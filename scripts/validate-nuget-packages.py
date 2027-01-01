#!/usr/bin/env python3
"""Validate Hexalith.Tenants NuGet packages before publishing."""

from __future__ import annotations

import argparse
import json
import re
import sys
import zipfile
import zlib
from collections import Counter
from dataclasses import dataclass
from pathlib import Path
from xml.etree import ElementTree


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_MANIFEST = ROOT / "tools" / "release-packages.json"

FORBIDDEN_DEPENDENCY_IDS = frozenset({
    "Hexalith.Tenants",
    "Hexalith.Tenants.Api",
    "Hexalith.Tenants.AppHost",
    "Hexalith.Tenants.UI",
    "Hexalith.Tenants.ServiceDefaults",
    "Hexalith.Tenants.Sample",
    "Hexalith.Tenants.Sample.Tests",
})

FORBIDDEN_DEPENDENCY_FRAGMENTS = (
    ".Tests",
    ".Test",
    ".Sample",
    ".Samples",
    ".AppHost",
    ".ServiceDefaults",
)

SERVER_TECHNICAL_DEPENDENCY_IDS = frozenset({
    "Hexalith.EventStore.ServiceDefaults",
    "Hexalith.Commons.ServiceDefaults",
})

FORBIDDEN_DEPENDENCY_IDS_NORMALIZED = frozenset(
    dependency_id.casefold() for dependency_id in FORBIDDEN_DEPENDENCY_IDS
)
FORBIDDEN_DEPENDENCY_FRAGMENTS_NORMALIZED = tuple(
    fragment.casefold() for fragment in FORBIDDEN_DEPENDENCY_FRAGMENTS
)
ALLOWED_DEPENDENCIES_BY_PACKAGE = {
    "hexalith.tenants.aspire": frozenset({"hexalith.eventstore.servicedefaults"}),
    "hexalith.tenants.server": frozenset(
        dependency_id.casefold() for dependency_id in SERVER_TECHNICAL_DEPENDENCY_IDS
    ),
}


@dataclass(frozen=True)
class PackageMetadata:
    package_id: str
    version: str
    readme: str
    has_license: bool
    dependencies: dict[str, dict[str, tuple[str, str]]]


def normalize_version(value: str) -> str:
    """Canonicalize NuGet numeric core aliases and case-insensitive prereleases."""
    core, separator, prerelease = value.partition("-")
    parts = [int(part) for part in core.split(".")]
    parts += [0] * (3 - len(parts))
    if len(parts) == 4 and parts[-1] == 0:
        parts.pop()
    return ".".join(map(str, parts)) + ("-" + prerelease.casefold() if separator else "")


def normalize_range(value: object) -> str:
    """Normalize supported NuGet ranges without turning exact pins into minimums."""
    if not isinstance(value, str):
        raise ValueError("Dependency version range must be a string")
    version = r"(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){1,3}(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?"
    text = value.strip()
    if re.fullmatch(version, text):
        return f"[{normalize_version(text)},)"
    minimum = re.fullmatch(rf">=\s*({version})", text)
    if minimum:
        return f"[{normalize_version(minimum[1])},)"
    exact = re.fullmatch(rf"\[\s*({version})\s*\]", text)
    if exact:
        return f"[{normalize_version(exact[1])}]"
    interval = re.fullmatch(rf"([\[(])\s*({version})?\s*,\s*({version})?\s*([\])])", text)
    if interval:
        opening, lower, upper, closing = interval.groups()
        if (not lower and opening != "(") or (not upper and closing != ")") or not (lower or upper):
            raise ValueError(f"Malformed dependency version range '{value}'")
        lower = normalize_version(lower) if lower else ""
        upper = normalize_version(upper) if upper else ""
        if lower and upper:
            if lower == upper and opening == "[" and closing == "]":
                return f"[{lower}]"
            def version_order(version_text: str) -> tuple:
                numeric, separator, prerelease = version_text.partition("-")
                parts = [int(part) for part in numeric.split(".")]
                labels = tuple((0, int(label)) if label.isdecimal() else (1, label)
                               for label in prerelease.split(".")) if separator else ()
                return tuple((parts + [0, 0, 0, 0])[:4]), not separator, labels
            if version_order(lower) > version_order(upper) or (version_order(lower) == version_order(upper) and (opening != "[" or closing != "]")):
                raise ValueError(f"Malformed dependency version range '{value}'")
        return f"{opening}{lower},{upper}{closing}"
    raise ValueError(f"Unsupported or malformed dependency version range '{value}'")


