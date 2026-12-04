---
ticket: 4
status: done
type: bugfix
migrated_from: _bmad-output/implementation-artifacts/spec-5-4-understand-audit-availability-and-recovery-6.md
baseline_revision: 73a5e61a1973eea40d4b70eac44c1d1202f98cdb
title: 'Close Story 5.4 audit state review findings'
created: '2026-10-01'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: 73a5e61a1973eea40d4b70eac44c1d1202f98cdb
context:
  - _bmad-output/initiative-tenants/archive-v6/epic-5-context.md
  - _bmad-output/initiative-tenants/archive-v6/spec-5-4-understand-audit-availability-and-recovery.md
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 5.4 Review 6 leaves four audit-state derivation patches open. Lifecycle and configuration snapshots retain misleading audit states after readable status recovery or failed reads, collapse missing event-count evidence into runtime unavailability, and retain pending or delayed audit after a rejected configuration removal.

**Approach:** Route the affected audit assignments through the existing canonical helpers, keeping command lifecycle, stored-event evidence, projection confirmation, attempt ownership, and recovery behavior intact. Pin the distinctions with focused snapshot regressions: a pending lookup keeps the audit state; a retryable failed lookup becomes unavailable; a readable Received/Processing clears earlier uncertainty when no events were stored; a zero-event completion implies no audit unless earlier events exist; a missing count stays audit-pending; and rejection implies audit not started even when the command's stronger lifecycle evidence is retained. Close the parent spec's four Review 6 patches with current verification evidence.

</frozen-after-approval>

## Implementation Notes

- Investigation: all four Review 6 findings are present. The work changes audit assignments in `TenantLifecycleCommandSnapshot.ApplyStatus` within `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs` and in `TenantSetConfigurationCommandSnapshot.ApplyStatus` / `TenantRemoveConfigurationCommandSnapshot.ApplyStatus`, with regressions in their three `tests/Hexalith.Tenants.UI.Tests/State/*CommandSnapshotTests.cs` files. Reuse `TenantCommandAuditStates.FromStatusLookup` and `FromCommandStatus`; do not change either helper.
- Planning facts: no unresolved intent gaps or irreversible operations; three existing reducer files plus their three existing test files, the parent review record, this follow-up spec, and sprint tracking. No new public API or dependency changes.
- Existing tests require command lifecycle to stay unable-to-verify for missing/invalid event counts where it does today, and removal to preserve projection-pending/degraded lifecycle after a delayed rejection. Correct only their independent audit dimension.
- The already-running Aspire topology was inspected before editing; the Tenants backend reports Running/Healthy. This change does not require AppHost edits.
- Implemented the four audit-state fixes through the existing helpers. Both configuration reducers also recompute audit on their guarded Received/Processing arms, allowing readable status to recover after a failed lookup without changing stronger command lifecycle evidence.
- Added 41 snapshot regression cases across the three snapshot test files, and corrected the two lifecycle/removal rows plus the comment in `TenantCommandAuditStatesTests.A_completed_status_with_zero_events_never_claims_a_pending_audit_record`. Existing source line endings are preserved.
- Regression evidence before reducer edits: Debug build succeeded with zero warnings/errors; the four-class run found 29 failures out of 291 tests, all on the targeted audit mismatches. After the reducer edits, the same 291 tests pass with zero failed/skipped.
- Build: `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Debug -p:UseNuGetDeps=false --no-restore -m:1` passed with zero warnings/errors. The initial baseline build used the same command without `--no-restore` and also passed. Debug uses available Hexalith source project references.
- Focused tests: `tests/Hexalith.Tenants.UI.Tests/bin/Debug/net10.0/Hexalith.Tenants.UI.Tests -noLogo -class '*TenantLifecycleCommandSnapshotTests' -class '*TenantSetConfigurationCommandSnapshotTests' -class '*TenantRemoveConfigurationCommandSnapshotTests' -class '*TenantCommandAuditStatesTests'` passed 291/291.
- Full UI suite: `dotnet test --project tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Debug -p:UseNuGetDeps=false --no-build --no-restore` passed 3659/3659, zero failed/skipped. The parent spec's four Review 6 patches are closed, and the parent and legacy story now await review.
- Review amendments: expanded both configuration readable-recovery theories to Accepted, ProjectionPending, and Degraded, each with and without earlier stored events where applicable. Twelve additional rows bring the new regression count to 53. All newly added public test methods use PascalCase and have XML summaries and parameter documentation.
- Completion policy is unchanged: the existing canonical helper maps every readable Completed status except zero-without-earlier-events to AuditPending, including a null or malformed negative count. Those counts never establish HasCommandEventEvidence; the existing fail-closed command-verification branches remain intact. Review 6 explicitly requests the helper result. Review 5's stopped-tracking exception is specifically the terminal Lifecycle ProjectionUnverified path, which is unchanged. The Lifecycle panel cannot requery a terminal missing-count attempt but still offers its authorized Inspect audit navigation; no receipt or projection confirmation is fabricated.

