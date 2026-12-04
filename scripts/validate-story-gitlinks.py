#!/usr/bin/env python3
"""Verify story-owned submodule pointer commits and new working-tree movement.

Story commits must not silently carry `references/` gitlink bumps. This check
diffs the submodule pointers between the story's recorded `baseline_commit` and
the current tree, then requires every drifted pointer to be declared in the
story's File List (or Completion Notes). Undeclared drift fails the check.

Declaring a path is necessary but not sufficient. Where the story also states a
target SHA for that path, the stated SHA must match the tree: a story whose own
pointer table has gone stale asserts a state that is not the one it ships, and
naming the path alone let that pass. Stated SHAs are matched by prefix, so both
short and full forms are accepted. Claims may use arrows or three-column
`path | baseline | target` rows; tables still require explicit path declarations.

Long-lived stories may record full commit IDs in `Story-Owned Gitlink Commits`.
That record validates each pointer-bearing story commit and requires the compared
revision to retain the final recorded targets, with other gitlinks unchanged
from baseline. Use `--ref <story-endpoint>` to audit a historical story before
later independent dependency updates. Stories without that record use the
original baseline-to-tree check, which rejects a baseline detected as already
touching this story's artifacts: earlier pointer changes would be excluded.
Both modes fail on new working-tree pointer movement. The check fails closed
for unusable baselines or recorded commits.
"""

from __future__ import annotations

import argparse
import re
import subprocess
import sys
import unicodedata
from pathlib import Path

SCRIPT_PATH = Path(__file__).resolve()
REPO_ROOT = SCRIPT_PATH.parents[1]

SUBMODULE_ROOT = "references/"
NO_VCS = "NO_VCS"

EXIT_PASS = 0
EXIT_FAIL = 1
EXIT_USAGE = 2


class CheckError(Exception):
    """A condition that prevents the check from producing a verdict."""


def run_git(*args: str) -> str:
    result = subprocess.run(
        ["git", *args],
        cwd=REPO_ROOT,
        capture_output=True,
        text=True,
        check=False,
    )
    if result.returncode != 0:
        raise CheckError(f"git {' '.join(args)} failed: {result.stderr.strip()}")
    return result.stdout


def read_frontmatter(story_text: str) -> dict[str, str]:
    """Parse the leading `---` delimited block as flat `key: value` pairs."""
    lines = story_text.splitlines()
    if not lines or lines[0].strip() != "---":
        return {}
    fields: dict[str, str] = {}
    for line in lines[1:]:
        if line.strip() == "---":
            break
        key, separator, value = line.partition(":")
        if separator and not key.startswith((" ", "\t", "#")):
            fields[key.strip()] = value.strip().strip("'\"")
    return fields


def extract_section(story_text: str, heading: str, stop_at_subheading: bool = False) -> str:
    """Return the body of a markdown section, or an empty string when absent.

    By default the body runs until the next heading of the same or higher level,
    so nested subsections stay inside it. `stop_at_subheading` ends the body at the
    very next heading of any level instead.

    That stricter form is used for `## Completion Notes List` only. A long-lived
    story accumulates `### Review Findings` subsections there, and those carry
    retained historical pointer tables the story explicitly labels superseded.
    Swallowing them made the newest text in the file a stale table, so a last-wins
    reading picked the wrong SHA and failed a correct tree.

    `## File List` deliberately does NOT use it. A story is free to group its File
    List under `### Source` / `### Tests` headings, and terminating at the first of
    them dropped every entry below: a correctly declared bump then read as
    UNDECLARED and failed a correct tree, while a misstated SHA in that region
    passed unchecked. The guard must not be sensitive to a cosmetic heading edit.
    """
    lines = story_text.splitlines()
    body: list[str] = []
    depth = 0
    for line in lines:
        stripped = line.strip()
        if depth == 0:
            if stripped.lstrip("#").strip().lower() == heading.lower() and stripped.startswith("#"):
                depth = len(stripped) - len(stripped.lstrip("#"))
            continue
        if stripped.startswith("#"):
            level = len(stripped) - len(stripped.lstrip("#"))
            if stop_at_subheading or level <= depth:
                break
        body.append(line)
    return "\n".join(body)


