---
ticket: 6
status: done
type: chore
migrated_from: _bmad-output/implementation-artifacts/spec-5-6-preview-confirm-and-link-a-tenant-correction-3.md
baseline_revision: 032573384d3df4bc7a5bc0e69945ecca4e00967f
title: 'Reverify tenant correction at the current dependency revisions'
created: '2026-10-08'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: 032573384d3df4bc7a5bc0e69945ecca4e00967f
context:
  - _bmad-output/project-context.md
  - _bmad-output/initiative-tenants/archive-v6/epic-5-context.md
  - _bmad-output/initiative-tenants/archive-v6/spec-5-6-preview-confirm-and-link-a-tenant-correction.md
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 5.6 is implemented, but five later dependency advances have invalidated its recorded current targets and gitlink guard. Verification must describe the actual checkouts used now.

**Approach:** Reverify the existing tenant correction through the complete UI test project, the maintained five-class EventStore command-proof lane, and the rendered EN/FR browser harness. Add a dated current-revision record and persistent raw results while preserving original acceptance, baselines and historical evidence. Keep production code, tests, package pins, dependency checkouts, Git indexes and history unchanged. Preserve the intentional sprint review status; create no commits or pushes. Record exact blockers and validation scope without weakening gates or claiming authenticated live-command coverage.

</frozen-after-approval>

## Implementation Notes

- Planning facts: no unresolved user-visible choice; no irreversible work; the footprint is verification documentation, structured evidence and a raw-log archive. The existing correction surfaces and checks are reused. The Epic 5 cache is valid and is not regenerated.
- Story key: `5-6-preview-confirm-and-link-a-tenant-correction`; sprint is already review, later than in-progress, so synchronization requires no edit.
- Initial original-story gitlink guard exited 1 with five MISSTATED targets: Builds, Commons, EventStore, Memories and Platform. All nine actual root-declared submodule HEADs equal their committed gitlinks and have clean working trees. Original frozen-block SHA-256 is `f4cc2b4f01d2bc0e3426ff40040c8c5d14c5416dc91cb6d709cc5c68a9e4c866`.
- The read-only investigation verified tenant-command authority, retained-attempt admission, committed-sequence confirmation, and refusal to pair unassociated tenant audit rows, but missed the audit page's re-enabled global-administrator correction branch. Pass 17 identified that branch as a breach of Story 5.5/5.6's frozen read-only boundary, despite the passing 3,986-test lane. The user chose option (a) on 2026-10-08: restore the read-only gate and its regression test, preserving the standalone panel and complete-evidence loader for Story 5.7. This historical reverification made no source/test changes; its results do not establish compliance with that boundary.
- Both projects restored their existing source mode before Debug serialized builds. Restore/build commands exited 0; both builds reported zero warnings/errors. The complete maintained UI lane passed 3,986 tests with zero failed/skipped. The existing five-class EventStore command-proof lane passed 165 tests with zero failed/skipped. Full commands and raw combined stdout/stderr are preserved in the evidence below.
- The rendered EN/FR browser harness exited 0 with Chrome 154.0.8037.57. Desktop, narrow viewport, forced colors, recovery-reason DOM focus and negative controls passed. This verifies rendered component fixtures and static focus helpers, not an authenticated live application or live command delivery.
- Added an explicitly superseding current-head dependency paragraph to the original Completion Notes, preserving earlier targets as historical records. Original-story and current reverification gitlink guards both exit 0; root `git diff --check` passes. The older reverification spec `-2.md` and its JSON remain historical evidence at their recorded revisions, without a current-head validation claim.
- Persistent results: `story-5-6-current-head-2026-10-08.json`; complete logs, command runner and snapshot helper: `story-5-6-current-head-raw-logs-2026-10-08.zip`. The report hashes the archive and each command log, states exact validation scope and preserves equal before/after root HEAD, root and all nine submodule index hashes, actual submodule HEADs/status, committed gitlinks, original frozen block/baselines and package-configuration hashes. No staging, commits, pushes, dependency updates or initialization occurred. Sprint remains review.
- Independent review prompted two evidence additions: the initial clean-root observation and a final comparison of 613 protected tracked source/test/configuration files to HEAD through Git content filters, plus raw current file SHA-256 values; and evaluated MSBuild source roots/references, SDK 10.0.401, four restored asset hashes and their resolved project/package lists. The initial clean-root observation came from the workflow's tool output; it is not an archived earlier byte snapshot. An initial raw byte comparison encountered Git line-ending normalization; the corrected filtered-blob comparison passes. Archive README identifies capture scripts as historical workspace records and states the serial execution order. They are not maintained portable validation tools.

