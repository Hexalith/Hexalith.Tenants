"""Exercise the ordinary pack lifecycle against real stale and qualified DLLs."""

import asyncio
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
PACKAGES = ('Contracts', 'Server', 'Client', 'Testing', 'Aspire')


@dataclass(frozen=True)
class GuardCase:
    project: str
    target: str
    properties: tuple[str, ...]
    diagnostics: tuple[str, ...] = ()


async def guard_result(stream, project):
    """Read through one serialized task's completion marker, including its diagnostics."""
    lines = []
    while raw := await stream.readline():
        line = raw.decode().rstrip('\r\n')
        if not line.strip().startswith('GuardResult|'):
            lines.append(line)
            continue
        _, path, outcome = line.strip().split('|')
        if path != project or outcome not in ('true', 'false'):
            raise AssertionError(f'Unexpected or duplicate guard result for {project}: {line}')
        return outcome == 'true', lines
    raise AssertionError(f'Missing guard result for {project}: {lines}')


def check_guard_result(project, case, result):
    succeeded, lines = result
    errors = [line for line in lines if ': error ' in line]
    if succeeded != (not case.diagnostics) or len(errors) != int(bool(case.diagnostics)):
        raise AssertionError(f'Unexpected guard outcome for {project}: {result}')
    if case.diagnostics and (not errors[0].endswith(f'[{project}]')
                             or any(text not in errors[0] for text in case.diagnostics)):
        raise AssertionError(f'Expected {case.diagnostics} from {project}, got {errors[0]}')
    if list(Path(project).parent.rglob('*.nupkg')):
        raise AssertionError(f'Guard evaluation produced a package for {project}')


async def run_guard_batch(test, command, fixture, environment, projects, timeout):
    process = await asyncio.create_subprocess_exec(
        *command, cwd=fixture, env=environment, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        start_new_session=os.name == 'posix')
    try:
        for project, case in projects.items():
            try:
                result = await asyncio.wait_for(guard_result(process.stdout, project), timeout)
            except asyncio.TimeoutError:
                raise AssertionError(f'Guard timed out after {timeout}s for {project}: {case}') from None
            with test.subTest(project=case.project, target=case.target, properties=case.properties):
                check_guard_result(project, case, result)
        trailing, _ = await asyncio.wait_for(process.communicate(), timeout)
        test.assertFalse(trailing.strip(), f'Unexpected trailing output: {trailing}')
        test.assertEqual(process.returncode, int(any(case.diagnostics for case in projects.values())))
    finally:
        if process.returncode is None:
            try:
                if os.name == 'posix':
                    os.killpg(process.pid, signal.SIGKILL)
                else:
                    process.kill()
            except ProcessLookupError:
                pass
            await asyncio.wait_for(process.communicate(), 5)


def run_guards(test, fixture, environment, cases, *, timeout):
    # A unique project directory keeps obj/bin, target caching and error ownership
    # independent. ErrorAndContinue runs every case while still failing MSBuild.
    with tempfile.TemporaryDirectory(dir=fixture, prefix='guard-cases-') as temporary:
        root = Path(temporary)
        batches = []
        for batch_index, offset in enumerate(range(0, len(cases), 32)):
            driver = ET.Element('Project')
            target = ET.SubElement(driver, 'Target', Name='EvaluateGuards')
            projects = {}
            for index, case in enumerate(cases[offset:offset + 32], offset):
                project = root / str(index) / Path(case.project).name
                project.parent.mkdir()
                shutil.copyfile(fixture / case.project, project)
                projects[str(project)] = case
                properties = (*case.properties, f'PackageOutputPath={project.parent / "packages"}')
                ET.SubElement(target, 'MSBuild', Projects=str(project), Targets=case.target,
                              Properties=';'.join(properties), BuildInParallel='false',
                              ContinueOnError='ErrorAndContinue')
                ET.SubElement(target, 'Message', Importance='High',
                              Text=f'GuardResult|{project}|$(MSBuildLastTaskResult)')
            path = root / f'Batch-{batch_index}.proj'
            ET.ElementTree(driver).write(path, encoding='unicode')
            command = ['dotnet', 'msbuild', str(path), '-nologo', '-nr:false', '-m:1', '-tl:off',
                       '-verbosity:minimal', '-clp:NoSummary;ForceNoAlign']
            batches.append((command, projects))

        async def run_all():
            semaphore = asyncio.Semaphore(min(os.cpu_count() or 1, 4, max(1, len(batches))))

            async def run_one(command, projects):
                async with semaphore:
                    await run_guard_batch(
                        test,
                        command,
                        fixture,
                        {**environment, 'DOTNET_CLI_UI_LANGUAGE': 'en-US'},
                        projects,
                        timeout,
                    )

            await asyncio.gather(*(run_one(command, projects) for command, projects in batches))

        asyncio.run(run_all())