def is_null_sha(sha: str) -> bool:
    return set(sha) == {"0"}


def describe_change(old_sha: str, new_sha: str) -> str:
    if is_null_sha(old_sha):
        return f"absent at baseline -> {new_sha[:7]}"
    if is_null_sha(new_sha):
        return f"{old_sha[:7]} -> removed"
    return f"{old_sha[:7]} -> {new_sha[:7]}"


def normalize_line(line: str) -> str:
    """Drop invisible format controls and fold every separator to a plain space.

    Applied once, to the whole line, before either the path tokenizer or the arrow
    scan reads it -- so both agree on where a token starts and ends.

    Two classes of character are handled, and they are handled differently:

    * Category `Cf` (zero-width space, joiners, bidi controls) carries no width. It
      is invisible decoration pasted from a browser or editor, never part of a path
      or a SHA, so it is removed. Left in, `references/X<ZWSP>` became a phantom key
      that could never match a real gitlink while the report still printed the line
      as declared.
    * Categories `Zs`/`Zl`/`Zp` and the ASCII tab/vertical-tab/form-feed are
      separators the eye reads as a space but `str.split(" ")` and `\\s` do not.
      NBSP is the common one -- Word and Confluence paste it freely. They are folded
      to U+0020 rather than removed, because they really are token boundaries.

    Removing `Cf` shortens the line, which is why normalization happens before
    tokenizing rather than per-token: the offsets the arrow scan and the tokenizer
    compare are then indices into the same string.
    """
    normalized: list[str] = []
    for character in line:
        category = unicodedata.category(character)
        if category == "Cf":
            continue
        normalized.append(" " if category in ("Zs", "Zl", "Zp") or character in "\t\v\f" else character)
    return "".join(normalized)


def declared_paths(story_text: str) -> set[str]:
    """Return paths declared as list entries in File List / Completion Notes.

    A declaration is a list item whose entire content is the path. Prose that
    merely mentions a path does not declare it -- a sentence such as
    "`references/X` was left untouched" is a denial, and matching it as a
    declaration would pass exactly the drift this check exists to catch.
    """
    declared: set[str] = set()
    sections = (
        extract_section(story_text, "File List"),
        extract_section(story_text, "Completion Notes List", stop_at_subheading=True),
    )
    for section in sections:
        for line in section.splitlines():
            entry = normalize_line(line).strip()
            if not entry.startswith(("-", "*", "+")):
                continue
            entry = entry[1:].strip()
            if entry.startswith("[") and "]" in entry:
                entry = entry.split("]", 1)[1].strip()
            entry = entry.strip("`").strip()
            if entry.startswith(SUBMODULE_ROOT) and " " not in entry:
                declared.add(entry.rstrip("/"))
    return declared


TOKEN_TRIM = ",.;:()[]<>\"'|*"

# The right-hand side of the last hop in a chain. `(?:...)+` keeps the final
# repetition, so `a -> b -> c` states c, not b: a story correcting its own record
# in place ships the last SHA it names, and reading the first hop failed a tree
# that was right. `–>` (en dash) is accepted alongside `->`, `—>` and `→`.
ARROW_CHAIN = re.compile(
    r"([0-9a-fA-F]{7,40})(?:\s*(?:-+>|—>|–>|→)\s*([0-9a-fA-F]{7,40}))+"
)


def _path_tokens(normalized: str) -> list[tuple[int, str]]:
    """Return (offset, path) for every `references/` token on an already-normalized line.

    The caller must pass a line through `normalize_line` first. Offsets are indices
    into that same string, which is what lets `stated_targets` match an arrow chain
    to the path token preceding it.
    """
    found: list[tuple[int, str]] = []
    offset = 0
    for token in normalized.split(" "):
        bare = token.strip(TOKEN_TRIM).rstrip("/")
        if bare.startswith(SUBMODULE_ROOT):
            found.append((offset, bare))
        offset += len(token) + 1
    return found