def normalize_framework(value: object) -> str:
    """Accept equivalent long/short .NET, CoreApp and Standard framework forms."""
    if not isinstance(value, str) or not value.strip():
        raise ValueError("Dependency group must identify a target framework")
    text = value.strip().casefold()
    match = re.fullmatch(r"\.net(coreapp|standard)?(?:,version=)?v?([0-9]+\.[0-9]+)", text)
    if match:
        family, version = match.groups()
        prefix = "net"
        if family == "standard":
            prefix = "netstandard"
        elif family == "coreapp" and int(version.split(".")[0]) < 5:
            prefix = "netcoreapp"
        text = prefix + version
    if not re.fullmatch(r"net(?:standard|coreapp)?\d+\.\d+(?:-[a-z0-9.]+)?", text):
        raise ValueError(f"Unsupported or malformed target framework '{value}'")
    return text


def decode_json_object(content: bytes, path: Path, description: str) -> dict[str, object]:
    """Parse the same UTF-8 bytes that the release handoff binds by digest."""
    def unique_fields(pairs):
        fields = dict(pairs)
        if len(fields) != len(pairs):
            counts = Counter(key for key, _ in pairs)
            duplicates = sorted(key for key, count in counts.items() if count > 1)
            raise ValueError(f"duplicate JSON properties: {duplicates}")
        return fields

    def invalid_constant(token):
        raise ValueError(f"non-JSON constant {token}")

    try:
        data = json.loads(content.decode("utf-8"), object_pairs_hook=unique_fields, parse_constant=invalid_constant)
    except (ValueError, RecursionError) as exc:
        raise ValueError(f"{description} '{path}' is unusable: {exc}") from exc
    if not isinstance(data, dict):
        raise ValueError(f"{description} '{path}' must contain a JSON object")
    return data


def load_json_object(path: Path, description: str) -> dict[str, object]:
    """Identify missing or unreadable evidence before inspecting packages."""
    try:
        content = path.read_bytes()
    except OSError as exc:
        raise ValueError(f"{description} '{path}' is unusable: {exc}") from exc
    return decode_json_object(content, path, description)


def require_object(value: object, path: str, assets_path: Path) -> dict[str, object]:
    """Return a restore-assets object or reject the malformed evidence."""
    if not isinstance(value, dict):
        raise ValueError(f"Restore assets '{assets_path}' must define object '{path}'")
    return value


def load_restore_dependencies(
    package_id: str, project_path: Path, project_root: Path, assets_path: Path | None = None,
) -> dict:
    """Derive a package boundary from one project's NuGet restore evidence."""
    assets_path = assets_path if assets_path is not None else project_path.parent / "obj" / "project.assets.json"
    resolved_assets_path = assets_path.resolve()
    if project_root not in resolved_assets_path.parents:
        raise ValueError(f"Restore assets must stay below '{project_root}': {assets_path}")
    if not resolved_assets_path.is_file():
        raise ValueError(f"Restore assets are missing for {package_id}: {assets_path}")

    assets = load_json_object(resolved_assets_path, "Restore assets")
    return restore_dependencies(assets, package_id, project_path, project_root, resolved_assets_path)


