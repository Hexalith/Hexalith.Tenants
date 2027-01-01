#!/usr/bin/env python3
"""Qualify framework and version boundaries using the executable package validator."""
from copy import deepcopy
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]


class NuGetDependencyRangeTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        (self.root / "src/obj").mkdir(parents=True)
        (self.root / "src/Fixture.csproj").write_text("<Project />")
        (self.root / "packages").mkdir()
        self.manifest = self.root / "release-packages.json"
        self.package_id = "Fixture"
        self.manifest.write_text(json.dumps({"packages": [{"id": self.package_id, "project": "src/Fixture.csproj"}]}))
        self.assets = {
            "projectFileDependencyGroups": {"net10.0": ["Fixture.Direct >= 1.0.0"]},
            "centralTransitiveDependencyGroups": {"net10.0": {"Fixture.Central": {"version": "[2.0.0, )"}}},
            "project": {"restore": {"projectPath": str(self.root / "src/Fixture.csproj"), "projectName": "Fixture", "projectUniqueName": str(self.root / "src/Fixture.csproj"),
                                     "projectStyle": "PackageReference", "originalTargetFrameworks": ["net10.0"]},
                        "frameworks": {"net10.0": {}}},
        }

    def write_fixture(self, groups, *, identity=None, version="1.2.3", readme="README.md",
                      license_xml="<license>MIT</license>", namespace="", members=("README.md",),
                      specs=("Fixture.nuspec",), extra=""):
        self.asset_path = self.root / "src/obj/project.assets.json"
        self.asset_path.write_text(json.dumps(self.assets))
        self.package = self.root / "packages/Fixture.1.2.3.nupkg"
        xml = (f'<package{namespace}><metadata><id>{self.package_id if identity is None else identity}</id>'
               f'<version>{version}</version><readme>{readme}</readme>{license_xml}{extra}{groups}'
               '</metadata></package>')
        with zipfile.ZipFile(self.package, "w") as archive:
            for name in specs:
                archive.writestr(name, xml)
            for name in members:
                archive.writestr(name, "fixture")

    def check_cli(self, accepted=True, cause=""):
        result = subprocess.run(["python3", str(ROOT / "scripts/validate-nuget-packages.py"),
                                 str(self.root / "packages"), "--manifest", str(self.manifest)],
                                text=True, capture_output=True)
        self.assertEqual(result.returncode, 0 if accepted else 1, result.stdout + result.stderr)
        if not accepted:
            self.assertTrue(result.stderr.startswith("Package validation failed: "), result.stderr)
            self.assertTrue(cause)
            self.assertIn(cause, result.stderr)
            self.assertEqual(result.stdout, "")
        return result

    def run_validator(self, groups, accepted=True, cause=""):
        self.write_fixture(groups)
        return self.check_cli(accepted, cause)

    @staticmethod
    def group(framework="net10.0", direct="1.0.0", central="2.0.0"):
        return f'<dependencies><group targetFramework="{framework}"><dependency id="Fixture.Direct" version="{direct}" />' \
               f'<dependency id="Fixture.Central" version="{central}" /></group></dependencies>'

    def test_metadata_and_exact_archive_members(self):
        self.write_fixture(self.group(), identity="fixture", namespace=' xmlns="urn:nuget"',
                           license_xml="<licenseFile>LICENSE</licenseFile>", readme="docs/README.md",
                           members=("docs/README.md", "LICENSE"))
        for suffix in ("symbols.nupkg", "snupkg"):
            (self.package.parent / ("Fixture." + suffix)).touch()
        self.assertEqual(self.check_cli().stdout.splitlines(), [
            "Validated 1 NuGet packages at version 1.2.3:",
            "- Fixture dependencies: Fixture.Central, Fixture.Direct"])
        for change, cause in (
            (dict(specs=()), "exactly one"), (dict(specs=("one.nuspec", "two.nuspec")), "exactly one"),
            (dict(extra="<"), "XML"), (dict(identity=" "), "package id"), (dict(version=""), "version"),
            (dict(extra="<id>Fixture</id>"), "id"), (dict(extra="<version>9.9.9</version>"), "version"),
            (dict(readme=" "), "readme"), (dict(members=()), "README.md"),
            (dict(members=("readme.md",)), "README.md"), (dict(license_xml=""), "license"),
            (dict(license_xml="<license> </license><licenseFile/>"), "license"),
        ):
            with self.subTest(change=change):
                self.write_fixture(self.group(), **change)
                self.check_cli(False, cause)
        self.package.write_bytes(b"broken")
        self.check_cli(False, "zip")

    def test_duplicate_payload_names_cannot_hide_a_damaged_entry(self):
        member = "lib/net10.0/Fixture.dll"
        self.write_fixture(self.group(), members=("README.md", member))
        self.check_cli()
        with zipfile.ZipFile(self.package, "a") as archive:
            with self.assertWarnsRegex(UserWarning, "Duplicate name"):
                archive.writestr(member, "replacement")
        self.check_cli(False, "duplicate archive member")

    def test_manifest_and_restore_structure_precede_count(self):
        self.write_fixture(self.group())
        self.check_cli()
        self.package.unlink()
        original = self.manifest.read_bytes()
        entry = json.loads(original)["packages"][0]
        external = self.root / "escape.csproj"
        external.symlink_to(self.root.parent / "outside.csproj")
        for entries, cause in (
            ([], "non-empty"), (["project"], "object"), ([dict(entry, id=1)], "string"),
            ([dict(entry, project=None)], "string"), ([dict(entry, id=" ")], "non-empty"),
            ([dict(entry, project="")], "non-empty"), ([entry, dict(entry, id="fixture")], "Duplicate package id"),
            ([entry, dict(id="Second", project="src/../src/Fixture.csproj")], "Duplicate package project"),
            ([dict(entry, project="--help")], "option"), ([dict(entry, project="missing.csproj")], ".csproj"),
            ([dict(entry, project=self.manifest.name)], ".csproj"),
            ([dict(entry, project="../outside.csproj")], "stay below"),
            ([dict(entry, project=external.name)], "stay below"),
        ):
            with self.subTest(entries=entries):
                self.manifest.write_text(json.dumps({"packages": entries}))
                self.check_cli(False, cause)
        self.manifest.write_bytes(original)
        for field, value, cause in (("projectPath", "another.csproj", "belong"),
                                    ("projectName", "Other", "identify package"),
                                    ("projectStyle", "PackagesConfig", "project style")):
            with self.subTest(field=field):
                assets = deepcopy(self.assets)
                assets["project"]["restore"][field] = value
                self.asset_path.write_text(json.dumps(assets))
                self.check_cli(False, cause)
        self.asset_path.unlink()
        self.asset_path.symlink_to(self.root.parent / "outside.json")
        self.check_cli(False, "stay below")

    def test_restore_framework_records_are_unambiguous(self):
        self.assets["project"]["restore"]["projectPath"] = "src/Fixture.csproj"
        self.run_validator(self.group())
        self.package.unlink()
        for field, value, cause in (
            ("projectFileDependencyGroups", [], "projectFileDependencyGroups"),
            ("projectFileDependencyGroups", {}, "no target-framework"),
            ("centralTransitiveDependencyGroups", {}, "inconsistent"),
            ("project.frameworks", {"net10.0": []}, "project.frameworks"),
            ("project.restore.originalTargetFrameworks", "net10.0", "original target"),
            ("project.restore.originalTargetFrameworks", ["net10.0", "net10.0"], "original target"),
            ("projectFileDependencyGroups.net10.0", {}, "array"),
            ("projectFileDependencyGroups.net10.0", [1], "non-string"),
            ("projectFileDependencyGroups.net10.0", ["Fixture"], "unusable"),
            ("projectFileDependencyGroups.net10.0", ["A 1.0", "a 1.0"], "duplicate direct"),
            ("centralTransitiveDependencyGroups.net10.0", [], "object"),
            ("centralTransitiveDependencyGroups.net10.0", {"A": []}, "unusable"),
            ("centralTransitiveDependencyGroups.net10.0",
             {"A": {"version": "1.0"}, "a": {"version": "1.0"}}, "duplicate centrally"),
        ):
            with self.subTest(field=field, cause=cause):
                assets = deepcopy(self.assets)
                target = assets
                while field not in target:
                    section, field = field.split(".", 1)
                    target = target[section]
                target[field] = value
                self.asset_path.write_text(json.dumps(assets))
                self.check_cli(False, cause)

    def test_ambiguous_restore_across_frameworks(self):
        for name, cause in ((".NETCoreApp10.0", "duplicate normalized"), ("net9.0", "ambiguous")):
            with self.subTest(name=name):
                assets = deepcopy(self.assets)
                assets["project"]["restore"]["originalTargetFrameworks"].append(name)
                assets["project"]["frameworks"][name] = {}
                assets["projectFileDependencyGroups"][name] = ["fixture.direct 1.0"]
                assets["centralTransitiveDependencyGroups"][name] = {}
                self.write_fixture(self.group())
                self.asset_path.write_text(json.dumps(assets))
                self.check_cli(False, cause)

    def test_malformed_dependency_containers_and_records(self):
        valid = self.group()
        self.run_validator(valid)
        for groups, cause in (
            (valid * 2, "Duplicate"), ("<dependencies><dependency /></dependencies>", "group"),
            (valid.replace('id="Fixture.Direct"', 'id=""'), "Malformed"),
            (valid.replace('version="2.0.0"', ''), "range"),
            (valid.replace('version="2.0.0" />', 'version="2.0.0"><extra/></dependency>'), "Malformed"),
            (valid.replace("Fixture.Direct", "Extra"), "Extra"),
            (valid.replace('version="1.0.0"', 'version="(1.0,2.0]"'), "range mismatch"),
        ):
            with self.subTest(groups=groups):
                self.run_validator(groups, False, cause)

    def test_rejects_misplaced_dependencies_even_with_empty_restore(self):
        stray = '<dependency id="Hexalith.Tenants.Api" version="1.0" />'
        self.run_validator(self.group() + stray, False, "group")
        self.run_validator("<wrapper>" + self.group() + "</wrapper>", False, "container")
        self.assets["projectFileDependencyGroups"]["net10.0"] = []
        self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
        self.run_validator(stray, False, "group")

    def test_forbidden_restore_edges_are_excluded_but_never_packable(self):
        self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
        for name in ("Hexalith.Tenants", "Hexalith.Tenants.Api", "Hexalith.Tenants.UI",
                     "Other.AppHost", "Other.sAmPlEs", "Other.TeST", "Other.Tests", "Other.ServiceDefaults"):
            with self.subTest(name=name):
                self.assets["projectFileDependencyGroups"]["net10.0"] = [name + " 1.0"]
                self.run_validator("")
                self.run_validator(f'<dependencies><group targetFramework="net10.0">'
                                   f'<dependency id="{name}" version="1.0"/></group></dependencies>',
                                   False, "forbidden projects")

    def test_sibling_must_use_produced_minimum(self):
        sibling = self.root / "sibling"
        (sibling / "obj").mkdir(parents=True)
        (sibling / "Sibling.csproj").touch()
        assets = deepcopy(self.assets)
        assets["project"]["restore"].update(projectPath="sibling/Sibling.csproj", projectName="Sibling")
        (sibling / "obj/project.assets.json").write_text(json.dumps(assets))
        inventory = json.loads(self.manifest.read_text())
        inventory["packages"].append(dict(id="Sibling", project="sibling/Sibling.csproj"))
        self.manifest.write_text(json.dumps(inventory))
        self.write_fixture(self.group(), identity="Sibling")
        self.package.rename(self.package.parent / "Sibling.nupkg")
        self.assets["projectFileDependencyGroups"]["net10.0"] = ["Sibling >= 1.0"]
        for version in ("1.2.3", "[1.2.3]", "1.0"):
            with self.subTest(version=version):
                self.run_validator(self.group(direct=version).replace("Fixture.Direct", "sibling"),
                                   version == "1.2.3", "range mismatch")

    def test_equivalent_minimum_ranges_are_accepted(self):
        for minimum in ("1.0.0", ">= 1.0.0", "[1.0.0, )"):
            with self.subTest(minimum=minimum): self.run_validator(self.group(direct=minimum))
        self.run_validator(self.group(framework=".NETCoreApp10.0"))

    def test_equivalent_nuget_bound_versions_preserve_exact_range_semantics(self):
        for restored, observed in (("1.0", "1.0.0"), ("1.0.0.0", "1.0"),
                                   ("1.0.0-RC.1", "1.0.0-rc.1"), ("[1.0]", "[1.0.0.0]"),
                                   ("[1.0-RC.1, 2.0)", "[1.0.0-rc.1, 2.0.0.0)"),
                                   ("[1.0, 2.0.0.0)", "[1.0.0.0, 2.0)")):
            with self.subTest(restored=restored, observed=observed):
                self.assets["projectFileDependencyGroups"]["net10.0"] = ["Fixture.Direct " + restored]
                self.run_validator(self.group(direct=observed))
                self.run_validator(self.group(direct="9.0.0"), False, "range mismatch")
        self.assets["projectFileDependencyGroups"]["net10.0"] = ["Fixture.Direct >= 1.0"]
        self.run_validator(self.group(direct="[1.0.0.0]"), False, "range mismatch")
        self.run_validator(self.group(direct="1.0.0.1"), False, "range mismatch")

    def test_supported_framework_long_and_short_names_are_equivalent(self):
        for short, long in (("netcoreapp3.1", ".NETCoreApp3.1"), ("netstandard2.0", ".NETStandard2.0"),
                             ("net10.0", ".NETCoreApp,Version=v10.0"), ("net11.0", ".NETCoreApp,Version=v11.0"),
                             ("net10.0", ".NET,Version=v10.0")):
            with self.subTest(short=short):
                for section in ("projectFileDependencyGroups", "centralTransitiveDependencyGroups"):
                    self.assets[section] = {short: next(iter(self.assets[section].values()))}
                self.assets["project"]["frameworks"] = {short: {}}
                self.assets["project"]["restore"]["originalTargetFrameworks"] = [short]
                self.run_validator(self.group(framework=long))
                self.run_validator(self.group(framework=short))
                self.run_validator(self.group(framework="net9.0"), False, "groups mismatch")

    def test_wrong_exact_missing_and_malformed_ranges_are_rejected(self):
        for version in ("9.0.0", "[1.0.0]", "(1.0.0,)", "", "1.*", "[1.0.0,", "(,)", "[2.0.0, 1.0.0]"):
            with self.subTest(version=version): self.run_validator(self.group(direct=version), False, "range")
        self.run_validator(self.group(central="9.0.0"), False, "range mismatch")

    def test_wrong_missing_and_duplicate_frameworks_are_rejected(self):
        self.run_validator(self.group(framework="net9.0"), False, "groups mismatch")
        self.run_validator(self.group().replace(' targetFramework="net10.0"', ''), False, "identify a target framework")
        group = self.group().removeprefix('<dependencies>').removesuffix('</dependencies>')
        self.run_validator('<dependencies>' + group + group + '</dependencies>', False, "Duplicate nuspec dependency group")
        self.run_validator(self.group().replace('</group>', '<dependency id="fixture.direct" version="1.0.0" /></group>'), False, "Duplicate nuspec dependency")

    def test_framework_dependency_swaps_are_rejected(self):
        self.assets["projectFileDependencyGroups"]["net9.0"] = ["Fixture.Direct >= 3.0.0"]
        self.assets["centralTransitiveDependencyGroups"]["net9.0"] = {"Fixture.Central": {"version": "4.0.0"}}
        self.assets["project"]["frameworks"]["net9.0"] = {}
        self.assets["project"]["restore"]["originalTargetFrameworks"].append("net9.0")
        def groups(first, second):
            return '<dependencies>' + self.group("net10.0", *first)[14:-15] + self.group("net9.0", *second)[14:-15] + '</dependencies>'
        self.run_validator(groups(("1.0.0", "2.0.0"), ("3.0.0", "4.0.0")))
        self.run_validator(groups(("3.0.0", "4.0.0"), ("1.0.0", "2.0.0")), False, "range mismatch")

        self.assets["projectFileDependencyGroups"]["net9.0"] = ["Other.Direct >= 1.0"]
        self.assets["centralTransitiveDependencyGroups"]["net9.0"] = {"Other.Central": {"version": "2.0"}}
        same_ranges = groups(("1.0", "2.0"), ("1.0", "2.0"))
        first, second = same_ranges.split("</group>", 1)
        self.run_validator(first + "</group>" + second.replace("Fixture.", "Other."))
        self.run_validator(first.replace("Fixture.", "Other.") + "</group>" + second, False, "Missing:")

    def test_technical_exceptions_obey_ordinary_range_checks(self):
        self.package_id = "Hexalith.Tenants.Server"
        self.assets["project"]["restore"]["projectName"] = self.package_id
        self.manifest.write_text(json.dumps({"packages": [{"id": self.package_id, "project": "src/Fixture.csproj"}]}))
        for dependency_id in ("Hexalith.EventStore.ServiceDefaults", "Hexalith.Commons.ServiceDefaults"):
            with self.subTest(dependency_id=dependency_id):
                self.assets["projectFileDependencyGroups"]["net10.0"] = [dependency_id + " >= 1.0.0"]
                self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
                group = '<dependencies><group targetFramework="net10.0"><dependency id="' + dependency_id + '" version="{}" /></group></dependencies>'
                self.run_validator(group.format("1.0.0"))
                self.run_validator(group.format("9.0.0"), False, "range mismatch")
                self.run_validator(group.format("1.0.0").replace('targetFramework="net10.0"', 'targetFramework="net9.0"'), False, "groups mismatch")

    def test_technical_defaults_are_refused_for_every_other_package_layer(self):
        for package_id in ("Hexalith.Tenants.Contracts", "Hexalith.Tenants.Client", "Hexalith.Tenants.Testing",
                           "Hexalith.Tenants.Aspire", "Unknown.Package"):
            for dependency_id in ("Hexalith.EventStore.ServiceDefaults", "Hexalith.Commons.ServiceDefaults",
                                  "Other.ServiceDefaults", "Hexalith.EventStore.ServiceDefaults.Extra"):
                if package_id == "Hexalith.Tenants.Aspire" and dependency_id == "Hexalith.EventStore.ServiceDefaults":
                    continue  # Public EventStore.Aspire's exact promoted technical dependency is tested separately.
                with self.subTest(package=package_id, dependency=dependency_id):
                    self.package_id = package_id
                    self.assets["project"]["restore"]["projectName"] = package_id
                    self.manifest.write_text(json.dumps({"packages": [{"id": package_id, "project": "src/Fixture.csproj"}]}))
                    self.assets["projectFileDependencyGroups"]["net10.0"] = [dependency_id + " >= 1.0.0"]
                    self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
                    group = f'<dependencies><group targetFramework="net10.0"><dependency id="{dependency_id}" version="1.0.0" /></group></dependencies>'
                    self.run_validator(group, False, "forbidden projects")

    def test_aspire_exact_sdk_exception_retains_restore_range_and_framework_checks(self):
        for package_id in ("Hexalith.Tenants.Aspire", "HEXALITH.TENANTS.ASPIRE"):
            self.package_id = package_id
            self.assets["project"]["restore"]["projectName"] = package_id
            self.manifest.write_text(json.dumps({"packages": [{"id": package_id, "project": "src/Fixture.csproj"}]}))
            for restored_id, packed_id in (("Hexalith.EventStore.ServiceDefaults", "HEXALITH.EVENTSTORE.SERVICEDEFAULTS"),
                                            ("HEXALITH.EVENTSTORE.SERVICEDEFAULTS", "Hexalith.EventStore.ServiceDefaults")):
                for promoted in (False, True):
                    with self.subTest(package=package_id, restored=restored_id, packed=packed_id, promoted=promoted):
                        self.assets["projectFileDependencyGroups"]["net10.0"] = [] if promoted else [restored_id + " >= 3.131.0"]
                        self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {restored_id: {"version": "[3.131.0, )"}} if promoted else {}
                        group = '<dependencies><group targetFramework="net10.0"><dependency id="' + packed_id + '" version="{}" /></group></dependencies>'
                        self.run_validator(group.format("3.131.0"))
                        self.run_validator(group.format("3.130.2"), False, "range mismatch")
                        self.run_validator(group.format("[3.131.0]"), False, "range mismatch")
                        self.run_validator(group.format("3.131.0").replace('targetFramework="net10.0"', 'targetFramework="net9.0"'), False, "groups mismatch")
                        self.run_validator('<dependencies><group targetFramework="net10.0" /></dependencies>', False, "Missing:")
                        self.assets["projectFileDependencyGroups"]["net10.0"] = []
                        self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
                        self.run_validator(group.format("3.131.0"), False, "unexpected:")

    def test_unusable_central_evidence_is_rejected(self):
        for details in ({}, {"version": ""}, {"version": "1.*"}, {"version": None}):
            with self.subTest(details=details):
                self.assets["centralTransitiveDependencyGroups"]["net10.0"]["Fixture.Central"] = details
                self.run_validator(self.group(), False, "range")

    def test_duplicate_direct_central_evidence_is_rejected(self):
        self.assets["centralTransitiveDependencyGroups"]["net10.0"]["Fixture.Direct"] = {"version": "1.0.0"}
        self.run_validator(self.group(), False, "direct/central")

    def test_dependency_free_package_remains_accepted(self):
        self.assets["centralTransitiveDependencyGroups"]["net10.0"] = {}
        self.assets["projectFileDependencyGroups"]["net10.0"] = []
        self.run_validator("")


if __name__ == "__main__": unittest.main()