- Final verification after review amendments: the Debug/source-reference build above passed with zero warnings/errors; the same focused four-class command passed 303/303; the full UI command passed 3671/3671, zero failed/skipped, in 45.954 seconds. No new deferred work remains from this review.
- Tracking: this follow-up is done; the parent spec is in-review, the legacy story is review, and sprint-status marks `5-4-understand-audit-availability-and-recovery` review. The existing last_updated date is 10-01-2026.
- Commit-message validation: `./node_modules/.bin/commitlint --edit /tmp/tenants-story-5-4-commit-message.txt --verbose` exited 0 using the owning repository's installed, lockfile-pinned CLI and `commitlint.config.mjs`. The exact full candidate below produced `found 0 problems, 0 warnings`; the successful output is preserved in `/tmp/tenants-story-5-4-commitlint.log`.

```text
fix(audit): align lifecycle and configuration audit states

Close Story 5.4 Review 6 findings without changing command lifecycle safeguards.
Add 53 regression cases and record focused and full UI verification.
```

## Review Triage Log

- BH1 — false as a regression defect: terminal Lifecycle Completed(null/-1) does keep AuditPending without automatic reconciliation, as Review 6 explicitly requires while preserving command lifecycle. The user-recorded Review 5 exception is limited to terminal ProjectionUnverified. Applying AfterTrackingEnds to Completed would introduce a second exception and contradict the current completion mapping. The lifecycle flow still supplies authorized Inspect audit navigation. The observation is recorded in Implementation Notes, including the absence of in-panel requery.
- BH2 — medium, patched: the first recovery theories exercised only ProjectionPending and left the changed configuration Degraded guards unpinned. Both theories now cover Received/Processing after PublishFailed and a failed lookup, with and without prior stored-event evidence, as well as the Accepted/ProjectionPending cases.
- BH3 — low, patched: new public test methods used underscore names contrary to the Hexalith baseline. Renamed all new methods to PascalCase.
- BH4 — low, patched: new public test methods lacked required XML documentation. Added summaries and parameter documentation to every newly introduced method.
- BH5 — false as unfinished work: sprint-status synchronization is the prescribed post-review finalization step; it had not run when the reviewer inspected the tree. The final story status is review and last_updated remains the current date.
- BH6 — false as unfinished work: the follow-up spec remains in-progress until this review's findings are classified, then the workflow marks it done. The parent story remains in-review for the later full-story review.
- BH7 — false as a new policy gap: no helper or negative-count policy changed. The intent requires the existing canonical derivation, and its Completed fallback already covers negative counts; command verification still fails closed where it did before. Implementation Notes explicitly record that distinction. No frozen intent amendment is needed.


## Accepted scope from the v6 epic

As an authorized user,
I want incomplete or unavailable audit evidence states to be explicit,
So that I know whether to wait, retry, inspect audit, continue read-only, or escalate without mistaking uncertainty for proof.

**Acceptance Criteria:**

**Given** audit evidence is not available as a complete authorized receipt
**When** its availability is evaluated
**Then** the typed model distinguishes `audit pending`, `audit delayed`, `audit unavailable`, and `missing implementation support`
**And** `audit available` remains a separate proven state while none of the four incomplete/unavailable states receives success styling, copy, announcement, or correction eligibility.

**Given** evidence is expected but has not arrived
**When** `audit pending` renders
**Then** the surface explains that proof is still expected and offers `wait`, refresh/status retry, or `inspect audit` when an authorized scoped path exists
**And** routine pending updates use polite announcement intent without claiming delay, failure, or proof.

**Given** the evidence capability exists but is taking longer than its defined state transition permits
**When** `audit delayed` renders
**Then** the surface explains the delay and offers `wait`, retry status/refresh, `inspect audit`, or `escalate` with a support-safe reference as appropriate
**And** delay is distinct from an unavailable path, missing implementation, projection lag, or command failure.

**Given** the authorized evidence path exists but is currently inaccessible or fails
**When** `audit unavailable` renders
**Then** the surface explains the runtime unavailability and offers retry, `continue read-only`, `inspect audit` when another authorized path remains, or `escalate`
**And** it does not imply the capability is unbuilt, the underlying action failed, or evidence never will exist.

**Given** the required evidence capability is not implemented
**When** `missing implementation support` renders
**Then** the surface names the missing capability honestly and offers `continue read-only` or `escalate` with a support-safe reference
**And** it is never mapped to empty audit data, a transient error, retry-as-success, or a fabricated fallback receipt.

**Given** a command is submitted, accepted, projection-pending, projection-confirmed, rejected, failed, degraded, or unable-to-verify
**When** audit availability is derived
**Then** command lifecycle, projection truth, and audit evidence remain separate typed dimensions in state/reducers and last-confirmed receipt data remains separate from in-flight intent
**And** command status, event-count hints, projection confirmation, or SignalR cannot advance audit availability to proven.