def restore_dependencies(assets: dict, package_id: str, project_path: Path, project_root: Path,
                         resolved_assets_path: Path) -> dict:
    """Check project attribution and derive boundaries from the supplied snapshot."""
    dependency_groups = require_object(
        assets.get("projectFileDependencyGroups"),
        "projectFileDependencyGroups",
        resolved_assets_path,
    )
    central_groups = require_object(
        assets.get("centralTransitiveDependencyGroups"),
        "centralTransitiveDependencyGroups",
        resolved_assets_path,
    )
    project = require_object(assets.get("project"), "project", resolved_assets_path)
    restore = require_object(project.get("restore"), "project.restore", resolved_assets_path)
    project_frameworks = require_object(project.get("frameworks"), "project.frameworks", resolved_assets_path)

    restored_project = restore.get("projectPath")
    restored_package_id = restore.get("projectName")
    project_style = restore.get("projectStyle")
    original_frameworks = restore.get("originalTargetFrameworks")
    if not isinstance(restored_project, str) or not restored_project.strip():
        raise ValueError(f"Restore assets '{resolved_assets_path}' have no usable project.restore.projectPath")
    restored_project_path = Path(restored_project)
    if not restored_project_path.is_absolute():
        restored_project_path = project_root / restored_project_path
    if restored_project_path.resolve() != project_path:
        raise ValueError(
            f"Restore assets '{resolved_assets_path}' belong to '{restored_project}', not '{project_path}'"
        )
    if not isinstance(restored_package_id, str) or restored_package_id.casefold() != package_id.casefold():
        raise ValueError(
            f"Restore assets '{resolved_assets_path}' identify package '{restored_package_id}', expected '{package_id}'"
        )
    if project_style != "PackageReference":
        raise ValueError(
            f"Restore assets '{resolved_assets_path}' use project style '{project_style}', expected 'PackageReference'"
        )

    framework_names = set(dependency_groups)
    if not framework_names:
        raise ValueError(f"Restore assets '{resolved_assets_path}' contain no target-framework dependency groups")
    if set(central_groups) != framework_names or set(project_frameworks) != framework_names:
        raise ValueError(f"Restore assets '{resolved_assets_path}' have inconsistent target-framework groups")
    if (
        not isinstance(original_frameworks, list)
        or any(not isinstance(framework, str) or not framework for framework in original_frameworks)
        or len(original_frameworks) != len(framework_names)
        or set(original_frameworks) != framework_names
    ):
        raise ValueError(f"Restore assets '{resolved_assets_path}' have inconsistent original target frameworks")

    canonical_ids: dict[str, str] = {}
    boundaries: dict[str, dict[str, tuple[str, str]]] = {}

    def add_dependency(dependency_id: str) -> None:
        normalized = dependency_id.casefold()
        previous = canonical_ids.get(normalized)
        if previous is not None and previous != dependency_id:
            raise ValueError(
                f"Restore assets '{resolved_assets_path}' contain ambiguous dependency IDs "
                f"'{previous}' and '{dependency_id}'"
            )
        canonical_ids[normalized] = dependency_id

    for framework in sorted(framework_names):
        require_object(project_frameworks[framework], f"project.frameworks.{framework}", resolved_assets_path)
        normalized_framework = normalize_framework(framework)
        if normalized_framework in boundaries:
            raise ValueError("Restore assets contain duplicate normalized target frameworks")
        boundary: dict[str, tuple[str, str]] = {}
        boundaries[normalized_framework] = boundary
        direct_dependencies = dependency_groups[framework]
        if not isinstance(direct_dependencies, list):
            raise ValueError(
                f"Restore assets '{resolved_assets_path}' must define an array for "
                f"projectFileDependencyGroups.{framework}"
            )
        direct_ids: set[str] = set()
        for dependency in direct_dependencies:
            if not isinstance(dependency, str):
                raise ValueError(
                    f"Restore assets '{resolved_assets_path}' contain a non-string direct dependency for {framework}"
                )
            parts = dependency.split(maxsplit=1)
            if len(parts) != 2 or not parts[0] or not parts[1].strip():
                raise ValueError(
                    f"Restore assets '{resolved_assets_path}' contain unusable direct dependency '{dependency}'"
                )
            dependency_id = parts[0]
            normalized = dependency_id.casefold()
            if normalized in direct_ids:
                raise ValueError(
                    f"Restore assets '{resolved_assets_path}' contain duplicate direct dependency '{dependency_id}' "
                    f"for {framework}"
                )
            direct_ids.add(normalized)
            add_dependency(dependency_id)
            boundary[normalized] = (dependency_id, normalize_range(parts[1]))

        transitive_dependencies = central_groups[framework]
        if not isinstance(transitive_dependencies, dict):
            raise ValueError(
                f"Restore assets '{resolved_assets_path}' must define an object for "
                f"centralTransitiveDependencyGroups.{framework}"
            )
        transitive_ids: set[str] = set()
        for dependency_id, details in transitive_dependencies.items():
            if not dependency_id or any(c.isspace() for c in dependency_id) or not isinstance(details, dict):
                raise ValueError(
                    f"Restore assets '{resolved_assets_path}' contain an unusable centrally transitive dependency "
                    f"for {framework}"
                )
            normalized = dependency_id.casefold()
            if normalized in transitive_ids:
                raise ValueError(
                    f"Restore assets '{resolved_assets_path}' contain duplicate centrally transitive dependency "
                    f"'{dependency_id}' for {framework}"
                )
            transitive_ids.add(normalized)
            add_dependency(dependency_id)
            if normalized in boundary:
                raise ValueError(f"Duplicate direct/central dependency '{dependency_id}' for {framework}")
            boundary[normalized] = (dependency_id, normalize_range(details.get("version")))

    return boundaries


