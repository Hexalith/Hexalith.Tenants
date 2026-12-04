---
ticket: 2
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-3-2-edit-tenant-metadata-with-recorded-updates.md
baseline_revision: 753f1ead9e155a0ea53009e9a9d8f9dcb3d5024a
title: 'Edit Tenant Metadata with Recorded Updates'
created: '2026-08-08'
baseline_commit: '753f1ead9e155a0ea53009e9a9d8f9dcb3d5024a'
review_loop_iteration: 2
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/epic-3-context.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Metadata edit (Story 2.5) still confirms from Name+Description match alone — including from `Accepted` — so same-value updates and ambient detail can false-confirm without projection-version or audit provenance. `UpdateTenantAsync` always mints a new messageId and in-flight resubmit returns without status refresh, unlike create/membership reconnect honesty.

**Approach:** Harden the existing Edit Metadata stack to the corrected Story 3.2 recorded-update contract: provenance-qualified confirmation (including identical submitted values), optional messageId reuse with reconnect refresh, and evidence that carries ProjectionVersion — mirroring Story 3.1 create / membership patterns without reshaping contracts.

## Boundaries & Constraints

**Always:**
- BFF egress only via `ITenantCommandGateway` → `POST /api/v1/commands` + correlation status; literal `TenantId` as AggregateId (never trim/normalize/GUID/ULID-parse).
- Domain already always emits `TenantUpdated` for successful updates (including identical Name+Description). UI must never treat same-value as NoOp, `already applied`, or unchanged-state rejection.
- `confirmed` requires submitted TenantId+Name+Description **and** projection-version advancement or safe command-specific audit provenance beyond a pre-submit baseline; confirm only from `ProjectionPending`.
- Missing qualifying provenance → `unable to verify`, not success.
- Same logical attempt reuses `messageId`/correlation; mint a new ULID only for a deliberate new attempt.
- Last-confirmed metadata stays visible and is never overwritten by in-flight intent; SignalR only nudges re-query.
- Fail closed on stale/unknown freshness, non-current projection lifecycle, disabled/unknown tenant, missing command surface, Unauthorized surface, or aggregate lock held — localized inline reason.
- Support-safe mapping; EN/FR parity; retain `tenants-edit-metadata-*` selectors.

**Ask First:**
- Adding a domain `UpdateTenantValidator` or server name/description length rules (none exist today).
- Inventing new BFF contributor/GA authorization-reflection plumbing solely for metadata (member flows still default `IsAuthorized=true`).
- Implementing deferred unsafe-viewport fail-closed in this slice.