**Given** a user invokes wait, retry/status lookup, refresh, inspect audit, continue read-only, or escalate
**When** the recovery executes
**Then** it reuses the existing authorized status/read/context path, preserves scope and return focus, and performs only the named action
**And** it does not submit a correction, redispatch the original command, edit history, add an endpoint, or use prohibited `undo`, `rollback`, or `hidden edit` language.

**Given** recovery produces new authorized audit evidence
**When** the BFF refreshes the state
**Then** transition to `audit available` occurs only from a complete redacted receipt/evidence source and preserves the absolute timestamp/projection marker of that evidence
**And** stale, partial, mismatched-scope, unauthorized, or unrelated audit rows cannot satisfy the transition.

**Given** recovery does not change the evidence state
**When** the user remains pending, delayed, unavailable, or missing-support
**Then** the current state and next valid recovery remain visible without looped success announcements, focus loss, or replacement of last-confirmed projection/receipt data
**And** repeated retry is bounded and never leaks raw diagnostics or internal identifiers.

**Given** the shared availability presentation appears in command panels, audit entry points, audit lists, receipts, or later correction surfaces
**When** it renders
**Then** all surfaces use the same typed state/recovery mapping while retaining their source-specific safe context
**And** no flow-local string or machine enum token changes canonical meaning, casing, or recovery behavior.

**Given** an unavailable or escalation message is assembled
**When** support-safe copy is produced
**Then** it includes only the minimum approved context and classifier-approved reference needed for recovery
**And** raw diagnostics, narrative/payloads, tokens, claims, internal correlations, MessageIds, ETags, cursors, metadata, stack traces, or PII are not rendered, copied, announced, logged, or serialized into component state.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** state, explanation, and recovery controls render
**Then** visible text plus icon/shape, accessible labels, focus order/return, stable dimensions, no-color-only meaning, and complete responsive context are preserved
**And** pending/delayed use polite intent while unavailable/missing-support or other blocking failures use appropriate assertive intent without repeated interruption.

**Given** English and French cultures
**When** state labels, explanations, accessible names, recovery verbs, live-region copy, and escalation text render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify availability control, typed state, each recovery, reference, and source context without depending on localized text or color.

**Given** Story 5.4 is limited to availability and recovery signaling
**When** the shared contract is applied
**Then** existing command submission, projection confirmation, consequence preview, receipt field derivation, audit paging, and aggregate locking remain unchanged except for consuming the shared typed view model
**And** correction start, correction preview/dispatch, and linked proof remain Stories 5.5–5.7.

**Given** historical Story 5.4 implementation evidence
**When** this corrected Story 5.4 contract is verified
**Then** the existing shared availability model/control, command/receipt integrations, localization, accessibility, and tests are retained where they satisfy the current contract
**And** historical completion does not waive exact state semantics, BFF evidence authority, canonical recovery, non-collapse, support-safety, or current evidence requirements.

**Given** the completed audit availability and recovery slice
**When** focused four-state, available-transition, recovery mapping, command/projection non-collapse, repeated retry, support-safe escalation, cross-surface, localization, accessibility, responsive, and E2E tests run
**Then** every state and transition exposes only valid recovery with exact evidence recorded
**And** no test accepts false success, machine-token leakage, command/projection state as audit proof, missing support as runtime error, or an unavailable state as a correction-ready receipt.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery-6.md)

## Prior builds

### spec-5-4-understand-audit-availability-and-recovery-5.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery-5.md)

### spec-5-4-understand-audit-availability-and-recovery-4.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery-4.md)

### spec-5-4-understand-audit-availability-and-recovery-3.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery-3.md)

### spec-5-4-understand-audit-availability-and-recovery-2.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery-2.md)

### spec-5-4-understand-audit-availability-and-recovery.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-4-understand-audit-availability-and-recovery.md)

### 5-4-audit-availability-state-recovery.md

[Full prior build, review, and implementation history](../../../archive-v6/5-4-audit-availability-state-recovery.md)

## Acceptance Criteria