## Review Triage Log

- R1 — low; patch. Index/HEAD equality alone does not demonstrate unchanged unstaged source. Added the initial clean-tree tool observation and a final protected-content record: all 613 normalized Git blob identities match HEAD, with current raw SHA-256 values. The record explicitly distinguishes this comparison from an earlier raw byte snapshot.
- R2 — medium; patch. Source-root overrides could make checkout-only provenance insufficient to identify which dependencies the tested projects consumed. Added evaluated root/reference paths for both owning test projects, SDK version, four asset hashes, and resolved project/package lists after the successful lanes with unchanged configuration/checkouts.
- R3 — low; reject. Archived capture scripts retain the absolute historical workspace path. They are execution records, not a portable replay tool; normal review reads logs and exact commands. Adding a root-argument interface for rare archive reuse is beyond a direct record correction. README now makes their purpose and fresh-directory repeat procedure explicit.
- R4 — low; reject. Reusing the runner directory could overwrite earlier logs while appending duplicate records. This run executed each behavioral lane once; the retained manifest and log hashes have one matching record per required command. Supporting historical reruns in that capture helper adds bookkeeping for uncommon archive reuse; repeat verification uses a fresh directory as documented.
- R5 — low; reject. Concurrent reuse could lose manifest rows because the archival runner does not lock writes. This run serialized UI and EventStore lanes, and the complete required command set is present. Adding interprocess locking for a non-maintained capture record adds complexity outside ordinary evidence review; README states the serial order.
- R6 — low; reject. Reusing finalization after failed/incomplete lanes could mislabel its command count. This archive has the complete required command set, all final commands exited 0, builds have zero warnings/errors, and both test logs have zero failed/skipped tests. Those outcomes and hashes were checked directly before completion. Making the historical helper a reusable guarded verifier adds new behavior for an uncommon replay path.

Both evidence omissions were corrected; four archive-reuse findings were rejected as low under the one-shot review rule. No findings were deferred. Final documentation/evidence checks verify archive/report hashes. Behavioral lanes are repeated when changed dependency source introduces new validation concerns, as recorded below.

## File List

- references/Hexalith.EventStore
- references/Hexalith.McpCli
- references/Hexalith.Memories
- references/Hexalith.Platform

## Completion Notes List

