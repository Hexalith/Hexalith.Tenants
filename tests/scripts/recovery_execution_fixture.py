#!/usr/bin/env python3
"""Create immutable source/tooling checkouts for offline recovery executable controls."""

import atexit
from functools import cache
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]


def commit(root):
    for args in (("init", "-q"), ("add", "."), ("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                                             "commit", "-qm", "test: create fixture")):
        subprocess.run(["git", "-C", str(root), *args], check=True, capture_output=True)
    return subprocess.check_output(["git", "-C", str(root), "rev-parse", "HEAD"], text=True).strip()


def _build_template(root):
    root = Path(root).resolve()
    root.mkdir(parents=True, exist_ok=True)
    builds = root / ".hexalith/builds-execution"
    for directory in ("Github/governed-provenance", "Github/publish-containers", "Github/initialize-build"):
        shutil.copytree(ROOT / "references/Hexalith.Builds" / directory, builds / directory,
                        ignore=shutil.ignore_patterns("__pycache__", "*.pyc"))
    builds_sha = commit(builds)
    workflows = root / ".github/workflows"
    workflows.mkdir(parents=True, exist_ok=True)
    # Synthetic immutable inputs exercise shipped recovery tooling, independently
    # of the module's delivered workflow YAML.
    (workflows / "release.yml").write_text("env:\n  HEXALITH_BUILDS_EXECUTION_SHA: " + builds_sha + "\n")
    (workflows / "recover-partial-release.yml").write_text("jobs:\n  recover:\n    steps: []\n")
    subprocess.run(["git", "-C", str(root), "init", "-q"], check=True)
    subprocess.run(["git", "-C", str(root), "add", ".github"], check=True)
    subprocess.run(["git", "-C", str(root), "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                    "commit", "-qm", "test: create source fixture"], check=True)
    source_sha = subprocess.check_output(["git", "-C", str(root), "rev-parse", "HEAD"], text=True).strip()
    workflow_path = ".github/workflows/recover-partial-release.yml"
    workflow_ref = "fixture/recovery/" + workflow_path + "@refs/heads/main"
    subprocess.run([sys.executable, "-B", str(builds / "Github/governed-provenance/governed_provenance.py"),
                    "--workflow-mode", "standalone", "--stage", "release", "--builds-root", str(builds),
                    "--builds-execution-sha", builds_sha, "--workflow-root", str(root),
                    "--workflow-path", workflow_path, "--workflow-repository", "fixture/recovery",
                    "--workflow-sha", source_sha, "--workflow-ref", workflow_ref,
                    "--workflow-file-path", workflow_path, "--caller-repository", "fixture/recovery",
                    "--caller-workflow-ref", workflow_ref, "--candidate", source_sha,
                    "--output", ".hexalith/recovery-workflow-provenance.json"],
                   cwd=root, check=True, capture_output=True)
    return root, source_sha, builds_sha


@cache
def _template():
    """Only immutable Git inputs and relocatable provenance live in this process-private template."""
    prebaked = os.environ.get("HEXALITH_RECOVERY_TEMPLATE_JSON")
    if prebaked:
        info = json.loads(Path(prebaked).read_text(encoding="utf-8"))
        return Path(info["template"]), info["source_sha"], info["builds_sha"]
    temporary = tempfile.TemporaryDirectory(prefix="tenants-recovery-template-")
    atexit.register(temporary.cleanup)
    return _build_template(temporary.name)


def create(root, *, template=None):
    """Give each case independent working copies, Git objects and path-bound identity."""
    template_dir, source_sha, builds_sha = _template() if template is None else template
    root = Path(root).resolve()
    shutil.copytree(template_dir, root, dirs_exist_ok=True)
    builds = root / ".hexalith/builds-execution"
    provenance = root / ".hexalith/recovery-workflow-provenance.json"
    execution_state = root / ".hexalith/recovery-execution-identity.json"
    subprocess.run([sys.executable, str(builds / "Github/governed-provenance/execution_identity.py"), "capture",
                    "--source", source_sha, "--declared", builds_sha, "--builds-root", str(builds),
                    "--provenance", str(provenance), "--state", str(execution_state)], cwd=root,
                   env={**os.environ, "GITHUB_REPOSITORY": "fixture/recovery", "PYTHONDONTWRITEBYTECODE": "1"},
                   check=True, capture_output=True)
    return {"source_sha": source_sha, "builds_sha": builds_sha, "builds_root": str(builds),
            "provenance": str(provenance), "identity": str(execution_state),
            "release_provenance": str(root / ".hexalith/release-workflow-provenance.json")}


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "--create-template":
        template_dir, source_sha, builds_sha = _build_template(sys.argv[2])
        print(json.dumps({"template": str(template_dir), "source_sha": source_sha, "builds_sha": builds_sha}))
    elif len(sys.argv) == 6 and sys.argv[1] == "--from-template":
        print(json.dumps(create(sys.argv[5], template=(Path(sys.argv[2]), sys.argv[3], sys.argv[4]))))
    else:
        print(json.dumps(create(sys.argv[1])))