def _table_target(normalized: str) -> tuple[str, str] | None:
    """Read a strict path/base/target row, with optional Markdown outer pipes.

    The baseline cell must be a SHA or `absent`, as used by addition records;
    only the target is a binding claim. Headers, prose and other table shapes
    are ignored. A full zero SHA is the existing removal-target representation.
    """
    if normalized.startswith("    "):
        return None  # Indented code is an example, not a Markdown table row.
    row = normalized.strip().removeprefix("|").removesuffix("|")
    cells = [cell.strip() for cell in row.split("|")]
    if len(cells) != 3:
        return None
    # Backticks must enclose individual cells, not one span around the whole row.
    cells = [cell[1:-1].strip() if cell.startswith("`") and cell.endswith("`") else cell for cell in cells]
    path, baseline, target = cells
    if not re.fullmatch(r"references/[^\s`|]+", path):
        return None
    if not re.fullmatch(r"(?:[0-9a-f]{7,40}|absent)", baseline, re.IGNORECASE):
        return None
    if not re.fullmatch(r"[0-9a-f]{7,40}", target, re.IGNORECASE):
        return None
    return path.rstrip("/"), target.lower()


def stated_targets(story_text: str) -> dict[str, str]:
    """Return the target SHA each arrow or three-column table claims for a path.

    Read an arrow's right-hand side or the target cell of a path/base/target row:
    these state where a submodule ended up, and go stale when a later commit
    moves the pointer again. Table rows do not implicitly declare a path.

    Three rules make this match how stories are actually written:

    * Only the File List and Completion Notes List are read, exactly as
      `declared_paths` does. Prose, fenced command examples and retained
      historical tables elsewhere in a story are not binding claims -- reading the
      whole document failed stories whose tree was correct because a paragraph
      recorded where a pointer used to be, or explicitly disowned a bump.
    * The last statement for a path wins. Stories correct their own record in
      place and keep the superseded table above it as history; a set union matched
      with `any()` meant one correct row exonerated every stale row for that path.
    * A line naming several pointers states one target for each, matched to the
      nearest preceding path. Skipping such lines as ambiguous made the check
      invisible on the multi-pointer bump format that motivated it.
    """
    targets: dict[str, str] = {}
    sections = (
        extract_section(story_text, "File List"),
        extract_section(story_text, "Completion Notes List", stop_at_subheading=True),
    )
    for section in sections:
        table_fence: str | None = None
        for line in section.splitlines():
            normalized = normalize_line(line)
            expanded = line.expandtabs(4)
            fence = re.match(r"^ {0,3}(`{3,}|~{3,})(.*)$", expanded)
            if fence is not None:
                marker, suffix = fence.groups()
                if table_fence is None:
                    table_fence = marker
                elif marker[0] == table_fence[0] and len(marker) >= len(table_fence) and not suffix.strip():
                    table_fence = None
            # Keep inherited arrow handling intact; only the new table form must
            # ignore fenced/indented examples when selecting binding table rows.
            table_target = _table_target(normalize_line(expanded)) if table_fence is None else None
            if table_target is not None:
                path, target = table_target
                targets[path] = target
                continue
            # Normalized once, here, so the arrow scan below reads the same string the tokenizer does.
            # Scanning the raw line instead meant a `Cf` character next to the arrow -- `53d53ae<ZWSP> -> x`
            # -- produced no match at all, because `\s` does not match U+200B. `stated_targets` then recorded
            # nothing for that path, `record_if_misstated` was never called, and the run printed `[declared]`
            # and PASSED while the stated SHA was stale: the exact failure this check exists to catch,
            # reachable by an invisible character.
            cleaned = normalized.replace("`", " ").replace("|", " ")
            paths = _path_tokens(cleaned)
            if not paths:
                continue
            for match in ARROW_CHAIN.finditer(cleaned):
                owner = None
                for offset, path in paths:
                    if offset <= match.start():
                        owner = path
                    else:
                        break
                # An arrow chain before the first path on the line still belongs to
                # that path -- "moved to X, see references/Y" reads that way.
                targets[owner or paths[0][1]] = match.group(2).lower()
    return targets