- Concurrent external root commit `57ee33ef2511eebdf15a401dc19787423696039e` committed the first verification artifacts and these four dependency advances. This workflow did not create or push that commit or update its checkouts. The original baseline is preserved. First-pass evidence at root `032573384d3df4bc7a5bc0e69945ecca4e00967f` remains the historical committed report/archive; later closeout evidence is recorded separately.
- references/Hexalith.EventStore 8dd7dc2ecdb2c06ecb900676042aa42b66619ee0 -> 07d1e23a6c5b06bbbb1fc8ddb5174cc3382d3d93
- references/Hexalith.McpCli e159f82b7528797fc245045625ff387d65294ba9 -> 342e072231279831c2fca0a85cbcd9205444fbec
- references/Hexalith.Memories 8c7c1e9621ecae31150f0e6ae65f3ce6ca81cbed -> 906bc07ad6a8e4912a7222d9d097da434148266a
- references/Hexalith.Platform d103ab8cdd3e523ca42ded8135cf7fdb0eeb792b -> f5a0d72f9b72e88008562147a7085da0607d55f7
- The final evidence capture initially stopped because the original-story gitlink guard detected the four concurrent moves. That failure prevented packaging stale current-head claims. The original Completion Notes now explicitly reconcile those targets. Because EventStore executable source changed, the maintained behavioral lanes are rerun at the new checkouts rather than treating first-pass results as current. Closeout preservation checks use a new measured root/index/checkout baseline and include a before/after raw-content fingerprint for 613 protected root files.
- Fresh closeout at root `57ee33ef2511eebdf15a401dc19787423696039e`: both source-mode restore/build lanes exit 0 with zero warnings/errors; complete UI tests pass 3,986, and the five-class EventStore command-proof lane passes 165, with zero failed/skipped. The rendered EN/FR browser harness passes with its existing fixture/static-helper scope. Evaluated source roots/references, four restored asset hashes and resolved package/project lists, SDK 10.0.401, original frozen text/baselines and equal closeout root/submodule HEAD/index/package/content fingerprints are preserved in `story-5-6-closeout-2026-10-08.json` and `story-5-6-closeout-raw-logs-2026-10-08.zip`. These separate artifacts complete the review evidence additions without overwriting the committed first-pass report/archive. Both current story guards and `git diff --check` pass. This workflow performs no Git mutation; sprint remains review. Pass 17 subsequently found that unchanged frozen text and passing tests did not prove the global-administrator read-only acceptance boundary: this closeout included the re-enabled branch and an inverted guard test. The dated option-(a) remediation is owned by the original Story 5.6 spec, not these historical archive bytes.


## Accepted scope from the v6 epic

As an authorized tenant operator,
I want to preview a membership correction against current state and link its proof to the original evidence,
So that recovery is deliberate, projection-confirmed, and auditable without rewriting history.

**Acceptance Criteria:**

**Given** Story 5.5 has produced an eligible non-submitting tenant correction intent
**When** the correction preview opens
**Then** the BFF presents all ten required items: original audit reference, tenant identity, target UserId, current membership/role, intended forward command/role and access/owner-count impact, authoritative freshness/provenance, authorization/aggregate-admission readiness, recovery path, audit/proof expectation, and known consequences versus known unknowns
**And** any missing, stale, unauthorized, unsafe, unsupported, or conflicting item blocks confirmation with a visible canonical reason.

**Given** preview data is assembled
**When** current projection differs from the historical evidence or Story 5.5 baseline
**Then** the preview explains the current-state conflict and re-derives, blocks, or requires an explicit supported path based on current truth
**And** historical outcome, role, or target state never overrides the authoritative re-query.

**Given** the target is absent for an add/restore intent or present for a role-change intent
**When** preview eligibility is evaluated
**Then** the intended explicit non-Unknown role and expected postcondition remain clear and valid for the selected command
**And** target-present add conflict switches to an explicit role-change path, target-absent role-change blocks, and exact current intended role reports `already applied` without dispatch.

**Given** the tenant is disabled, lifecycle is unknown, permission is lost, escalation is unsafe, the aggregate is locked, or the viewport cannot preserve complete correction context
**When** confirmation availability is calculated
**Then** the flow fails closed with refresh, choose-supported-path, continue read-only, request permission, inspect audit, or escalation recovery
**And** the complete original receipt remains visible or directly reachable.

**Given** the complete preview is displayed
**When** the user reviews, changes the explicit intended role, cancels, presses Escape, or deliberately confirms
**Then** any changed role triggers current-state re-evaluation, cancel/Escape dispatch nothing, focus remains complete and returns to the launching receipt/row, and confirmation cannot occur accidentally
**And** no control or copy calls the correction `undo`, `rollback`, `hidden edit`, or historical replacement.

**Given** preview data remains current and the user confirms an eligible restore or role correction
**When** the server-side gateway submits
**Then** it dispatches the existing `AddUserToTenant(TenantId, UserId, Role)` or `ChangeUserRole(TenantId, UserId, Role)` through fixed `POST /api/v1/commands` with the retained ULID attempt id in the tenant aggregate scope
**And** no correction/preview/proof endpoint, browser backend call, contract reshape, event edit, projection edit, or state-store mutation is introduced.