1. Given command or audit evidence is not immediately available, when the UI evaluates the evidence state, then it distinguishes `audit pending`, `audit delayed`, `audit unavailable`, and `missing implementation support`, and none of those states is shown as Success.
2. Given audit is pending or delayed, when the user sees the evidence state, then the UI provides appropriate wait, retry, or inspect-audit actions based on the state, and live-region announcements remain polite unless the state blocks, fails, or becomes unable to verify.
3. Given audit is unavailable or implementation support is missing, when the state renders, then the UI offers continue-read-only or escalate paths with localized support-safe copy, and raw diagnostics, stack traces, internal correlation ids, payloads, tokens, or PII are not exposed.
4. Given evidence state changes after refresh, command lifecycle update, or projection re-query, when the state transitions, then audit availability, command acceptance, and projection confirmation remain separate tokens in state and reducers, and in-flight intent never overwrites last-confirmed projection or receipt data.
5. Given an audit availability control appears in list, detail, command lifecycle, receipt, or correction surfaces, when keyboard or screen-reader users operate it, then the control has visible text, icon, accessible label, focus behavior, forced-colors-safe status, and stable selectors such as `data-testid="tenants-audit-availability"`, and recovery verbs use the canonical vocabulary and casing.
6. Given this story is complete, when verification is run, then unit/component tests cover all audit availability tokens, state transitions, recovery verb mapping, support-safe unavailable copy, non-collapse with command lifecycle states, and selector stability.
7. Given accessibility or E2E verification is run, then keyboard recovery actions, focus return, live-region politeness, forced-colors status rendering, and no false Success are verified.

### Acceptance Criteria audit

- **AC1 (four distinct non-success states):** Met. `TenantAuditAvailability.FromCommandAuditState` maps `AuditPending/AuditDelayed/AuditUnavailable/MissingSupport` to distinct states; `NotStarted` and any "available" case render nothing; `IsAuditAvailable` is always false; component asserts no "Success" copy.
- **AC2 (pending/delayed wait/retry/inspect + polite):** Met. Pending → Wait/Refresh/InspectAudit (polite); Delayed → Refresh/InspectAudit (polite). This also corrects the Story 5.3 receipt behavior where pending/delayed were assertive.
- **AC3 (unavailable/missing-support continue-read-only/escalate + support-safe):** Met. Unavailable → ContinueReadOnly/Refresh/Escalate (assertive); MissingSupport → ContinueReadOnly/Escalate (assertive). Reason copy is localized EN/FR and contains no diagnostics/tokens/PII (guarded by composition test).
- **AC4 (separate tokens, no collapse):** Met. Audit availability is derived from the separate `TenantCommandAuditState` field; command lifecycle and projection freshness remain independent. `Projection_evidence_confirms_without_exposing_internal_correlation_id` proves a Confirmed command can still show audit pending (non-collapse).
- **AC5 (control surfaces, a11y, selectors, canonical verbs):** Met. Visible text + non-color glyph + `aria-label` + `data-testid="tenants-audit-availability"` + focus-visible/forced-colors CSS; recovery verbs use canonical wording/casing; no `undo`/`rollback`/`hidden edit`.
- **AC6 (unit/component coverage):** Met. `TenantAuditAvailabilityTests` (all tokens + verbs + NotStarted), `AuditAvailabilityStateTests`, receipt/flow tests, EN/FR parity + no-machine-token guard.
- **AC7 (a11y/E2E behaviors):** Met. Native keyboard buttons, focus-return via `OnClose`, live-region politeness per state, forced-colors/reduced-motion CSS, no false Success.

### Findings

- **[Medium → Fixed] File List incomplete.** `tests/test-summary.md` was modified (Story 5.4 evidence addendum) but omitted from the Dev Agent Record File List. Added during review.
- **[Low → Accept, by design] Command-flow `InspectAudit` entry point only renders for Pending/Delayed.** For `AuditUnavailable`/`MissingSupport` the shared control intentionally offers ContinueReadOnly/Refresh/Escalate instead of inspect-audit (nothing to inspect), so the wrapped `AuditEvidenceEntryPoint` is not shown in those two states. Consistent with the recovery-verb design and covered by passing tests; no change made.
- **[Low → Accept] Receipt nests an `aria-live` availability section inside the `aria-live` receipt region.** Politeness matches between inner/outer per state, so screen readers attribute inner-content changes to the innermost region; not a double-announcement defect. Behavior is encoded by the updated receipt tests; no change made.

### Notes

- `_bmad-output/story-automator/orchestration-1-20260605-153745.md` remains dirty as expected (pre-existing, unrelated) and was not touched, per the story's Previous Story Intelligence.

### Review Findings

- [x] [Review][Patch] Finalize refresh gating and retry bookkeeping atomically on the renderer dispatcher [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:299]
- [x] [Review][Patch] Treat renderer teardown as non-fatal during refresh completion and focus hand-off [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:220]
- [x] [Review][Patch] Give both recovery-action stacks a semantic group role so their accessible names are exposed [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:51]
- [x] [Review][Patch] Repair the unsafe-summary test fixture so it reaches localized-template validation [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:651]
- [x] [Review][Patch] Cover unknown and category-mismatched audit outcomes through receipt derivation and downstream availability [tests/Hexalith.Tenants.UI.Tests/State/TenantAuditReceiptTests.cs:166]
- [x] [Review][Patch] Cover receipt-local recovery routing and callbacks for every non-shared receipt state [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:624]
- [x] [Review][Defer] Confirm that the first mounted availability state is announced by assistive technology [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:7] — deferred: unverified and medium if true; an NVDA/VoiceOver browser check of `NotStarted` to `Pending` or `Unavailable` is needed to determine whether inserting the live region with its first content is announced.
- [x] [Review][Defer] Decide whether `TenantAuditReceipt.FromEntry` should accept authoritative lifecycle/provenance or be removed [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditReceipt.cs:40] — deferred: pre-existing to the current Story 5.4 refinement; `TenantAuditRow.FromEntry` defaults lifecycle and provenance to `Unknown`, so this factory cannot produce `Ready`, and resolving that requires an API/authority decision.