def story_owned_commits(story_text: str) -> list[str] | None:
    """Read full canonical commit IDs from the dedicated provenance section.

    None means an older story uses the baseline-to-tree contract. A present but
    empty or malformed section fails instead of silently reverting to that mode.
    """
    if not re.search(r"^## Story-Owned Gitlink Commits\s*$", story_text, re.MULTILINE):
        return None
    section = extract_section(story_text, "Story-Owned Gitlink Commits")
    commits: list[str] = []
    for line in section.splitlines():
        if not line.strip().startswith(("-", "*", "+")):
            continue
        match = re.fullmatch(r"\s*[-*+]\s*`([0-9a-f]{40})`\s*", line)
        if match is None:
            raise CheckError("Story-Owned Gitlink Commits must contain only full 40-character commit IDs.")
        commits.append(match.group(1))
    if not commits or len(commits) != len(set(commits)):
        raise CheckError("Story-Owned Gitlink Commits must contain distinct full commit IDs.")
    return commits


def is_ancestor(ancestor: str, descendant: str) -> bool:
    result = subprocess.run(
        ["git", "merge-base", "--is-ancestor", ancestor, descendant],
        cwd=REPO_ROOT,
        capture_output=True,
        check=False,
    )
    return result.returncode == 0


def gitlink_changes(baseline: str, ref: str | None) -> list[tuple[str, str, str]]:
    """Return (path, old_sha, new_sha) for every changed pointer under references/.

    When `ref` is None the comparison runs against the working tree, so pointers
    that moved but are not yet committed are caught too. Those are the dangerous
    ones at completion time: a later `git add -A` sweeps them into an unrelated
    commit, which is exactly how this drift keeps happening.
    """
    if ref is None:
        unmerged = run_git("ls-files", "--unmerged", "-z", "--", SUBMODULE_ROOT)
        for entry in unmerged.split("\0"):
            metadata, _, path = entry.partition("\t")
            if metadata.split()[:1] == ["160000"]:
                raise CheckError(f"Unmerged gitlink {path}; resolve the index conflict before validation.")
    diff_args = ["diff", "--no-renames", "--ignore-submodules=dirty", "--no-abbrev", "--raw", baseline]
    if ref is not None:
        diff_args.append(ref)
    raw = run_git(*diff_args, "--", SUBMODULE_ROOT)
    changes: list[tuple[str, str, str]] = []
    for line in raw.splitlines():
        if not line.startswith(":"):
            continue
        meta, _, path = line.partition("\t")
        fields = meta.split()
        if len(fields) < 4:
            continue
        old_mode, new_mode, old_sha, new_sha = fields[0].lstrip(":"), fields[1], fields[2], fields[3]
        if "160000" not in (old_mode, new_mode):
            continue
        path = path.strip()
        # Against the working tree, --raw reports a null new SHA for a submodule
        # whose checked-out commit moved. Resolve the real commit so the report
        # says "moved to X" instead of the misleading "removed".
        if ref is None and is_null_sha(new_sha) and new_mode == "160000":
            try:
                new_sha = run_git("-C", path, "rev-parse", "HEAD").strip()
            except CheckError:
                pass
        changes.append((path, old_sha, new_sha))
    return sorted(changes)