**Given** the correction command is active
**When** aggregate admission is enforced
**Then** membership, metadata, lifecycle, and configuration commands for that tenant remain unavailable through terminal evidence while unrelated aggregates may proceed
**And** refresh, reconnect, retry, duplicate click, or rerender cannot double-dispatch or create a second logical attempt.

**Given** the domain returns `UserAlreadyInTenant`, `RoleEscalation`, an unchanged-role NoOp, `TenantDisabled`, `InsufficientPermissions`, or another rejection
**When** the BFF maps the result
**Then** the exact support-safe rejection or `already applied` state appears with an appropriate current-state/alternate-path recovery and the original evidence remains unchanged
**And** no rejection/NoOp is styled or announced as a completed correction.

**Given** the forward command is accepted
**When** status polling or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while one authoritative tenant projection refresh is scheduled for that correction refresh cycle
**And** command status, SignalR, correction intent, or optimistic membership changes cannot confirm recovery.

**Given** a correction status refresh requires projection evidence
**When** the page/panel refreshes current state
**Then** exactly one authoritative refreshed tenant projection snapshot is reused for conflict evaluation, expected-postcondition confirmation, and subsequent proof-search eligibility in that cycle
**And** no parent-callback-plus-second-direct-query duplication occurs and deduplication never weakens freshness, failure, or unable-to-verify behavior.

**Given** authoritative tenant projection is re-queried after submission
**When** correction reconciliation evaluates the result
**Then** add/restore confirms only when the target has the explicit intended role, role correction confirms only when the target's role matches, and both require projection-version advancement or safe command-specific audit provenance beyond the pre-submit baseline
**And** a pre-existing intended state becomes `already applied`, unrelated projection changes cannot confirm, and missing provenance becomes `unable to verify`.

**Given** projection confirmation occurs before corrective audit evidence
**When** lifecycle feedback renders
**Then** the correction remains projection-confirmed with `audit pending`, `audit delayed`, `audit unavailable`, or `missing implementation support` shown separately as applicable
**And** the original event remains immutable/visible and audit delay cannot retroactively turn projection truth into failure or full proof.

**Given** the existing authorized tenant-audit path returns a potential corrective row
**When** proof association is evaluated
**Then** the row must match the correction attempt through safe command-specific provenance plus expected event, tenant, target, and post-submit baseline constraints
**And** matching only target, role, event type, timestamp proximity, list position, or unrelated projection activity is insufficient.

**Given** deterministic corrective audit association is proven
**When** the original or corrective receipt is viewed
**Then** the BFF assembles a paired support-safe proof view exposing bidirectional navigation between original and corrective audit references with absolute timestamps and projection markers
**And** the UI link does not mutate either audit record and uses only redacted structured narrative/approved command-audit references.

**Given** deterministic association cannot be re-derived from existing authorized evidence
**When** proof link availability is evaluated
**Then** the flow shows the actual pending, delayed, unavailable, or missing-support state with retry, inspect-audit, continue-read-only, or escalation recovery
**And** it never persists or fabricates a bidirectional relationship from in-memory target/time coincidence alone.

**Given** correction state survives refresh, rerender, or circuit reconnect
**When** the panel is reconstructed
**Then** support-safe original reference, preview baseline, explicit role, attempt identity, aggregate lock, last-confirmed projection, lifecycle, and proven link state are restored without rearming a terminal submit
**And** raw tracking identifiers, payloads, narrative, tokens, claims, ETags, cursors, metadata, or stack traces are not rendered, copied, announced, logged, or serialized into unsafe component output.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** preview, confirmation, lifecycle, proof states, links, and recovery render
**Then** supported layouts preserve all ten preview items, original evidence access, focus trap/return, lifecycle-region terminal focus, no-color-only meaning, absolute timestamps, and dedicated live-region intent while mobile/unsafe widths fail closed visibly
**And** progress/confirmation is polite while conflicts, rejection, failure, degraded, and unable-to-verify are appropriately assertive.

