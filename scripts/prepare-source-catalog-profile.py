#!/usr/bin/env python3
"""Provision a cold catalog profile on one unused database of the job-owned Redis.

Dapr initialization belongs to Builds. This consumer accepts only its completed,
current-job receipt, and never resets Redis or reuses a profile database.
"""
import argparse
import base64
import datetime
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import tempfile
import xml.etree.ElementTree as ET


IDENTITY = {"repository": "GITHUB_REPOSITORY", "runId": "GITHUB_RUN_ID",
            "runAttempt": "GITHUB_RUN_ATTEMPT", "job": "GITHUB_JOB"}
RELEASE_PACKAGES = ("-p:Configuration=Release", "-p:UseHexalithProjectReferences=false",
                    "-p:UseNuGetDeps=true", "-p:HexalithEventStoreFromSource=false")
RUNTIME_HOSTS = ("Hexalith.Tenants.AppHost", "Hexalith.Tenants", "Hexalith.Tenants.Api", "Hexalith.Tenants.UI")


def command(*arguments, env=None):
    # Docker inspect can contain credentials. Keep failed output out of diagnostics.
    result = subprocess.run(arguments, text=True, capture_output=True, timeout=30, check=False, env=env)
    if result.returncode:
        raise ValueError("A required catalog prerequisite inspection failed.")
    return result.stdout.strip()


def instant(value):
    if not isinstance(value, str) or not re.fullmatch(
            r"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d+)?(?:Z|\+00:00)", value):
        raise ValueError("The backend timestamp is not UTC.")
    return datetime.datetime.fromisoformat(value.replace("Z", "+00:00"))


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("Duplicate receipt fields are refused.")
        result[key] = value
    return result


def document(path, temporary):
    if (not path.is_absolute() or path.is_symlink() or path.resolve() != path
            or not path.is_relative_to(temporary)):
        raise ValueError("Catalog receipts must be real files beneath RUNNER_TEMP.")
    metadata = path.stat()
    if (not stat.S_ISREG(metadata.st_mode) or metadata.st_uid != os.getuid()
            or stat.S_IMODE(metadata.st_mode) & 0o077 or metadata.st_size > 1024 * 1024):
        raise ValueError("Catalog receipts require private current-user custody.")
    return json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_object)


def private_directory(value, temporary):
    """Bind recursive cleanup to one canonical directory created by this profile."""
    path = Path(value)
    if (not temporary.is_absolute() or temporary.is_symlink() or temporary.resolve() != temporary
            or not path.is_absolute() or path.is_symlink() or path.resolve() != path
            or path.parent != temporary or re.fullmatch(r"tenants-source-catalog-[A-Za-z0-9_-]+", path.name) is None):
        raise ValueError("Catalog cleanup requires its own private directory directly beneath RUNNER_TEMP.")
    metadata = path.stat()
    if (not stat.S_ISDIR(metadata.st_mode) or metadata.st_uid != os.getuid()
            or stat.S_IMODE(metadata.st_mode) & 0o077):
        raise ValueError("Catalog cleanup requires private current-user directory custody.")
    return path


