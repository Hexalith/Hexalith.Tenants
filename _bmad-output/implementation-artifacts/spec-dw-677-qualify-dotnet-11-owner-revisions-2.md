---
title: 'Complete DW-677 exact-pin browser retries and split governed-CI follow-up (DW-718)'
type: 'chore'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
baseline_commit: '63f25557349ebe337453eee70672603b3b4327d1'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/deferred-work.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-dw-677-qualify-dotnet-11-owner-revisions.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** [spec-dw-677-qualify-dotnet-11-owner-revisions.md](spec-dw-677-qualify-dotnet-11-owner-revisions.md) is `done`, leaving DW-677 as the sole open entry in `deferred-work.md` (716 done, 1 open) with three remaining items: two concurrency-preempted FrontComposer exact-pin browser-regression jobs (`firefox` and `chromium` on Quality `46625898160`), skipped reusable-workflow `governed-ci` checks on both owner repositories, and independent published-package compatibility.

**Approach:** Apply approved Option C1: wait for FrontComposer `quality-refs/heads/main` to become idle, submit job-level retries for the two cancelled browser-regression jobs at pinned `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`, record verified outcomes and the approved `v6.4.0`/`v4.1.5` `.NET 11` published-package compatibility disposition, close DW-677 if both browser retries succeed, and split owner `governed-ci` / `Hexalith.CiCd` adoption (plus Memories `run-consumer-validation` and next-release package alignment) into a new open entry `DW-718`.

## Boundaries & Constraints

**Always:**
- Wait until `Hexalith/Hexalith.FrontComposer` has no active or queued `Quality` run in `quality-refs/heads/main` before submitting reruns so active `main` runs are not preempted.
- Use `gh run rerun 46625898160 --job <id> -R Hexalith/Hexalith.FrontComposer` for `142781269154` (`firefox`) and `142781344768` (`chromium`), submitting sequentially or together only if GitHub accepts both without creating conflicting attempts; verify the live attempt before any fallback.
- Verify live GitHub Actions metadata (run ID, attempt, job IDs, head SHA `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`, step conclusions, and any new artifact digests/expiry) before updating `deferred-work.md`.
- Record Tenants NuGet-mode CI `46683996737` (at `e45bffccef3e8d3471cd668025641b33fa20063b`) against published `net11.0` releases `Hexalith.FrontComposer 6.4.0` (`41cbe5d3d9d2b68bd13e1faea316b30e7112ea39`, 134 commits behind pin) and `Hexalith.Memories 4.1.5` (`3662d5be96c8960ea09c83a93a7ea1df33762c7d`, 83 commits behind pin) as satisfying the `.NET 11` published-package compatibility obligation.
- Preserve all unrelated `deferred-work.md` entries, original DW-677 `review`/`evidence`/attempt 1–3 records, and accurate done/open counts in line 3.

**Never:**
- Edit, commit, push, or open PRs in `Hexalith.FrontComposer`, `Hexalith.Memories`, `Hexalith.Builds`, or `Hexalith.CiCd`, or advance Tenants submodule gitlinks.
- Claim governed-provenance completion or close DW-677 if either retried FrontComposer browser-regression job fails or is cancelled.
- Submit additional retry attempts beyond the single authorized retry of each of the two named jobs without separate human approval.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Both browser retries pass | `firefox` and `chromium` succeed on Quality `46625898160` at `d1cc6fb3...` | Append verified job/step/artifact evidence to DW-677; set DW-677 `status: done 2026-12-01` with `resolution`; add open `DW-718`; update ledger header to `717 done and 1 open numbered entry (DW-718)` | N/A |
| Either browser retry fails or is cancelled | Either job finishes `failure` or `cancelled` (e.g., preempted by a new `main` push) | Append verified attempt/job/step conclusions to DW-677; keep DW-677 `status: open` for the uncompleted browser job(s); still record the approved `v6.4.0`/`v4.1.5` disposition and split `DW-718`; update ledger header to `716 done and 2 open numbered entries (DW-677, DW-718)` | Do not auto-retry again; report exact failure/preemption details |
| Concurrency group busy | Active `Quality` run on `refs/heads/main` (e.g., `46719798029`) | Wait for `quality-refs/heads/main` to clear before invoking `gh run rerun` | If still busy after bounded waiting, report blocker without preempting `main` |

</frozen-after-approval>

## Code Map

