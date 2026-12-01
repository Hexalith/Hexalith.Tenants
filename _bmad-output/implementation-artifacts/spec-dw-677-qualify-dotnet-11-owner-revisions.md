---
title: 'Qualify the pinned .NET 11 owner revisions for DW-677'
type: 'chore'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
baseline_commit: 'e45bffccef3e8d3471cd668025641b33fa20063b'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/deferred-work.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-complete-dotnet-11-source-graph.md'
---

<frozen-after-approval reason="human-owned intent">

## Intent

Complete the outstanding owner qualification for the .NET 11 migration recorded in DW-677. The Tenants source, package and release checks and the McpCli census already have evidence. The pinned owner workflow attempts did not finish their package and provider gates, and both owner reusable CI callers omitted the governed-workflow opt-in.

## Boundaries & Constraints

Use the committed Tenants gitlinks as the source identity for exact-pin qualification. Require successful hosted steps and matching run metadata for each claim. Preserve existing ledger findings, source revisions, gate definitions and publication state during the pin checks. Any owner workflow change and replacement pin require a separately approved scope.

The user approved retrying the two named cancelled jobs on their original runs and retaining the open governed-provenance requirement. This approval covers those two GitHub Actions job reruns and their read-only monitoring. Preserve all original run evidence.

</frozen-after-approval>

## Code Map

