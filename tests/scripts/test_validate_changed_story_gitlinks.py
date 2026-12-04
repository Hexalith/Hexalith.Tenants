#!/usr/bin/env python3
"""Verify that Method v7 registration preserves the story Gitlink guard."""

import importlib.util
from pathlib import Path
import sys
import unittest
from unittest.mock import patch


sys.dont_write_bytecode = True
SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "validate-changed-story-gitlinks.py"
SPEC = importlib.util.spec_from_file_location("changed_story_gitlinks", SCRIPT)
assert SPEC is not None and SPEC.loader is not None
guard = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(guard)

SOURCE = "_bmad-output/implementation-artifacts/1-2-example.md"
ARCHIVE = "_bmad-output/initiative-tenants/archive-v6/1-2-example.md"
PLAN = "_bmad-output/initiative-tenants/tickets/epic-example/tickets/story-example-plan.md"
ORIGINAL = "# Story 1.2\n\nStatus: done\n"
IMPORTED = f"---\nstatus: done\nmigrated_from: {SOURCE}\n---\n# Converted story\n"


class StoryMigrationTests(unittest.TestCase):
    def test_selects_rename_after_git_has_compared_both_locations(self):
        diff = f"R100\0{SOURCE}\0{ARCHIVE}\0A\0docs/unrelated.md\0"
        with patch.object(guard, "git", return_value=diff) as git:
            self.assertEqual([(SOURCE, ARCHIVE)], guard.changed_paths("before", "after"))
        self.assertNotIn(guard.ARTIFACT_ROOT, git.call_args.args)

    def test_recognizes_v7_plan_but_not_ordinary_evidence(self):
        self.assertTrue(guard.is_story(PLAN, "# Missing frontmatter still requires an audit"))
        self.assertFalse(guard.is_story(PLAN.replace("-plan.md", "-evidence.md"), None))

    def test_accepts_only_an_exact_archival_copy(self):
        with patch.object(guard, "snapshot", side_effect=self.snapshots):
            self.assertTrue(guard.is_historical_import(ARCHIVE, ORIGINAL, "base", "head", False))
            self.assertFalse(guard.is_historical_import(ARCHIVE, ORIGINAL + "\n", "base", "head", False))

    def test_initial_import_needs_original_and_immutable_archival_copy(self):
        with patch.object(guard, "snapshot", side_effect=self.snapshots):
            self.assertTrue(guard.is_historical_import(PLAN, IMPORTED, "base", "head", False))
            self.assertFalse(guard.is_historical_import(PLAN, IMPORTED, "base", "head", True))
            self.assertFalse(guard.is_historical_import(PLAN, IMPORTED, "next-base", "head", False))
            self.assertFalse(guard.is_historical_import(PLAN, IMPORTED, "base", "bad-head", False))
            self.assertFalse(
                guard.is_historical_import(PLAN, IMPORTED.replace("done", "built"), "base", "head", False),
            )

    def test_closed_legacy_record_cannot_mask_pointer_bearing_event(self):
        with patch.object(guard, "snapshot", side_effect=self.snapshots):
            self.assertFalse(guard.is_historical_import(ARCHIVE, ORIGINAL, "base", "head", True))

    def test_exact_relocated_evidence_snapshot_is_not_new_story_work(self):
        source = guard.ARTIFACT_ROOT + "evidence/run/spec-example.md"
        destination = "_bmad-output/initiative-tenants/evidence/run/spec-example.md"
        with patch.object(guard, "snapshot", side_effect=lambda ref, p, **_: ORIGINAL if (ref, p) == ("base", source) else None):
            self.assertTrue(guard.is_historical_import(destination, ORIGINAL, "base", "head", False))
            self.assertFalse(guard.is_historical_import(destination, ORIGINAL, "base", "head", True))
            self.assertFalse(guard.is_historical_import(destination, ORIGINAL + "\n", "base", "head", False))

    @staticmethod
    def snapshots(commit, path, regular=False):
        return {
            ("base", SOURCE): ORIGINAL,
            ("head", ARCHIVE): ORIGINAL,
            ("next-base", PLAN): IMPORTED,
            ("next-base", SOURCE): ORIGINAL,
            ("bad-head", ARCHIVE): ORIGINAL + "\n",
        }.get((commit, path))


if __name__ == "__main__":
    unittest.main()
