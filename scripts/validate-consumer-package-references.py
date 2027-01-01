#!/usr/bin/env python3
"""Build isolated consumers against local Hexalith.Tenants NuGet packages."""

from __future__ import annotations

import argparse
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path
from xml.etree import ElementTree


# Hexalith.Tenants.Aspire is deliberately absent: it is AppHost composition tooling whose
# consumer shape is an Aspire AppHost project, not a plain library consumer, so it is
# validated by pack/metadata checks (validate-nuget-packages.py) but not by this harness.
PACKAGE_IDS = [
    "Hexalith.Tenants.Contracts",
    "Hexalith.Tenants.Client",
    "Hexalith.Tenants.Server",
    "Hexalith.Tenants.Testing",
]
SCRIPT_PATH = Path(__file__).resolve()
REPO_ROOT = SCRIPT_PATH.parents[1]


def central_package_versions() -> dict[str, str]:
    # Match the first available Builds import in Directory.Packages.props.
    for parent in (REPO_ROOT / "references", REPO_ROOT.parent, REPO_ROOT.parent.parent):
        catalog = parent / "Hexalith.Builds/Props/Directory.Packages.props"
        if catalog.is_file():
            return {
                entry.attrib["Include"]: entry.attrib["Version"]
                for entry in ElementTree.parse(catalog).iter("PackageVersion")
                if "Include" in entry.attrib and "Version" in entry.attrib
            }
    raise ValueError("Missing Builds package catalog for the Testing consumer")


def read_identity(path: Path) -> tuple[str, str]:
    try:
        with zipfile.ZipFile(path) as archive:
            specs = [entry for entry in archive.infolist() if entry.filename.lower().endswith(".nuspec")]
            if len(specs) != 1:
                raise ValueError(f"{path.name}: expected one nuspec, found {len(specs)}")
            with archive.open(specs[0]) as stream:
                metadata = ElementTree.parse(stream).find("{*}metadata")
    except zipfile.BadZipFile as error:
        raise ValueError(f"{path.name}: invalid zip archive: {error}") from error
    except ElementTree.ParseError as error:
        raise ValueError(f"{path.name}: invalid nuspec XML: {error}") from error

    if metadata is None:
        raise ValueError(f"{path.name}: missing nuspec metadata")
    package_id = metadata.findtext("{*}id", "").strip()
    version = metadata.findtext("{*}version", "").strip()
    if not package_id:
        raise ValueError(f"{path.name}: missing id in nuspec")
    if not version:
        raise ValueError(f"{path.name}: missing version in nuspec")
    return package_id, version


def consumer_version(feed: Path) -> str:
    missing = set(PACKAGE_IDS)
    versions = set()
    for path in feed.iterdir():
        if path.suffix.lower() != ".nupkg" or path.name.lower().endswith(".symbols.nupkg"):
            continue
        package_id, version = read_identity(path)
        if package_id in PACKAGE_IDS:
            missing.discard(package_id)
            versions.add(version)
    if missing:
        raise ValueError(f"Missing local consumer packages: {sorted(missing)}")
    if len(versions) != 1:
        raise ValueError(f"Tenants consumer package versions disagree: {sorted(versions)}")
    return versions.pop()


def assert_package_only(project: Path, version: str, *required: str) -> None:
    document = ElementTree.parse(project)
    if document.find(".//{*}ProjectReference") is not None:
        raise ValueError(f"{project}: ProjectReference is forbidden in a package consumer")
    references = {
        node.get("Include"): node.get("Version")
        for node in document.findall("./{*}ItemGroup/{*}PackageReference")
    }
    for package_id in required:
        if references.get(package_id) != version:
            raise ValueError(f"{project}: expected PackageReference for {package_id} at {version}")


def prepare_workspace(root: Path, feed: Path, additional_sources: list[str]) -> None:
    if feed.is_relative_to(root) or Path.cwd().is_relative_to(root):
        raise ValueError(f"Consumer workspace would remove the package feed or working directory: {root}")
    if root.exists():
        shutil.rmtree(root)
    root.mkdir(parents=True)
    config = ElementTree.Element("configuration")
    sources = ElementTree.SubElement(config, "packageSources")
    for index, value in enumerate([str(feed), *additional_sources]):
        key = f"additional-source-{index}" if index else "local-tenants-packages"
        ElementTree.SubElement(sources, "add", key=key, value=value)
    ElementTree.ElementTree(config).write(root / "NuGet.Config", encoding="utf-8", xml_declaration=True)


