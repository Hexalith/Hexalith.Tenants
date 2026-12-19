#!/usr/bin/env python3
"""Run the integration tier or one isolated cold catalog profile."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import select
import shutil
import signal
import subprocess
import sys
import time


ROOT = Path(__file__).resolve().parents[1]
PROJECT = "tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj"
NATURAL_EXIT_TIMEOUT_SECONDS = 60
# The ordinary tier excludes exactly these five classes and Performance. Each
# cold profile uses one distinct nonzero database; DB0 remains the ordinary tier.
PROFILES = (
    ("rest", "AuthenticatedTenantsRouteTests", 1, 8, False, False),
    ("persisted", "AspireTopologyTests", 2, 7, True, True),
    ("anonymous-ui", "TenantsUiRouteSmokeTests", 3, 6, False, False),
    ("authenticated-ui", "AuthenticatedTenantsUiRouteTests", 4, 3, False, False),
    ("catalog-owner", "SourceCatalogOwnerProfileTests", 5, 1, True, False),
)
PROFILES_BY_NAME = {entry[0]: entry for entry in PROFILES}
SPEC = importlib.util.spec_from_file_location("catalog_profile", ROOT / "scripts/prepare-source-catalog-profile.py")
PROFILE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(PROFILE)


def stop_private_consumers(private):
    """Terminate and await only consumers inheriting this profile's private workspace."""
    descriptors = []
    for pid in PROFILE.active_processes(private):
        descriptor = None
        try:
            descriptor = os.pidfd_open(pid)
            if pid not in PROFILE.active_processes(private):
                os.close(descriptor)
                continue
            signal.pidfd_send_signal(descriptor, signal.SIGTERM)
            descriptors.append(descriptor)
        except ProcessLookupError:
            if descriptor is not None:
                os.close(descriptor)
            continue
    for descriptor in descriptors:
        try:
            if not select.select([descriptor], [], [], 30)[0]:
                signal.pidfd_send_signal(descriptor, signal.SIGKILL)
                if not select.select([descriptor], [], [], 30)[0]:
                    raise ValueError("A private topology consumer did not stop.")
        finally:
            os.close(descriptor)
    if PROFILE.active_processes(private):
        raise ValueError("Private topology cleanup is incomplete.")
    for identifier in PROFILE.private_containers(private):
        PROFILE.command("docker", "stop", "--time", "15", identifier)
        PROFILE.command("docker", "rm", identifier)
    if PROFILE.private_containers(private):
        raise ValueError("Private topology container cleanup is incomplete.")


def private_consumer_kinds(pids):
    """Identify known consumers without retaining process arguments or private values."""
    kinds = Counter()
    for pid in pids:
        process = Path("/proc") / str(pid)
        try:
            name = (process / "comm").read_text(encoding="utf-8", errors="replace").strip()
            if name in {"dcp", "dcpctrl"}:
                arguments = (process / "cmdline").read_bytes().split(b"\0", 2)
                if len(arguments) > 1 and arguments[1] in {
                    b"start-apiserver", b"run-controllers", b"monitor-process",
                    b"monitor-container", b"stop-process-tree", b"version", b"info",
                }:
                    name += " " + arguments[1].decode("ascii")
            elif name not in {"MSBuild", "VBCSCompiler", "dotnet", "daprd", "docker",
                              "node", "python3", "Hexalith.Tenant", "Hexalith.EventS"}:
                name = "other"
        except OSError:
            name = "unavailable"
        kinds[name] += 1
    return dict(kinds)


def private_consumer_fingerprint(pid, private):
    """Fingerprint a process without publishing its path, arguments or environment."""
    proc = Path("/proc") / str(pid)

    def read(file_name):
        try:
            return (proc / file_name).read_bytes()
        except OSError:
            return b""

    try:
        executable = os.fsencode(Path(os.readlink(proc / "exe")).name.removesuffix(" (deleted)"))
    except OSError:
        executable = b""

    status = {name: value.strip() for line in read("status").splitlines()
              for name, _, value in [line.partition(b":")]}
    owner = status.get(b"Uid", b"").split()
    command = read("cmdline")
    environment = read("environ")
    directory = os.fsencode(private)
    comm = read("comm").strip()
    program = command.partition(b"\0")[0].rsplit(b"/", 1)[-1]
    result = {
        "commSha256": hashlib.sha256(comm).hexdigest(),
        "executableNameSha256": hashlib.sha256(executable).hexdigest(),
        "programNameSha256": hashlib.sha256(program).hexdigest(),
        "ownedByCurrentUser": bool(owner) and owner[0] == str(os.getuid()).encode("ascii"),
        "privateArgumentMatch": directory in command,
        "privateTempMatch": b"TMPDIR=" + directory + b"\0" in environment,
    }
    # Keep common runner helpers legible while fingerprinting every other name.
    known = {
        b"aspire", b"aspire-cli", b"bash", b"cat", b"chrome", b"chrome_crashpad_handler",
        b"chromium", b"containerd", b"containerd-shim", b"curl", b"dash", b"dapr",
        b"daprd", b"dcp", b"dcpctrl", b"dcpproc", b"dcptun", b"docker",
        b"docker-proxy", b"dockerd", b"dotnet", b"gpg-agent", b"node", b"openssl",
        b"placement", b"redis-server", b"runc", b"Runner.Worker", b"scheduler",
        b"sentry", b"sh", b"sleep", b"sudo", b"tail", b"testhost", b"timeout",
        b"unshare", b"Xvfb", b"zot",
    }
    for name in (executable, comm, program):
        if name in known:
            result["knownProgram"] = name.decode("ascii")
            break
    return result