#### Rejected

- [Rejected][low] Retry budget is keyed only to availability state — the approved contract defines the bound by unchanged state; carrying it across a rare same-state hand-off is low impact, while an evidence identity would add API/remount complexity.
- [Rejected][low] Refresh has no separate busy announcement — the approved interaction ignores merged clicks while the host refresh owns progress; adding a second progress state is not warranted for this low-impact case.
- [Rejected][false] Close can render without a callback — every production `AuditEvidenceReceipt` call site supplies `OnClose`; only isolated test renders omit it.
- [Rejected][false] Start correction can render without a callback — the only production call site that supplies a correction intent also supplies `OnStartCorrection`; the other receipt host supplies no intent.
- [Rejected][false] Receipt heading IDs collide — each production surface renders at most one receipt instance, and the two hosts are on distinct pages/flows.
- [Rejected][false] Full receipt copy omits a proven command reference — no production receipt currently carries a non-null authoritative command reference; the former caller-controlled hint was intentionally removed as uncorrelated evidence.
- [Rejected][false] Non-zero timestamp offsets are valid Ready evidence — the current receipt proof contract deliberately requires UTC input and has a focused test pinning non-UTC offsets to `Partial`.
- [Rejected][false] Culture-specific calendars corrupt UTC labels — the application supports only `en` and `fr`, both Gregorian for this fixed format.
- [Rejected][false] Receipt scope can disagree with tenant identity — the sole production row mapper derives both fields from the same authorized `TenantId`.
- [Rejected][false] Receipt target can disagree with typed narrative — the sole production row mapper derives the target directly from that sanitized narrative and no production caller constructs rows independently.
- [Rejected][false] Removed receipt members break consumers — the UI project is not a published package, and all in-repository callers compile against the current surface.
- [Rejected][low] A new same-state receipt inherits the retry count — duplicate of the state-scoped retry-budget concern; the rare impact does not justify adding identity state to the shared component.
- [Rejected][low] A never-completing host refresh strands the control — production refresh paths own their network/deadline policy; imposing a second generic timeout would add conflicting cancellation semantics.
- [Rejected][false] Close without a delegate is an enabled no-op — duplicate; all production hosts provide the delegate.
- [Rejected][false] Correction without a delegate is an enabled no-op — duplicate; the production correction host always provides the delegate.
- [Rejected][false] Empty, filtered-empty, or unknown surfaces can certify a row — valid production snapshots cannot pair an empty surface with a row, and unknown enum values are not externally deserialized here.
- [Rejected][false] An unknown command-audit enum becomes Ready — the enum is internal typed state, not untrusted input, and no current path can create an unknown value.
- [Rejected][false] A mismatched narrative target can be Ready — duplicate; production mapping derives both together.
- [Rejected][false] Receipt rendering loses target-type safety — production receipts receive a target already sanitized under its typed narrative policy before the component's defensive display check.
- [Rejected][false] Correction reasons can expose raw localization keys — every current enum member has EN/FR resources and unknown enum values cannot arise from the typed correction evaluator.
- [Rejected][false] Support-safe command references were improperly dropped — the current approved receipt contract forbids placing a caller-supplied command hint into proof without an authoritative row-to-command link.
- [Rejected][false] Story 5.4 implements correction start — Git attribution shows the correction block was introduced by the distinct `feat(story-5.5)` commit `eeb0a49d`, not Story 5.4.
- [Rejected][false] Pending and delayed must render a Wait button — the approved Story 5.4 refinement explicitly removed the no-op Wait action and conveys waiting through state/explanation text.
- [Rejected][medium] The story's recorded `baseline_commit` is invalid — `validate-story-gitlinks.py` fails because `a5ca6e3f…` is not a commit; the unambiguous parent is `a5ca6e38…`, but the workflow rejects findings whose only fix edits the spec under review.

### Review Findings (2026-09-30 re-review of `d728ff46..82b13514`)

Scope: the post-review hardening commit `82b13514` against `spec-5-4-understand-audit-availability-and-recovery-2.md`. Layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor; none failed. Baseline evidence on a clean tree at `82b13514`: a `--no-incremental` Release UI-test build had 0 warnings and 0 errors, and the suite passed 3,570/3,570. Mutation evidence, with each mutation restored and the build redone with `--no-incremental` afterwards:
- Reverting the refresh region to `d728ff46`, dropping the refresh `when (_disposed)` filters, or moving the gate reset off the dispatcher each still passes all 55 `AuditAvailabilityStateTests`.
- Deleting the template `IsSafe` check still passes `Receipt_component_rejects_an_unsafe_localized_summary`.
- Ignoring the outcome category fails 2 of 3 rows of the new outcome theory.
- Making the focus catches unconditional fails `Live_focus_handoff_does_not_hide_non_teardown_failures`.