class GuardResultTests(unittest.TestCase):
    def test_missing_duplicate_and_unknown_results_are_rejected(self):
        async def read(output):
            stream = asyncio.StreamReader()
            stream.feed_data(output.encode())
            stream.feed_eof()
            for project in ('a', 'b'):
                await guard_result(stream, project)

        for output in ('GuardResult|a|false', 'GuardResult|a|false\nGuardResult|a|false',
                       'GuardResult|a|true\nGuardResult|other|false'):
            with self.subTest(output=output), self.assertRaises(AssertionError):
                asyncio.run(read(output))

    def test_deadline_restarts_only_after_a_complete_guard_result(self):
        with tempfile.TemporaryDirectory() as temporary:
            projects = {str(Path(temporary) / name): GuardCase(name, 'PrepareForBuild', ())
                        for name in ('first', 'second', 'stalled')}
            first, second, _ = projects
            child = f"""import time
for project in ({first!r}, {second!r}):
    time.sleep(0.6)
    print('GuardResult|' + project + '|true')
for _ in range(50):
    time.sleep(0.1)
    print('still working')
"""
            with self.assertRaisesRegex(AssertionError, 'timed out after 1s for .*stalled.*PrepareForBuild'):
                asyncio.run(run_guard_batch(self, [sys.executable, '-u', '-c', child], temporary, os.environ,
                                            projects, timeout=1))

    def test_a_rejected_case_cannot_pass_package_or_borrow_another_error(self):
        with tempfile.TemporaryDirectory() as temporary:
            project = str(Path(temporary) / 'guard.csproj')
            case = GuardCase(project, 'PrepareForBuild', (), ('expected', 'exact'))
            valid = (False, [f'guard: error : expected exact [{project}]'])
            check_guard_result(project, case, valid)
            for result in ((True, []), (False, ['guard: error : expected exact [other.csproj]']),
                           (False, [f'guard: error : expected [{project}]']), (False, [])):
                with self.subTest(result=result), self.assertRaises(AssertionError):
                    check_guard_result(project, case, result)
            package = Path(temporary) / 'packages' / 'nested' / 'unexpected.nupkg'
            package.parent.mkdir(parents=True)
            package.touch()
            with self.assertRaises(AssertionError):
                check_guard_result(project, case, valid)