- `deferred-work.md` records DW-672 source completion, DW-676 census completion and the remaining DW-677 conditions. Tenants `e45bffccef3e8d3471cd668025641b33fa20063b` records FrontComposer `d1cc6fb38eecf28c2630fef264f1c1f8002ec676` and Memories `33cca5e4191b180c97a31fcaea81696d293f5c1c`.
- `references/Hexalith.FrontComposer/.github/workflows/quality.yml` defines Gate 2c live EventStore provider verification and its contract artifact check, and Gate 4 library ApiCompat. Both gates were skipped in cancelled [job 142567613928](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898160/job/142567613928).
- `references/Hexalith.Memories/.github/workflows/ci.yml` defines the package-only `Pack and validate release packages` step. It was skipped in cancelled [job 142561159258](https://github.com/Hexalith/Hexalith.Memories/actions/runs/46624100137/job/142561159258).
- The pinned owner `ci.yml` callers select Builds `7d2019adf4591a2c320a9288f76fc5f0f6905f65` and `28c6d245bcb1584efbb6e8e1cbbcb12b7feeb250`, respectively. Both reusable `domain-ci.yml` revisions default `governed-ci` to `false` and condition contract validation and provenance evaluation on that input. FrontComposer uploaded its owner AD-13 dependency release handoff from the exact push. Its shared workflow provenance step was skipped. [FrontComposer CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898965) [Memories CI](https://github.com/Hexalith/Hexalith.Memories/actions/runs/46624100137)

## Tasks & Acceptance

- [x] `references/Hexalith.FrontComposer/.github/workflows/quality.yml` and `references/Hexalith.Memories/.github/workflows/ci.yml` — check for active workflows in the same concurrency groups. Submit the two named job-level reruns, then monitor both to terminal state and record the attempts, head SHAs and required step conclusions. If the connector denies the request or gives an indeterminate response, verify the live run attempt before falling back to `gh run rerun <original-run-id> --job <original-job-id> -R Hexalith/<owner-repo>` using the existing authenticated account. Avoid competing with newer owner runs.
- [x] `deferred-work.md` — add the exact-pin results and remaining provenance requirement to DW-677. Keep DW-677 open and preserve the ledger totals.

**Acceptance Criteria**

- Given the two recorded owner gitlinks, when the hosted job attempts finish, then qualifying evidence identifies the matching commits and successful provider, contract artifact, ApiCompat and release-package steps.
- Given missing required governed provenance, when recording the outcome, then DW-677 stays open and the evidence identifies which steps passed, failed or skipped.

## Implementation Notes

- FrontComposer job `142781265266` (Quality `46625898160`, attempt 2) passed live provider verification, contract artifact validation, contract artifact upload (`15508544981`) and library ApiCompat at pinned commit `d1cc6fb38eecf28c2630fef264f1c1f8002ec676`. The overall Quality attempt retains the cancellation of the Firefox and Chromium jobs from attempt 1.
- Memories job `142781297865` (CI `46624100137`, attempt 2) was cancelled during `Run integration-fast coverage verifier fixtures` by a higher-priority request in `ci-CI-refs/heads/main` (push `782660b4ffbeda110551ac7e8847928be948e4e0`, run `46691165084`).
- After separate user authorization once `ci-CI-refs/heads/main` was idle, Memories CI `46624100137` attempt 3 (`gh run rerun --job 142781297865 -R Hexalith/Hexalith.Memories`) ran job `142839410532` (`test-unit-contract`) at pinned commit `33cca5e4191b180c97a31fcaea81696d293f5c1c`. `Pack and validate release packages`, `Run Docker-free unit and contract tests`, `Validate scoped line coverage`, `Upload unit and contract test results` (`15518332156`), and the overall CI run all succeeded. Both owner reusable CI governed-provenance checks remain skipped and open in DW-677. [Recorded results](deferred-work.md#dw-677-source-only-resolution-of-the-earlier-net-11-framework-and-browser-path-deferral-package-and-governance-qualification-remain-independent)

## Spec Change Log

- 2026-12-01: User authorized one additional job-level retry (attempt 3) of Memories CI run `46624100137` (`test-unit-contract`, latest attempt job `142781297865`) after attempt 2 was preempted by a concurrent push in `ci-CI-refs/heads/main`, while keeping `<frozen-after-approval>` unchanged.

## Review Triage Log

- **BH-1 (`deferred-work.md:5643,5645`) — `medium` / `patch`:** Verified via GitHub Actions API that FrontComposer Quality `46625898160` Firefox (`142567613618`/`142781269154`) and Chromium (`142567614200`/`142781344768`) jobs were cancelled during `Run all specs for selected browser engine` and failed `Validate selected Linux accessibility engine and run`, while `qualification-provenance` narrowed remaining obligations exclusively to governed provenance. Patched `deferred-work.md` to record those job IDs, links, failed step, and open exact-pin browser-regression status.
- **BH-2 (`deferred-work.md:5639,5644-5645`) — `medium` / `patch`:** Verified in `references/Hexalith.Memories/.github/workflows/ci.yml` that `Pack and validate release packages` runs `-PackageOnly` (`-Version 0.0.264`) and `shared-ci` sets `run-consumer-validation: false`. Patched `deferred-work.md` to retain the `-PackageOnly` and `run-consumer-validation: false` qualifiers and state that published-package compatibility remains an independent open obligation.
- **BH-3 (`deferred-work.md:5643-5645`) — `low` / `patch`:** Verified via GitHub Actions API that FrontComposer's retried job is `build-and-test` (attempt 1 cancelled in `Gate 2b: Dependency graph semantic policy tests` with failed `Quarantine Summary` and `Coverage Summary`), and Memories attempt 1/2 also skipped `Run Docker-free unit and contract tests` and `Validate scoped line coverage` and failed `Upload unit and contract test results`. Patched `deferred-work.md` to record complete job names and passed/cancelled/skipped/failed step accounting.
- **BH-4 (`deferred-work.md:5645`) — `low` / `patch`:** Verified via GitHub Actions API that FrontComposer CI `46625898965` uploaded the AD-13 handoff from `dependency-governance` (`142571965420`), not `ci / build-and-test` (`142567413350`), and that both owners' reusable CI runs also skipped `Checkout approved Builds actions`, `Initialize root-declared submodules (governed)`, and `Install and initialize Dapr (governed)`. Patched `deferred-work.md` to link `dependency-governance` (`142571965420`) and list all skipped governed steps.
- **BH-5 (`deferred-work.md:5636,5641-5645`) — `low` / `patch`:** Verified that preserved line 5636 (`review`) reflects the pre-retry attempt 1 snapshot without an explicit supersession note or link to this spec. Patched `qualification-date` in `deferred-work.md` to clarify supersession while preserving `review` verbatim and linking [spec-dw-677-qualify-dotnet-11-owner-revisions.md](spec-dw-677-qualify-dotnet-11-owner-revisions.md).
- **BH-6 (`deferred-work.md:5643-5645`) — `low` / `patch`:** Verified via GitHub Actions API that linked artifacts `15508544981` and `15518332156` expire `2026-12-15` and `15479555455` expires `2026-12-31`, with no digests or expiry timestamps preserved in the ledger. Patched `deferred-work.md` to record each artifact's `sha256` digest and UTC expiration timestamp inline.
- **BH-7 (`spec-dw-677-qualify-dotnet-11-owner-revisions.md:33,37,47-49,57-60`) — `low` / `rejected`:** Verified that `## Verification` lists commands without recorded outputs, `## File List` is absent, and line 33 lacks a link separator; rejected per Step 4 triage rule ("Reject any finding whose fix is to edit this build's spec").

## Verification

- `git ls-tree HEAD references/Hexalith.FrontComposer references/Hexalith.Memories` verifies the pins. GitHub Actions attempt and job records verify the head SHAs and each named gate.
- `git diff --check` verifies ledger and spec edits. Compare the ledger before and after to verify the DW-677 status, total count and preservation of other entries.