def write_contracts_client_consumer(root: Path, version: str) -> Path:
    project_dir = root / "contracts-client-consumer"
    project_dir.mkdir(parents=True)
    project_file = project_dir / "ContractsClientConsumer.csproj"
    project_file.write_text(
        f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="Hexalith.Tenants.Contracts" Version="{version}" />
    <PackageReference Include="Hexalith.Tenants.Client" Version="{version}" />
  </ItemGroup>
</Project>
""",
        encoding="utf-8",
    )
    (project_dir / "Program.cs").write_text(
        """using Hexalith.Tenants.Client.Registration;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Queries;

using Microsoft.Extensions.DependencyInjection;

IServiceCollection services = new ServiceCollection();
services.AddHexalithTenants(options => options.PubSubName = "pubsub");

CreateTenant command = new("acme", "Acme Corp", "Consumer smoke");
TenantCreated created = new(command.TenantId, command.Name, command.Description, DateTimeOffset.UtcNow);
string queryType = ListTenantsQuery.QueryType;

if (created.TenantId != command.TenantId || queryType.Length == 0 || services.Count == 0) {
    throw new InvalidOperationException("Hexalith.Tenants Contracts and Client package surface is unavailable.");
}
""",
        encoding="utf-8",
    )
    return project_file


def write_testing_consumer(root: Path, version: str, versions: dict[str, str]) -> Path:
    project_dir = root / "testing-consumer"
    project_dir.mkdir(parents=True)
    project_file = project_dir / "TestingConsumer.csproj"
    project_file.write_text(
        f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Hexalith.Tenants.Testing" Version="{version}" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="{versions["Microsoft.NET.Test.Sdk"]}" />
    <PackageReference Include="xunit.v3" Version="{versions["xunit.v3"]}" />
    <PackageReference Include="xunit.runner.visualstudio" Version="{versions["xunit.runner.visualstudio"]}" PrivateAssets="all" />
  </ItemGroup>
</Project>
""",
        encoding="utf-8",
    )
    (project_dir / "TenantPackageSmokeTests.cs").write_text(
        """using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Testing.Fakes;
using Hexalith.Tenants.Testing.Helpers;
using Hexalith.Tenants.Testing.Projections;

using Shouldly;

using Xunit;

public sealed class TenantPackageSmokeTests
{
    [Fact]
    public void InMemoryTenantServiceCreatesTenantWithoutInfrastructure()
    {
        var service = new InMemoryTenantService();

        var result = TenantTestHelpers.CreateTenant(service, "acme", "Acme Corp");

        result.IsSuccess.ShouldBeTrue();
        TenantCreated created = result.Events.ShouldHaveSingleItem().ShouldBeOfType<TenantCreated>();
        created.TenantId.ShouldBe("acme");
        service.EventHistory.ShouldHaveSingleItem().ShouldBe(created);
        var projection = new InMemoryTenantProjection();
        projection.ApplyEvents(service.EventHistory);
        projection.GetTenant(created.TenantId)!.Name.ShouldBe("Acme Corp");
    }
}
""",
        encoding="utf-8",
    )
    return project_file


def run_xunit_assembly(project: Path, env: dict[str, str]) -> None:
    assembly = project.parent / "bin/Release/net11.0/TestingConsumer.dll"
    subprocess.run(["dotnet", str(assembly), "-parallel", "none", "-noLogo"],
                   cwd=project.parent, check=True, env=env)


def validate_consumers(root: Path, version: str) -> None:
    client = write_contracts_client_consumer(root, version)
    testing = write_testing_consumer(root, version, central_package_versions())
    assert_package_only(client, version, "Hexalith.Tenants.Contracts", "Hexalith.Tenants.Client")
    assert_package_only(testing, version, "Hexalith.Tenants.Testing")

    env = dict(os.environ, NUGET_PACKAGES=str(root / ".nuget/packages"))
    for switch in ("DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER", "MSBUILDDISABLENODEREUSE"):
        env.setdefault(switch, "1")
    for project in (client, testing):
        subprocess.run(["dotnet", "restore", str(project)], cwd=project.parent, check=True, env=env)
        # A local CI stamp can resolve to a higher published transitive version (NU1603).
        subprocess.run(
            ["dotnet", "build", str(project), "--no-restore", "--configuration", "Release",
             "-warnaserror", "-p:WarningsNotAsErrors=NU1603"],
            cwd=project.parent, check=True, env=env,
        )
    run_xunit_assembly(testing, env)


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate package-only consumer restore/build experience.")
    parser.add_argument("package_directory", type=Path, help="Directory containing local Hexalith.Tenants .nupkg files.")
    parser.add_argument("--work-directory", type=Path)
    parser.add_argument(
        "--nuget-source",
        action="append",
        default=[],
        help="Additional NuGet package source to add. May be supplied more than once; inherited NuGet.Config sources are preserved.",
    )
    args = parser.parse_args()

    try:
        feed = args.package_directory.resolve()
        version = consumer_version(feed)
        workspace = args.work_directory or Path(tempfile.gettempdir()) / "hexalith-tenants-consumer-package-smoke"
        if workspace.is_symlink():
            raise ValueError(f"Consumer workspace must not be a symlink: {workspace}")
        root = workspace.resolve()
        prepare_workspace(root, feed, args.nuget_source)
        validate_consumers(root, version)
    except subprocess.CalledProcessError as error:
        print(f"Consumer package-reference validation failed with exit code {error.returncode}.", file=sys.stderr)
        return error.returncode
    except Exception as error:
        print(f"Consumer package-reference validation failed: {error}", file=sys.stderr)
        return 1

    print(f"Validated package-only consumer restore/build experience at {version}:")
    print("- Contracts + Client consumer build")
    print("- Testing consumer infrastructure-free unit test")
    return 0


if __name__ == "__main__":
    sys.exit(main())