- `HEAD` (`63f25557349ebe337453eee70672603b3b4327d1`) -- Tenants `main` (1 commit ahead of `origin/main` `e45bffccef3e8d3471cd668025641b33fa20063b`). Committed gitlinks: `references/Hexalith.FrontComposer` `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`, `references/Hexalith.Memories` `33cca5e4191b180c97a31fcaea81696d293f5c1c`, `references/Hexalith.Builds` `c391e11523e6ca0171897937386f20dbb75695ef`, `references/Hexalith.CiCd` `31ec156b6bf17e1e93b7a63f75b3e20718c3c82a`.
- `references/Hexalith.FrontComposer/.github/workflows/quality.yml:27-30,776-880` -- Concurrency `quality-${{ github.ref }}` (`cancel-in-progress: true`); `browser-regressions-linux` matrix `[chromium, firefox, webkit]` (`timeout-minutes: 45`). On Quality `46625898160` (attempt 2, pin `d1cc6fb3...`), `webkit` (`142781268671`) passed; `firefox` (`142781269154`) and `chromium` (`142781344768`) were concurrency-preempted in step 16 (`Run all specs for selected browser engine`) and failed step 18 (`Validate selected Linux accessibility engine and run`). Do not modify this file.
- `references/Hexalith.FrontComposer/.github/workflows/ci.yml:16-33` and `references/Hexalith.Memories/.github/workflows/ci.yml:165-177,411-412` -- Neither enables `governed-ci: true` (Builds `domain-ci.yml:181-369` requires 7 inputs); Memories also sets `run-consumer-validation: false` and packs `-PackageOnly -Version 0.0.264`. Neither repo nor Tenants is managed by `Hexalith.CiCd` yet. Do not modify these files.
- `Directory.Build.props:7,75-113` and `Directory.Packages.props:11-13` -- Tenants targets `net11.0`, defaults to `UseNuGetDeps=true`, and pins published `net11.0` releases `Hexalith.FrontComposer 6.4.0` (`41cbe5d3...`) and `Hexalith.Memories 4.1.5` (`3662d5be...`), verified by Tenants CI `46683996737`.
- `_bmad-output/implementation-artifacts/deferred-work.md:3,5630-5645,6004-6014` -- Line 3 holds current counts (`716 done and 1 open numbered entry (DW-677)`); lines 5630–5645 hold DW-677; lines 6004–6014 hold `DW-717` (append new `DW-718` after `DW-717` following the same `origin`/`location`/`source_spec`/`reason`/`status`/`summary`/`evidence` format).

## Tasks & Acceptance

**Execution:**
- [x] `references/Hexalith.FrontComposer/.github/workflows/quality.yml` (read-only monitoring & retry target) -- Confirm `quality-refs/heads/main` has no active/queued `Quality` run (including `46719798029`), submit the authorized job-level reruns for `browser-regressions-linux (firefox)` (`142781269154`) and `browser-regressions-linux (chromium)` (`142781344768`) on Quality `46625898160` (`-R Hexalith/Hexalith.FrontComposer`), monitor to terminal state, and capture attempt number, new job IDs, head SHA, step conclusions, overall run conclusion, and any uploaded artifact IDs/digests/expiry -- produces exact-pin browser-regression evidence without mutating owner repos.
- [x] `_bmad-output/implementation-artifacts/deferred-work.md` -- Update DW-677 (lines 5630–5645) with the verified FrontComposer browser-regression retry results, the approved `v6.4.0`/`v4.1.5` + Tenants CI `46683996737` published-package compatibility disposition (noting the 134/83-commit delta to pinned submodules), and the split reference to `DW-718`; close DW-677 as `done 2026-12-01` only if both browser jobs succeeded (otherwise keep DW-677 `open`). Append open entry `DW-718` after `DW-717` scoping owner `governed-ci` / `Hexalith.CiCd` adoption (FrontComposer and Memories) plus Memories `run-consumer-validation` and next-release package alignment. Update line 3 totals accurately -- closes `.NET 11` migration qualification cleanly while preserving transparent tracking of governance/release follow-ups.

**Acceptance Criteria:**
- Given `quality-refs/heads/main` is idle, when the two authorized job-level retries on FrontComposer Quality `46625898160` complete, then `deferred-work.md` records the exact attempt number, job IDs, matching pin `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`, and step/run conclusions verbatim from GitHub Actions API.
- Given both retried browser-regression jobs pass, when updating `deferred-work.md`, then DW-677 is marked `done 2026-12-01` citing `v6.4.0`/`v4.1.5` (`net11.0`) + Tenants CI `46683996737` and linking `DW-718`, `DW-718` is appended as `open` with accurate governance/package scope, and line 3 states `717 done and 1 open numbered entry (DW-718)`.
- Given either retried browser-regression job fails or is cancelled, when updating `deferred-work.md`, then DW-677 remains `open` with the exact failure/cancellation evidence, `DW-718` is still appended as `open`, and line 3 states `716 done and 2 open numbered entries (DW-677, DW-718)`.