def write_exclusive(path, value):
    descriptor = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW, 0o600)
    with os.fdopen(descriptor, "w", encoding="utf-8") as output:
        json.dump(value, output, indent=2)
        output.write("\n")


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def job_identity():
    value = {key: os.environ.get(variable, "") for key, variable in IDENTITY.items()}
    if (os.environ.get("GITHUB_ACTIONS") != "true"
            or re.fullmatch(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+", value["repository"]) is None
            or any(re.fullmatch(r"[1-9][0-9]*", value[key]) is None for key in ("runId", "runAttempt"))
            or re.fullmatch(r"[A-Za-z_][A-Za-z0-9_-]*", value["job"]) is None):
        raise ValueError("The catalog profile requires a supported shared CI job identity.")
    return value


def initialization(temporary, identity):
    receipt_path = Path(os.environ["HEXALITH_DAPR_INITIALIZATION_RECEIPT"])
    receipt = document(receipt_path, temporary)
    if (receipt_path.name != "hexalith-dapr-initialization.json"
            or receipt.get("schema") != "hexalith.dapr-initialization.v1"
            or receipt.get("status") != "complete" or receipt.get("identity") != identity):
        raise ValueError("A completed Dapr initialization receipt for this job is required.")
    started, completed = instant(receipt.get("startedAt")), instant(receipt.get("completedAt"))
    if completed < started or completed > datetime.datetime.now(datetime.timezone.utc):
        raise ValueError("The Dapr initialization interval is invalid.")
    before = receipt.get("preexistingVolumes")
    previous_containers = receipt.get("preexistingContainerIds")
    if (not isinstance(before, list) or any(not isinstance(name, str) for name in before)
            or len(set(before)) != len(before)
            or not isinstance(previous_containers, list)
            or any(not isinstance(name, str) for name in previous_containers)):
        raise ValueError("The pre-initialization backend inventory is invalid.")
    candidates = [item for item in receipt.get("createdContainers", [])
                  if isinstance(item, dict) and item.get("Name") == "/dapr_redis"]
    if len(candidates) != 1:
        raise ValueError("The initialization receipt does not identify one newly created Redis.")
    selected = candidates[0]
    backend = json.loads(command("docker", "inspect", "dapr_redis"))[0]
    if (backend.get("Id") != selected.get("Id") or backend["Id"] in previous_containers
            or not re.fullmatch(r"[0-9a-f]{64}", backend["Id"])
            or backend.get("Created") != selected.get("Created")
            or backend.get("Name") != "/dapr_redis" or selected.get("Running") is not True
            or not backend["State"]["Running"] or not started <= instant(backend["Created"]) <= completed
            or backend["Config"]["Image"] != selected.get("Image")):
        raise ValueError("The backend was not created by this job's initialization.")
    mounts = backend["Mounts"]
    recorded_mounts = selected.get("Mounts")
    if not mounts or not isinstance(recorded_mounts, list) or len(mounts) != len(recorded_mounts):
        raise ValueError("The actual backend mounts differ from initialization.")
    volumes = []
    for mount, recorded in zip(mounts, recorded_mounts):
        if mount.get("Type") != "volume":
            raise ValueError("A bind mount cannot establish a fresh business backend.")
        if {key: mount.get(key) for key in recorded} != recorded:
            raise ValueError("The actual backend mounts differ from initialization.")
        records = [item for item in receipt.get("mountedVolumes", []) if item.get("Name") == mount.get("Name")]
        volume = json.loads(command("docker", "volume", "inspect", mount["Name"]))[0]
        if (len(records) != 1 or any(volume.get(key) != value for key, value in records[0].items())
                or mount["Name"] in before or volume["Driver"] != "local" or volume.get("Scope") != "local"
                or instant(volume["CreatedAt"]) < started.replace(microsecond=0)
                or instant(volume["CreatedAt"]) > completed):
            raise ValueError("A retained or substituted volume cannot receive newly provisioned owner keys.")
        volumes.append({"name": volume["Name"], "created": volume["CreatedAt"]})
    ports = backend["NetworkSettings"]["Ports"].get("6379/tcp") or []
    if not any(port["HostPort"] == "6379" and port["HostIp"] in ("0.0.0.0", "127.0.0.1") for port in ports):
        raise ValueError("The actual backend does not serve the selected localhost:6379 owner component.")
    return receipt_path, backend, volumes


def redis_metadata(text, name):
    # These two checked-in component templates have literal Redis metadata. Reject
    # duplicates, YAML aliases/anchors and alternate value forms rather than guess.
    if re.search(r"^[^#\n]*[&*]", text, re.MULTILINE):
        raise ValueError("Component aliases and anchors cannot select the business backend.")
    entries = re.findall(r"(?m)^    - name: " + re.escape(name) + r"\s*\n      value: ([^\n]+)$", text)
    active = "\n".join(line.split("#", 1)[0] for line in text.splitlines() if not line.lstrip().startswith("#"))
    count = len(re.findall(r"\b" + re.escape(name) + r"\b", active))
    if count != len(entries) or count > 1:
        raise ValueError("Redis component metadata must be unique and literal.")
    return entries[0].strip('"') if entries else None


def components(root, private, database):
    source = root / "src/Hexalith.Tenants.AppHost/DaprComponents"
    target = private / "components"
    target.mkdir(mode=0o700)
    hashes = {}
    for original in sorted([*source.glob("*.yaml"), source / "secrets.json"]):
        if original.is_symlink() or not original.is_file():
            raise ValueError("The complete component set must contain regular checked-in files.")
        text = original.read_text(encoding="utf-8")
        if original.name in ("statestore.yaml", "pubsub.yaml", "configstore.yaml"):
            if redis_metadata(text, "redisDB") is not None or redis_metadata(text, "redisHost") != "localhost:6379":
                raise ValueError("The default Redis component backend differs from its qualified profile.")
            text = text.replace("    - name: redisHost\n", f'    - name: redisDB\n      value: "{database}"\n    - name: redisHost\n')
            if redis_metadata(text, "redisDB") != str(database):
                raise ValueError("The isolated Redis database was not selected canonically.")
        if original.name == "secretstore.memories.yaml":
            text = text.replace('value: "DaprComponents/secrets.json"', "value: " + json.dumps(str(target / "secrets.json")))
        destination = target / original.name
        destination.write_text(text, encoding="utf-8")
        destination.chmod(0o600)
        hashes[original.name] = digest(destination)
    if not {"statestore.yaml", "pubsub.yaml"} <= hashes.keys():
        raise ValueError("The complete state and pub/sub component set is required.")
    return target, hashes


def shipping_versions(root):
    """Read the release package defaults before building any linked host."""
    apphost = root / "src/Hexalith.Tenants.AppHost/Hexalith.Tenants.AppHost.csproj"
    environment = {key: value for key, value in os.environ.items()
                   if key.lower() not in ("hexalitheventstoreversion", "hexalithmcpcliversion")}
    properties = json.loads(command("dotnet", "msbuild", str(apphost), "-nologo",
        "-getProperty:HexalithEventStoreVersion,HexalithMcpCliVersion", *RELEASE_PACKAGES,
        env=environment))["Properties"]
    versions = (properties["HexalithEventStoreVersion"], properties["HexalithMcpCliVersion"])
    if not all(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version) for version in versions):
        raise ValueError("The shipping profile requires exact stable EventStore and McpCli package versions.")
    return versions


