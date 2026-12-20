"""Exercise the deployment ACLs and both bootstrap hops with disposable mTLS sidecars.

The receivers only count synthetic transport probes. The separate Gateway and domain
tests exercise application authentication. Each --mutate-retries run must fail.
"""
import argparse
from collections import Counter
from contextlib import ExitStack
from http.client import HTTPConnection
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import socket
import subprocess
import tempfile
import threading
import time

DEPLOY = Path(__file__).resolve().parents[2] / "deploy"
COMMAND = "/api/v1/commands"
BOUND = COMMAND + "/bound/workload"
READ = "/api/v1/streams/read/workload"
STATUS = COMMAND + "/status/fixture"
QUERIES = "/api/v1/queries"
ADMIN = "/api/v1/admin/fixture"
CALLERS = {"tenants": "eventstore", "eventstore": "tenants"}


def port():
    with socket.socket() as listener:
        listener.bind(("127.0.0.1", 0))
        return listener.getsockname()[1]


def request(listener, path, method="GET", trial=""):
    connection = HTTPConnection("127.0.0.1", listener, timeout=20)
    try:
        connection.request(method, path, b"{}" if method == "POST" else None,
                           {"Content-Type": "application/json", "X-Trial": trial})
        response = connection.getresponse()
        return response.status, response.read()
    finally:
        connection.close()


def stop(process):
    process.terminate()
    try:
        process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait()


def start(stack, root, name, args, env, ready):
    log = root / (name + ".log")
    output = stack.enter_context(log.open("w"))
    process = subprocess.Popen(args, env=env, stdout=output, stderr=subprocess.STDOUT)
    stack.callback(stop, process)
    deadline = time.monotonic() + 35
    while process.poll() is None and time.monotonic() < deadline:
        try:
            if ready(log):
                return
        except OSError:
            pass
        time.sleep(0.1)
    raise RuntimeError(f"{name} did not become ready")


def start_sentry(stack, root, version, namespace):
    container = subprocess.check_output(
        ["docker", "create", "--pull=never", "daprio/sentry:" + version, "/sentry"], text=True).strip()
    binary = root / "sentry"
    try:
        subprocess.run(["docker", "cp", container + ":/sentry", binary], check=True)
    finally:
        subprocess.run(["docker", "rm", "-f", container], check=True, stdout=subprocess.DEVNULL)
    binary.chmod(0o700)
    certs = root / "certs"
    certs.mkdir()
    config = root / "mtls.yaml"
    config.write_text("""apiVersion: dapr.io/v1alpha1
kind: Configuration
metadata:
  name: bootstrap
spec:
  mtls:
    enabled: true
  accessControl:
    defaultAction: deny
    trustDomain: hexalith.io
""")
    listener = port()
    env = os.environ | {"NAMESPACE": namespace, "DAPR_HOST_IP": "127.0.0.1"}
    start(stack, root, "sentry", [
        binary, "--issuer-credentials", certs, "--trust-domain", "hexalith.io",
        "--port", str(listener), "--healthz-port", str(port()), "--metrics-port", str(port()),
        "--config", config], env, lambda _: (certs / "issuer.key").exists())
    return f"127.0.0.1:{listener}", env | {
        "DAPR_TRUST_ANCHORS": (certs / "ca.crt").read_text(),
        "DAPR_CERT_CHAIN": (certs / "issuer.crt").read_text(),
        "DAPR_CERT_KEY": (certs / "issuer.key").read_text(),
    }


def policy(app, mutation):
    ordinary = (DEPLOY / "dapr/resiliency.yaml").read_text()
    if app not in CALLERS:
        return ordinary
    profile = (DEPLOY / "bootstrap" / app / "resiliency.yaml").read_text()
    target = f"      {CALLERS[app]}:\n        retry: "
    if (ordinary.count(target + "defaultRetry") != 1
            or ordinary.replace(target + "defaultRetry", target + "noReadRetry") != profile):
        raise ValueError(f"{app} profile must change only its bootstrap destination retry")
    return ordinary if mutation == app else profile