def load_release_projects(manifest_path: Path) -> tuple[Path, list[tuple[str, Path]]]:
    """Load the authoritative inventory without requiring generated restore metadata."""
    resolved_manifest = manifest_path.resolve()
    if not resolved_manifest.is_file():
        raise ValueError(f"Release package manifest is missing: {manifest_path}")

    # The production manifest lives in tools/. A custom test manifest may live directly at
    # an isolated project root, while retaining the same project-relative path semantics.
    project_root = (
        resolved_manifest.parent.parent
        if resolved_manifest.parent.name == "tools"
        else resolved_manifest.parent
    )
    manifest = load_json_object(resolved_manifest, "Release package manifest")
    packages = manifest.get("packages")
    if not isinstance(packages, list) or not packages:
        raise ValueError(f"Release package manifest '{resolved_manifest}' must contain a non-empty 'packages' array")

    seen_ids: set[str] = set()
    seen_projects: set[str] = set()
    projects: list[tuple[str, Path]] = []
    for index, package in enumerate(packages, start=1):
        if not isinstance(package, dict):
            raise ValueError(f"Release package manifest entry #{index} must be an object")

        package_id = package.get("id")
        project = package.get("project")
        if not isinstance(package_id, str) or not isinstance(project, str):
            raise ValueError(
                f"Release package manifest entry #{index} must define string 'id' and 'project'"
            )
        package_id = package_id.strip()
        project = project.strip()
        if not package_id or not project:
            raise ValueError(
                f"Release package manifest entry #{index} must define non-empty 'id' and 'project'"
            )

        normalized_id = package_id.casefold()
        if normalized_id in seen_ids:
            raise ValueError(f"Duplicate package id in '{resolved_manifest}': {package_id}")
        if project.startswith("-"):
            raise ValueError(f"Package project must not look like an option: {project}")

        resolved_project = (project_root / project).resolve()
        if project_root not in resolved_project.parents:
            raise ValueError(f"Package project must stay below '{project_root}': {project}")
        normalized_project = str(resolved_project).casefold()
        if normalized_project in seen_projects:
            raise ValueError(f"Duplicate package project in '{resolved_manifest}': {project}")
        if resolved_project.suffix != ".csproj" or not resolved_project.is_file():
            raise ValueError(f"Package project must be an existing .csproj file: {project}")

        seen_ids.add(normalized_id)
        seen_projects.add(normalized_project)
        projects.append((package_id, resolved_project))

    return project_root, projects


def load_dependency_boundaries(manifest_path: Path) -> dict[str, dict]:
    """Load the release inventory and its restore-backed dependency boundaries."""
    project_root, projects = load_release_projects(manifest_path)
    return {
        package_id: load_restore_dependencies(package_id, project_path, project_root)
        for package_id, project_path in projects
    }


def nuspec_dependencies(metadata: ElementTree.Element) -> dict[str, dict[str, tuple[str, str]]]:
    """Read only explicitly grouped, unambiguous dependency records."""
    containers = metadata.findall("dependencies")
    if not containers:
        return {}
    if len(containers) != 1:
        raise ValueError("Duplicate nuspec dependencies containers")
    container = containers[0]
    if not len(container) or any(text.strip() for text in container.itertext()):
        raise ValueError("Malformed nuspec dependency groups")

    groups = {}
    for group in container:
        if group.tag != "group":
            raise ValueError("Nuspec dependencies require explicit target-framework groups")
        framework = normalize_framework(group.get("targetFramework"))
        if framework in groups:
            raise ValueError(f"Duplicate nuspec dependency group '{framework}'")
        records = {}
        for dependency in group:
            name = dependency.get("id", "")
            if dependency.tag != "dependency" or len(dependency) or not name or any(c.isspace() for c in name):
                raise ValueError("Malformed nuspec dependency")
            key = name.casefold()
            if key in records:
                raise ValueError(f"Duplicate nuspec dependency '{name}'")
            records[key] = (name, normalize_range(dependency.get("version")))
        groups[framework] = records
    return groups


