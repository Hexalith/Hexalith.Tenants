#!/usr/bin/env python3
"""Qualify compiled catalogs from current net11 and retained canonical net10 archives."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import runpy
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
IDS = ('Hexalith.Tenants.Contracts', 'Hexalith.Tenants.Server')
MCPCLI_6_VERSIONS = ('6.0.0', '6.0.2', '6.0.3', '6.0.5')
NORMALIZE_RANGE = runpy.run_path(str(ROOT / 'scripts/validate-nuget-packages.py'))['normalize_range']
RETAINED_NET10_COHORTS = {
    '4.0.0': '2.0.0',
    '4.0.1': '2.0.0',
    '4.0.2': '2.0.0',
    '4.0.3': '2.0.0',
    '4.0.4': '2.0.0',
    '4.1.0': '2.0.0',
    '4.2.0': '2.0.1',
}


def catalog_version(family):
    """Follow the Builds import order in Directory.Packages.props."""
    for parent in (ROOT / 'references', ROOT.parent, ROOT.parent.parent):
        props = parent / 'Hexalith.Builds/Props/Directory.Packages.props'
        if props.is_file():
            versions = ET.parse(props).findall(f'./PropertyGroup/Hexalith{family}Version')
            if len(versions) != 1 or not re.fullmatch(r'(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}', versions[0].text or ''):
                raise ValueError(f'Expected one canonical stable {family} version in the Builds catalog.')
            return versions[0].text
    return None


def verify(directory, expected_source=None, output=None, target_framework="net11.0"):
    if target_framework not in ("net10.0", "net11.0"):
        raise ValueError("The catalog consumer framework is not qualified.")
    retained = target_framework == 'net10.0'
    # Retain the McpCli versions used by earlier published net11 archives.
    allowed_mcp = ('2.0.0', '2.0.1') if retained else ('3.0.0', '5.0.0', '5.0.2', '5.0.3', *MCPCLI_6_VERSIONS)
    current_sdk = None
    archives = {}
    version = None
    sdk = None
    mcp = None
    for path in sorted(directory.glob('*.nupkg')):
        with zipfile.ZipFile(path) as archive:
            names = [name for name in archive.namelist() if name.endswith('.nuspec')]
            if len(names) != 1:
                raise ValueError('A single package specification is required.')
            metadata = ET.fromstring(archive.read(names[0])).find('{*}metadata')
            if metadata is None:
                raise ValueError('Package specification has no package metadata.')
            package_id = metadata.findtext('{*}id')
            if package_id not in IDS:
                continue
            if package_id in archives:
                raise ValueError('Duplicate actual catalog package: ' + package_id)
            current_version = metadata.findtext('{*}version')
            if version is not None and current_version != version:
                raise ValueError('Catalog package versions disagree.')
            version = current_version
            repository = metadata.find('{*}repository')
            source = repository.get('commit') if repository is not None else None
            if expected_source is not None and source != expected_source:
                raise ValueError('Catalog package source differs from the exact reviewed source.')
            dependency_ids = {dependency.get("id") for dependency in metadata.findall(".//{*}dependency")}
            required = "Hexalith.EventStore.Contracts" if package_id == IDS[0] else "Hexalith.EventStore.Server"
            if required not in dependency_ids:
                raise ValueError("Catalog package is missing its required SDK dependency.")
            mcp_dependencies = [dependency.get('version', '') for dependency in metadata.findall('.//{*}dependency')
                                if dependency.get('id') == 'Hexalith.McpCli.Abstractions']
            try:
                mcp_range = NORMALIZE_RANGE(mcp_dependencies[0]) if len(mcp_dependencies) == 1 else ''
            except ValueError as error:
                raise ValueError('Catalog package requires a well-formed inclusive McpCli dependency range.') from error
            selected_mcp = mcp_range[1:].split(',')[0].rstrip(']') if mcp_range.startswith('[') else None
            # Retained releases remain verifiable without a checkout of the current catalog.
            catalog_only = selected_mcp not in allowed_mcp
            if (catalog_only and (retained or not selected_mcp or selected_mcp != catalog_version('McpCli'))
                    or mcp is not None and selected_mcp != mcp):
                raise ValueError('Catalog package requires one coordinated McpCli '
                                 + ' or '.join(allowed_mcp) + ' dependency cohort.')
            mcp = selected_mcp
            for dependency in metadata.findall('.//{*}dependency'):
                if dependency.get('id', '').startswith('Hexalith.EventStore.'):
                    # NuGet build metadata does not change a stable binary identity. Remove
                    # only complete metadata suffixes before validating the entire range.
                    dependency_range = re.sub(r'\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*(?=\s*(?:[,\])]|$))',
                                              '', dependency.get('version', ''))
                    try:
                        sdk_range = NORMALIZE_RANGE(dependency_range)
                    except ValueError as error:
                        raise ValueError('Catalog SDK dependency is not one inclusive qualified stable cohort.') from error
                    selected = sdk_range[1:].split(',')[0].rstrip(']') if sdk_range.startswith('[') else ''
                    normalized = re.fullmatch(r'(3\.129\.[01]|3\.130\.[012]|3\.131\.0|3\.132\.[012]|3\.133\.0|4\.0\.[01234]|4\.[12]\.0|5\.0\.1|5\.1\.[01]|5\.2\.0|5\.3\.[01]|5\.4\.0|5\.5\.[12]|5\.6\.0|5\.7\.1|5\.8\.0)', selected)
                    qualified = bool(normalized)
                    if catalog_only or selected_mcp in MCPCLI_6_VERSIONS:
                        historical = (selected_mcp == '6.0.0' and selected in ('5.8.0', '6.0.0')) or (selected_mcp == '6.0.3' and selected == '7.6.0')
                        historical = historical or (selected == '8.1.0' and selected_mcp == '6.0.5')
                        if not historical and sdk is None:
                            current_sdk = catalog_version('EventStore')
                        qualified = not retained and (historical or selected == current_sdk)
                    if not qualified or (sdk is not None and selected != sdk):
                        raise ValueError('Catalog SDK dependency is not one qualified stable cohort.')
                    sdk = selected
            dll = archive.read('lib/' + target_framework + '/' + package_id + '.dll')
            archives[package_id] = {'file': path, 'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                                    'dll_sha256': hashlib.sha256(dll).hexdigest(), 'source': source}
    if set(archives) != set(IDS) or sdk is None:
        raise ValueError('Both actual Contracts and Server archives and their SDK dependencies are required.')
    if retained and RETAINED_NET10_COHORTS.get(sdk) != mcp:
        raise ValueError('Retained net10 catalog archives require a qualified EventStore and McpCli dependency pair.')
    # A coordinated local candidate feed may contain the unpublished SDK and McpCli
    # packages. Bind every restored package from either producer to those exact bytes.
    candidate_archives = {}
    candidate_prefixes = set()
    for path in sorted(directory.glob('*.nupkg')):
        with zipfile.ZipFile(path) as archive:
            names = [name for name in archive.namelist() if name.endswith('.nuspec')]
            if len(names) != 1:
                raise ValueError('A single package specification is required.')
            metadata = ET.fromstring(archive.read(names[0])).find('{*}metadata')
            if metadata is None:
                raise ValueError('Local dependency candidate has no package metadata.')
            package_id = (metadata.findtext('{*}id') or '').strip()
            package_version = (metadata.findtext('{*}version') or '').strip()
            if not package_id or not package_version:
                raise ValueError('Local dependency candidate has no package identity or version.')
            folded_id = package_id.casefold()
            folded_version = package_version.casefold()
            prefix = next((value for value in ('Hexalith.EventStore.', 'Hexalith.McpCli.')
                           if folded_id.startswith(value.casefold())), None)
            if prefix is None:
                continue
            if prefix == 'Hexalith.EventStore.' and folded_version != sdk.casefold():
                raise ValueError('Local SDK candidate differs from the catalog dependency cohort.')
            if prefix == 'Hexalith.McpCli.' and folded_version != mcp.casefold():
                raise ValueError('Local McpCli candidate differs from the catalog dependency cohort.')
            key = folded_id + '/' + folded_version
            if key in candidate_archives:
                raise ValueError('Duplicate local dependency candidate: ' + package_id + '/' + package_version)
            candidate_archives[key] = path
            candidate_prefixes.add(prefix)
    with tempfile.TemporaryDirectory(prefix='tenants-packed-catalog-consumer-') as temporary:
        root = Path(temporary)
        shutil.copyfile(ROOT / 'global.json', root / 'global.json')
        packages = root / 'packages'
        project = ET.Element('Project', Sdk='Microsoft.NET.Sdk')
        properties = ET.SubElement(project, 'PropertyGroup')
        for key, value in {'OutputType': 'Exe', 'TargetFramework': target_framework, 'ImplicitUsings': 'enable',
                           'Nullable': 'enable', 'TreatWarningsAsErrors': 'true'}.items():
            ET.SubElement(properties, key).text = value
        references = ET.SubElement(project, 'ItemGroup')
        for package_id in IDS:
            ET.SubElement(references, 'PackageReference', Include=package_id, Version='[' + version + ']')
        for package_id in ('Hexalith.EventStore.ServiceDefaults', 'Hexalith.EventStore.DomainService'):
            ET.SubElement(references, 'PackageReference', Include=package_id, Version='[' + sdk + ']')
        ET.SubElement(references, 'PackageReference', Include='Hexalith.McpCli.Abstractions', Version='[' + mcp + ']')
        ET.ElementTree(project).write(root / 'Consumer.csproj', encoding='unicode')
        configuration = ET.Element('configuration')
        sources = ET.SubElement(configuration, 'packageSources')
        ET.SubElement(sources, 'clear')
        ET.SubElement(sources, 'add', key='packed', value=str(directory.resolve()))
        ET.SubElement(sources, 'add', key='nuget', value='https://api.nuget.org/v3/index.json')
        mappings = ET.SubElement(configuration, 'packageSourceMapping')
        local = ET.SubElement(mappings, 'packageSource', key='packed')
        for package_id in IDS:
            ET.SubElement(local, 'package', pattern=package_id)
        for prefix in sorted(candidate_prefixes):
            ET.SubElement(local, 'package', pattern=prefix + '*')
        ET.SubElement(ET.SubElement(mappings, 'packageSource', key='nuget'), 'package', pattern='*')
        ET.ElementTree(configuration).write(root / 'NuGet.Config', encoding='unicode')
        route_ids = 'approved-route-ids-net10.txt' if retained else 'approved-route-ids.txt'
        for name in ('Program.cs', route_ids):
            shutil.copyfile(ROOT / 'tools/catalog-package-consumer' / name, root / name)
        environment = os.environ.copy()
        for key in ('CustomBeforeDirectoryBuildProps', 'CustomAfterMicrosoftCommonProps', 'CustomBeforeDirectoryBuildTargets',
                    'CustomAfterDirectoryBuildTargets', 'AfterMicrosoftNETSdkTargets', 'HEXALITH_SOURCE_MAPPING_HASH'):
            environment.pop(key, None)
        subprocess.run(['dotnet', 'restore', str(root / 'Consumer.csproj'), '--configfile', str(root / 'NuGet.Config'),
                        '--packages', str(packages), '--no-cache'], cwd=root, env=environment, check=True, timeout=180)
        assets = json.loads((root / 'obj/project.assets.json').read_text())
        restored_mcp = [(key, library) for key, library in assets['libraries'].items()
                        if key.partition('/')[0].casefold() == 'hexalith.mcpcli.abstractions']
        if (len(restored_mcp) != 1
                or restored_mcp[0][0].partition('/')[2].casefold() != mcp.casefold()
                or restored_mcp[0][1]['type'] != 'package'):
            raise ValueError('Restored McpCli dependency differs from the admitted package cohort.')
        for key, library in assets['libraries'].items():
            package_id, _, package_version = key.partition('/')
            folded_id = package_id.casefold()
            if folded_id.startswith('hexalith.mcpcli.'):
                if package_version.casefold() != mcp.casefold() or library['type'] != 'package':
                    raise ValueError('Restored McpCli dependency differs from the admitted package cohort.')
            elif folded_id.startswith('hexalith.eventstore.'):
                if package_version.casefold() != sdk.casefold() or library['type'] != 'package':
                    raise ValueError('Restored EventStore dependency differs from the admitted package cohort.')
        for package_id, record in archives.items():
            key = package_id + '/' + version
            if assets['libraries'][key]['type'] != 'package':
                raise ValueError('Source/project references cannot qualify a packaged catalog.')
            restored = packages / package_id.lower() / version.lower() / (package_id.lower() + '.' + version.lower() + '.nupkg')
            if hashlib.sha256(restored.read_bytes()).hexdigest() != record['sha256']:
                raise ValueError('Restored catalog archive differs from the actual candidate bytes.')
        folded_candidate_prefixes = tuple(prefix.casefold() for prefix in candidate_prefixes)
        for key, library in assets['libraries'].items():
            package_id, separator, package_version = key.partition('/')
            folded_id = package_id.casefold()
            if not any(folded_id.startswith(prefix) for prefix in folded_candidate_prefixes):
                continue
            if not separator or not package_version:
                raise ValueError('A local dependency candidate was missing from the package-only restore.')
            path = candidate_archives.get(folded_id + '/' + package_version.casefold())
            if path is None or library['type'] != 'package':
                raise ValueError('A local dependency candidate was missing from the package-only restore.')
            restored = packages / package_id.lower() / package_version.lower() / (package_id.lower() + '.' + package_version.lower() + '.nupkg')
            if hashlib.sha256(restored.read_bytes()).digest() != hashlib.sha256(path.read_bytes()).digest():
                raise ValueError('Restored dependency differs from the local candidate bytes.')
        subprocess.run(['dotnet', 'build', str(root / 'Consumer.csproj'), '--no-restore', '-c', 'Release',
                        '-m:1', '-nr:false', '-warnaserror'], cwd=root, env=environment, check=True, timeout=120)
        for package_id, record in archives.items():
            built = root / 'bin/Release' / target_framework / (package_id + '.dll')
            if hashlib.sha256(built.read_bytes()).hexdigest() != record['dll_sha256']:
                raise ValueError('Consumer loaded a DLL other than the archived catalog artifact.')
        try:
            result = subprocess.run(['dotnet', str(root / 'bin/Release' / target_framework / 'Consumer.dll')], cwd=root,
                                    env=environment, capture_output=True, text=True, check=True, timeout=30)
        except subprocess.CalledProcessError as error:
            raise ValueError('Packed catalog discovery failed: ' + error.stdout + error.stderr) from error
        discovery = json.loads(result.stdout)
        receipt = {'version': version, 'sdk': sdk, 'source': expected_source, 'targetFramework': target_framework,
                   'packages': {key: {name: value for name, value in row.items() if name != 'file'} for key, row in archives.items()},
                   'discovery': discovery}
        if output:
            output.write_text(json.dumps(receipt, indent=2) + '\n')
        print(json.dumps(receipt, indent=2))
        return receipt


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('package_directory', type=Path)
    parser.add_argument('--expected-source-sha', default=os.environ.get('GITHUB_SHA'))
    parser.add_argument('--output', type=Path)
    parser.add_argument('--target-framework', choices=('net10.0', 'net11.0'), default='net11.0',
                        help='net11.0 checks the current 27 routes/27 operations/16 adapters; '
                             'net10.0 checks the retained canonical 23 routes/23 operations/12 adapters.')
    arguments = parser.parse_args()
    if arguments.expected_source_sha is not None and not re.fullmatch('[0-9a-f]{40}', arguments.expected_source_sha):
        parser.error('An exact lowercase source SHA is required.')
    verify(arguments.package_directory, arguments.expected_source_sha, arguments.output, arguments.target_framework)