def current_pointer(path: str, ref: str | None) -> str | None:
    """Return the submodule commit currently recorded for `path`, or None.

    Needed for paths a story states a target for but never moved. The changed-
    pointer diff cannot see those, so a story claiming a bump it never made -- or
    made and then reverted to baseline -- passed with "no pointer changes".

    Default runs prefer a dependency's own checkout. Git ascends from an empty
    directory to the superproject, so verify ownership before reading its HEAD.
    Without a checkout, the index supplies the working-tree comparison's pointer,
    including staged changes. Explicit refs always read their recorded tree.
    """
    if ref is None:
        raw = run_git("ls-files", "--stage", "-z", "--", path)
        indexed_pointer = None
        for entry in raw.split("\0"):
            metadata, _, entry_path = entry.partition("\t")
            fields = metadata.split()
            if entry_path == path and len(fields) == 3:
                if fields[2] != "0":
                    raise CheckError(f"Unmerged gitlink claim for {path}; resolve the index conflict before validation.")
                if fields[0] == "160000":
                    indexed_pointer = fields[1]
        try:
            checkout_root = run_git("-C", path, "rev-parse", "--show-toplevel").strip()
            if Path(checkout_root).resolve() == (REPO_ROOT / path).resolve():
                return run_git("-C", path, "rev-parse", "HEAD").strip()
        except CheckError:
            pass
        return indexed_pointer
    try:
        raw = run_git("ls-tree", ref, "--", path)
    except CheckError:
        return None
    for line in raw.splitlines():
        fields = line.split()
        if len(fields) >= 3 and fields[1] == "commit":
            return fields[2]
    return None


def _baseline_story_artifacts(baseline: str, story_key: str) -> list[str]:
    """Return changed paths whose names contain the story's filename stem.

    This conservative heuristic includes associated spec and evidence names.
    A matching baseline narrows the diff and can hide earlier story drift.
    """
    touched = run_git("show", "--pretty=format:", "--name-only", baseline)
    return [line for line in touched.splitlines() if line.strip() and story_key in line]


def baseline_is_mid_story(baseline: str, story_key: str) -> bool:
    """Report whether the baseline touches a matching story artifact."""
    return bool(_baseline_story_artifacts(baseline, story_key))


def resolve_baseline(story_path: Path, story_text: str) -> str:
    fields = read_frontmatter(story_text)
    baseline = (fields.get("baseline_commit") or fields.get("baseline_revision", "")).strip()
    if not baseline:
        raise CheckError(
            f"{story_path.name} has no `baseline_commit` or `baseline_revision` in its frontmatter.\n"
            "  The gitlink check cannot prove which pointer changes belong to this story.\n"
            "  Record the story's starting commit as `baseline_commit:` in the frontmatter,\n"
            "  or explicitly declare every references/ pointer this story intends to change."
        )
    if baseline == NO_VCS:
        raise CheckError(
            f"{story_path.name} records `baseline_commit: {NO_VCS}`, so pointer drift is unprovable."
        )
    try:
        return run_git("rev-parse", "--verify", f"{baseline}^{{commit}}").strip()
    except CheckError as error:
        raise CheckError(f"baseline_commit `{baseline}` is not a commit in this repository.") from error