def read_nuspec(content: bytes) -> PackageMetadata:
    """Require one metadata record in the package namespace and one value per field."""
    try:
        root = ElementTree.fromstring(content)
    except (ElementTree.ParseError, LookupError) as error:
        raise ValueError(f"Invalid nuspec XML: {error}") from error
    namespace, _, _ = root.tag.rpartition("}")
    for node in root.iter():
        prefix, _, local = node.tag.rpartition("}")
        if prefix != namespace:
            raise ValueError("Inconsistent nuspec XML namespaces")
        node.tag = local
    sections = root.findall("metadata")
    if root.tag != "package" or len(sections) != 1:
        raise ValueError("Expected one nuspec package metadata section")
    metadata = sections[0]
    if root.findall(".//dependencies") != metadata.findall("dependencies"):
        raise ValueError("Misplaced nuspec dependencies container")
    if root.findall(".//dependency") != metadata.findall("dependencies/group/dependency"):
        raise ValueError("Nuspec dependencies require explicit target-framework groups")
    fields = {}
    for node in metadata:
        if node.tag in ("id", "version", "readme", "license", "licenseFile"):
            if node.tag in fields or len(node):
                raise ValueError(f"Ambiguous nuspec {node.tag}")
            fields[node.tag] = (node.text or "").strip()
    for field, label in (("id", "package id"), ("version", "version"), ("readme", "readme metadata")):
        if not fields.get(field):
            raise ValueError(f"missing nuspec {label}")
    if not (fields.get("license") or fields.get("licenseFile")):
        raise ValueError("missing license metadata")
    return PackageMetadata(fields["id"], fields["version"], fields["readme"], True, nuspec_dependencies(metadata))


def package_archives(directory: Path) -> list[Path]:
    """Use the same case-insensitive package extension as the consumer on every OS."""
    return sorted(path for path in directory.iterdir() if path.suffix.casefold() == ".nupkg")


def get_metadata(package_path: Path) -> PackageMetadata:
    """Verify the archive payload and bind the specification to its embedded README."""
    try:
        with zipfile.ZipFile(package_path) as archive:
            members = [item for item in archive.infolist() if not item.is_dir()]
            specs = [item for item in members if item.filename.casefold().endswith(".nuspec")]
            if len(specs) != 1:
                raise ValueError("expected exactly one .nuspec file")
            metadata = read_nuspec(archive.read(specs[0]))
            readmes = [item for item in members if item.filename == metadata.readme]
            if not readmes:
                raise ValueError(f"readme file '{metadata.readme}' is not in the package")
            if len(readmes) > 1:
                raise ValueError(f"duplicate readme file '{metadata.readme}'")
            if len(set(archive.namelist())) != len(archive.infolist()):
                raise ValueError("duplicate archive member name")
            # Verify CRCs for binaries too, including packages the smoke test never loads.
            damaged = archive.testzip()
            if damaged is not None:
                raise ValueError(f"corrupt archive member '{damaged}'")
            return metadata
    except (ValueError, OSError, RuntimeError, EOFError, zipfile.BadZipFile, zlib.error) as error:
        raise ValueError(f"{package_path.name}: {error}") from error


def validate_dependency_boundaries(
    package_path: Path,
    metadata: PackageMetadata,
    expected_dependencies: dict,
    sibling_package_ids: frozenset[str],
) -> None:
    """Validate package dependency metadata against restore evidence and forbidden boundaries."""
    forbidden_dependencies = sorted(
        dependency
        for group in metadata.dependencies.values()
        for dependency, _ in group.values()
        if dependency_is_forbidden(metadata.package_id, dependency)
    )
    if forbidden_dependencies:
        raise ValueError(
            f"{package_path.name}: dependency boundary includes host, samples, tests, or other forbidden projects: "
            f"{forbidden_dependencies}"
        )

    # Restore records the catalog pin, while pack stamps sibling projects with the version
    # being produced. Compare those edges to that produced version. Transitive host packages
    # must not be republished, so drop them after the nuspec has been rejected for containing them.
    packed_sibling_range = normalize_range(metadata.version)
    expected_dependencies = {
        framework: {
            key: (
                value[0],
                packed_sibling_range if value[0].casefold() in sibling_package_ids else value[1],
            )
            for key, value in group.items()
            if not dependency_is_forbidden(metadata.package_id, value[0])
        }
        for framework, group in expected_dependencies.items()
    }

    # A package with no dependencies may omit the dependencies element altogether.
    if not metadata.dependencies and all(not group for group in expected_dependencies.values()):
        return
    if metadata.dependencies.keys() != expected_dependencies.keys():
        raise ValueError(f"{package_path.name}: dependency target-framework groups mismatch")
    for framework, expected in expected_dependencies.items():
        validate_dependency_group(package_path, framework, metadata.dependencies[framework], expected)


