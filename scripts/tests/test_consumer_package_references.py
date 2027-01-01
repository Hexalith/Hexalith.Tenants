"""Run the consumer CLI with real archives and projects, recording only dotnet."""
import contextlib
import io
import os
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from xml.etree import ElementTree as ET
import zipfile


VERSION = "8.3.2-ci.12"
CONTRACTS = "Hexalith.Tenants.Contracts"
CLIENT = "Hexalith.Tenants.Client"
TESTING = "Hexalith.Tenants.Testing"
SERVER = "Hexalith.Tenants.Server"
SWITCHES = ("DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER", "MSBUILDDISABLENODEREUSE")


class ConsumerPackageTests(unittest.TestCase):
    def setUp(self):
        scratch = tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.root = Path(scratch.name).resolve()
        self.feed = self.root / "feed"
        self.feed.mkdir()
        self.work = self.root / "hexalith-tenants-consumer-package-smoke"
        self.client = self.work / "contracts-client-consumer/ContractsClientConsumer.csproj"
        self.testing = self.work / "testing-consumer/TestingConsumer.csproj"
        self.archives = {}
        for index, name in enumerate((CONTRACTS, CLIENT, TESTING, SERVER)):
            path = self.feed / f"unrelated-{index}.nupkg"
            self.archives[name] = path
            self.package(path, name, namespace=index % 2)
        for suffix in (".symbols.nupkg", ".snupkg"):
            (self.feed / ("ignore" + suffix)).write_bytes(b"invalid")
        self.ambient = self.root / "ambient"
        self.ambient.mkdir()
        self.package(self.ambient / "conflict.nupkg", CLIENT, version="99.0.0")

    @staticmethod
    def package(path, name, version=VERSION, namespace=False):
        xmlns = ' xmlns="urn:nuget"' if namespace else ""
        with zipfile.ZipFile(path, "w") as archive:
            archive.writestr("actual.nuspec", f"<package{xmlns}><metadata><id> {name} </id>"
                             f"<version> {version} </version></metadata></package>")

    def invoke(self, *, fail_at=None, switches=None, sources=(), default_work=False):
        self.calls = []
        self.stdout, self.stderr = io.StringIO(), io.StringIO()

        def dotnet(argv, *, cwd, env, check):
            self.assertTrue(check)
            self.assertEqual(argv[0], "dotnet")
            if not self.calls:
                self.assertTrue(self.client.is_file() and self.testing.is_file())
            self.calls.append((argv, cwd, {key: env[key] for key in (*SWITCHES, "NUGET_PACKAGES")}))
            if fail_at == "launch":
                raise FileNotFoundError("missing dotnet")
            if len(self.calls) == fail_at:
                raise subprocess.CalledProcessError(20 + fail_at, argv)
            return subprocess.CompletedProcess(argv, 0)

        args = ["validate-consumer-package-references.py", os.path.relpath(self.feed)]
        if not default_work:
            args.extend(["--work-directory", str(self.work)])
        for source in sources:
            args.extend(["--nuget-source", source])
        env = {"NUGET_PACKAGES": str(self.ambient), **(switches or {})}
        with (patch.dict(os.environ, env, clear=True), patch.object(tempfile, "tempdir", str(self.root)),
              patch.object(sys, "argv", args), patch("subprocess.run", side_effect=dotnet),
              contextlib.redirect_stdout(self.stdout), contextlib.redirect_stderr(self.stderr),
              self.assertRaises(SystemExit) as exit_status):
            runpy.run_module("scripts.validate-consumer-package-references", run_name="__main__")
        return exit_status.exception.code

    def assert_refused(self, diagnostic, **options):
        self.assertEqual(self.invoke(**options), 1)
        self.assertEqual(self.calls, [])
        self.assertIn("Consumer package-reference validation failed", self.stderr.getvalue())
        self.assertIn(diagnostic, self.stderr.getvalue())
        self.assertEqual(self.stdout.getvalue(), "")

    def test_selects_trimmed_identities_with_or_without_aspire(self):
        for aspire in (False, True):
            with self.subTest(aspire=aspire):
                if aspire:
                    self.package(self.feed / "extra.nupkg", "Hexalith.Tenants.Aspire", "1.0.0")
                self.assertEqual(self.invoke(default_work=True), 0, self.stderr.getvalue())
                self.assertEqual(self.stderr.getvalue(), "")
                self.assertEqual(self.stdout.getvalue().splitlines(), [
                    f"Validated package-only consumer restore/build experience at {VERSION}:",
                    "- Contracts + Client consumer build",
                    "- Testing consumer infrastructure-free unit test",
                ])

    def test_requires_each_package_and_one_version(self):
        for name, path in self.archives.items():
            with self.subTest(missing=name):
                original = path.read_bytes()
                path.unlink()
                self.assert_refused(name)
                path.write_bytes(original)
        self.package(self.archives[SERVER], SERVER, "9.0.0")
        self.assert_refused("9.0.0")

    def test_conflicting_repeat_cannot_be_overwritten(self):
        self.package(self.feed / "a.nupkg", CLIENT, "7.0.0")
        self.assert_refused("7.0.0")

    def test_workspace_cannot_replace_the_feed(self):
        self.work = self.feed
        self.assert_refused("workspace")
        self.assertTrue(all(path.exists() for path in self.archives.values()))

    def test_workspace_cannot_follow_a_symlink_and_delete_the_target(self):
        self.work.symlink_to(self.ambient, target_is_directory=True)
        self.assert_refused("workspace")
        self.assertTrue((self.ambient / "conflict.nupkg").exists())

    def test_checks_even_unrelated_non_symbol_archives(self):
        extra = self.feed / "extra.symbols.data.nupkg"
        extra.write_bytes(b"bad zip")
        self.assert_refused("zip")
        for specs, diagnostic in [
            ([], "nuspec"), (["<package/>", "<package/>"], "nuspec"), (["<broken"], "XML"),
            (["<version>1</version>"], "missing id"), (["<id>Extra</id>"], "missing version"),
            (["<id> </id><version>1</version>"], "missing id"),
            (["<id>Extra</id><version> </version>"], "missing version"),
        ]:
            with self.subTest(specs=specs):
                with zipfile.ZipFile(extra, "w") as archive:
                    for index, body in enumerate(specs):
                        archive.writestr(f"{index}.nuspec", f"<package><metadata>{body}</metadata></package>")
                self.assert_refused(diagnostic)

    def test_generated_packages_and_framework(self):
        self.assertEqual(self.invoke(), 0, self.stderr.getvalue())
        client, testing = ET.parse(self.client), ET.parse(self.testing)
        repo = Path(__file__).resolve().parents[2]
        props = next(
            candidate for root in (repo / "references", repo.parent, repo.parent.parent)
            if (candidate := root / "Hexalith.Builds/Props/Directory.Packages.props").is_file()
        )
        catalog = {item.get("Include"): item.get("Version") for item in ET.parse(props).iter("PackageVersion")}
        for project, expected in [
            (client, {CONTRACTS: VERSION, CLIENT: VERSION}),
            (testing, {TESTING: VERSION, **{key: catalog[key] for key in
                                        ("Microsoft.NET.Test.Sdk", "xunit.v3", "xunit.runner.visualstudio")}}),
        ]:
            self.assertEqual(project.findtext("./PropertyGroup/TargetFramework"), "net11.0")
            self.assertEqual({p.get("Include"): p.get("Version") for p in project.iter("PackageReference")}, expected)
            self.assertIsNone(project.find(".//ProjectReference"))
        self.assertEqual(client.find(".//FrameworkReference").get("Include"), "Microsoft.AspNetCore.App")
        runner = testing.find(".//PackageReference[@Include='xunit.runner.visualstudio']")
        self.assertEqual(runner.get("PrivateAssets"), "all")

    def test_both_projects_are_checked_before_restore(self):
        write = Path.write_text
        for project, packages in [(self.client, (CONTRACTS, CLIENT)), (self.testing, (TESTING,))]:
            for missing in (None, *packages):
                with self.subTest(project=project.name, missing=missing):
                    def mutate(path, text, **kwargs):
                        if path == project:
                            if missing is None:
                                text = text.replace("<ItemGroup>", '<ItemGroup><ProjectReference Include="local.csproj"/>')
                            else:
                                # Keep the original text inside a comment, invisible to MSBuild.
                                line = next(line for line in text.splitlines() if f'Include="{missing}"' in line)
                                text = text.replace(line, f"<!--{line}-->")
                        return write(path, text, **kwargs)

                    with patch.object(Path, "write_text", mutate):
                        self.assert_refused(project.name)
                        self.assertIn(missing or "ProjectReference", self.stderr.getvalue())

    def test_clean_workspace_sources_and_checked_commands(self):
        (self.root / "NuGet.Config").write_text(
            '<configuration><packageSources><add key="parent" value="parent"/></packageSources></configuration>')
        extras = ["https://example.test/a?x=1&y=2", str(self.root / "second feed")]
        cache = self.work / ".nuget/packages"
        flags = ["--no-restore", "--configuration", "Release", "-warnaserror", "-p:WarningsNotAsErrors=NU1603"]
        commands = []
        for project in (self.client, self.testing):
            commands.append((["dotnet", "restore", str(project)], project.parent))
            commands.append((["dotnet", "build", str(project), *flags], project.parent))
        dll = self.testing.parent / "bin/Release/net11.0/TestingConsumer.dll"
        commands.append((["dotnet", str(dll), "-parallel", "none", "-noLogo"], self.testing.parent))
        for switches in ({}, {SWITCHES[0]: "0"}, {SWITCHES[0]: "0", SWITCHES[1]: "false"}):
            with self.subTest(switches=switches):
                stale = [cache / "old.nupkg", self.client.parent / "old.csproj"]
                for path in stale:
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.touch()
                self.assertEqual(self.invoke(sources=extras, switches=switches), 0, self.stderr.getvalue())
                self.assertFalse(any(path.exists() for path in stale))
                expected_env = {**dict.fromkeys(SWITCHES, "1"), **switches, "NUGET_PACKAGES": str(cache)}
                self.assertEqual(self.calls, [(argv, cwd, expected_env) for argv, cwd in commands])
                sources = ET.parse(self.work / "NuGet.Config").find("packageSources")
                self.assertEqual([(node.tag, node.get("value")) for node in sources],
                                 [("add", str(self.feed)), ("add", extras[0]), ("add", extras[1])])
                self.assertNotIn("parent", [node.get("key") for node in sources])

    def test_stops_with_each_child_exit_code(self):
        for step in range(1, 6):
            with self.subTest(step=step):
                self.assertEqual(self.invoke(fail_at=step), 20 + step)
                self.assertEqual(len(self.calls), step)
                self.assertIn("Consumer package-reference validation failed", self.stderr.getvalue())
                self.assertIn(str(20 + step), self.stderr.getvalue())
                self.assertEqual(self.stdout.getvalue(), "")

    def test_reports_missing_executable(self):
        self.assertEqual(self.invoke(fail_at="launch"), 1)
        self.assertEqual(len(self.calls), 1)
        self.assertIn("Consumer package-reference validation failed", self.stderr.getvalue())
        self.assertIn("missing dotnet", self.stderr.getvalue())
        self.assertEqual(self.stdout.getvalue(), "")