class CatalogArtifactPackTests(unittest.TestCase):
    def test_tenants_uses_the_imported_package_catalog(self):
        builds = next(path for path in (ROOT / 'references/Hexalith.Builds', ROOT.parent / 'Hexalith.Builds')
                      if (path / 'Props/Directory.Packages.props').is_file())
        with tempfile.TemporaryDirectory(prefix='tenants-catalog-') as temporary:
            fixture = Path(temporary)
            for name in ('Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)
            props = fixture / 'references/Hexalith.Builds/Props/Directory.Packages.props'
            shutil.copytree(builds / 'Props', props.parent)
            catalog = ET.parse(props)
            expected = {
                'HexalithEventStoreVersion': '8.7.2',
                'HexalithMcpCliVersion': '6.7.3',
                'HexalithFrontComposerVersion': '6.7.4',
                'HexalithMemoriesVersion': '4.7.5',
                'HexalithPolymorphicSerializationsVersion': '2.7.6',
            }
            for name, value in expected.items():
                catalog.find('PropertyGroup/' + name).text = value
            catalog.write(props, encoding='utf-8')
            project = fixture / 'Hexalith.Tenants.csproj'
            project.write_text('<Project Sdk="Microsoft.NET.Sdk" />')
            command = ['dotnet', 'msbuild', project.name, '-nologo', '-p:Configuration=Release',
                       '-target:CollectPackageReferences', '-getProperty:' + ','.join(expected) + ',DefineConstants',
                       '-getItem:PackageVersion']
            result = subprocess.run(command, cwd=fixture, capture_output=True, text=True, timeout=60)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            evaluation = json.loads(result.stdout)
            properties = evaluation['Properties']
            constants = properties.pop('DefineConstants').split(';')
            self.assertEqual(properties, expected)
            self.assertIn('TENANTS_EVENTSTORE_REQUEST_PIPELINE', constants)
            packages = {row['Identity']: row['Version'] for row in evaluation['Items']['PackageVersion']}
            for package in ('Hexalith.EventStore.Contracts', 'Hexalith.EventStore.Server', 'Hexalith.McpCli.Abstractions',
                            'Hexalith.FrontComposer.Shell', 'Hexalith.Memories.Contracts', 'Hexalith.PolymorphicSerializations'):
                self.assertEqual(packages[package], expected['Hexalith' + package.split('.')[1] + 'Version'])
            for version in ('', '3.128.3'):
                with self.subTest(unusable_sdk=version):
                    catalog.find('PropertyGroup/HexalithEventStoreVersion').text = version
                    catalog.write(props, encoding='utf-8')
                    result = subprocess.run(command, cwd=fixture, capture_output=True, text=True, timeout=60)
                    self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)
                    self.assertIn('EventStore', result.stdout + result.stderr)

    def test_normal_pack_lifecycle_preserves_owner_legacy_and_stale_byte_refusals(self):
        builds = next(path for path in (ROOT / 'references/Hexalith.Builds', ROOT.parent / 'Hexalith.Builds')
                      if (path / 'Props/Directory.Packages.props').is_file())
        with tempfile.TemporaryDirectory(prefix='tenants-real-pack-guard-') as temporary:
            parent = Path(temporary)
            fixture = parent / 'Hexalith.Tenants'
            fixture.mkdir()
            shutil.copytree(builds / 'Props', parent / 'Hexalith.Builds/Props')
            for name in ('Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props', 'README.md', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)
            shutil.copytree(ROOT / 'tools/CatalogArtifactVerifier', fixture / 'tools/CatalogArtifactVerifier',
                            ignore=shutil.ignore_patterns('bin', 'obj'))

            # These compiled test fixtures exercise the pack guards without compiling
            # today's canonical Contracts sources against an obsolete producer API.
            # The synthetic external attribute assembly supplies only metadata shapes;
            # it is neither a producer package nor evidence of SDK qualification.
            attributes = fixture / 'references/CatalogAttributeFixture'
            attributes.mkdir(parents=True)
            (attributes / 'CatalogAttributeFixture.csproj').write_text(
                '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><IsPackable>false</IsPackable>'
                '</PropertyGroup></Project>')
            for namespace, name in (('Hexalith.EventStore.Contracts.Routing', 'RouteCatalogDeclarationSourceAttribute'),
                                    ('Hexalith.EventStore.DomainService', 'RouteCatalogAdapterSourceAttribute')):
                (attributes / (name + '.cs')).write_text(
                    f'namespace {namespace};\n[AttributeUsage(AttributeTargets.Assembly)]\n'
                    f'public sealed class {name} : Attribute\n{{\n    public {name}(Type source) {{ }}\n}}\n')
            solution = ET.Element('Solution')
            for package in PACKAGES:
                directory = fixture / ('src/Hexalith.Tenants.' + package)
                directory.mkdir(parents=True)
                project = ET.Element('Project', Sdk='Microsoft.NET.Sdk')
                references = ET.SubElement(project, 'ItemGroup')
                ET.SubElement(references, 'ProjectReference', Include='../../references/CatalogAttributeFixture/CatalogAttributeFixture.csproj')
                dependencies = ('Server',) if package == 'Testing' else ('Contracts',) if package in ('Server', 'Client') else ()
                for dependency in dependencies:
                    ET.SubElement(references, 'ProjectReference',
                                  Include=f'../Hexalith.Tenants.{dependency}/Hexalith.Tenants.{dependency}.csproj')
                project_path = directory / ('Hexalith.Tenants.' + package + '.csproj')
                ET.ElementTree(project).write(project_path, encoding='unicode')
                (directory / 'FixtureMarker.cs').write_text(f'namespace Hexalith.Tenants.{package};\npublic sealed class FixtureMarker;\n')
                ET.SubElement(solution, 'Project', Path=str(project_path.relative_to(fixture)))
            ET.ElementTree(solution).write(fixture / 'PackFixtures.slnx', encoding='unicode')

            environment = os.environ.copy()
            for key in ('CustomBeforeDirectoryBuildProps', 'CustomAfterMicrosoftCommonProps', 'CustomBeforeDirectoryBuildTargets',
                        'CustomAfterDirectoryBuildTargets', 'AfterMicrosoftNETSdkTargets', 'HEXALITH_SOURCE_MAPPING_HASH'):
                environment.pop(key, None)
            common = ['-c', 'Release', '-m:1', '-nr:false', '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true']

            def run(*arguments, cwd=fixture):
                return subprocess.run(['dotnet', *arguments], cwd=cwd, env=environment,
                                      capture_output=True, text=True, timeout=120)

            def project(package):
                return f'src/Hexalith.Tenants.{package}/Hexalith.Tenants.{package}.csproj'

            def binary(package, assembly=None):
                return fixture / f'src/Hexalith.Tenants.{package}/bin/Release/net11.0/Hexalith.Tenants.{assembly or package}.dll'

            workers = min(os.cpu_count() or 1, 4)
            built = run('build', 'PackFixtures.slnx', *common, '-warnaserror')
            self.assertEqual(built.returncode, 0, built.stdout + built.stderr)
            verifier_built = run('build', 'tools/CatalogArtifactVerifier/CatalogArtifactVerifier.csproj',
                                 '-c', 'Release', '-m:1', '-nr:false')
            self.assertEqual(verifier_built.returncode, 0, verifier_built.stdout + verifier_built.stderr)
            stale = {package: binary(package).read_bytes() for package in ('Contracts', 'Server')}
            canonical_guard_cases = (
                    ('HexalithEventStoreVersion', '3.128.4', 'Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0'),
                    ('HexalithEventStoreVersion', '3.133.0', 'Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0'),
                    ('HexalithEventStoreVersion', '4.2.0-preview.1', "Catalog SDK selection '4.2.0-preview.1' is not qualified"),
                    ('HexalithEventStoreVersion', '4.2.1', "Catalog SDK selection '4.2.1' is not qualified"),
                    ('HexalithEventStoreVersion', '4.3.0', "Catalog SDK selection '4.3.0' is not qualified"),
                    ('HexalithEventStoreVersion', '5.0.0', "Catalog SDK selection '5.0.0' is not qualified"),
                    ('HexalithEventStoreVersion', '5.0.1-preview.1', "Catalog SDK selection '5.0.1-preview.1' is not qualified"),
                    ('HexalithEventStoreVersion', '5.0.2', "Catalog SDK selection '5.0.2' is not qualified"),
                    ('HexalithEventStoreVersion', '5.1.2', "Catalog SDK selection '5.1.2' is not qualified"),
                    ('HexalithEventStoreVersion', '5.1.1-preview.1', "Catalog SDK selection '5.1.1-preview.1' is not qualified"),
                    ('HexalithEventStoreVersion', '5.1.0-preview.1', "Catalog SDK selection '5.1.0-preview.1' is not qualified"),
                    ('HexalithMcpCliVersion', '1.1.0', 'Canonical Tenants packages require McpCli.Abstractions from the Builds catalog'),
                    ('HexalithMcpCliVersion', '2.0.1', 'Canonical Tenants packages require McpCli.Abstractions from the Builds catalog'))
            with ThreadPoolExecutor(max_workers=workers) as pool:
                rejected_builds = list(pool.map(
                    lambda item: (item, run('build', project('Contracts'), '--no-restore', *common,
                                            f'-p:{item[0]}={item[1]}')),
                    canonical_guard_cases))
            for (property_name, _, diagnostic), rejected in rejected_builds:
                with self.subTest(canonical_guard=property_name):
                    self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                    self.assertIn(diagnostic, rejected.stdout + rejected.stderr)
            # Only snapshot-capable current production cohorts may build current packages.
            canonical_sdks = ('5.3.0', '5.3.1', '5.4.0', '5.5.1', '5.5.2', '5.6.0', '5.7.1', '5.8.0')

            def build_canonical_sdk(sdk):
                clone = parent / f'Hexalith.Tenants-sdk-{sdk}'
                shutil.copytree(fixture, clone)
                return sdk, run('build', 'PackFixtures.slnx', *common, '-warnaserror',
                                '-p:HexalithEventStoreVersion=' + sdk, cwd=clone)

            with ThreadPoolExecutor(max_workers=workers) as pool:
                sdk_builds = list(pool.map(build_canonical_sdk, canonical_sdks))
            for sdk, compatible in sdk_builds:
                with self.subTest(canonical_sdk=sdk):
                    self.assertEqual(compatible.returncode, 0, compatible.stdout + compatible.stderr)
            package_mode = ('UseHexalithProjectReferences=false', 'UseNuGetDeps=true')
            guards = []
            for mcp, accepted in (('6.0.0', True), ('5.0.3', False)):
                guards.append(GuardCase(project('Contracts'),
                    'ValidateCatalogSdkSelection;ValidateCanonicalBoundaryPackageCohort',
                    (*package_mode, 'HexalithEventStoreVersion=6.0.0', 'HexalithMcpCliVersion=' + mcp),
                    () if accepted else ("Catalog SDK selection '6.0.0' is not qualified",)))
            # The sibling Builds catalog supplies both defaults.
            catalog = ET.parse(parent / 'Hexalith.Builds/Props/Directory.Packages.props')
            defaults = catalog.findall('PropertyGroup/HexalithEventStoreVersion')
            self.assertEqual(len(defaults), 1, 'Expected one EventStore default in the Builds catalog')
            sdk_version = defaults[0].text
            self.assertRegex(sdk_version or '', r'\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\Z')
            expected = {'HexalithEventStoreVersion': sdk_version,
                        'HexalithMcpCliVersion': catalog.findtext('PropertyGroup/HexalithMcpCliVersion')}
            for options in ((), ('-p:Configuration=Release', '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true')):
                with self.subTest(defaults=options):
                    selected = run('msbuild', project('Contracts'), '-nologo', *options,
                                   '-getProperty:HexalithEventStoreVersion,HexalithMcpCliVersion')
                    self.assertEqual(selected.returncode, 0, selected.stdout + selected.stderr)
                    self.assertEqual(json.loads(selected.stdout)['Properties'], expected)
            for selected_mcp, catalog_mcp, should_pass in (
                    ('5.0.4', '5.0.4', True),
                    ('5.0.4', '6.0.0', False),
                    ('5.0.4-preview.1', '5.0.4-preview.1', False)):
                guards.append(GuardCase(project('Contracts'), 'ValidateCanonicalBoundaryPackageCohort',
                    ('Configuration=Release', *package_mode, f'HexalithMcpCliVersion={selected_mcp}',
                     f'HexalithCatalogMcpCliVersion={catalog_mcp}'),
                    () if should_pass else ('Canonical Tenants packages require McpCli.Abstractions from the Builds catalog',)))
            rejected_pack_cases = []
            for package in PACKAGES:
                rejected_pack_cases.append((
                    {'old_mcpcli_current_package': package},
                    package,
                    parent / ('old-mcpcli-rejected-' + package),
                    '-p:HexalithMcpCliVersion=1.1.0',
                    'Canonical Tenants packages require McpCli.Abstractions from the Builds catalog',
                ))
                for sdk in ('3.128.4', '3.133.0', '4.0.4', '4.1.0', '4.2.0', '5.0.1', '5.1.1', '5.2.0'):
                    rejected_pack_cases.append((
                        {'old_sdk_current_package': package, 'sdk': sdk},
                        package,
                        parent / ('old-sdk-rejected-' + package + '-' + sdk),
                        '-p:HexalithEventStoreVersion=' + sdk,
                        'Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0',
                    ))
                    for entry in ('CollectPackageReferences', 'PrepareForBuild'):
                        guards.append(GuardCase(project(package), entry,
                            ('HexalithEventStoreFromSource=false', 'HexalithEventStoreVersion=' + sdk),
                            ('Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0',)))
            with ThreadPoolExecutor(max_workers=workers) as pool:
                rejected_packs = list(pool.map(
                    lambda item: (item, run('pack', project(item[1]), '--no-build', '--no-restore', *common,
                                            '-p:CatalogArtifactVerifierNoBuild=true', item[3], '--output', str(item[2]))),
                    rejected_pack_cases))
            for (subtest_kwargs, _, output, _, diagnostic), packed in rejected_packs:
                with self.subTest(**subtest_kwargs):
                    self.assertNotEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                    self.assertIn(diagnostic, packed.stdout + packed.stderr)
                    self.assertFalse(list(output.glob('*.nupkg')))
            run_guards(self, fixture, environment, guards, timeout=120)

            for package, namespace, attribute, declaration, members in (
                    ('Contracts', 'Hexalith.EventStore.Contracts.Routing', 'RouteCatalogDeclarationSource',
                     'TenantCatalogDeclarations', 'public static object[] Operations { get; } = [];'),
                    ('Server', 'Hexalith.EventStore.DomainService', 'RouteCatalogAdapterSource', 'TenantIntentAdapters', '')):
                (fixture / f'src/Hexalith.Tenants.{package}/{declaration}.cs').write_text(
                    f'[assembly: {namespace}.{attribute}(typeof(Hexalith.Tenants.{package}.Routing.{declaration}))]\n'
                    f'namespace Hexalith.Tenants.{package}.Routing;\npublic static class {declaration} {{ {members} }}\n')
            built = run('build', 'PackFixtures.slnx', *common, '-warnaserror')
            self.assertEqual(built.returncode, 0, built.stdout + built.stderr)
            with ThreadPoolExecutor(max_workers=workers) as pool:
                qualified_packs = list(pool.map(
                    lambda package: (package, parent / ('qualified-' + package),
                                     run('pack', project(package), '--no-build', '--no-restore', *common,
                                         '-p:CatalogArtifactVerifierNoBuild=true', '--output', str(parent / ('qualified-' + package)))),
                    PACKAGES))
            for package, output, packed in qualified_packs:
                with self.subTest(qualified_package=package):
                    self.assertEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                    self.assertIn('Actual pack-target catalog enrollment verified: Hexalith.Tenants.' + package,
                                  packed.stdout + packed.stderr)
                    archives = list(output.glob('*.nupkg'))
                    self.assertEqual(len(archives), 1)
                    with zipfile.ZipFile(archives[0]) as archive:
                        self.assertEqual(archive.read(f'lib/net11.0/Hexalith.Tenants.{package}.dll'), binary(package).read_bytes())

            stale_cases = (('Contracts', 'Contracts'), ('Server', 'Server'), ('Server', 'Contracts'),
                           ('Client', 'Contracts'), ('Testing', 'Contracts'), ('Testing', 'Server'))

            def run_stale_pack(pair):
                package, assembly = pair
                clone = parent / f'Hexalith.Tenants-stale-{package}-{assembly}'
                shutil.copytree(fixture, clone)
                (clone / f'src/Hexalith.Tenants.{package}/bin/Release/net11.0/Hexalith.Tenants.{assembly}.dll').write_bytes(stale[assembly])
                output = parent / ('rejected-' + package + '-' + assembly)
                packed = run('pack', project(package), '--no-build', '--no-restore', *common,
                             '-p:CatalogArtifactVerifierNoBuild=true', '--output', str(output), cwd=clone)
                return package, assembly, output, packed

            with ThreadPoolExecutor(max_workers=workers) as pool:
                stale_packs = list(pool.map(run_stale_pack, stale_cases))
            for package, assembly, output, packed in stale_packs:
                with self.subTest(package=package, stale_assembly=assembly):
                    self.assertNotEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                    self.assertIn('Catalog artifact publication refused', packed.stdout + packed.stderr)
                    self.assertFalse(list(output.glob('*.nupkg')), 'A rejected stale DLL must not produce any archive.')


    def test_solution_build_allows_foreign_generated_packages_with_their_own_sdk(self):
        builds = next(path for path in (ROOT / 'references/Hexalith.Builds', ROOT.parent / 'Hexalith.Builds')
                      if (path / 'Props/Directory.Packages.props').is_file())
        with tempfile.TemporaryDirectory(prefix='tenants-foreign-pack-boundary-') as temporary:
            parent = Path(temporary)
            fixture = parent / 'Hexalith.Tenants'
            fixture.mkdir()
            shutil.copytree(builds / 'Props', parent / 'Hexalith.Builds/Props')
            for name in ('Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props',
                         'Directory.Solution.targets', 'README.md', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)
            solution = ET.Element('Solution')
            for package in ('Aspire', 'ServiceDefaults', 'UniqueIds'):
                directory = fixture / ('references/Foreign/Hexalith.Commons.' + package)
                directory.mkdir(parents=True)
                project = directory / ('Hexalith.Commons.' + package + '.csproj')
                project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                                   '<HexalithEventStoreVersion>3.128.4</HexalithEventStoreVersion>'
                                   '<GeneratePackageOnBuild>true</GeneratePackageOnBuild>'
                                   '<Version>1.0.0</Version></PropertyGroup></Project>')
                ET.SubElement(solution, 'Project', Path=str(project.relative_to(fixture)))
            ET.ElementTree(solution).write(fixture / 'Foreign.slnx', encoding='unicode')
            built = subprocess.run(['dotnet', 'build', 'Foreign.slnx', '-c', 'Release', '-m:1', '-nr:false', '-warnaserror'],
                                   cwd=fixture, capture_output=True, text=True, timeout=120)
            self.assertEqual(built.returncode, 0, built.stdout + built.stderr)
            for package in ('Aspire', 'ServiceDefaults', 'UniqueIds'):
                directory = fixture / ('references/Foreign/Hexalith.Commons.' + package)
                self.assertEqual(len(list((directory / 'bin/Release').glob('*.nupkg'))), 1)
                selected = subprocess.run(['dotnet', 'msbuild', str(directory / ('Hexalith.Commons.' + package + '.csproj')),
                                           '-nologo', '-getProperty:HexalithEventStoreVersion'], cwd=fixture,
                                          capture_output=True, text=True, timeout=30)
                self.assertEqual(selected.returncode, 0, selected.stdout + selected.stderr)
                self.assertEqual(selected.stdout.strip(), '3.128.4')

    def test_domain_host_enforces_canonical_eventstore_cohort_floor(self):
        builds = next(path for path in (ROOT / 'references/Hexalith.Builds', ROOT.parent / 'Hexalith.Builds')
                      if (path / 'Props/Directory.Packages.props').is_file())
        with tempfile.TemporaryDirectory(prefix='tenants-host-cohort-guard-') as temporary:
            parent = Path(temporary)
            fixture = parent / 'Hexalith.Tenants'
            fixture.mkdir()
            shutil.copytree(builds / 'Props', parent / 'Hexalith.Builds/Props')
            for name in ('Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props', 'README.md', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)
            host_directory = fixture / 'src/Hexalith.Tenants'
            host_directory.mkdir(parents=True)
            shutil.copyfile(ROOT / 'src/Hexalith.Tenants/Hexalith.Tenants.csproj', host_directory / 'Hexalith.Tenants.csproj')

            environment = os.environ.copy()
            for key in ('CustomBeforeDirectoryBuildProps', 'CustomAfterMicrosoftCommonProps', 'CustomBeforeDirectoryBuildTargets',
                        'CustomAfterDirectoryBuildTargets', 'AfterMicrosoftNETSdkTargets', 'HEXALITH_SOURCE_MAPPING_HASH'):
                environment.pop(key, None)

            host_project = 'src/Hexalith.Tenants/Hexalith.Tenants.csproj'
            cohort_diagnostic = 'Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0'
            mcp_diagnostic = 'Canonical Tenants packages require McpCli.Abstractions from the Builds catalog'

            guards = []

            def add(entry, sdk, use_published_sdk, diagnostic=None, *extra):
                properties = ('UseHexalithProjectReferences=false', 'UseNuGetDeps=true',
                              'HexalithEventStoreFromSource=false', 'HexalithEventStoreVersion=' + sdk,
                              'HexalithUsePublishedSdkForHostedTests=' + use_published_sdk, *extra)
                guards.append(GuardCase(host_project, entry, properties, (diagnostic,) if diagnostic else ()))

            for use_published_sdk in ('false', 'true'):
                for sdk in ('4.0.4', '5.0.1', '5.2.0'):
                    for entry in ('CollectPackageReferences', 'PrepareForBuild'):
                        add(entry, sdk, use_published_sdk, cohort_diagnostic)
                for sdk in ('4.0.4', '5.0.1'):
                    for entry in ('Publish', 'PublishContainer'):
                        add(entry, sdk, use_published_sdk, cohort_diagnostic, 'NoBuild=true')
                for entry in ('CollectPackageReferences', 'PrepareForBuild', 'Publish', 'PublishContainer'):
                    extra = ('NoBuild=true',) if entry in ('Publish', 'PublishContainer') else ()
                    add(entry, '5.6.0', use_published_sdk, mcp_diagnostic, 'HexalithMcpCliVersion=2.0.0', *extra)

            for sdk in ('5.3.0', '5.3.1', '5.4.0', '5.5.1', '5.5.2', '5.6.0', '5.7.1', '5.8.0'):
                entries = ('CollectPackageReferences', 'PrepareForBuild') if sdk in ('5.3.0', '5.8.0') else ('CollectPackageReferences',)
                hosted_modes = ('false', 'true') if sdk in ('5.3.0', '5.8.0') else ('false',)
                for use_published_sdk in hosted_modes:
                    for entry in entries:
                        add(entry, sdk, use_published_sdk)
            run_guards(self, fixture, environment, guards, timeout=60)

    def test_canonical_boundary_cohort_enforces_exact_three_part_semver_policy(self):
        builds = next(path for path in (ROOT / 'references/Hexalith.Builds', ROOT.parent / 'Hexalith.Builds')
                      if (path / 'Props/Directory.Packages.props').is_file())
        with tempfile.TemporaryDirectory(prefix='tenants-canonical-alias-policy-') as temporary:
            parent = Path(temporary)
            fixture = parent / 'Hexalith.Tenants'
            fixture.mkdir()
            shutil.copytree(builds / 'Props', parent / 'Hexalith.Builds/Props')
            for name in ('Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props', 'README.md', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)

            projects = {}
            for package in PACKAGES:
                directory = fixture / ('src/Hexalith.Tenants.' + package)
                directory.mkdir(parents=True)
                project_path = directory / ('Hexalith.Tenants.' + package + '.csproj')
                project_path.write_text('<Project Sdk="Microsoft.NET.Sdk" />')
                projects['Hexalith.Tenants.' + package] = str(project_path.relative_to(fixture))

            host_directory = fixture / 'src/Hexalith.Tenants'
            host_directory.mkdir(parents=True)
            shutil.copyfile(ROOT / 'src/Hexalith.Tenants/Hexalith.Tenants.csproj', host_directory / 'Hexalith.Tenants.csproj')
            projects['Hexalith.Tenants'] = 'src/Hexalith.Tenants/Hexalith.Tenants.csproj'

            environment = os.environ.copy()
            for key in ('CustomBeforeDirectoryBuildProps', 'CustomAfterMicrosoftCommonProps', 'CustomBeforeDirectoryBuildTargets',
                        'CustomAfterDirectoryBuildTargets', 'AfterMicrosoftNETSdkTargets', 'HEXALITH_SOURCE_MAPPING_HASH'):
                environment.pop(key, None)

            eventstore_diagnostic = 'Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0'
            exact_semver_diagnostic = 'exact 3-part canonical SemVer'
            mcp_diagnostic = 'Canonical Tenants packages require McpCli.Abstractions from the Builds catalog'

            def evaluate(project_path, target, sdk, *extra_args):
                return subprocess.run(
                    ['dotnet', 'msbuild', project_path, '-nologo', '-nr:false', '-target:' + target,
                     '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true',
                     '-p:HexalithEventStoreFromSource=false', '-p:HexalithMcpCliFromSource=false',
                     '-p:HexalithEventStoreVersion=' + sdk, *extra_args],
                    cwd=fixture, env=environment, capture_output=True, text=True, timeout=60)

            # ValidateCatalogSdkSelection and ValidatePublishedCatalogSdk retain alias normalization.
            alias_cases = (
                    ('5.3.0.0', '5.3.0'),
                    ('5.6.0+sha', '5.6.0'),
                    ('5.6.0.0+sha', '5.6.0'),
                    ('5.1.0.0', '5.1.0'),
                    ('5.1.0+sha', '5.1.0'),
                    ('5.2.0.0', '5.2.0'),
                    ('5.2.0+sha', '5.2.0'))
            with ThreadPoolExecutor(max_workers=min(os.cpu_count() or 1, 4)) as pool:
                alias_results = list(pool.map(
                    lambda pair: (pair[0], pair[1], evaluate(
                        projects['Hexalith.Tenants.Contracts'],
                        'ValidateCatalogSdkSelection;ValidatePublishedCatalogSdk',
                        pair[0],
                        '-getProperty:HexalithTenantsCatalogSdkVersion,HexalithTenantsCatalogArtifactsAvailable')),
                    alias_cases))
            for alias, normalized, result in alias_results:
                with self.subTest(normalized_alias=alias):
                    self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                    properties = json.loads(result.stdout)['Properties']
                    self.assertEqual(properties['HexalithTenantsCatalogSdkVersion'], normalized)
                    self.assertEqual(properties['HexalithTenantsCatalogArtifactsAvailable'], 'true')

            guards = []

            def add(project_path, target, sdk, diagnostics=(), *extra):
                properties = ('UseHexalithProjectReferences=false', 'UseNuGetDeps=true',
                              'HexalithEventStoreFromSource=false', 'HexalithMcpCliFromSource=false',
                              'HexalithEventStoreVersion=' + sdk, *extra)
                guards.append(GuardCase(project_path, target, properties, diagnostics))

            for malformed in ('5.3.0.1', '5.6.0-rc.1', '5.6.0+'):
                add(projects['Hexalith.Tenants.Contracts'], 'ValidateCatalogSdkSelection', malformed,
                    ('is not qualified',))
                add(projects['Hexalith.Tenants.Contracts'], 'ValidatePublishedCatalogSdk', malformed,
                    ('Published Tenants packages require the qualified EventStore',))

            # ValidateCanonicalBoundaryPackageCohort accepts only exact 3-part canonical 5.3.0..5.8.0
            # and rejects aliases, historical cohorts/aliases, and malformed versions across all 5 packages + host.
            rejected_versions = (
                '5.3.0.0', '5.6.0+sha', '5.6.0.0+sha',
                '5.1.0', '5.1.0.0', '5.1.0+sha',
                '5.2.0', '5.2.0.0', '5.2.0+sha',
                '5.3.0.1', '5.6.0-rc.1', '5.6.0+', '8.1.0.0', '8.1.0+sha', '8.1.0-preview.1',
            )
            cohort = 'ValidateCanonicalBoundaryPackageCohort'
            for project_path in projects.values():
                for sdk in ('5.3.0', '5.8.0'):
                    add(project_path, cohort, sdk)
                add(project_path, cohort, '8.1.0', (), 'HexalithMcpCliVersion=6.0.5')
                add(project_path, cohort, '8.1.0', ('requires the matching McpCli',),
                    'HexalithMcpCliVersion=6.0.4', 'HexalithCatalogMcpCliVersion=6.0.4')
                for sdk in rejected_versions:
                    add(project_path, cohort, sdk, (eventstore_diagnostic, exact_semver_diagnostic))
                for mcp_override in ('5.0.0', '5.0.1', '5.0.2', '6.0.0.0', '6.0.0+sha', '6.0.0.0+sha', '6.0.1',
                                     '6.0.2', '6.0.3', '6.0.4', '6.0.5.0', '6.0.5+sha'):
                    add(project_path, cohort, '5.6.0', (mcp_diagnostic, exact_semver_diagnostic),
                        'HexalithMcpCliVersion=' + mcp_override)

            # Prove aliases are blocked in the real restore/build lifecycle even though catalog selection normalizes them.
            for name in ('Hexalith.Tenants.Contracts', 'Hexalith.Tenants'):
                for alias in ('5.3.0.0', '5.6.0+sha', '5.6.0.0+sha', '5.1.0.0', '5.2.0+sha'):
                    add(projects[name], 'CollectPackageReferences', alias, (eventstore_diagnostic, exact_semver_diagnostic))
            run_guards(self, fixture, environment, guards, timeout=60)


if __name__ == '__main__':
    unittest.main()
