"""Exercise the ordinary pack lifecycle against real stale and qualified DLLs."""

import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
PACKAGES = ('Contracts', 'Server', 'Client', 'Testing', 'Aspire')


class CatalogArtifactPackTests(unittest.TestCase):
    def test_tenants_pins_cli_independently_of_the_builds_default(self):
        with tempfile.TemporaryDirectory(prefix='tenants-cli-pin-') as temporary:
            fixture = Path(temporary)
            for name in ('Directory.Build.props', 'Directory.Packages.props', 'global.json'):
                shutil.copyfile(ROOT / name, fixture / name)
            props = fixture / 'references/Hexalith.Builds/Props/Directory.Packages.props'
            props.parent.mkdir(parents=True)
            props.write_text("""<Project><PropertyGroup>
                <HexalithVersionsLoaded>true</HexalithVersionsLoaded>
                <HexalithEventStoreVersion>7.1.0</HexalithEventStoreVersion>
                <HexalithMcpCliVersion Condition="'$(HexalithMcpCliVersion)' == ''">5.0.4</HexalithMcpCliVersion>
            </PropertyGroup></Project>""")
            project = fixture / 'Hexalith.Tenants.Contracts.csproj'
            project.write_text('<Project Sdk="Microsoft.NET.Sdk" />')
            result = subprocess.run(['dotnet', 'msbuild', project.name, '-nologo', '-p:Configuration=Release',
                                     '-getProperty:HexalithEventStoreVersion,HexalithMcpCliVersion'],
                                    cwd=fixture, capture_output=True, text=True, timeout=60)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertEqual(json.loads(result.stdout)['Properties'],
                             {'HexalithEventStoreVersion': '7.1.0', 'HexalithMcpCliVersion': '6.0.0'})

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

            def run(*arguments):
                return subprocess.run(['dotnet', *arguments], cwd=fixture, env=environment,
                                      capture_output=True, text=True, timeout=120)

            def project(package):
                return f'src/Hexalith.Tenants.{package}/Hexalith.Tenants.{package}.csproj'

            def binary(package, assembly=None):
                return fixture / f'src/Hexalith.Tenants.{package}/bin/Release/net11.0/Hexalith.Tenants.{assembly or package}.dll'

            built = run('build', 'PackFixtures.slnx', *common, '-warnaserror')
            self.assertEqual(built.returncode, 0, built.stdout + built.stderr)
            stale = {package: binary(package).read_bytes() for package in ('Contracts', 'Server')}
            for property_name, version, diagnostic in (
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
                    ('HexalithMcpCliVersion', '1.1.0', 'Canonical Tenants packages require McpCli.Abstractions 6.0.0'),
                    ('HexalithMcpCliVersion', '2.0.1', 'Canonical Tenants packages require McpCli.Abstractions 6.0.0')):
                with self.subTest(canonical_guard=property_name):
                    rejected = run('build', project('Contracts'), '--no-restore', *common,
                                   f'-p:{property_name}={version}')
                    self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                    self.assertIn(diagnostic, rejected.stdout + rejected.stderr)
            # Only snapshot-capable current production cohorts may build current packages.
            for sdk in ('5.3.0', '5.3.1', '5.4.0', '5.5.1', '5.5.2', '5.6.0', '5.7.1', '5.8.0'):
                with self.subTest(canonical_sdk=sdk):
                    compatible = run('build', 'PackFixtures.slnx', *common, '-warnaserror',
                                     '-p:HexalithEventStoreVersion=' + sdk)
                    self.assertEqual(compatible.returncode, 0, compatible.stdout + compatible.stderr)
            for mcp, accepted in (('6.0.0', True), ('5.0.3', False)):
                with self.subTest(explicit_sdk='6.0.0', mcp=mcp):
                    paired = run('msbuild', project('Contracts'), '-nologo',
                                 '-target:ValidateCatalogSdkSelection;ValidateCanonicalBoundaryPackageCohort',
                                 '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true',
                                 '-p:HexalithEventStoreVersion=6.0.0', '-p:HexalithMcpCliVersion=' + mcp)
                    self.assertEqual(paired.returncode == 0, accepted, paired.stdout + paired.stderr)
                    if not accepted:
                        self.assertIn("Catalog SDK selection '6.0.0' is not qualified", paired.stdout + paired.stderr)
            # Builds supplies the default SDK. Tenants pins the CLI independently.
            catalog = ET.parse(parent / 'Hexalith.Builds/Props/Directory.Packages.props')
            defaults = catalog.findall('PropertyGroup/HexalithEventStoreVersion')
            self.assertEqual(len(defaults), 1, 'Expected one EventStore default in the Builds catalog')
            sdk_version = defaults[0].text
            self.assertRegex(sdk_version or '', r'\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\Z')
            expected = {'HexalithEventStoreVersion': sdk_version, 'HexalithMcpCliVersion': '6.0.0'}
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
                with self.subTest(selected_mcp=selected_mcp, catalog_mcp=catalog_mcp):
                    guard = run('msbuild', project('Contracts'), '-nologo', '-target:ValidateCanonicalBoundaryPackageCohort',
                                '-p:Configuration=Release', '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true',
                                f'-p:HexalithMcpCliVersion={selected_mcp}', f'-p:HexalithCatalogMcpCliVersion={catalog_mcp}')
                    self.assertEqual(guard.returncode == 0, should_pass, guard.stdout + guard.stderr)
                    if not should_pass:
                        self.assertIn('Canonical Tenants packages require McpCli.Abstractions 6.0.0', guard.stdout + guard.stderr)
            for package in PACKAGES:
                with self.subTest(old_mcpcli_current_package=package):
                    output = parent / ('old-mcpcli-rejected-' + package)
                    packed = run('pack', project(package), '--no-build', '--no-restore', *common,
                                 '-p:HexalithMcpCliVersion=1.1.0', '--output', str(output))
                    self.assertNotEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                    self.assertIn('Canonical Tenants packages require McpCli.Abstractions 6.0.0', packed.stdout + packed.stderr)
                    self.assertFalse(list(output.glob('*.nupkg')))
                for sdk in ('3.128.4', '3.133.0', '4.0.4', '4.1.0', '4.2.0', '5.0.1', '5.1.1', '5.2.0'):
                    with self.subTest(old_sdk_current_package=package, sdk=sdk):
                        output = parent / ('old-sdk-rejected-' + package + '-' + sdk)
                        # GenerateNuspec must refuse incompatible metadata even with a valid existing DLL.
                        packed = run('pack', project(package), '--no-build', '--no-restore', *common,
                                     '-p:HexalithEventStoreVersion=' + sdk, '--output', str(output))
                        self.assertNotEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                        self.assertIn('Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0', packed.stdout + packed.stderr)
                        self.assertFalse(list(output.glob('*.nupkg')))
                        for entry in ('CollectPackageReferences', 'PrepareForBuild'):
                            rejected = run('msbuild', project(package), '-nologo', '-target:' + entry,
                                           '-p:HexalithEventStoreFromSource=false', '-p:HexalithEventStoreVersion=' + sdk)
                            self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                            self.assertIn('Current Tenants packages require EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1 or 5.8.0', rejected.stdout + rejected.stderr)

            for package, namespace, attribute, declaration, members in (
                    ('Contracts', 'Hexalith.EventStore.Contracts.Routing', 'RouteCatalogDeclarationSource',
                     'TenantCatalogDeclarations', 'public static object[] Operations { get; } = [];'),
                    ('Server', 'Hexalith.EventStore.DomainService', 'RouteCatalogAdapterSource', 'TenantIntentAdapters', '')):
                (fixture / f'src/Hexalith.Tenants.{package}/{declaration}.cs').write_text(
                    f'[assembly: {namespace}.{attribute}(typeof(Hexalith.Tenants.{package}.Routing.{declaration}))]\n'
                    f'namespace Hexalith.Tenants.{package}.Routing;\npublic static class {declaration} {{ {members} }}\n')
            built = run('build', 'PackFixtures.slnx', *common, '-warnaserror')
            self.assertEqual(built.returncode, 0, built.stdout + built.stderr)
            for package in PACKAGES:
                with self.subTest(qualified_package=package):
                    output = parent / ('qualified-' + package)
                    packed = run('pack', project(package), '--no-build', '--no-restore', *common, '--output', str(output))
                    self.assertEqual(packed.returncode, 0, packed.stdout + packed.stderr)
                    self.assertIn('Actual pack-target catalog enrollment verified: Hexalith.Tenants.' + package,
                                  packed.stdout + packed.stderr)
                    archives = list(output.glob('*.nupkg'))
                    self.assertEqual(len(archives), 1)
                    with zipfile.ZipFile(archives[0]) as archive:
                        self.assertEqual(archive.read(f'lib/net11.0/Hexalith.Tenants.{package}.dll'), binary(package).read_bytes())
            for package, assembly in (('Contracts', 'Contracts'), ('Server', 'Server'), ('Server', 'Contracts'),
                                      ('Client', 'Contracts'), ('Testing', 'Contracts'), ('Testing', 'Server')):
                with self.subTest(package=package, stale_assembly=assembly):
                    target = binary(package, assembly)
                    qualified = target.read_bytes()
                    target.write_bytes(stale[assembly])
                    output = parent / ('rejected-' + package + '-' + assembly)
                    try:
                        packed = run('pack', project(package), '--no-build', '--no-restore', *common, '--output', str(output))
                    finally:
                        target.write_bytes(qualified)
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
            mcp_diagnostic = 'Canonical Tenants packages require McpCli.Abstractions 6.0.0'

            def evaluate(entry, sdk, use_published_sdk, *extra_args):
                return subprocess.run(
                    ['dotnet', 'msbuild', host_project, '-nologo', '-nr:false', '-target:' + entry,
                     '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true',
                     '-p:HexalithEventStoreFromSource=false', '-p:HexalithEventStoreVersion=' + sdk,
                     '-p:HexalithUsePublishedSdkForHostedTests=' + use_published_sdk, *extra_args],
                    cwd=fixture, env=environment, capture_output=True, text=True, timeout=60)

            for use_published_sdk in ('false', 'true'):
                for sdk in ('4.0.4', '5.0.1', '5.2.0'):
                    for entry in ('CollectPackageReferences', 'PrepareForBuild'):
                        with self.subTest(rejected_host_sdk=sdk, entry=entry, use_published_sdk=use_published_sdk):
                            rejected = evaluate(entry, sdk, use_published_sdk)
                            self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                            self.assertIn(cohort_diagnostic, rejected.stdout + rejected.stderr)

                for sdk in ('4.0.4', '5.0.1'):
                    for entry in ('Publish', 'PublishContainer'):
                        with self.subTest(rejected_host_nobuild=sdk, entry=entry, use_published_sdk=use_published_sdk):
                            rejected = evaluate(entry, sdk, use_published_sdk, '-p:NoBuild=true')
                            self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                            self.assertIn(cohort_diagnostic, rejected.stdout + rejected.stderr)

                for entry in ('CollectPackageReferences', 'PrepareForBuild', 'Publish', 'PublishContainer'):
                    with self.subTest(rejected_host_mcpcli=entry, use_published_sdk=use_published_sdk):
                        extra = ('-p:HexalithMcpCliVersion=2.0.0', '-p:NoBuild=true') if entry in ('Publish', 'PublishContainer') else ('-p:HexalithMcpCliVersion=2.0.0',)
                        rejected = evaluate(entry, '5.6.0', use_published_sdk, *extra)
                        self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                        self.assertIn(mcp_diagnostic, rejected.stdout + rejected.stderr)

            for sdk in ('5.3.0', '5.3.1', '5.4.0', '5.5.1', '5.5.2', '5.6.0', '5.7.1', '5.8.0'):
                entries = ('CollectPackageReferences', 'PrepareForBuild') if sdk in ('5.3.0', '5.8.0') else ('CollectPackageReferences',)
                hosted_modes = ('false', 'true') if sdk in ('5.3.0', '5.8.0') else ('false',)
                for use_published_sdk in hosted_modes:
                    for entry in entries:
                        with self.subTest(accepted_host_sdk=sdk, entry=entry, use_published_sdk=use_published_sdk):
                            accepted = evaluate(entry, sdk, use_published_sdk)
                            self.assertEqual(accepted.returncode, 0, accepted.stdout + accepted.stderr)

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
            mcp_diagnostic = 'Canonical Tenants packages require McpCli.Abstractions 6.0.0'

            def evaluate(project_path, target, sdk, *extra_args):
                return subprocess.run(
                    ['dotnet', 'msbuild', project_path, '-nologo', '-nr:false', '-target:' + target,
                     '-p:UseHexalithProjectReferences=false', '-p:UseNuGetDeps=true',
                     '-p:HexalithEventStoreFromSource=false', '-p:HexalithMcpCliFromSource=false',
                     '-p:HexalithEventStoreVersion=' + sdk, *extra_args],
                    cwd=fixture, env=environment, capture_output=True, text=True, timeout=60)

            # ValidateCatalogSdkSelection and ValidatePublishedCatalogSdk retain alias normalization.
            for alias, normalized in (
                    ('5.3.0.0', '5.3.0'),
                    ('5.6.0+sha', '5.6.0'),
                    ('5.6.0.0+sha', '5.6.0'),
                    ('5.1.0.0', '5.1.0'),
                    ('5.1.0+sha', '5.1.0'),
                    ('5.2.0.0', '5.2.0'),
                    ('5.2.0+sha', '5.2.0')):
                with self.subTest(normalized_alias=alias):
                    result = evaluate(
                        projects['Hexalith.Tenants.Contracts'],
                        'ValidateCatalogSdkSelection;ValidatePublishedCatalogSdk',
                        alias,
                        '-getProperty:HexalithTenantsCatalogSdkVersion,HexalithTenantsCatalogArtifactsAvailable')
                    self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                    properties = json.loads(result.stdout)['Properties']
                    self.assertEqual(properties['HexalithTenantsCatalogSdkVersion'], normalized)
                    self.assertEqual(properties['HexalithTenantsCatalogArtifactsAvailable'], 'true')

            for malformed in ('5.3.0.1', '5.6.0-rc.1', '5.6.0+'):
                with self.subTest(malformed_sdk_selection=malformed):
                    rejected_selection = evaluate(projects['Hexalith.Tenants.Contracts'], 'ValidateCatalogSdkSelection', malformed)
                    self.assertNotEqual(rejected_selection.returncode, 0, rejected_selection.stdout + rejected_selection.stderr)
                    self.assertIn('is not qualified', rejected_selection.stdout + rejected_selection.stderr)
                    rejected_published = evaluate(projects['Hexalith.Tenants.Contracts'], 'ValidatePublishedCatalogSdk', malformed)
                    self.assertNotEqual(rejected_published.returncode, 0, rejected_published.stdout + rejected_published.stderr)
                    self.assertIn('Published Tenants packages require the qualified EventStore', rejected_published.stdout + rejected_published.stderr)

            # ValidateCanonicalBoundaryPackageCohort accepts only exact 3-part canonical 5.3.0..5.8.0
            # and rejects aliases, historical cohorts/aliases, and malformed versions across all 5 packages + host.
            rejected_versions = (
                '5.3.0.0', '5.6.0+sha', '5.6.0.0+sha',
                '5.1.0', '5.1.0.0', '5.1.0+sha',
                '5.2.0', '5.2.0.0', '5.2.0+sha',
                '5.3.0.1', '5.6.0-rc.1', '5.6.0+',
            )
            for name, project_path in projects.items():
                for sdk in ('5.3.0', '5.8.0'):
                    with self.subTest(project=name, canonical_sdk=sdk):
                        accepted = evaluate(project_path, 'ValidateCanonicalBoundaryPackageCohort', sdk)
                        self.assertEqual(accepted.returncode, 0, accepted.stdout + accepted.stderr)
                for sdk in rejected_versions:
                    with self.subTest(project=name, rejected_sdk=sdk):
                        rejected = evaluate(project_path, 'ValidateCanonicalBoundaryPackageCohort', sdk)
                        self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                        output = rejected.stdout + rejected.stderr
                        self.assertIn(eventstore_diagnostic, output)
                        self.assertIn(exact_semver_diagnostic, output)
                for mcp_override in ('5.0.0', '5.0.1', '5.0.2', '6.0.0.0', '6.0.0+sha', '6.0.0.0+sha'):
                    with self.subTest(project=name, rejected_mcp_override=mcp_override):
                        rejected = evaluate(project_path, 'ValidateCanonicalBoundaryPackageCohort', '5.6.0',
                                            '-p:HexalithMcpCliVersion=' + mcp_override)
                        self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                        output = rejected.stdout + rejected.stderr
                        self.assertIn(mcp_diagnostic, output)
                        self.assertIn(exact_semver_diagnostic, output)

            # Prove aliases are blocked in the real restore/build lifecycle even though catalog selection normalizes them.
            for name in ('Hexalith.Tenants.Contracts', 'Hexalith.Tenants'):
                for alias in ('5.3.0.0', '5.6.0+sha', '5.6.0.0+sha', '5.1.0.0', '5.2.0+sha'):
                    with self.subTest(lifecycle_project=name, alias=alias):
                        rejected = evaluate(projects[name], 'CollectPackageReferences', alias)
                        self.assertNotEqual(rejected.returncode, 0, rejected.stdout + rejected.stderr)
                        output = rejected.stdout + rejected.stderr
                        self.assertIn(eventstore_diagnostic, output)
                        self.assertIn(exact_semver_diagnostic, output)


if __name__ == '__main__':
    unittest.main()