def wait_for_private_consumers(private):
    """Await natural exit under one deadline while retaining private custody."""
    deadline = time.monotonic() + NATURAL_EXIT_TIMEOUT_SECONDS
    while pids := PROFILE.active_processes(private):
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            diagnostic = {"phase": "shutdown-deadline", "consumerKinds": private_consumer_kinds(pids),
                          "shutdownRecorded": (private / "shutdown.json").is_file()}
            if "other" in diagnostic["consumerKinds"]:
                diagnostic["processFingerprints"] = [private_consumer_fingerprint(pid, private) for pid in pids]
            print("Cold product profile diagnostic " + json.dumps(diagnostic, sort_keys=True),
                  file=sys.stderr, flush=True)
            raise ValueError("Private topology consumers did not exit before the shutdown deadline.")
        time.sleep(min(0.1, remaining))


def resolve_profile_from_job_parameters(raw_parameters):
    """Parse HEXALITH_JOB_PARAMETERS strictly without shell evaluation."""
    if not isinstance(raw_parameters, str) or not raw_parameters.strip():
        raise ValueError("HEXALITH_JOB_PARAMETERS is required for matrix profile selection.")
    try:
        parsed = json.loads(raw_parameters)
    except ValueError as exc:
        raise ValueError("HEXALITH_JOB_PARAMETERS must be valid JSON.") from exc
    if not isinstance(parsed, dict):
        raise ValueError("HEXALITH_JOB_PARAMETERS must be a JSON object.")
    profile_name = parsed.get("id")
    if not isinstance(profile_name, str) or profile_name not in PROFILES_BY_NAME:
        raise ValueError("HEXALITH_JOB_PARAMETERS.id must name a supported cold product profile.")
    return PROFILES_BY_NAME[profile_name]


def write_github_output(profile_name):
    """Record the validated profile name for always-run artifact retention."""
    output_path = os.environ.get("GITHUB_OUTPUT")
    if output_path:
        with Path(output_path).open("a", encoding="utf-8") as handle:
            handle.write("profile=" + profile_name + "\n")