## Implementation Notes

- Verified `quality-refs/heads/main` idle (including `46719798029` completed) before submitting sequential job-level retries on FrontComposer Quality `46625898160` (`head_sha` `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`). Note: `gh run rerun` rejects combining `<run-id>` and `--job`; used `gh run rerun --job <id> -R Hexalith/Hexalith.FrontComposer`.
- Attempt 3 (`gh run rerun --job 142781269154 -R Hexalith/Hexalith.FrontComposer`): `browser-regressions-linux (firefox)` job `142969197356` passed steps 1–15, was `cancelled` during step 16 (`Run all specs for selected browser engine`) by a higher-priority request in `quality-refs/heads/main` from push `b4e1a67ecd1b112bb984b40af056a964a9cad801` (Quality run `46740976577`), skipped step 17 (`Test accessibility evidence attempt validation`), failed step 18 (`Validate selected Linux accessibility engine and run`), and succeeded steps 19–20, uploading artifact `15538745935` (`browser-regressions-linux-results-firefox-3`, `sha256:a517f8abc4c81b23f27b0090ceb8069765260ce5aa2178dd2f738405a72543f0`, expires `2026-12-15T20:44:11Z`). Per the single-authorized-retry boundary, no additional automatic retry of `firefox` was submitted.
- Waited for `46740976577` (preempted/cancelled by push `87bb575c17cadffd3ca34fcf833bb79371ee4420`) and Quality run `46742847818` (`success`) to complete so `quality-refs/heads/main` returned to idle. Attempt 2 job ID `142781344768` was rejected by GitHub as superseded by attempt 3 (`job 142781344768 cannot be rerun`); verified live attempt 3 carried-over `chromium` job `142969311718` and submitted `gh run rerun --job 142969311718 -R Hexalith/Hexalith.FrontComposer`.
- Attempt 4: `browser-regressions-linux (chromium)` job `143005051244` succeeded across all steps 1–20 at `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`, uploading artifact `15545460732` (`browser-regressions-linux-results-chromium-4`, `sha256:de0318453b65ac9babacb69f7b335f9471144d44ff14fcc66cf26cd069418f6c`, expires `2026-12-15T21:56:37Z`). Overall Quality `46625898160` attempt 4 remains `cancelled` solely because carried-over `browser-regressions-linux (firefox)` (`143005138293`) remains `cancelled`; all other 7 jobs are `success`.
- Updated `_bmad-output/implementation-artifacts/deferred-work.md`: recorded attempt 3/4 browser-retry evidence, recorded the approved `v6.4.0`/`v4.1.5` + Tenants CI `46683996737` published-package compatibility disposition (134/83-commit delta verified via `git rev-list --count`), kept DW-677 `status: open` solely for the uncompleted `firefox` job (`143005138293`), appended open `DW-718`, and updated line 3 to `716 done and 2 open numbered entries (DW-677, DW-718)`.

## Spec Change Log

## Review Triage Log