def package_producer(root, version, *, generator=False):
    """Read the official source revision from the restored catalog package."""
    project = "Hexalith.Tenants.Api" if generator else "Hexalith.Tenants.AppHost"
    directory = root / "src" / project
    assets = json.loads((directory / "obj/project.assets.json").read_text(encoding="utf-8"),
                        object_pairs_hook=unique_object)
    package_id = "Hexalith.EventStore.RestApi.Generators" if generator else "Hexalith.EventStore.Aspire"
    package = package_id + "/" + version
    targets = assets["targets"]
    if not targets:
        raise ValueError(f"The restored {project} has no targets.")
    for target in targets.values():
        matches = [key for key in target if key.startswith(package_id + "/")]
        if matches != [package] or target[package].get("type") != "package":
            raise ValueError(f"{project} did not resolve the selected catalog package for every target.")
    entry = assets["libraries"].get(package)
    if (not isinstance(entry, dict) or entry.get("type") != "package"
            or not isinstance(entry.get("sha512"), str) or not entry["sha512"]):
        raise ValueError("The catalog SDK must be the exact restored published package.")
    relative = Path(entry["path"])
    if relative.is_absolute() or ".." in relative.parts:
        raise ValueError("The restored catalog package path is invalid.")
    candidates = [Path(folder) / relative / (package_id.lower() + ".nuspec") for folder in assets["packageFolders"]]
    candidates = [path for path in candidates if path.is_file() and not path.is_symlink()]
    if len(candidates) != 1:
        raise ValueError("The restored catalog package producer is ambiguous or absent.")
    metadata = ET.parse(candidates[0]).getroot().find("{*}metadata")
    if (metadata is None or metadata.findtext("{*}id") != package_id
            or metadata.findtext("{*}version") != version):
        raise ValueError("The restored catalog package manifest does not match the selected identity.")
    repository = metadata.find("{*}repository")
    if (repository is None or repository.get("url", "").removesuffix(".git").rstrip("/") != "https://github.com/Hexalith/Hexalith.EventStore"
            or re.fullmatch(r"[0-9a-f]{40}", repository.get("commit", "")) is None):
        raise ValueError("The restored catalog package has no exact producer revision.")
    producer = {"id": package_id, "version": version, "sha512": entry["sha512"],
                "revision": repository.get("commit")}
    if generator:
        producer["assemblySha256"] = api_generator_digest(
            directory / (project + ".csproj"), producer, candidates[0].parent, entry["files"])
    return producer