def run_profile(profile, class_name, database, minimum, workers, sample, *, temporary, output, producer, source):
    receipt = output / (profile + ".json")
    env_path = temporary / ("tenants-profile-environment-" + profile)
    descriptor = os.open(env_path, os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW, 0o600)
    os.close(descriptor)
    environment = {**os.environ, "GITHUB_ENV": str(env_path), "TENANTS_SOURCE_SDK_PRODUCER_VERSION": producer}
    private = None
    try:
        subprocess.run([sys.executable, "scripts/prepare-source-catalog-profile.py", "--profile", profile,
                        "--redis-db", str(database), "--worker-backed-responses", str(workers).lower(),
                        "--sdk-source-sha", source, "--output", str(receipt)], cwd=ROOT, env=environment, check=True)
        values = dict(line.split("=", 1) for line in env_path.read_text(encoding="utf-8").splitlines())
        provisioning = json.loads(receipt.read_text(encoding="utf-8"))
        private = PROFILE.private_directory(provisioning["privateDirectory"], temporary)
        result_path = private / "catalog-result.json"
        # Build workers that inherit the private directory must exit with the
        # profile so the existing natural-shutdown guard can release custody.
        child = {**environment, **values, "TMPDIR": str(private), "TMP": str(private), "TEMP": str(private),
                 # Use the Docker backend verified at provisioning. Auto-detecting Podman can
                 # leave a rootless pause process holding the private profile directory.
                 # Runtime discovery can start a Podman helper that outlives the profile.
                 "ASPIRE_CONTAINER_RUNTIME": "docker", "DcpPublisher__ContainerRuntime": "docker",
                 "DOTNET_CLI_USE_MSBUILD_SERVER": "false", "MSBUILDDISABLENODEREUSE": "1",
                 "UseSharedCompilation": "false",
                 "TENANTS_LIVE_REQUIRE_COLD_BOOTSTRAP": "true", "TENANTS_SOURCE_CATALOG_RESULT": str(result_path),
                 "TENANTS_SOURCE_CATALOG_INCLUDE_SAMPLE": str(sample).lower(),
                 "EventStore__Projections__WorkersEnabled": str(workers).lower()}
        print("Cold product profile: " + profile, flush=True)
        with (private / "test.log").open("x", encoding="utf-8") as log:
            (private / "test.log").chmod(0o600)
            process = subprocess.Popen(["dotnet", "test", "--project", PROJECT, "--configuration", "Release",
                "--no-build", "--no-restore", "--stop-on-fail", "off", "--filter-class",
                "Hexalith.Tenants.IntegrationTests." + class_name, "--minimum-expected-tests", str(minimum),
                "--fail-skips", "on", "--results-directory", "TestResults/authenticated-routes/" + profile,
                "--report-xunit-trx", "--report-xunit-trx-filename", profile + ".trx"],
                cwd=ROOT, env=child, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
            try:
                status = process.wait(timeout=2400)
            except BaseException:
                os.killpg(process.pid, signal.SIGTERM)
                try:
                    process.wait(timeout=30)
                except subprocess.TimeoutExpired:
                    os.killpg(process.pid, signal.SIGKILL)
                    process.wait()
                raise
        # Only the existing support-safe result shapes cross private custody.
        if result_path.is_file() and not result_path.is_symlink():
            PROFILE.write_exclusive(output / (profile + "-catalog-result.json"), json.loads(result_path.read_text()))
        for index, result in enumerate(sorted(private.glob("tenants-live-routes-*/result.json"))):
            if result.is_file() and not result.is_symlink():
                PROFILE.write_exclusive(output / (profile + "-browser-" + str(index) + ".json"), json.loads(result.read_text()))
        # The awaited fixture has requested native shutdown. Keep its custody
        # until detached consumers exit, then apply every original finish guard.
        wait_for_private_consumers(private)
        PROFILE.finish(receipt, temporary, PROFILE.job_identity())
        private = None
        if status:
            raise ValueError("A cold product profile failed: " + profile)
    finally:
        env_path.unlink(missing_ok=True)
        if private is not None:
            # This cleanup never creates a successful shutdown receipt. A failed
            # fixture still blocks later profiles and the job remains failed.
            private = PROFILE.private_directory(private, temporary)
            stop_private_consumers(private)
            shutil.rmtree(PROFILE.private_directory(private, temporary))


def parse_args(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--ordinary-only", action="store_true",
                      help="Run only the ordinary integration tier (DB0) without cold catalog profiles.")
    mode.add_argument("--profile", choices=tuple(PROFILES_BY_NAME),
                      help="Run only the named cold catalog profile on an isolated worker.")
    mode.add_argument("--profile-from-job-parameters", action="store_true",
                      help="Select one cold catalog profile from HEXALITH_JOB_PARAMETERS JSON.")
    return parser.parse_args(argv)


def main(argv=None):
    args = parse_args([] if argv is None else argv)
    selected_profile = None
    if args.profile_from_job_parameters:
        selected_profile = resolve_profile_from_job_parameters(os.environ.get("HEXALITH_JOB_PARAMETERS", ""))
        write_github_output(selected_profile[0])
    elif args.profile is not None:
        selected_profile = PROFILES_BY_NAME[args.profile]
        write_github_output(selected_profile[0])

    if os.environ.get("TENANTS_SOURCE_CATALOG_PROFILE") == "true":
        raise ValueError("The ordinary integration tier cannot inherit a cold catalog profile.")
    packages = PROFILE.shipping_runtime_evidence(ROOT)
    temporary = Path(os.environ["RUNNER_TEMP"]).resolve(strict=True)
    output = temporary / "tenants-product-profiles"
    output.mkdir(mode=0o700)
    PROFILE.write_exclusive(output / "package-provenance.json", packages)

    if selected_profile is not None:
        run_profile(*selected_profile, temporary=temporary, output=output,
                    producer=packages["sdkPackageProducer"]["version"], source=packages["sdkSource"])
        return

    subprocess.run(["bash", "scripts/run-aspire-integration-tier.sh"], cwd=ROOT, check=True)
    if args.ordinary_only:
        return
    for values in PROFILES:
        run_profile(*values, temporary=temporary, output=output,
                    producer=packages["sdkPackageProducer"]["version"], source=packages["sdkSource"])


if __name__ == "__main__":
    try:
        main(sys.argv[1:])
    except Exception:
        print("Tenants product integration failed; only support-safe results are retained and private topology material is cleaned.", file=sys.stderr)
        raise SystemExit(1)