- [x] [Review][Patch] Make the refresh-teardown test fault the host refresh after disposal. It currently passes on the pre-patch code, so the six new refresh/finalize catches are unproven [tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:349]
- [x] [Review][Patch] Pin the live-failure path of the refresh `when (_disposed)` filters and of the focus `ObjectDisposedException`/`TaskCanceledException` filters. A live host refresh that faults must surface, count no retry, and leave Refresh re-invocable [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:312]
- [x] [Review][Patch] Add a test that distinguishes the atomic dispatcher finalization from the old off-dispatcher gate reset. Hold the dispatcher, release the host task, click again, and assert one host call and one counted retry [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditAvailabilityState.razor:340]
- [x] [Review][Patch] Isolate the template safety check in the unsafe-summary test (`"Actor: Bearer {actor} | …"` keeps the label structure) and add a positive control. `DirectReceipt(Ready)` with the default template must render exactly one copy button [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:214]
- [x] [Review][Patch] Restore the accents in the now-announced French receipt group name: `Actions de reprise du reçu d’audit` [src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx:3257]
- [x] [Review][Patch] Mirror `role="group"` in the browser-harness availability fixture and pin `role` in the fixture-parity test [tests/Hexalith.Tenants.UI.Tests/Browser/tenants-focus-browser-validation.html:51]
- [x] [Review][Patch] Bound the refresh-teardown test's final await with a timeout, so a regression fails the test instead of hanging the run [tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:368]
- [x] [Review][Patch] Assert that no receipt action group renders when a state has no actions, such as Loading [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:681]
- [x] [Review][Defer] The legacy story's `baseline_commit` is not a commit, so the gitlink guard fails on this artifact, and the 2026-09-30 note that the story guard "reported no pointer changes" overstates it [_bmad-output/initiative-tenants/archive-v6/5-4-audit-availability-state-recovery.md:3] — deferred: the fix edits this story's frontmatter and needs an owner decision. `a5ca6e3f…` does not resolve. The intended `a5ca6e38` (Story 5.3, 2026-06-06) predates the `references/` layout, so correcting it gives 7 "absent at baseline" failures. The PASS came from `spec-…-2.md` (`d728ff46`), and the primary spec's range (`55f3dc63..HEAD`) passes with all three bumps declared.
- [x] [Review][Defer] The legacy story record is stale in several places [_bmad-output/initiative-tenants/archive-v6/5-4-audit-availability-state-recovery.md:211] — deferred: the fix edits this story artifact's historical sections.
  - The "Senior Developer Review (AI)" header still reads "Outcome: Approve (status → done)" while Status is `review`.
  - The file:line anchors on the ticked 2026-09-30 patches are stale: `role="group"` is at `:56`, not `:51`, and the refresh logic spans `:287-376`, not `:299`.
  - There are no 2026-09-30 Debug Log References with exact commands.
  - The "three mutation rejections" are never named.

#### Rejected (2026-09-30 re-review)

- [Rejected][low] Refresh reads `AuditAuthorityRefresh`, `OwnerRefreshIncludesAuditAuthority`, and the host version probe off the dispatcher after `ConfigureAwait(false)`. This predates the diff (the lines are unchanged), and a harmful race needs a host re-render that reassigns a stable cascading delegate mid-refresh. The fix restructures the refresh continuation.
- [Rejected][false] The `TaskCanceledException` catches are no-ops, miss `OperationCanceledException`, and could let cancellation crash the circuit. The renderer's error-handled task wrapper ignores canceled tasks for both event handlers and after-render, so no bad outcome occurs.
- [Rejected][false] Delegate-absent receipt routing is untested, so Unauthorized could offer Refresh. Both production hosts wire `OnClose` (`RemoveTenantMemberFlow.razor:191`, `TenantAuditPage.razor:273`), so that fallthrough is unreachable. The reachable delegate-absent branch (Ready without inspect) is pinned by `RemoveTenantMemberFlowTests.Confirmed_removal_with_matching_audit_row_renders_wp2a_receipt`: a mutation letting Ready fall through failed exactly that test.
- [Rejected][false] The unknown-outcome theory is too thin. A mutation that ignored the category failed 2 of its 3 rows, and `IsKnownOutcome` is an ordinal exact-match switch, so case and whitespace variants already hit `_ => false`.
- [Rejected][false] The reflection-based focus teardown tests are unrealistic and fragile. They exercise the same filtered catches as the real race, removing the containment fails all 3 disposed rows, and a member rename fails loudly rather than passing vacuously.
- [Rejected][false] Stale follow-up spec bookkeeping (`review_loop_iteration: 0`, the AppHost health note). The only fix edits the spec under review.
- [Rejected][low] A host that unmounts the control during its own refresh and then throws a real `ObjectDisposedException`/`InvalidOperationException` has that exception swallowed, because `_disposed` is a lifetime proxy, not the exception's origin. This needs a host defect after the same refresh removed the control, and the fix splits host-task awaiting from dispatch awaiting.
- [Rejected][false] A live focus `TaskCanceledException` (JS interop timeout) ends the circuit. A canceled after-render task is non-fatal to the renderer.
- [Rejected][false] A concurrent session mutated `AuditAvailabilityState.razor` around 14:58. Those edits were this review's own mutation runs. They were restored, the tree is clean at `82b13514`, and the binaries were rebuilt with `--no-incremental`.

