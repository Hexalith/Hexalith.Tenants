#!/usr/bin/env python3
"""Run a Python unittest module's test methods concurrently across isolated worker processes."""

from __future__ import annotations

from concurrent.futures import ProcessPoolExecutor, as_completed
import importlib.util
import io
import json
import os
from pathlib import Path
import sys
import tempfile
import time
import unittest


def _load_module(script_path: str):
    path = Path(script_path).resolve()
    parent = str(path.parent)
    if parent not in sys.path:
        sys.path.insert(0, parent)
    spec = importlib.util.spec_from_file_location(path.stem, path)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Cannot load unittest module: {path}")
    module = importlib.util.module_from_spec(spec)
    sys.modules[path.stem] = module
    spec.loader.exec_module(module)
    return module


def _collect_test_ids(suite: unittest.TestSuite) -> list[str]:
    ids: list[str] = []
    for item in suite:
        if isinstance(item, unittest.TestSuite):
            ids.extend(_collect_test_ids(item))
        else:
            ids.append(item.id())
    return ids


def _run_one(script_path: str, test_id: str, template_json: str | None) -> tuple[str, bool, int, int, str]:
    if template_json is not None:
        os.environ["HEXALITH_RECOVERY_TEMPLATE_JSON"] = template_json
    module = _load_module(script_path)
    # Strip module prefix added by TestCase.id() so loadTestsFromName resolves against module.
    local_name = test_id.removeprefix(module.__name__ + ".")
    suite = unittest.defaultTestLoader.loadTestsFromName(local_name, module)
    stream = io.StringIO()
    runner = unittest.TextTestRunner(stream=stream, verbosity=1)
    result = runner.run(suite)
    ok = result.wasSuccessful() and result.testsRun == 1 and len(result.skipped) == 0
    return test_id, ok, result.testsRun, len(result.skipped), stream.getvalue()


def main(argv: list[str]) -> int:
    if len(argv) != 1:
        print("Usage: run_unittest_parallel.py <test-script.py>", file=sys.stderr)
        return 2
    script_path = str(Path(argv[0]).resolve())
    module = _load_module(script_path)
    test_ids = _collect_test_ids(unittest.defaultTestLoader.loadTestsFromModule(module))
    if not test_ids:
        print(f"No unittest methods discovered in {script_path}", file=sys.stderr)
        return 1

    workers = min(os.cpu_count() or 1, 4, len(test_ids))
    started = time.monotonic()
    failures: list[tuple[str, str]] = []
    total_ran = 0
    total_skipped = 0

    with tempfile.TemporaryDirectory(prefix="tenants-unittest-template-") as tmp:
        template_json: str | None = None
        if "recovery_execution_fixture" in sys.modules:
            import recovery_execution_fixture

            template_dir, source_sha, builds_sha = recovery_execution_fixture._build_template(Path(tmp) / "template")
            meta = Path(tmp) / "template.json"
            meta.write_text(
                json.dumps({"template": str(template_dir), "source_sha": source_sha, "builds_sha": builds_sha}),
                encoding="utf-8",
            )
            template_json = str(meta)

        with ProcessPoolExecutor(max_workers=workers) as executor:
            futures = {
                executor.submit(_run_one, script_path, test_id, template_json): test_id
                for test_id in test_ids
            }
            for future in as_completed(futures):
                test_id, ok, ran, skipped, output = future.result()
                total_ran += ran
                total_skipped += skipped
                if not ok:
                    failures.append((test_id, output))

    elapsed = time.monotonic() - started
    if failures or total_ran != len(test_ids) or total_skipped != 0:
        for test_id, output in sorted(failures):
            print(f"=== FAILED: {test_id} ===", file=sys.stderr)
            print(output, file=sys.stderr)
        print(
            f"FAILED (ran={total_ran}/{len(test_ids)}, failures={len(failures)}, skipped={total_skipped}) in {elapsed:.3f}s",
            file=sys.stderr,
        )
        return 1

    print(f"Ran {total_ran} tests in {elapsed:.3f}s (workers={workers})\n\nOK", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