def api_generator_digest(project, producer, package_root, files):
    """Match the default Release analyzer input to the API's restored package."""
    inputs = json.loads(command("dotnet", "msbuild", str(project), "-nologo", "-p:Configuration=Release",
        "-t:ResolveLockFileAnalyzers", "-getItem:Analyzer",
        "-getProperty:HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,UseNuGetDeps,"
        "UseHexalithProjectReferences,HexalithEventStoreFromSource"), object_pairs_hook=unique_object)
    properties = inputs["Properties"]
    if (properties["HexalithEventStoreVersion"] != producer["version"]
            or properties["HexalithCatalogEventStoreVersion"] != producer["version"]
            or properties["UseNuGetDeps"] != "true" or properties["UseHexalithProjectReferences"] != "false"
            or properties["HexalithEventStoreFromSource"] == "true"):
        raise ValueError("The API requires the default catalog package selection.")
    name = producer["id"] + ".dll"
    analyzers = [item for item in inputs["Items"]["Analyzer"] if Path(item["Identity"]).name == name]
    if len(analyzers) != 1:
        raise ValueError("Expected exactly one REST generator input.")
    item = analyzers[0]
    assembly = Path(item["Identity"])
    if (item.get("NuGetPackageId") != producer["id"] or item.get("NuGetPackageVersion") != producer["version"]
            or not assembly.is_file() or not assembly.resolve().is_relative_to(package_root.resolve())
            or assembly.relative_to(package_root).as_posix() not in files):
        raise ValueError("The REST generator must come from the restored API package.")
    return digest(assembly)


def verified_host_revision(root, producer):
    checkout = root / "references/Hexalith.EventStore"
    revision = command("git", "-C", str(checkout), "rev-parse", "HEAD")
    if revision != producer["revision"]:
        raise ValueError("The EventStore host checkout differs from the restored package producer.")
    return revision


def shipping_runtime_evidence(root):
    eventstore, mcpcli = shipping_versions(root)
    producer = package_producer(root, eventstore)
    generator = package_producer(root, eventstore, generator=True)
    if generator["revision"] != producer["revision"]:
        raise ValueError("The REST generator and AppHost SDK must have the same producer revision.")
    # A matching checkout alone cannot detect an older assembly version inherited
    # from Builds. The gateway loads the packaged Tenants adapters in-process.
    gateway = root / "references/Hexalith.EventStore/src/Hexalith.EventStore/Hexalith.EventStore.csproj"
    gateway_deps = Path(command("dotnet", "msbuild", str(gateway), "-nologo",
                                "-getProperty:ProjectDepsFilePath", *RELEASE_PACKAGES))
    gateway_manifest = json.loads(gateway_deps.read_bytes(), object_pairs_hook=unique_object)
    gateway_target = gateway_manifest["targets"][gateway_manifest["runtimeTarget"]["name"]]
    # Project keys reflect restore defaults. MSBuild applies the host edge's
    # AdditionalProperties at compile time, so inspect the actual DLL identities.
    assembly_version = eventstore + ".0"
    for name in ("Hexalith.EventStore.Contracts", "Hexalith.EventStore.DomainService"):
        versions = [entry.get("runtime", {}).get(name + ".dll", {}).get("assemblyVersion")
                    for key, entry in gateway_target.items() if key.startswith(name + "/")]
        if versions != [assembly_version]:
            raise ValueError(f"The EventStore gateway must load {name} {assembly_version} to bind the Tenants adapters.")
    manifests = {}
    for host in RUNTIME_HOSTS:
        project = root / "src" / host / (host + ".csproj")
        deps_path = Path(command("dotnet", "msbuild", str(project), "-nologo",
                                 "-getProperty:ProjectDepsFilePath", *RELEASE_PACKAGES))
        data = deps_path.read_bytes()
        deps = json.loads(data, object_pairs_hook=unique_object)
        runtime = deps["runtimeTarget"]["name"]
        target = deps["targets"][runtime]
        expected = {"Hexalith.EventStore.Contracts": eventstore, "Hexalith.McpCli.Abstractions": mcpcli}
        if host == "Hexalith.Tenants.AppHost":
            expected[producer["id"]] = eventstore
        if host == "Hexalith.Tenants.Api":
            expected.update({"Hexalith.EventStore.Client": eventstore, "Hexalith.EventStore.ServiceDefaults": eventstore})
        for package_id, version in expected.items():
            key = package_id + "/" + version
            matches = [entry for entry in target if entry.startswith(package_id + "/")]
            library = deps["libraries"].get(key, {})
            if matches != [key] or library.get("type") != "package" or not target[key].get("runtime"):
                raise ValueError(f"{host} does not load the shipping {key} package for {runtime}.")
            if package_id == producer["id"] and library.get("sha512") != "sha512-" + producer["sha512"]:
                raise ValueError("The built AppHost catalog package hash differs from its restore.")
        manifests[host] = {"runtimeTarget": runtime, "manifestSha256": hashlib.sha256(data).hexdigest(), "packages": expected}
    return {"sdkSource": verified_host_revision(root, producer),
            "sdkPackageProducer": producer, "apiGenerator": generator, "runtimeManifests": manifests}