### Review Findings (2026-09-30 re-review 2 of `55fc6f91..a4a1ce13`)

Scope: the verification-gap closure commit `6a608e73` (merged as `a4a1ce13`, PR #49) against `spec-5-4-understand-audit-availability-and-recovery-3.md`. Layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor; none failed. All eight 2026-09-30 re-review patches are implemented, and neither `AuditAvailabilityState.razor` nor `AuditEvidenceReceipt.razor` changed. Independent evidence on a clean tree at `a4a1ce13`:
- **Build:** `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj -c Debug -m:1 --no-incremental -p:UseHexalithProjectReferences=true` gave 0 warnings and 0 errors.
- **Full suite:** the maintained MTP run passed 3,585 of 3,586. The only failure was a `WaitForAssertion` timeout in `TenantDetailSurfaceTests.Detail_lifecycle_actions_fail_closed_while_authorization_is_pending`, which is not in the diff and passes 3 of 3 runs on its own.
- **Changed classes:** `AuditAvailabilityStateTests`, `AuditEvidenceReceiptTests`, `TenantListSurfaceTests` and `GeneratedTenantsSurfaceTests` passed 263 of 263, five times in a row.
- **Mutations:** each file was restored and rebuilt with `--no-incremental` afterwards.
  - Deleting the whole-template `IsSafe` condition fails `Receipt_component_checks_template_safety_across_summary_segments`, while `Receipt_component_rejects_an_unsafe_localized_summary` still passes.
  - Moving `_refreshInFlight = false` before the finalization dispatch fails `Dispatcher_finalization_keeps_the_gate_closed_until_the_retry_is_counted`, because the host is called twice.
- **CI:** PR #49 was merged with `ci / build-and-test` and `validate-remove-focus-in-chromium` red, so no Tenants test tier ran in CI. The verification report doesn't mention CI.

- [x] [Review][Patch] Pin the sort direction and column for a non-empty ascending sort event, including the Status column. Dropping the `Ascending` read still passes the suite, because only descending and empty sorts reach `OnTenantSortChanged` [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:1656] — closed 2026-10-01: both real grid ascending events assert column/direction, canonical URL, and cursor/history reset; both reject the descending-only mutation.
- [x] [Review][Patch] Drive the successful post-disposal refresh through the real Refresh click (`ClickAsync`). Otherwise no teardown test covers click → `InvokeRecoveryAsync` → `RefreshAsync`, and the verification report's "original successful-disposal case is retained" is inaccurate [tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:388] — closed 2026-10-01: real Refresh click with bounded host completion after disposal and zero counted retries; historical report wording corrected.
- [x] [Review][Patch] Correct the `aria-rowcount` rationale here and in the verification report (line 42). `5.0.0-rc.5-26219.1` and `5.0.0` both render `TotalItemCount + 1`. What changed is that the item count is filled in by the time bUnit asserts, so the old `"1"` meant zero counted rows [tests/Hexalith.Tenants.UI.Tests/GeneratedTenantsSurfaceTests.cs:170] — closed 2026-10-01: test comment, File List, Change Log, and report now describe populated item-count timing.
- [x] [Review][Patch] In the finalization theory, assert exception identity (`ShouldBeSameAs`), not just the type, for the live `ObjectDisposedException` and `InvalidOperationException` rows, as the verification report says it does [tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:440] — closed 2026-10-01: non-cancellation rows assert identity; cancellation keeps exact-type verification.
- [x] [Review][Patch] Correct the new Change Log entry. It says "six mutation", while the Completion Notes and verification report record nine, and it leaves out the final 3,586/3,586 run [_bmad-output/initiative-tenants/archive-v6/5-4-audit-availability-state-recovery.md:210] — closed 2026-10-01: the historical entry records nine mutations and 3,586/3,586; today's 3,588/3,588 run is recorded separately.
- [x] [Review][Defer] CI has not run the Tenants test tiers since at least 2026-09-29. `ci / build-and-test` fails at "Validate package consumer references" because the `Hexalith.Tenants.Server` nupkg dependency boundary includes `Hexalith.EventStore.ServiceDefaults`, so Tier 1 and Tier 2 report no counts. PR #49 was merged red (runs `36747901026` and `36747920099`) [src/Hexalith.Tenants.Server/Hexalith.Tenants.Server.csproj:6] — deferred: pre-existing (first failed in run `36590317356` at `e077e65e`); the cause is the source-referenced `Hexalith.EventStore.Server` graph at the bumped EventStore gitlink, not this diff
- [x] [Review][Defer] `validate-remove-focus-in-chromium` aborts in CI (Chrome 153 core dump, exit 134) on every `main` push since at least 2026-09-29; it last passed on 2026-09-22 [tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh:200] — deferred: pre-existing. Local Chrome 154 passes. A runner sandbox restriction is suspected but unverified; settle it by capturing the `.stderr` output in the workflow
- [x] [Review][Defer] The browser harness hardcodes `obj/Release` scoped-CSS inputs. Local Debug-only verification therefore needs an uncommitted `/tmp` copy, and the recorded Chrome evidence can't be reproduced from the repository [tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh:8] — deferred: pre-existing harness design
- [x] [Review][Defer] Some bUnit `WaitForAssertion` checks time out under load. Two cases so far: an unnamed metadata-confirmation test during development, and `TenantDetailSurfaceTests.Detail_lifecycle_actions_fail_closed_while_authorization_is_pending` in this review's full run [tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:1924] — deferred: pre-existing; neither test is in the diff
- [x] [Review][Defer] `validate-story-gitlinks.py` still exits 1 on this legacy story, because `baseline_commit` `a5ca6e3f…` is not a commit [_bmad-output/initiative-tenants/archive-v6/5-4-audit-availability-state-recovery.md:3] — deferred: already recorded 2026-09-30. The spec-3 range (`55fc6f9..HEAD`, no pointer changes) and the primary spec range (`55f3dc6..HEAD`, 3 declared bumps) both pass

#### Rejected (2026-09-30 re-review 2)

- [Rejected][low] The Fluent UI sort migration and test updates are bundled into `fix(audit)`. They were required, because the Builds bump in `55fc6f91` moved Fluent UI to `5.0.0` and CI failed with CS1061 (run `36726541810`). The spec and File List document them, and merged history can't be relabeled.
- [Rejected][false] The unsafe-summary test does not isolate the template check. Deleting that check fails the new cross-segment test (verified by mutation); the older test is a combined rejection test, and spec-3 documents why.
- [Rejected][fix edits the spec under review] Spec-3 bookkeeping: `review_loop_iteration: 0` and the superseded 3,580/3,580 and "six" statements.
- [Rejected][false] The 2026-09-30 deferral about Debug Log References is stale. The new Debug Log entry only points to the report, so "no … Debug Log References with exact commands" still holds.
- [Rejected][false] Commitlint evidence used a `/tmp` message file. Validating the exact candidate file before committing is the prescribed flow, and CI commitlint passed on PR #49.
- [Rejected][false] The new PascalCase test names break the file's convention. The Hexalith baseline requires PascalCase test names. The unbounded await in `Disposed_focus_handoff_contains_renderer_teardown` predates this diff and is low.
- [Rejected][low] The SSR route test still asserts `aria-rowcount="1"` (`GeneratedTenantsSurfaceTests.cs:151`). This weakness predates the diff: that test never asserted data rows, and tightening it needs prerender investigation.
- [Rejected][false] A live finalization dispatcher fault closes the Refresh gate for good. That exception escapes the click handler, which ends the circuit, so no later click exists.
- [Rejected][false] The teardown exception set is too narrow. Canceled tasks don't break the renderer (already rejected in the previous re-review), and the host refresh makes gateway calls, not JS calls. More negative cases would add tests without a demonstrated bad outcome.
- [Rejected][low] The dispatcher test has no guard proving it reached the race window. It is valid on the current framework (the off-dispatcher gate-reset mutation fails it), and a framework-change guard would add more reflection.
- [Rejected][false] Reflection-string access to private members is fragile. A rename fails loudly with `NullReferenceException`, not silently; this was already rejected in the previous re-review.
- [Rejected][low] The French receipt copy still mixes accented and unaccented spellings. This predates the diff and is already tracked (DW-270, DW-306, DW-324 and the 2026-09-28 receipt entry).
- [Rejected][low] The browser fixture's French button and badge labels are hand-written and unchecked. This predates the diff; the patch only asked for group-role parity.
- [Rejected][false] `SortColumns[0]` depends on an unpinned `SortMode`. `SortMode` defaults to `Single` and is never set, so `SortColumns` holds at most one entry.
- [Rejected][low] The fault branch of `AuditAuthorityRefresh` is untested. The same `when (_disposed)` catches are already exercised through the owner-refresh faults.