def dependency_is_forbidden(package_id: str, dependency_id: str) -> bool:
    """Return whether a dependency is outside this package's technical exception list."""
    folded = dependency_id.casefold()
    if folded in ALLOWED_DEPENDENCIES_BY_PACKAGE.get(package_id.casefold(), frozenset()):
        return False
    return folded in FORBIDDEN_DEPENDENCY_IDS_NORMALIZED or any(
        fragment in folded for fragment in FORBIDDEN_DEPENDENCY_FRAGMENTS_NORMALIZED
    )


def validate_dependency_group(package_path: Path, framework: str, actual: dict, expected: dict) -> None:
    """Compare one framework's IDs and ranges, including technical exceptions."""
    expected_by_normalized_id = {key: value[0] for key, value in expected.items()}
    actual_by_normalized_id = {key: value[0] for key, value in actual.items()}
    if actual_by_normalized_id.keys() != expected_by_normalized_id.keys():
        missing = sorted(
            expected_by_normalized_id[dependency_id]
            for dependency_id in expected_by_normalized_id.keys() - actual_by_normalized_id.keys()
        )
        unexpected = sorted(
            actual_by_normalized_id[dependency_id]
            for dependency_id in actual_by_normalized_id.keys() - expected_by_normalized_id.keys()
        )
        raise ValueError(
            f"{package_path.name}: dependency boundary mismatch. Missing: {missing}; unexpected: {unexpected}"
        )
    for key, (dependency_id, expected_range) in expected.items():
        if actual[key][1] != expected_range:
            raise ValueError(f"{package_path.name}: dependency version range mismatch for {dependency_id} in {framework}: "
                             f"expected {expected_range}, found {actual[key][1]}")


def normalize_dependency_boundaries(
    dependency_boundaries: dict[str, dict],
) -> dict[str, tuple[str, dict]]:
    """Index manifest boundaries case-insensitively while retaining canonical spellings."""
    return {
        package_id.casefold(): (package_id, dependencies)
        for package_id, dependencies in dependency_boundaries.items()
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate Hexalith.Tenants NuGet package output.")
    parser.add_argument("package_directory", type=Path, help="Directory containing .nupkg files.")
    parser.add_argument(
        "--manifest",
        type=Path,
        default=DEFAULT_MANIFEST,
        help="Release package manifest (defaults to tools/release-packages.json).",
    )
    args = parser.parse_args()

    dependency_boundaries = normalize_dependency_boundaries(load_dependency_boundaries(args.manifest))
    expected_package_ids = frozenset(dependency_boundaries)
    packages = [
        path
        for path in package_archives(args.package_directory)
        if not path.name.casefold().endswith(".symbols.nupkg")
    ]

    if len(packages) != len(expected_package_ids):
        package_list = ", ".join(path.name for path in packages) or "<none>"
        raise ValueError(
            f"Expected {len(expected_package_ids)} packages, found {len(packages)}: {package_list}"
        )

    package_ids: dict[str, str] = {}
    versions: set[str] = set()
    for package in packages:
        metadata = get_metadata(package)
        normalized_package_id = metadata.package_id.casefold()
        if normalized_package_id in package_ids:
            raise ValueError(f"Duplicate package id in package output: {metadata.package_id}")
        package_ids[normalized_package_id] = metadata.package_id
        versions.add(metadata.version)
        expected_boundary = dependency_boundaries.get(normalized_package_id)
        if expected_boundary is None:
            raise ValueError(f"{package.name}: package id is not declared in the release manifest")
        _, expected_dependencies = expected_boundary
        validate_dependency_boundaries(package, metadata, expected_dependencies, expected_package_ids)

    if len(versions) != 1:
        raise ValueError(f"Expected all packages to share one version, found: {sorted(versions)}")

    version = next(iter(versions))
    print(f"Validated {len(packages)} NuGet packages at version {version}:")
    for package_id, expected_dependencies in sorted(dependency_boundaries.values()):
        ids = {dependency_id for group in expected_dependencies.values() for dependency_id, _ in group.values()}
        print(f"- {package_id} dependencies: {', '.join(sorted(ids))}")

    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as exc:  # noqa: BLE001 - command-line validator should print concise failures.
        print(f"Package validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