**Never:**
- New endpoints, browser-direct backend calls, optimistic metadata overwrite, or reshaped `UpdateTenant`/`TenantUpdated` contracts.
- Confirming from acceptance, SignalR alone, metadata match without provenance, or unrelated projection churn.
- Domain same-value NoOp or UI AlreadyApplied for metadata.
- Stories 3.3–3.6 scope, hard delete, or event/projection edits.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Provenance-qualified confirm | Match + version/audit advances past baseline | `Confirmed` (+ audit-pending) | N/A |
| Match without provenance | Same Name/Description, no baseline advancement | Not `Confirmed` — pending or `unable to verify` | Refresh / continue read-only |
| Same-value recorded update | Submitted equals last-confirmed; domain emits `TenantUpdated`; provenance advances | Dispatch proceeds; confirm only with provenance | Missing provenance → UnableToVerify |
| Confirm too early | State is `Accepted` only | Confirm is a no-op until ProjectionPending | Keep polling |
| Disabled / not found / permissions | Domain rejection | Rejected + safe localized copy; last-confirmed unchanged | Mapped gateway text |
| Reconnect same attempt | In-flight / duplicate submit with tracking | RefreshStatus and/or reuse messageId; no second dispatch | Lost tracking → unable to verify |
| Whitespace name | Empty/whitespace Name | No dispatch | Field guidance |
| Command surface down | Unavailable gateway / BFF disconnected | Fail closed before dispatch | Localized unavailable reason |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs` -- `TenantUpdateMetadataCommandSnapshot` (~1041–1188); weak `ConfirmProjection` (~1159–1188) match-only + allows Accepted; add `BaselineProjectionVersion` like create (~109) / membership
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantMembershipCommandProvenance.cs` -- reuse `HasProjectionVersionAdvancement` / `HasQualifyingAuditProvenance` (do not duplicate)
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs` -- `UpdateTenantAsync` (~27–29) lacks optional `messageId` (Create/Add/Change/Remove already have it)
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs` -- `UpdateTenantAsync` (~168–196) always `NewUlid`; reuse `ResolveMessageId`; `SafeUpdateTenantRejection` (~811–835)
- `src/Hexalith.Tenants.UI/Services/Gateways/UnavailableTenantCommandGateway.cs` -- mirror optional messageId signature
- `src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor` -- submit (~419–488) in-flight silent return (~423–426); wire baseline capture + reconnect refresh like `CreateTenantFlow` / `AddTenantMemberFlow`
- `src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor` -- compose (~148–155); `GetUpdateMetadataProjectionEvidenceAsync` (~1311–1315) returns ambient Detail without version; pass/version evidence like members (`ProjectionVersion` ~188–189)
- `src/Hexalith.Tenants.Server/Aggregates/TenantAggregate.cs` -- `Handle(UpdateTenant)` (~39–54) already always-emits `TenantUpdated` (read-only unless proven defect)
- `src/Hexalith.Tenants.Contracts/Commands/UpdateTenant.cs` -- contract shape (read-only)
- Resources `TenantsResources.resx` (+ `.fr.resx`) -- extend `Tenants.EditMetadata.*` for UnableToVerify/provenance keys
- Patterns: create `ConfirmProjection` (~225–280); AddMember reconnect (~352–414); Story 3.1 `spec-3-1-create-tenant-with-projection-confirmation.md`
- Tests: `TenantUpdateMetadataCommandSnapshotTests.cs`, `EditTenantMetadataFlowTests.cs`, `TenantCommandGatewayTests.cs`; optional Server same-value always-emit assertion in `TenantAggregateTests.cs`
- Tracking: `sprint-status.yaml` → `3-2-edit-tenant-metadata-with-recorded-updates`
- Continuity: prior epic story `spec-3-1-create-tenant-with-projection-confirmation.md` (done); historical UI base `2-5-edit-tenant-metadata-with-safe-validation.md`

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs` -- capture pre-submit baseline ProjectionVersion (+ attempt start if needed); harden `TenantUpdateMetadataCommandSnapshot.ConfirmProjection` for metadata match + version/audit provenance; confirm only from ProjectionPending; missing provenance → UnableToVerify -- confirmation honesty
- [x] `src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs` (+ `TenantCommandGateway.cs`, `UnavailableTenantCommandGateway.cs`) -- optional `messageId` on `UpdateTenantAsync` via existing ResolveMessageId -- reconnect/idempotency
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor` -- capture baseline before dispatch; in-flight/same-attempt → RefreshStatus and reuse messageId; confirm with versioned evidence -- flow meets narrowed contract
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor` -- provide ProjectionVersion (and authoritative re-query if already used by sibling flows) into metadata evidence path -- evidence honesty
- [x] `src/Hexalith.Tenants.UI/Resources/TenantsResources.resx` (+ `.fr.resx`) -- EditMetadata UnableToVerify/provenance whole-strings with EN/FR parity -- support-safe copy
- [x] `tests/Hexalith.Tenants.UI.Tests/State/TenantUpdateMetadataCommandSnapshotTests.cs` (+ `EditTenantMetadataFlowTests.cs`, `TenantCommandGatewayTests.cs`; optional `TenantAggregateTests` same-value emit) -- cover I/O matrix edges -- regression net
- [x] `_bmad-output/initiative-tenants/archive-v6/sprint-status.yaml` -- move `3-2-edit-tenant-metadata-with-recorded-updates` through ready-for-dev → in-progress → review -- tracking

**Acceptance Criteria:**
- Given update reaches reconciliation, when metadata matches submitted values but provenance does not advance past baseline, then the attempt is not `Confirmed`.
- Given identical submitted Name+Description with qualifying provenance, when reconciliation runs, then the attempt may `Confirmed` and is never labeled NoOp/already-applied.
- Given state is only `Accepted`, when ConfirmProjection runs, then state does not become `Confirmed`.
- Given the same logical attempt is retried with tracking available, when submit is considered, then the original `messageId` is reused (or status refreshed) with no second dispatch.
- Given focused snapshot, gateway, and flow tests run, when verification completes, then the matrix and non-collapse invariants pass.

## Spec Change Log

## Design Notes

Reuse `TenantMembershipCommandProvenance` rather than copying opaque version comparison. Capture baseline from the detail snapshot's ProjectionVersion at RequestSent (null/whitespace baseline fails closed to UnableToVerify when match exists without advancement — same posture as change-role/remove-member). Prefer extending evidence provider to include version over inventing a new proof DTO. Deferred: unsafe-viewport fail-closed and new contributor/GA reflection plumbing (`Ask First` / `deferred-work.md` if carved later).

## Verification

**Commands:**
- `dotnet test tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --filter "FullyQualifiedName~TenantUpdateMetadataCommandSnapshotTests|FullyQualifiedName~EditTenantMetadataFlowTests|FullyQualifiedName~TenantCommandGatewayTests"` -- expected: matching tests pass (xUnit v3 executable fallback if MTP/VSTest hits)
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-edit-tenant-metadata-with-recorded-updates-plan.md --ref 91914b948290aea4b0e5feef15e4937b4c0fe20a` -- expected: exit 0; compare the preserved baseline to the Story 3.2 implementation commit so later `main` gitlink changes remain outside this story