**Given** English and French cultures
**When** preview, role choice, consequences, conflicts, confirmation, lifecycle, proof link/state, absolute timestamps, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify preview, all ten items, role, confirm/cancel, lock, lifecycle, original/corrective links, audit state, and recoveries without depending on identity text or color.

**Given** historical Story 5.6 evidence plus former pre-restructure Story 5.8 evidence now folded into current Story 5.6
**When** this corrected Story 5.6 contract is verified
**Then** the existing preview/confirmation snapshot, membership gateway reuse, projection truth gate, proof-link UI, single-refresh provider, focus handling, localization, and tests are retained where they satisfy the current contract
**And** historical completion does not waive complete preview, provenance-qualified confirmation/linking, terminal-state reconnect safety, support-safety, accessibility, or current evidence requirements.

**Given** the completed tenant correction slice
**When** focused preview-completeness, current-state conflict, add/role selection, already-applied/rejection, idempotency, aggregate-lock, single authoritative refresh, projection-provenance, deterministic proof association, bidirectional receipt navigation, reconnect, immutable-history, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** eligible correction, safe refusal, duplicate, degraded, unconfirmable, audit-delayed, and linked-proof scenarios pass with exact commands/results recorded
**And** no test accepts stale history, partial preview, command acceptance, optimistic state, duplicate projection queries, target/time coincidence, or in-memory-only association as completed linked correction proof.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-5-6-preview-confirm-and-link-a-tenant-correction-3.md)

## Prior builds

### spec-5-6-preview-confirm-and-link-a-tenant-correction-2.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-6-preview-confirm-and-link-a-tenant-correction-2.md)

### spec-5-6-preview-confirm-and-link-a-tenant-correction.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-6-preview-confirm-and-link-a-tenant-correction.md)

### 5-6-preview-and-confirm-correction-with-linked-proof.md

[Full prior build, review, and implementation history](../../../archive-v6/5-6-preview-and-confirm-correction-with-linked-proof.md)

## Acceptance Criteria

1. Given a correction flow has been started from audit evidence, when the correction preview opens, then the UI shows original evidence reference, current projection state, intended forward command, known consequences, known unknowns, audit/evidence expectation, and recovery path, and submission is blocked if any required preview item is unavailable.
2. Given current projection state conflicts with the original evidence or intended correction, when preview data is evaluated, then the UI shows the conflict with localized safe text and unavailable or warning state as appropriate, and it does not submit a stale correction based only on historical evidence.
3. Given the user confirms an eligible tenant-domain correction, when the command is submitted, then the reusable command gateway sends the forward command through the existing command endpoint, enforces one-at-a-time locking, tracks status and SignalR nudges, and re-queries the authoritative projection, and correction success is shown only after projection confirmation.
4. Given the correction is accepted, pending, rejected, failed, degraded, unable to verify, audit pending, delayed, unavailable, or missing support, when the lifecycle and evidence surfaces render, then each state remains distinct and accessible, and the UI never rewrites, deletes, hides, or relabels the original event as undone.
5. Given correction proof becomes available, when the user views the original or corrective receipt, then both records are linked with support-safe references and absolute timestamps, and the link uses structured narrative metadata and command/audit references rather than raw payloads.
6. Given the correction flow completes, fails, or is cancelled, when focus and feedback are handled, then focus returns to the launching receipt or audit row, live-region politeness matches state severity, and copy remains support-safe, and stable selectors such as `data-testid="tenants-correction-preview"` and `data-testid="tenants-correction-proof-link"` are present.
7. Given this story is complete, when verification is run, then unit/component tests cover preview completeness, current-state conflict blocking, forward command submission, projection-confirmed correction, rejection/unknown/audit-unavailable states, original/corrective record linking, and no history rewrite.
8. Given accessibility or E2E verification is run, then destructive/corrective confirmation focus behavior, keyboard complete-or-exit, live-region politeness, forced-colors status rendering, support-safe proof links, and stable selectors are verified.