def active_processes(directory):
    """Do not release the next profile while any private-component consumer survives."""
    selected = []
    for path in Path("/proc").glob("[0-9]*/cmdline"):
        try:
            if int(path.parent.name) == os.getpid():
                continue
            if (str(directory).encode() in path.read_bytes()
                    or b"TMPDIR=" + os.fsencode(directory) + b"\0" in (path.parent / "environ").read_bytes()):
                selected.append(int(path.parent.name))
        except (FileNotFoundError, ProcessLookupError, PermissionError):
            continue
    return selected


def private_containers(directory):
    """Inspect only identities; no raw Docker configuration crosses private custody."""
    identifiers = command("docker", "ps", "--all", "--quiet", "--no-trunc").splitlines()
    if len(set(identifiers)) != len(identifiers) or any(re.fullmatch(r"[0-9a-f]{64}", item) is None for item in identifiers):
        raise ValueError("The topology shutdown container inventory is invalid.")
    if not identifiers:
        return []
    records = json.loads(command("docker", "inspect", *identifiers))
    if (not isinstance(records, list) or any(not isinstance(item, dict) for item in records)
            or len(records) != len(identifiers) or {item.get("Id") for item in records} != set(identifiers)):
        raise ValueError("The topology shutdown container identities changed.")
    owned = []
    for record in records:
        mounts = record.get("Mounts")
        if not isinstance(mounts, list) or any(not isinstance(mount, dict) for mount in mounts):
            raise ValueError("The topology shutdown mount inventory is invalid.")
        if any(isinstance(mount.get("Source"), str) and Path(mount["Source"]).is_absolute()
               and Path(os.path.abspath(mount["Source"])).is_relative_to(directory) for mount in mounts):
            owned.append(record["Id"])
    return owned