- **BH-1 (`_bmad-output/implementation-artifacts/deferred-work.md:5641-5648`) — `medium` / `patch`:** Verified that `qualification-date` (line 5641) only notes supersession of `review` (line 5636), leaving pre-Option-C1 remaining-scope sentences in lines 5643–5645 contradicting lines 5646–5648; patch `qualification-date` and `qualification-split-and-remaining` to state that lines 5646–5648 supersede those remaining-scope conclusions while preserving lines 5643–5645 verbatim.
- **BH-2 (`_bmad-output/implementation-artifacts/deferred-work.md:6027`, spec:98) — `low` / `patch`:** Verified in both owner `ci.yml` files that FrontComposer's `ci` job spans `23-41` (not `16-33`) and Memories' `shared-ci` job spans `164-179` (not `165-177`); patch those ranges in `deferred-work.md:6027` (spec Code Map portion rejected per Step 4 spec-edit rule).
- **BH-3 (`_bmad-output/implementation-artifacts/deferred-work.md:6027`, spec:98) — `low` / `patch`:** Verified that `references/Hexalith.Memories/.github/workflows/ci.yml:170` already supplies `builds-execution-sha: 28c6d245bcb1584efbb6e8e1cbbcb12b7feeb250` and omits `governed-ci: true` plus the remaining 6 required inputs, whereas FrontComposer omits `governed-ci: true` and all 7; patch `deferred-work.md:6027` (spec Code Map portion rejected per Step 4 spec-edit rule).
- **BH-4 (`_bmad-output/implementation-artifacts/deferred-work.md:6022`, spec:99) — `low` / `patch`:** Verified that `DW-718`'s `location` omits the `references/` prefix on `Hexalith.CiCd`; patch to `references/Hexalith.CiCd` (spec Code Map `Directory.Packages.props:11-13` portion rejected per Step 4 spec-edit rule).
- **BH-5 (`_bmad-output/implementation-artifacts/deferred-work.md:6027`) — `medium` / `patch`:** Verified that `63f25557349ebe337453eee70672603b3b4327d1` is unpushed local `main` ahead of `origin/main` `e45bffccef3e8d3471cd668025641b33fa20063b` with identical submodule gitlinks; anchor `DW-718`'s gitlink snapshot to pushed `e45bffccef3e8d3471cd668025641b33fa20063b` (matching DW-677) and note unchanged gitlinks at local `63f25557...`.
- **BH-6 (`_bmad-output/implementation-artifacts/deferred-work.md:5647,6027`) — `low` / `patch`:** Verified via GitHub API that Tenants CI `46683996737` had 10 jobs total (`9` passed, `1` skipped: `ci / performance-tests` `142783223465`), Tenants `ci / build-and-test` (`142772779365`) also skipped all 5 governed steps, and `Hexalith.FrontComposer.Contracts` multi-targets `net11.0;netstandard2.0` at `v6.4.0`; patch lines 5647 and 6027 with those exact details.
- **BH-7 (`_bmad-output/implementation-artifacts/deferred-work.md:5646`) — `low` / `patch`:** Verified via GitHub API and job logs that attempt 3 carried-over `chromium` (`142969311718`) and Quality `46742847818` lacked links, step 18 logged missing `playwright-report/index.html, test-results/junit.xml, test-results/playwright.json`, and post-job steps 38–39 (`Post Run actions/setup-node`, `Post Run actions/setup-dotnet`) were `skipped` in `142969197356`; patch line 5646.
- **BH-8 (`_bmad-output/implementation-artifacts/spec-dw-677-qualify-dotnet-11-owner-revisions-2.md:97`) — `low` / `rejected`:** Verified `quality.yml:29` includes the `workflow_dispatch` concurrency branch, but the only fix is editing this build's spec; rejected per Step 4 triage rule.
- **BH-9 (`_bmad-output/implementation-artifacts/spec-dw-677-qualify-dotnet-11-owner-revisions-2.md:74,105,115,117,121,125-131`) — `low` / `rejected`:** Operational deviations were recorded in `## Implementation Notes` (`## Spec Change Log` is reserved for `bad_spec` loopbacks), and adding verification outputs or a file list only edits this build's spec; rejected per Step 4 triage rule.
- **BH-10 (`_bmad-output/implementation-artifacts/deferred-work.md:6019-6027`) — `medium` / `patch`:** Verified that `DW-718` parenthetically mentions `(nor Tenants)` without clarifying that Tenants' own `Hexalith.CiCd` adoption is tracked separately and omits explicit closure criteria / `ordered-module-adoption.md` alignment; patch `DW-718` `evidence` to state scope boundary and closure criteria cleanly.
- **BH-11 (`_bmad-output/implementation-artifacts/deferred-work.md:3`) — `low` / `patch`:** Verified that line 3 updated the open count to 2 (`DW-677, DW-718`) without explaining why it grew from 1 to 2; patch line 3 with a concise sentence noting the approved Option C1 split of `DW-718` and DW-677's remaining `firefox` retry.

## Verification

**Commands:**
- `git ls-tree HEAD references/Hexalith.FrontComposer references/Hexalith.Memories` -- expected: unchanged pins `d1cc6fb38eecf28c2630fef264f1c1f8002ec676` and `33cca5e4191b180c97a31fcaea81696d293f5c1c`.
- `git diff --check` -- expected: exit code 0 with no whitespace or formatting errors.
- `git status --short` -- expected: only `_bmad-output/implementation-artifacts/deferred-work.md` and `_bmad-output/implementation-artifacts/spec-dw-677-qualify-dotnet-11-owner-revisions-2.md` modified/untracked.
- `python3 -c 'import re; t=open("_bmad-output/implementation-artifacts/deferred-work.md").read(); ids=re.findall(r"^### (DW-\d+):", t, re.M); statuses=re.findall(r"^status:\s*(\S+)", t, re.M); print(len(ids), ids[-2:], statuses.count("open"), statuses.count("done"))'` -- expected: `718 ['DW-717', 'DW-718']` with `open`/`done` counts matching line 3.