### Review Findings

_Code review 2026-08-21 (loop 2)._ Range `8f6f8cb8..a53cb979` (the story's own implementation commit). Four layers: blind-hunter, edge-case-hunter, verification-gap, acceptance-auditor.

- [x] [Review][Patch] Spec frontmatter regresses to `status: 'done'` while `sprint-status.yaml` only reaches `review` — reproduces the exact tracking contradiction already fixed in loop 1 (see the `Tracking metadata contradicts itself` item below) [_bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-edit-tenant-metadata-with-recorded-updates-plan.md:5]
- [x] [Review][Patch] Duplicate `## Suggested Review Order` H2 heading (lines 106 and 186) with no loop/date qualifier distinguishing the two competing sections [_bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-edit-tenant-metadata-with-recorded-updates-plan.md:106]
- [x] [Review][Patch] `RefreshStatusAsync` now requests the parent projection refresh only when state settles at `ProjectionPending`, dropping the previously-unconditional callback for Failed/Rejected/Degraded outcomes (sibling `AddTenantMemberFlow` still fires unconditionally) [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:717]
- [x] [Review][Patch] `GetUpdateMetadataAuditEvidenceAsync` fetches a single 100-row audit page and never follows `NextCursor`; a tenant with more than 100 qualifying administrative events in the attempt window permanently fails closed on same-value audit confirmation instead of walking pages like the file's own GA-evidence pattern [src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor:1809]
- [x] [Review][Patch] New fail-closed reconciliation gate `ProjectionConfirmationUnavailableReason` and the `Degraded` resubmit path are untested beyond the Authorization branch — no test covers Freshness/SurfaceKind, Lifecycle, tenant Disabled/Unknown, or CommandSurface branches, and no test resubmits from `Degraded` or exercises an `AuditEvidenceProvider` exception [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:498]
- [x] [Review][Patch] Duplicate `deferred-work.md` entries: the create-command messageId defect is recorded twice with inconsistent `source_spec` path conventions (one hardcoded absolute developer path) and a missing blank-line separator [_bmad-output/initiative-tenants/deferred-work.md:29]
- [x] [Review][Patch] `ProjectionConfirmationUnavailableReason` is a deeply nested mixed ternary (6+ conditions combining `is X or Y or Z` with `||`) guarding a support-safety-critical fail-closed decision — hard to verify by inspection [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:498]

_Loop 2 patches verified: UI suite 2173/2173 green (`dotnet test tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj`); production build 0 warnings/0 errors. The audit-pagination fix preserves the pre-existing "an incomplete page never confirms, even if it already contains a match" invariant (verified against `Detail_page_does_not_confirm_identical_metadata_from_non_authoritative_audit_evidence("incomplete")`) while adding a bounded cursor-follow loop; a new test (`Detail_page_confirms_identical_metadata_from_a_qualifying_row_on_a_later_audit_page`) proves a match on a later page now confirms._

_Code review 2026-08-21 (loop 1). All 12 patch items applied. Verified: UI suite 2121/2121 green, plus
mutation-verification of the messageId gate and the causal-provenance gate (each fix confirmed to fail
when reverted). EXCEPTION: the page-level test `Detail_page_confirms_metadata_update_from_the_authoritative_proof_read`
is written but NOT yet compiled or run -- a concurrent session bumped `references/Hexalith.Builds` to
`744b282`, whose catalog pins xunit.v3 4.0.0 against xunit.v3.assert/extensibility 3.2.2, so every test
project now fails restore with NU1107. Production code still builds clean (0 warnings). Re-run
`dotnet test tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj` once that gitlink is
coherent. Not a Story 3.2 defect._

_Original review header:_ Range `753f1ead..91914b94`. Four layers: blind-hunter, edge-case-hunter, verification-gap, acceptance-auditor. Line refs are HEAD (`44362aed`); the metadata regions are byte-identical between the story commit and HEAD, so they resolve correctly._

- [x] [Review][Patch] Metadata confirmation evidence is the ambient page snapshot, not an authoritative re-query — add a `GetUpdateMetadataProjectionProofAsync` on the query gateway and use it, mirroring `GetSetConfigurationProjectionProofAsync` / `GetRemoveConfigurationProjectionProofAsync`. Resolved from [Review][Decision] on 2026-08-21: user chose to patch. [src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor:1632]

- [x] [Review][Patch] HIGH — Unconditional `messageId` reuse replays the previous attempt on a deliberate new edit (regression) [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:479]
- [x] [Review][Patch] Metadata confirmation uses the non-causal legacy provenance overload while all three membership siblings were since hardened onto the causal one [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:1243]
- [x] [Review][Patch] Stale `SafeMessageKey` survives the Rejected / PublishFailed / TimedOut / null-status / default `ApplyStatus` arms [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:1136]
- [x] [Review][Patch] In-flight-without-tracking `Blocked(...)` discards last-confirmed metadata and leaks the aggregate command-activity lease [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:456]
- [x] [Review][Patch] No page-level test drives the provenance handshake end to end; the two halves stub each other out [tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:1565]
- [x] [Review][Patch] No flow-level test observes a non-null reused `messageId` reaching the gateway — the reason the reuse regression shipped green [tests/Hexalith.Tenants.UI.Tests/Components/EditTenantMetadataFlowTests.cs:380]
- [x] [Review][Patch] Tracking metadata contradicts itself: spec frontmatter `status: 'done'` vs `sprint-status.yaml: review`; `epic-3: done` while 3-1/3-2 are `review` and 3-3..3-6 are `backlog` [_bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-edit-tenant-metadata-with-recorded-updates-plan.md:5]
- [x] [Review][Patch] `ProjectionPending` is synthesizable by `SignalRNudge`, so the new guard's comment "Only status-driven ProjectionPending (Completed/Events*) may confirm" is not enforced — latent only, as the metadata flow's nudge entry point has no callers [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:1197]
- [x] [Review][Patch] `CanRefresh` uses `is not null` while `RefreshStatusAsync` uses `IsNullOrWhiteSpace`; a blank tracking id enables a refresh button that immediately takes the lost-tracking branch [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:272]
- [x] [Review][Patch] `SafeMessageText` resolves `Localizer[key].Value` with no `ResourceNotFound` guard, so a drifted key renders the raw resource id to the user [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:301]
- [x] [Review][Patch] The four new `deferred-work.md` entries land under the preceding `## Deferred from: ... spec-3-1 ...` heading (each entry does carry a correct `source_spec:`, so this is cosmetic) [_bmad-output/initiative-tenants/deferred-work.md:999]

- [x] [Review][Defer] `AttemptStartedAtUtc` and `hasQualifyingAuditProvenance` are dead in production; a test pins an unreachable branch [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:1181] — deferred, pre-existing
- [x] [Review][Defer] Story premise unproven on the projection side: nothing asserts `ProjectionVersion` advances for a same-value update [tests/Hexalith.Tenants.Server.Tests/Aggregates/TenantAggregateTests.cs] — deferred, pre-existing
- [x] [Review][Defer] Hard-coded English on paths the diff made localizable (`"Command status could not be verified."`, gateway validation literal) — both pre-existing context lines [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:1165] — deferred, pre-existing
- [x] [Review][Defer] `ApplyProjectionEvidence` on the metadata flow is dead code; the diff threaded a version into an entry point with no callers [src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor:409] — deferred, pre-existing
- [x] [Review][Defer] Reflection-based tests poke private `_snapshot` / `RefreshStatusAsync` to synthesize states production reaches only narrowly [tests/Hexalith.Tenants.UI.Tests/Components/EditTenantMetadataFlowTests.cs:395] — deferred, pre-existing
- [x] [Review][Defer] `messageId` is now inconsistent across `ITenantCommandGateway` — configuration, global-administrator, and lifecycle methods still lack it [src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs:27] — deferred, pre-existing

## Suggested Review Order

**Reconciliation entry point**

- Tracked updates reconcile status, authoritative detail, and audit proof without collapsing confirmed truth.
  [`EditTenantMetadataFlow.razor:661`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor#L661)

- Confirmation separates changed-value version proof from identical-value command-specific audit proof.
  [`TenantCreateCommandModels.cs:1324`](../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs#L1324)

- Exact audit matching binds proof to message, tenant, event type, and attempt time.
  [`TenantCreateCommandModels.cs:1424`](../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs#L1424)

**Evidence and tenant isolation**

- Route-keyed composition prevents metadata lifecycle state leaking between tenant navigations.
  [`TenantDetailPage.razor:149`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor#L149)

- Authoritative detail proof uses route-scoped cancellation and post-await generation checks.
  [`TenantDetailPage.razor:1765`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor#L1765)

- Audit proof requires one complete, current, projection-backed attempt-scoped result.
  [`TenantDetailPage.razor:1809`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor#L1809)

- The BFF query gateway owns authoritative metadata projection reads.
  [`TenantQueryGateway.cs:285`](../../../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs#L285)

**Retry and support safety**

- Submit distinguishes reconnect retries from deliberate new attempts while preserving causal baselines.
  [`EditTenantMetadataFlow.razor:515`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor#L515)

- Optional message identity enables idempotent metadata retry through the command gateway.
  [`TenantCommandGateway.cs:176`](../../../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs#L176)

- Missing localization keys fall back to generic support-safe unable-to-verify copy.
  [`EditTenantMetadataFlow.razor:322`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Metadata/EditTenantMetadataFlow.razor#L322)

**Regression evidence**

- Snapshot tests pin same-value audit causality and reject unrelated version churn.
  [`TenantUpdateMetadataCommandSnapshotTests.cs:136`](../../../../../tests/Hexalith.Tenants.UI.Tests/State/TenantUpdateMetadataCommandSnapshotTests.cs#L136)

- Flow tests preserve retry identity, baseline, timestamps, and last-confirmed metadata.
  [`EditTenantMetadataFlowTests.cs:382`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/EditTenantMetadataFlowTests.cs#L382)

- Page tests prove exact audit confirmation and reject non-authoritative evidence.
  [`TenantDetailSurfaceTests.cs:2390`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs#L2390)

- Delayed proof tests prevent superseded tenant routes from mutating current state.
  [`TenantDetailSurfaceTests.cs:2447`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs#L2447)


## Accepted scope from the v6 epic

As an authorized tenant contributor or global administrator,
I want to edit tenant metadata through a projection-confirmed command flow,
So that tenant records are maintained without hiding validation errors or recorded updates.

**Acceptance Criteria:**

**Given** an authorized tenant contributor or global administrator opens metadata editing from an eligible tenant detail surface
**When** the form renders
**Then** the literal tenant identity is fixed and visible while Fluent controls edit name and optional description using the last-confirmed metadata baseline
**And** labels, descriptions, validation relationships, freshness, cancel/submit controls, and stable selectors are complete without generated CRUD or raw interactive controls.

**Given** name or description is empty/whitespace where prohibited, exceeds a domain boundary, or otherwise fails validation
**When** local or domain validation runs
**Then** safe localized field guidance is associated with the affected control and no invalid command is sent
**And** valid caller input is preserved without silent normalization or leaking backend validation payloads.

**Given** tenant freshness is stale or unknown, the tenant is disabled, authorization reflection is missing or indeterminate, lifecycle support is unavailable, or another command owns the tenant aggregate lock
**When** metadata action availability is evaluated
**Then** editing fails closed with a canonical localized inline unavailable reason and named recovery
**And** server-side API/domain authorization remains the enforcement boundary for contributor and global-administrator access.

**Given** valid eligible metadata input
**When** the user submits
**Then** the server-side gateway dispatches `UpdateTenant(TenantId, Name, Description)` through fixed `POST /api/v1/commands` with a client-generated ULID attempt id in the tenant aggregate scope
**And** the aggregate lock prevents overlapping commands for that tenant while unrelated aggregates remain usable.

**Given** submitted name and description equal the authoritative current values
**When** the authorized command is handled
**Then** the flow expects the backend to emit `TenantUpdated` exactly as it does for any successful edit
**And** it never suppresses dispatch or labels the outcome as a NoOp, `already applied`, validation error, or unchanged-state rejection.

**Given** the tenant is disabled or missing, permission is lost, input is rejected, or another domain rejection occurs
**When** the BFF maps the response
**Then** the lifecycle displays the applicable support-safe localized rejection while keeping last-confirmed metadata unchanged
**And** raw Problem Details, command/event payloads, policy internals, tokens, correlations, metadata, stack traces, or PII are not disclosed.

**Given** the command is accepted
**When** status polling or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while an authoritative tenant-detail re-query evaluates the literal tenant id, submitted name, and submitted description
**And** status completion, SignalR, or submitted form state cannot overwrite visible last-confirmed metadata or confirm the update.

**Given** authoritative detail data is re-queried after submission
**When** metadata reconciliation evaluates the result
**Then** `confirmed` requires the submitted metadata plus projection-version advancement or safe command-specific audit provenance beyond the pre-submit baseline
**And** this provenance requirement also applies when values are identical, unrelated projection changes cannot confirm, and missing evidence becomes `unable to verify`.

**Given** a refresh, rerender, circuit reconnect, or duplicate interaction occurs while editing or awaiting evidence
**When** the component restores state
**Then** it preserves the last-confirmed metadata, submitted intent, attempt identity, aggregate lock, validation state, and honest lifecycle without double-dispatching
**And** stale intent never overwrites newer authoritative tenant detail.

**Given** the user cancels, validation fails, permission is lost, the command is rejected, or terminal evidence is reached
**When** focus and announcement handling runs
**Then** focus returns to the launching detail control or moves to the relevant invalid/failure region without becoming stranded
**And** routine progress uses polite intent, blockers/failures use appropriate assertive intent, and success is announced only after qualified projection confirmation.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, and reduced-motion use
**When** the metadata form and inline lifecycle render
**Then** supported widths preserve tenant identity, complete fields, freshness, focus order, lock state, lifecycle, and recovery while unsafe widths fail closed with a visible reason
**And** validation, availability, lifecycle, and recovery never depend on color, placement, or animation alone.

**Given** English and French cultures
**When** labels, validation, lifecycle, rejection, unavailable-reason, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify entry, fields, submit/cancel, lock, lifecycle states, and recoveries without depending on tenant metadata or color.

**Given** historical Story 2.5 implementation evidence
**When** this corrected Story 3.2 contract is verified
**Then** existing update gateway, metadata flow, state model, localization, and tests are retained where they satisfy the current contract
**And** historical completion does not waive always-emit semantics, aggregate locking, provenance-qualified same-value confirmation, reconnect, support-safety, accessibility, or current evidence requirements.

**Given** the completed metadata-edit flow
**When** focused validation, contributor/global-admin authorization, disabled/missing tenant, same-value update, idempotency, aggregate-lock, lifecycle, projection-provenance, reconnect, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** changed-value, same-value, rejected, duplicate, degraded, and unconfirmable scenarios pass with exact commands/results recorded
**And** no test accepts matching values, command acceptance, status completion, or unrelated projection activity alone as update success.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-3-2-edit-tenant-metadata-with-recorded-updates.md)

## Prior builds

### 2-5-edit-tenant-metadata-with-safe-validation.md

[Full prior build, review, and implementation history](../../../archive-v6/2-5-edit-tenant-metadata-with-safe-validation.md)

## Acceptance Criteria

1. Given an authorized tenant contributor or global administrator opens the edit-metadata flow, when the form renders, then editable fields use localized labels, whole-string validation messages, accessible descriptions, stable selectors, and support-safe display rules, and users without permission see inline unavailable-action reasons instead of mutation controls.
2. Given the user submits valid metadata changes, when the command is accepted, then the UI keeps the last-confirmed metadata visible until the tenant detail projection re-query confirms `TenantUpdated`, and every successful edit is treated as an emitted update with no same-state suppression assumption.
3. Given validation fails locally or in the domain, when errors are returned, then the form shows safe localized field messages, and it does not expose raw backend payloads, stack traces, metadata, tokens, internal correlation ids, or PII.
4. Given command confirmation is pending, rejected, failed, degraded, or unknown, when the lifecycle panel renders, then each state remains distinct and accessible, and the UI does not display Success until projection truth confirms the metadata value.
5. Given metadata editing is attempted on a disabled, stale, unauthorized, or unknown-freshness tenant, when eligibility is evaluated, then the action fails closed with a visible localized reason, and stale or unknown projection data cannot be used to imply a safe edit.
6. Given edit outcome evidence is available, delayed, or unavailable, when the result is shown, then the UI provides the appropriate audit/evidence handoff state, and correction remains a future forward command, never an event rewrite.
7. Given this story is complete, when verification is run, then unit/component tests cover contributor/global-admin permission reflection, validation messages, command submission, projection-confirmed metadata update, no same-state suppression assumption, stale/disabled/unauthorized gating, and audit handoff.
8. Given accessibility verification is run, then Playwright or component tests verify keyboard editing, focus return, live-region politeness, forced-colors-safe status rendering, stable selectors, support-safe errors, and no optimistic metadata overwrite.