def finish(path, temporary, identity):
    receipt = document(path, temporary)
    private = private_directory(receipt["privateDirectory"], temporary)
    active_path = temporary / "tenants-catalog-active.json"
    active = document(active_path, temporary)
    if (receipt.get("schema") != "tenants.catalog-profile.v1" or receipt.get("identity") != identity
            or active != {"receipt": str(path), "sha256": digest(path)}):
        raise ValueError("The active catalog profile identity changed.")
    shutdown = document(private / "shutdown.json", temporary)
    if shutdown != {"provisioningSha256": digest(path), "disposed": True}:
        raise ValueError("The topology did not complete its awaited shutdown.")
    for name, expected in receipt["components"].items():
        if digest(private / "components" / name) != expected:
            raise ValueError("The private component set changed during qualification.")
    if active_processes(private):
        raise ValueError("The previous profile still has running component consumers.")
    if private_containers(private):
        raise ValueError("The previous profile still has private-custody container resources.")
    # Database reservations and receipts remain until job cleanup. A completed
    # profile's populated state is never reset or reused by another profile.
    active_path.unlink()
    shutil.rmtree(private_directory(private, temporary))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sdk-source-sha")
    parser.add_argument("--profile")
    parser.add_argument("--redis-db")
    parser.add_argument("--worker-backed-responses", choices=("true", "false"), default="false")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--finish", type=Path)
    parser.add_argument("--shipping-versions", action="store_true", help="Print the release package selection for GITHUB_ENV.")
    parser.add_argument("--shipping-runtime-evidence", type=Path, help="Verify the built Release hosts and write their package identities.")
    args = parser.parse_args()
    if args.shipping_versions:
        eventstore, mcpcli = shipping_versions(Path(__file__).resolve().parents[1])
        print("TENANTS_SOURCE_SDK_PRODUCER_VERSION=" + eventstore)
        print("TENANTS_SHIPPING_MCPCLI_VERSION=" + mcpcli)
        return
    if args.shipping_runtime_evidence:
        write_exclusive(args.shipping_runtime_evidence, shipping_runtime_evidence(Path(__file__).resolve().parents[1]))
        return
    identity = job_identity()
    temporary = Path(os.environ["RUNNER_TEMP"])
    if not temporary.is_absolute() or temporary.resolve() != temporary or not temporary.is_dir():
        raise ValueError("The catalog profile requires a real absolute RUNNER_TEMP.")
    if args.finish:
        finish(args.finish, temporary, identity)
        return
    if (not args.output or not args.sdk_source_sha or not re.fullmatch(r"[0-9a-f]{40}", args.sdk_source_sha)
            or not args.profile or not re.fullmatch(r"[a-z][a-z0-9-]{0,63}", args.profile)
            or not args.redis_db or not re.fullmatch(r"[1-9]|1[0-5]", args.redis_db)):
        raise ValueError("A named profile and a canonical unused Redis database 1 through 15 are required; DB0 is reserved.")
    producer = os.environ.get("TENANTS_SOURCE_SDK_PRODUCER_VERSION", "")
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+(?:[.+-][0-9A-Za-z.-]+)?", producer):
        raise ValueError("The exact selected package producer identity is required.")
    root = Path(command("git", "rev-parse", "--show-toplevel"))
    producer_package = package_producer(root, producer)
    # Only the development catalog job runs hosts built from the committed gitlink.
    source_catalog_job = (identity["job"] == "development-catalog" and args.profile == "catalog-owner"
                          and os.environ.get("UseHexalithProjectReferences") == "true"
                          and os.environ.get("UseNuGetDeps") == "false")
    for module in ("Hexalith.EventStore", "Hexalith.Builds"):
        relative = f"references/{module}"
        if command("git", "config", "--file", ".gitmodules", "--get", f"submodule.{module}.path") != relative:
            raise ValueError("A source prerequisite is not root-declared.")
        if module == "Hexalith.EventStore" and not source_catalog_job:
            actual = verified_host_revision(root, producer_package)
        else:
            expected = command("git", "rev-parse", f"HEAD:{relative}")
            actual = command("git", "-C", str(root / relative), "rev-parse", "HEAD")
            if actual != expected:
                raise ValueError("The actual source prerequisite differs from the selected gitlink.")
        if module == "Hexalith.EventStore" and actual != args.sdk_source_sha:
            raise ValueError("The selected EventStore host revision differs from the checkout.")
    if args.output.exists() or args.output.is_symlink():
        raise ValueError("Existing source qualification evidence must remain unchanged.")
    if (not args.output.is_absolute() or args.output.parent.resolve() != args.output.parent
            or not args.output.is_relative_to(temporary)):
        raise ValueError("Profile evidence must be beneath RUNNER_TEMP.")
    receipt_path, backend, volumes = initialization(temporary, identity)
    active = temporary / "tenants-catalog-active.json"
    reservation = temporary / f"tenants-catalog-database-{args.redis_db}.json"
    profile_reservation = temporary / f"tenants-catalog-profile-{args.profile}.json"
    if any(path.exists() or path.is_symlink() for path in (active, reservation, profile_reservation)):
        raise ValueError("A profile is still active or the database/profile was already consumed.")
    if command("docker", "exec", backend["Id"], "redis-cli", "-n", args.redis_db, "DBSIZE") != "0":
        raise ValueError("The selected business database is not empty; no replacement owner material is provisioned.")
    server_identity = re.findall(r"(?m)^run_id:([0-9a-f]{40})\r?$", command(
        "docker", "exec", backend["Id"], "redis-cli", "--raw", "INFO", "server"))
    if len(server_identity) != 1:
        raise ValueError("The actual Redis server identity is unavailable.")
    # Reservation is exclusive and retained even on interruption, so a failed
    # startup cannot accidentally make a used business database available again.
    write_exclusive(reservation, {"identity": identity, "profile": args.profile,
                                  "database": int(args.redis_db), "initializationSha256": digest(receipt_path)})
    write_exclusive(profile_reservation, {"database": int(args.redis_db)})
    private = Path(tempfile.mkdtemp(prefix="tenants-source-catalog-", dir=temporary))
    private.chmod(0o700)
    try:
        selected_components, hashes = components(root, private, args.redis_db)
        evidence = {"schema": "tenants.catalog-profile.v1", "identity": identity,
                    "profile": args.profile, "database": int(args.redis_db),
                    "endpoint": "127.0.0.1:6379", "privateDirectory": str(private),
                    "initializationReceipt": str(receipt_path), "initializationSha256": digest(receipt_path),
                    "sdkSource": args.sdk_source_sha, "sdkProducerVersion": producer, "sdkPackageProducer": producer_package,
                    "buildsSource": command("git", "rev-parse", "HEAD:references/Hexalith.Builds"),
                    "components": hashes,
                    "backend": {"containerId": backend["Id"], "imageId": backend["Image"],
                                "created": backend["Created"], "volumes": volumes, "initialDatabaseSize": 0, "redisRunId": server_identity[0]},
                    "materialProvisionedWithFreshBackend": True}
        write_exclusive(args.output, evidence)
        write_exclusive(active, {"receipt": str(args.output), "sha256": digest(args.output)})
        ring = base64.b64encode(os.urandom(32)).decode()
        issuer_material = os.urandom(32).hex()
        values = {
            "TENANTS_SOURCE_CATALOG_PROFILE": "true",
            "TENANTS_SOURCE_WORKER_BACKED_RESPONSES_ENABLED": args.worker_backed_responses,
            "TENANTS_SOURCE_CATALOG_REDIS_DATABASE": args.redis_db,
            "TENANTS_SOURCE_CATALOG_REDIS_ENDPOINT": "127.0.0.1:6379",
            "TENANTS_SOURCE_CATALOG_PROVISIONING_RECEIPT": str(args.output),
            "TENANTS_SOURCE_CATALOG_PROVISIONING_SHA256": digest(args.output),
            "TENANTS_SOURCE_CATALOG_SHUTDOWN_PATH": str(private / "shutdown.json"),
            "Dapr__Mtls__CertificateDirectory": str(private / "dapr-certificates"),
            "TENANTS_SOURCE_SDK_SHA": args.sdk_source_sha,
            "TENANTS_SOURCE_SDK_PRODUCER_REVISION": producer_package["revision"],
            "Dapr__StateStoreComponentPath": str(selected_components / "statestore.yaml"),
            "Dapr__PubSubComponentPath": str(selected_components / "pubsub.yaml"),
            "TENANTS_SOURCE_CATALOG_SIGNING_KEY": issuer_material,
            "Tenants__DevelopmentRouteCatalog__CustodyDirectory": str(private / "custody"),
            "Tenants__DevelopmentRouteCatalog__AuthorityComponentName": "routing-tenants-owner",
            "Tenants__DevelopmentRouteCatalog__AuthorityStateKey": "tenants-owner-authority",
            "Tenants__DevelopmentRouteCatalog__ActiveDigestKeyGeneration": "development-v1",
            "Tenants__DevelopmentRouteCatalog__DigestKeys__development-v1": ring,
            "Tenants__DevelopmentRouteCatalog__SecretMapGeneration": "development-v1",
            "EventStore__Authentication__Issuer": "hexalith-dev",
            "EventStore__Authentication__Audience": "hexalith-eventstore",
            "EventStore__Authentication__SigningKey": issuer_material,
            "EventStore__Authentication__Subject": "11111111-1111-1111-1111-111111111111",
            # The Admin UI issuer needs one ordinary tenant for its read-only Dapr overview.
            # The reserved system stream is internal and cannot appear in a human bearer.
            "EventStore__Authentication__GlobalAdmin": "false",
            "EventStore__Authentication__Tenants__0": "catalog-owner",
            "EventStore__Authentication__Domains__0": "tenants",
            "EventStore__Authentication__Domains__1": "global-administrators",
            "EventStore__Authentication__Permissions__0": "admin:read",
        }
        for category in ("Hexalith.EventStore.ServiceDefaults.Routing.TechnicalHttpRouteCatalogReceiver",
                         "Hexalith.EventStore.Server.Commands.CommandRouter", "Hexalith.EventStore.Server.Pipeline.SubmitCommandHandler"):
            values["Logging__LogLevel__" + category] = "Debug"
        # Keys are masked before they cross the environment boundary. No raw
        # diagnostics, private custody, or test results become public artifacts.
        for masked_value in (ring, issuer_material):
            print("::add-mask::" + masked_value, flush=True)
        with open(os.environ["GITHUB_ENV"], "a", encoding="utf-8") as output:
            for key, value in values.items():
                output.write(f"{key}={value}\n")
    except BaseException:
        shutil.rmtree(private_directory(private, temporary))
        raise


if __name__ == "__main__":
    main()