def check(story_path: Path, ref: str) -> int:
    story_text = story_path.read_text(encoding="utf-8")
    story_key = story_path.stem

    baseline = resolve_baseline(story_path, story_text)
    head = run_git("rev-parse", "--verify", f"{ref}^{{commit}}").strip()

    ancestor = subprocess.run(
        ["git", "merge-base", "--is-ancestor", baseline, head],
        cwd=REPO_ROOT,
        capture_output=True,
        check=False,
    )
    if ancestor.returncode != 0:
        raise CheckError(
            f"baseline_commit {baseline[:7]} is not an ancestor of {ref} ({head[:7]}).\n"
            "  The recorded baseline does not describe this working tree."
        )

    # Default runs include the working tree; an explicit --ref audits that commit only.
    compare_worktree = ref == "HEAD"
    print(f"Story:    {story_path.name}")
    print(f"Baseline: {baseline[:7]}")
    print(f"Compared: {ref} ({head[:7]}){' + working tree' if compare_worktree else ''}")

    owned_commits = story_owned_commits(story_text)
    warnings: list[str] = []
    baseline_artifacts = _baseline_story_artifacts(baseline, story_key)
    if baseline_artifacts:
        matched_paths = "\n".join(f"    {path}" for path in baseline_artifacts)
        if owned_commits is None:
            raise CheckError(
                f"baseline_commit {baseline[:7]} is a mid-story baseline: it already touches this story's own files.\n"
                f"  Filename-stem heuristic matched `{story_key}` in these changed paths:\n{matched_paths}\n"
                "  Earlier pointer changes are outside the legacy baseline-to-tree audit.\n"
                "  Record the verified commit at the story's true start as baseline_commit, then rerun the check."
            )
        warnings.append(
            f"baseline_commit {baseline[:7]} already touches this story's own files, so it is a\n"
            "  mid-story baseline. Pointer changes made earlier in the story are outside this diff.\n"
            f"  Filename-stem heuristic matched `{story_key}` in these changed paths:\n{matched_paths}"
        )

    if owned_commits is not None:
        declared = declared_paths(story_text)
        stated = stated_targets(story_text)
        owned_targets: dict[str, str] = {}
        failures: list[str] = []
        print(f"\n{len(owned_commits)} recorded story-owned pointer commit(s):")
        for commit in owned_commits:
            canonical = run_git("rev-parse", "--verify", f"{commit}^{{commit}}").strip()
            if canonical != commit or commit == baseline or not is_ancestor(baseline, commit) or not is_ancestor(commit, head):
                raise CheckError(f"recorded story-owned commit {commit} is not a canonical commit after the baseline and at or before {ref}.")
            changes_in_commit = gitlink_changes(f"{commit}^", commit)
            if not changes_in_commit:
                failures.append(f"  [NO GITLINK] {commit} has no references/ pointer change")
            print(f"  {commit}")
            for path, old_sha, new_sha in changes_in_commit:
                expected_old = owned_targets.get(path, current_pointer(path, baseline) or "0" * 40)
                if expected_old != old_sha:
                    failures.append(
                        f"  [CHAIN GAP] {path} in {commit} starts at {old_sha}, expected {expected_old}"
                    )
                owned_targets[path] = new_sha
                print(f"    {path} {describe_change(old_sha, new_sha)}")
                if path not in declared:
                    failures.append(f"  [UNDECLARED] {path} changed in {commit}")

        for path, actual in sorted(owned_targets.items()):
            claim = stated.get(path)
            if claim is None:
                failures.append(f"  [UNSTATED] {path} has no story-owned target SHA")
            elif not actual.startswith(claim):
                failures.append(f"  [MISSTATED] {path} story-owned target is {actual}, but the story states {claim}")
        for path in sorted(stated.keys() - owned_targets.keys()):
            failures.append(f"  [UNOWNED CLAIM] {path} has a target SHA but no recorded story-owned pointer commit")

        endpoint_changes = {
            path: (old_sha, new_sha)
            for path, old_sha, new_sha in gitlink_changes(baseline, head)
        }
        endpoint_mismatch = False
        # Include owned paths even when a later commit reverts them to baseline:
        # those disappear from the net diff but still contradict the story.
        for path in sorted(owned_targets.keys() | endpoint_changes.keys()):
            if path in owned_targets:
                expected = owned_targets[path]
                actual = current_pointer(path, head) or "0" * 40
            else:
                expected, actual = endpoint_changes[path]
            if actual != expected:
                endpoint_mismatch = True
                failures.append(
                    f"  [UNRECORDED ENDPOINT] {path} expected {expected if not is_null_sha(expected) else 'absent'}, "
                    f"but {ref} records {actual if not is_null_sha(actual) else 'absent'}"
                )

        if compare_worktree:
            worktree_changes = gitlink_changes(head, None)
            for path, old_sha, new_sha in worktree_changes:
                failures.append(f"  [WORKTREE MOVE] {path} {describe_change(old_sha, new_sha)}")
        if failures:
            print("\n" + "\n".join(failures))
        for warning in warnings:
            print(f"\nWARNING: {warning}")
        print("\nCompared gitlink endpoints must match the recorded story targets or unchanged baseline.")
        if endpoint_mismatch:
            print("For a historical story before later dependency updates, use --ref <story-endpoint>.")
        print("\nRESULT: FAIL" if failures else "\nRESULT: PASS")
        return EXIT_FAIL if failures else EXIT_PASS

    compare_ref = None if compare_worktree else head
    changes = gitlink_changes(baseline, compare_ref)
    declared = declared_paths(story_text)
    stated = stated_targets(story_text)

    undeclared: list[tuple[str, str, str]] = []
    misstated: list[tuple[str, str, str]] = []

    def record_if_misstated(path: str, actual: str) -> None:
        """Declaring the path is not enough: the stated `to` must be the tree SHA.

        Naming the path while the table records a superseded target is exactly how
        this record went stale. Stated SHAs are matched by prefix, so both short
        and full forms are accepted.
        """
        claim = stated.get(path)
        if claim and not (actual.startswith(claim) or claim.startswith(actual)):
            misstated.append((path, actual, claim))

    if changes:
        print(f"\n{len(changes)} references/ pointer change(s) in range:")
        for path, old_sha, new_sha in changes:
            is_declared = path in declared
            marker = "declared" if is_declared else "UNDECLARED"
            print(f"  [{marker}] {path}  {describe_change(old_sha, new_sha)}")
            if not is_declared:
                undeclared.append((path, old_sha, new_sha))
                continue
            record_if_misstated(path, new_sha)
    else:
        print("\nNo references/ pointer changes in range.")

    # A stated target for a pointer that did not move is still a claim about the
    # tree, and the diff above cannot see it. Without this a story could assert a
    # bump it never made, or one it made and reverted to baseline, and pass.
    changed_paths = {path for path, _, _ in changes}
    for path in sorted(stated):
        if path in changed_paths:
            continue
        actual = current_pointer(path, compare_ref) or "0" * 40
        record_if_misstated(path, actual)

    for path, actual, claim in misstated:
        print(
            f"\n  [MISSTATED] {path} is {actual} in the tree, "
            f"but the story states {claim}."
        )

    for warning in warnings:
        print(f"\nWARNING: {warning}")

    if misstated and not undeclared:
        print("\nRESULT: FAIL")
        print(
            "\nEvery stated pointer SHA must be the one this story ships. A declaration that\n"
            "names the right path but the wrong commit asserts a state the tree does not have.\n"
            "Update the story's pointer record to the tree values above, or restore the tree to\n"
            "the values the story states."
        )
        return EXIT_FAIL

    if undeclared:
        print("\nRESULT: FAIL")
        print(
            "\nEvery submodule pointer this story moves must be a deliberate, stated change.\n"
            "For each UNDECLARED entry above, do one of:\n"
            "  DECLARE — add the path to the story's File List and say in the Completion Notes\n"
            "            why the bump belongs to this story.\n"
            "  REVERT  — restore the baseline pointer, then commit the bump separately:\n"
        )
        for path, old_sha, _ in undeclared:
            if is_null_sha(old_sha):
                print(f"    # {path}: absent at baseline — confirm the baseline is the story's true start")
            else:
                print(f"    git checkout {old_sha} -- {path}")
        return EXIT_FAIL

    print("\nRESULT: PASS")
    return EXIT_PASS


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Verify a story declares or reverts every references/ submodule pointer change.",
    )
    parser.add_argument("story", type=Path, help="Path to the story markdown file")
    parser.add_argument(
        "--ref",
        default="HEAD",
        help="Commit or ref to compare the baseline against (default: HEAD)",
    )
    args = parser.parse_args()

    story_path = args.story if args.story.is_absolute() else (Path.cwd() / args.story)
    story_path = story_path.resolve()
    if not story_path.is_file():
        sys.stderr.write(f"error: story file not found: {args.story}\n")
        return EXIT_USAGE

    try:
        return check(story_path, args.ref)
    except CheckError as error:
        print(f"Story:    {story_path.name}")
        print(f"\nRESULT: FAIL\n\n{error}")
        return EXIT_FAIL


if __name__ == "__main__":
    sys.exit(main())