def run(stack, root, daprd, version, mutation):
    suffix = "-" + secrets.token_hex(5)
    namespace = "bootstrap" + suffix
    sentry, env = start_sentry(stack, root, version, namespace)
    listeners = {}
    counts = Counter()
    channel = {app: secrets.token_hex(24) for app in CALLERS}
    mismatches = ("wrong-namespace", "wrong-trust") if not mutation else ()

    def invoke(caller, target, path, method, trial):
        route = f"/v1.0/invoke/{target}{suffix}/method{path}"
        return request(listeners[caller], route, method, trial)[0]

    class Receiver(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def respond(self):
            app = self.server.app
            trial = self.headers.get("X-Trial")
            status = 404
            if trial:
                counts[trial, app, self.command, self.path] += 1
                if self.headers.get("dapr-api-token") != channel[app]:
                    status = 401
                elif self.path == BOUND:
                    if trial == "gateway-failure":
                        status = 503
                    else:
                        status = invoke("eventstore", "tenants", "/process", "POST", trial)
                        if status == 200:
                            status = 202
                elif self.path == "/process" and trial == "processing-failure":
                    status = 503
                elif self.path in (COMMAND, READ, STATUS, ADMIN, QUERIES, "/ready", "/alive", "/process"):
                    status = 200
            self.send_response(status)
            self.end_headers()

        do_GET = do_POST = do_PUT = respond

    def sidecar(app):
        resources = root / app
        resources.mkdir()
        # A per-run suffix isolates mDNS. Apply the same mapping to peer ACLs and targets.
        profile = re.sub(r"^      (eventstore|tenants|tenants-api):$",
                         rf"      \1{suffix}:", policy(app, mutation), flags=re.M)
        (resources / "resiliency.yaml").write_text(profile)
        receiver = "eventstore" if app in mismatches else app
        acl = (DEPLOY / "dapr" / f"accesscontrol.{receiver}.yaml").read_text()
        if app == "wrong-namespace":
            acl = acl.replace("{env:DAPR_NAMESPACE|hexalith}", "unmatched")
        elif app == "wrong-trust":
            acl = acl.replace("{env:DAPR_TRUST_DOMAIN|hexalith.io}", "unmatched")
        acl = acl.replace("{env:DAPR_TRUST_DOMAIN|hexalith.io}", "public")
        acl = acl.replace("{env:DAPR_NAMESPACE|hexalith}", namespace)
        config = root / (app + ".yaml")
        config.write_text(re.sub(r"(- appId: [\w-]+)$", rf"\1{suffix}", acl, flags=re.M))
        http = port()
        listeners[app] = http
        args = [daprd, "--app-id", app + suffix, "--log-level", "debug",
                "--dapr-http-port", str(http), "--dapr-grpc-port", str(port()),
                "--dapr-internal-grpc-port", str(port()), "--metrics-port", str(port()),
                "--enable-mtls", "--sentry-address", sentry, "--control-plane-trust-domain",
                "hexalith.io", "--control-plane-namespace", namespace, "--config", config,
                "--resources-path", resources, "--dapr-graceful-shutdown-seconds", "1", "--scheduler-host-address", "", "--placement-host-address", ""]
        local = env.copy()
        local.pop("DAPR_API_TOKEN", None)
        if receiver in CALLERS:
            backend = stack.enter_context(ThreadingHTTPServer(("127.0.0.1", 0), Receiver))
            backend.app = receiver
            thread = threading.Thread(target=backend.serve_forever)
            thread.start()
            stack.callback(thread.join)
            stack.callback(backend.shutdown)
            args.extend(["--app-port", str(backend.server_port)])
            local["APP_API_TOKEN"] = channel[receiver]
        start(stack, root, app, args, local, lambda log:
              request(http, "/v1.0/healthz/outbound")[0] == 204
              and "Loading Resiliency configuration: resiliency" in log.read_text(errors="replace"))

    for app in (*CALLERS, "tenants-api", "eventstore-admin", "tenants-ui", *mismatches):
        sidecar(app)
    time.sleep(2)
    code, metadata = request(listeners["tenants"], "/v1.0/metadata")
    if code != 200 or json.loads(metadata)["id"] != "tenants" + suffix:
        raise RuntimeError("sidecar identity mismatch")
    results = []

    def trial(name, caller, target, path, method, expected, deliveries):
        status = invoke(caller, target, path, method, name)
        results.append((name, status, expected, deliveries))
        if path == "/alive" and name == "self" and status != 200:
            raise RuntimeError(f"self readiness refused ({status})")

    trial("self", "tenants", "tenants", "/alive", "GET", 200, (0, 1))
    trial("peer-health", "tenants-api", "tenants", "/alive", "GET", 403, (0, 0))
    for app in ("tenants-api", "eventstore-admin", "tenants-ui"):
        trial(app + "-denied", app, "eventstore", BOUND, "POST", 403, (0, 0))
    for app in ("tenants", "tenants-api", "eventstore-admin"):
        trial(app + "-ordinary", app, "eventstore", COMMAND, "POST", 200, (1, 0))
    trial("admin-status", "eventstore-admin", "eventstore", STATUS, "GET", 200, (1, 0))
    trial("admin-delegation", "eventstore-admin", "eventstore", ADMIN, "PUT", 200, (1, 0))
    trial("api-ready", "tenants-api", "eventstore", "/ready", "GET", 200, (1, 0))
    trial("api-query", "tenants-api", "eventstore", QUERIES, "POST", 200, (1, 0))
    trial("read", "tenants", "eventstore", READ, "POST", 200, (1, 0))
    for mismatch in mismatches:
        trial(mismatch, "tenants", mismatch, BOUND, "POST", 403, (0, 0))
    # With retries restored even a rejected verb can trip the destination breaker.
    if mutation != "tenants":
        trial("wrong-verb", "tenants", "eventstore", BOUND, "GET", 403, (0, 0))
    trial("wrong-callback", "tenants-api", "tenants", "/process", "POST", 403, (0, 0))
    trial("success", "tenants", "eventstore", BOUND, "POST", 202, (1, 1))
    # Four failures can open the ordinary circuit breaker. Each mutation isolates
    # its own retryable failure so a tripped breaker cannot mask the count.
    if mutation != "tenants":
        trial("processing-failure", "tenants", "eventstore", BOUND, "POST", 503, (1, 1))
    if mutation != "eventstore":
        trial("gateway-failure", "tenants", "eventstore", BOUND, "POST", 503, (1, 0))

    time.sleep(4)  # Ordinary defaultRetry allows three retries at one-second intervals.
    passed = True
    print(f"Dapr {version} mTLS, isolated namespace, public workload trust domain, mutation={mutation}")
    print("trial HTTP eventstore tenants")
    for name, status, expected, deliveries in results:
        actual = tuple(sum(count for (trial_id, receiver, _, _), count in counts.items()
                           if trial_id == name and receiver == app) for app in ("eventstore", "tenants"))
        ok = status == expected and actual == deliveries
        print(name, status, *actual, "PASS" if ok else "FAIL")
        passed &= ok
    return passed


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--mutate-retries", choices=CALLERS)
    parser.add_argument("--daprd", type=Path)
    options = parser.parse_args()
    home = Path(os.environ.get("HEXALITH_DAPR_HOME", Path.home()))
    runtime = options.daprd or shutil.which("daprd") or home / ".dapr/bin/daprd"
    runtime_version = re.search(r"\d+\.\d+\.\d+", subprocess.check_output([runtime, "--version"], text=True))[0]
    with tempfile.TemporaryDirectory(prefix="bootstrap-") as directory, ExitStack() as cleanup:
        if not run(cleanup, Path(directory), runtime, runtime_version, options.mutate_retries):
            raise SystemExit(1)
