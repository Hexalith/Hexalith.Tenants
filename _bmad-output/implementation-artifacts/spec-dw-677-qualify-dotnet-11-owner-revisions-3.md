---
title: 'Retry the remaining DW-677 Firefox gate at the pinned FrontComposer revision'
type: 'chore'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
baseline_commit: '4af7ef375fa7faa529d8f3d74cee10ddd97a759b'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/deferred-work.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-dw-677-qualify-dotnet-11-owner-revisions-2.md'
---

<frozen-after-approval reason="human-owned intent">

## Intent

The Firefox browser-regression job is the only remaining DW-677 gate after the approved DW-718 split. The user authorized one additional retry of FrontComposer job `143005138293` on Quality run `46625898160` at the pinned revision, once the `main` Quality concurrency group is idle.

## Boundaries & Constraints

- Confirm the latest run attempt and job identity before submission. Wait for `quality-refs/heads/main` to be idle. If a submission response is indeterminate, inspect the live run before considering a fallback so at most one retry is accepted.
- Monitor the accepted retry through completion. Close DW-677 only with matching run and job SHAs, a successful Firefox job and successful required steps. Record an unsuccessful attempt and keep DW-677 open if the hosted evidence fails that gate.
- Preserve existing qualification evidence, committed owner revisions, workflow definitions, and the published-package disposition. DW-718 holds governed CI, Memories consumer package validation, and next-release package alignment.

</frozen-after-approval>

## Code Map

- FrontComposer `.github/workflows/quality.yml` at `d1cc6fb38eecf28c2630fef264f1c1f8002ec676` defines `quality-${{ github.ref }}` for push and PR runs, with cancellation enabled. The three-engine Linux matrix sets a 45-minute job timeout and names uploaded evidence `browser-regressions-linux-results-<engine>-<attempt>`.
- `deferred-work.md` line 3 records 716 done and two open entries. Its DW-677 entry records successful provider, ApiCompat, package, Chromium and WebKit evidence, followed by the Firefox retry boundary. DW-718 records the independent follow-up.
- Quality attempt 4 completed as `cancelled` with seven successful jobs and the carried-over Firefox cancellation. GitHub Actions matched the run and Firefox job to the same committed FrontComposer gitlink.

## Tasks & Acceptance

**Execution**

- [x] `references/Hexalith.FrontComposer/.github/workflows/quality.yml` — Use its concurrency and gate definitions to verify the idle group and original job identity, submit the one authorized retry, then capture terminal run, job, step, and available artifact metadata.
- [x] `_bmad-output/implementation-artifacts/deferred-work.md` — Append the observed outcome to DW-677 and update the status and header counts if the evidence qualifies. Preserve earlier attempt records and DW-718 verbatim.

**Acceptance Criteria**

- Given an idle concurrency group and a matching current target, when the authorized job is retried and terminates, then the evidence records the run attempt, job ID, both head SHAs, job and run conclusions, and the required steps for Firefox.
- Given successful Firefox tests, accessibility evidence validation, visual governance and result upload at the pinned revision, when the ledger records the retry, then DW-677 is done and the header counts 717 done and one open entry, DW-718.
- Given failure, cancellation, or insufficient evidence, when the final state is recorded, then DW-677 remains open and the header counts 716 done and two open entries. Another retry requires separate authorization.

## Implementation Notes

- GitHub accepted one retry of Firefox job `143005138293` after the Quality concurrency group became idle. Attempt 5 finished `success` with all eight jobs successful. Firefox job `143046382255` passed steps 16–20. GitHub reported `d1cc6fb38eecf28c2630fef264f1c1f8002ec676` as the head SHA for both the job and the run, matching the Tenants gitlink. [Quality attempt 5](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898160/attempts/5)
- The downloaded Firefox artifact matched GitHub's SHA-256 digest `59bb73af026611f397fdb2188c8075baa4d7a8199ff624ac33538946a859e5b6` and expires `2026-12-15T22:48:52Z`. The ledger now marks DW-677 done. Comparison with the baseline confirmed 718 unique entries, 717 done, and DW-718 as the sole open entry. [Firefox results](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898160/artifacts/15547879017) · [DW-677](deferred-work.md#dw-677-source-only-resolution-of-the-earlier-net-11-framework-and-browser-path-deferral-package-and-governance-qualification-remain-independent)

## Spec Change Log

## Review Triage Log

- **BH-1 (`deferred-work.md:5648`) — `medium`, patch.** The preserved Option C1 paragraph still uses present tense for the open status and retry approval. Label it as the historical attempt 4 disposition and point to the attempt 5 resolution.
- **BH-2 (`deferred-work.md:5649`) — `low`, patch.** The run URL opens the default attempt, while the conclusion claim concerns attempt 5. The attempt 5 API returned the matching SHA and overall success. Use the attempt-specific link.
- **BH-3 (`spec-dw-677-qualify-dotnet-11-owner-revisions-3.md:49`) — `low`, rejected.** The submission record confirmed empty requested, waiting, pending, queued and in-progress states. The proposed timestamp and list would only edit the build spec.
- **BH-4 (`spec-dw-677-qualify-dotnet-11-owner-revisions-3.md:59`) — `low`, rejected.** The regular diff excludes untracked files. Check the new spec separately with `git diff --no-index --check`. The proposed documentation change only edits the build spec.
- **VG-1 (`deferred-work.md:5648`) — `medium`, patch.** The old open-status sentence reads as current alongside the new done status. Mark the paragraph as historical while preserving its account of the authorization boundary.
- **EC-1 (`deferred-work.md:5649`) — `low`, patch.** A later default attempt could show a different conclusion. The current attempt-specific API record substantiates the closure and the ledger link should identify attempt 5.
- **EC-2 (`spec-dw-677-qualify-dotnet-11-owner-revisions-3.md:31`) — `low`, rejected.** The Code Map's pre-retry counts are the baseline values, and the implementation notes give the current values. The proposed clarification only edits the build spec.

## Verification

- Compare the committed owner gitlinks with GitHub Actions run and job metadata. Verify the Firefox artifact ID, digest, and expiry if GitHub reports an upload.
- Run `git diff --check` and compare the ledger with the baseline. Verify the numbered entry count, the status totals, and the preservation of all other entries.
