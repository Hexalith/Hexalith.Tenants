#!/usr/bin/env python3
"""Require real Dapr HTTPS no-retry behavior and its four-call mutation control."""
from __future__ import annotations

import json
import os
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]


def verify_mutation_report(report_path: Path) -> None:
    report = json.loads(report_path.read_text(encoding="utf-8"))
    results = report["results"]
    retry = next(row for row in results if row["case"] == "no retry on 503")
    if retry["backendCalls"] != 4 or retry["pass"]:
        raise ValueError("Expected mutated retries=3 control to fail with 4 backend calls.")
    if len(results) != 13 or not all(row["pass"] for row in results if row is not retry):
        raise ValueError("Expected all 12 other Dapr read retry cases to remain passing under mutation.")


def main() -> int:
    runner_temp = Path(os.environ["RUNNER_TEMP"]).resolve(strict=True)
    no_retry_report = runner_temp / "tenants-dapr-no-retry.json"
    mutation_report = runner_temp / "tenants-dapr-retry-mutation.json"

    # Both runs use isolated random ports, namespaces, certificates, and sidecars.
    no_retry_proc = subprocess.Popen(
        [sys.executable, "tests/integration/qualify-dapr-read-retries.py", "--output", str(no_retry_report)],
        cwd=ROOT,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
    )
    mutated_proc = subprocess.Popen(
        [sys.executable, "tests/integration/qualify-dapr-read-retries.py", "--mutate-retries", "--output", str(mutation_report)],
        cwd=ROOT,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
    )
    mutated_out, _ = mutated_proc.communicate()
    no_retry_out, _ = no_retry_proc.communicate()

    if no_retry_out:
        print(no_retry_out, end="", flush=True)
    if mutated_out:
        print(mutated_out, end="", flush=True)

    if no_retry_proc.returncode != 0:
        return no_retry_proc.returncode
    if mutated_proc.returncode == 0:
        print("The retries=3 mutation unexpectedly passed.", file=sys.stderr)
        return 1
    verify_mutation_report(mutation_report)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
