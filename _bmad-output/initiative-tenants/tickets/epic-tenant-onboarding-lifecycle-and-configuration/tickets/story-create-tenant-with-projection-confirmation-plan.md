---
ticket: 1
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-3-1-create-tenant-with-projection-confirmation.md
baseline_revision: fa5ca5596f4a627713dce9ea712a0de81cf670bf
title: 'Create Tenant with Projection Confirmation'
created: '2026-08-08'
baseline_commit: 'fa5ca5596f4a627713dce9ea712a0de81cf670bf'
review_loop_iteration: 1
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/epic-3-context.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Create-tenant confirms from TenantId existence alone, treats all Unknown list freshness as creatable, and mints a new messageId on every submit — so acceptance, a pre-existing row, or a reconnect retry can be mistaken for proven creation.

**Approach:** Harden the existing Story 2.1 create flow for confirmation honesty: empty-list-only first-tenant freshness exception, provenance-qualified confirmation with submitted metadata, and messageId reuse — without inventing endpoints or absorbing deferred lock/nudge/mobile work.

## Boundaries & Constraints

**Always:**
- BFF egress only via `ITenantCommandGateway` → `POST /api/v1/commands` + correlation status; literal TenantId as AggregateId (never trim/normalize/GUID/ULID-parse/generate).
- Distinct lifecycle vocabulary; never collapse accepted / projection-pending / confirmed / rejected / unable-to-verify / audit handoff.
- `confirmed` requires literal tenant + submitted metadata **and** projection-version advancement or safe command-specific audit provenance beyond a pre-submit baseline.
- `TenantAlreadyExists` is always Rejected — never NoOp, already-applied, or success.
- First-tenant exception only for an authoritatively empty list whose freshness is `unknown` solely for missing first write timestamp; non-empty/ambiguous Unknown fails closed.
- Same logical attempt reuses `messageId`/correlation; mint a new ULID only for a deliberate new attempt.
- Fail closed on invalid/indeterminate validation, freshness, authorization reflection, or command-surface readiness with localized inline reason.
- Support-safe mapping; EN/FR parity; stable `data-testid` contracts.

**Ask First:**
- Adding a domain `CreateTenantValidator` or changing aggregate field rules beyond UI/gateway empty/whitespace guards.
- Implementing deferred AggregateIdentity lock, SignalR nudge wiring, or mobile fail-closed in this slice.

**Never:**
- New endpoints, browser-direct backend calls, optimistic tenant rows, or reshaped contracts.
- Confirming from acceptance, SignalR alone, unrelated projection churn, or pre-submit existence without provenance.
- Stories 3.2–3.6 scope, event/projection edits, or undo/rollback.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Provenance-qualified confirm | Tenant + submitted metadata **and** version/audit advances past baseline | `Confirmed` (+ audit-pending) | N/A |
| Existence without provenance | Match without baseline advancement / missing usable baseline when pre-existing | Not `Confirmed` — pending or `unable to verify` | Refresh / retry status / continue read-only |
| Pre-existing id | Backend `TenantAlreadyExists` | `Rejected` (never AlreadyApplied/success) | Refresh / open-existing copy when authorized |
| First-tenant Unknown | Empty authoritative list + Unknown | Create remains available | N/A |
| Non-empty Unknown | Rows/ambiguous + Unknown | Create unavailable (`stale data`) | Localized reason |
| Reconnect same attempt | Retry with stored tracking | Reuse `messageId`; no second dispatch | Lost tracking → `unable to verify` |
| Whitespace input | Empty/whitespace id or name | No dispatch | Field guidance |
| Command surface down | Unavailable gateway / BFF disconnected | Fail closed before dispatch | Localized unavailable reason |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor` -- form/lifecycle; existence-only confirm; always-new messageId; `IsNullOrEmpty` validation
- `src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor` -- blanket `IsFresh = Current or Unknown` (~156); no BFF surface pass; list-only `FindTenantProjectionEvidenceAsync`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs` -- `TenantCreateCommandSnapshot.ConfirmProjection` (~212–242) TenantId-only; membership snapshots already use baseline provenance
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantMembershipCommandProvenance.cs` -- reuse opaque version/audit advancement helpers
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs` / `TenantCommandGateway.cs` -- `CreateTenantAsync` lacks optional `messageId`; `TenantAlreadyExists` safe map present
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantsBffComposition.cs` -- `IsCommandSurfaceConnected` to thread into create
- `src/Hexalith.Tenants.UI/State/TenantList/TenantListSnapshot.cs` -- list `ProjectionVersion` + freshness/kind/items for baseline + first-tenant gate
- `src/Hexalith.Tenants.Contracts/Queries/TenantSummary.cs` -- Id+Name+Status; Description needs `GetTenant` when verifying full metadata
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantQueryGateway.cs` -- `GetTenantAsync` unused by create today
- Resources `TenantsResources.resx` (+ `.fr.resx`) -- extend `Tenants.Create.*` for provenance/first-tenant/stale keys
- Tests: `TenantCreateCommandSnapshotTests.cs`, `CreateTenantFlowTests.cs`, `TenantCommandGatewayTests.cs`
- Patterns only: membership confirm in same models file; `spec-2-1-reverify-projection-confirmed-membership-command-foundation.md`
- Tracking: `sprint-status.yaml` → `3-1-create-tenant-with-projection-confirmation`

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs` -- capture pre-submit baseline (list ProjectionVersion, tenant-absent, attempt start); harden `ConfirmProjection` for metadata match + version/audit provenance; never Confirm on pre-existing/missing provenance; keep AlreadyExists as Rejected-only -- confirmation honesty
- [x] `src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs` (+ `TenantCommandGateway.cs`) -- optional `messageId` on `CreateTenantAsync` -- reconnect/idempotency
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor` -- whitespace-safe validation; persist attempt tracking + reuse messageId; capture baseline; confirm via list and/or `GetTenant` detail with provenance -- flow meets narrowed contract
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor` -- empty-list-only Unknown exception; pass `BffComposition.IsCommandSurfaceConnected` -- host freshness/surface honesty
- [x] `src/Hexalith.Tenants.UI/Resources/TenantsResources.resx` (+ `.fr.resx`) -- Create provenance/first-tenant/stale/unable-to-verify whole-strings with EN/FR parity -- support-safe copy
- [x] `tests/Hexalith.Tenants.UI.Tests/State/TenantCreateCommandSnapshotTests.cs` (+ `CreateTenantFlowTests.cs`, `TenantCommandGatewayTests.cs`) -- cover I/O matrix edges -- regression net
- [x] `_bmad-output/initiative-tenants/archive-v6/sprint-status.yaml` -- move `3-1-create-tenant-with-projection-confirmation` through ready-for-dev → in-progress → review -- tracking

**Acceptance Criteria:**
- Given create reaches reconciliation, when the tenant matches submitted metadata but provenance does not advance past baseline, then the attempt is not `Confirmed`.
- Given an authoritatively empty Unknown list (missing first write only), when an otherwise eligible caller opens create, then it remains available; given non-empty/ambiguous Unknown, when availability is evaluated, then create fails closed as stale.
- Given `TenantAlreadyExists`, when lifecycle renders, then state is Rejected, never already-applied or success.
- Given the same logical attempt is retried with tracking available, when submit is considered, then the original `messageId` is reused with no second dispatch.
- Given focused snapshot, gateway, flow, and workspace tests run, when verification completes, then the matrix and non-collapse invariants pass.

### Review Findings

Code review 2026-08-21 (loop 1). Layers: blind-hunter, edge-case-hunter, verification-gap, acceptance-auditor — all four completed. Reviewed diff `fa5ca55..753f1ead`; every finding below re-verified against `HEAD` (44362ae) source, not the diff hunk alone.

**Decision needed** — all 5 resolved 2026-08-21; each is now a patch or a deferral below.

| # | Decision | Resolution |
|---|----------|------------|
| D1 | Vacuous provenance gate (detail-vs-list version, inequality overload) | **Adopt full membership posture** — add `HasCommandEventEvidence`, set it from `ApplyStatus`, switch to the causal 3-arg overload with same-projection baselines → patch |
| D2 | No deliberate-new-attempt path; `Blocked` wipes tracking | **Auto-reset on terminal state** — a differing submit after Confirmed/Rejected/Failed starts a fresh attempt; only a non-terminal in-flight attempt blocks → patch |
| D3 | `messageId` reuse is dead code; reconnect double-dispatches | **Persist tracking and reuse on retry** — store attempt tracking and pass `_snapshot.MessageId` on re-dispatch → patch |
| D4 | First-tenant / stale copy authored but never rendered | **Wire both keys into `UnavailableReason`** and update the three workspace tests to assert the specific copy → patch |
| D5 | Authorization reflection not threaded into create availability | **Deferred to Story 3.3** — 3.3 is scoped exactly as the fail-closed availability guardrail; server/API remains the enforcement boundary, so this is UI honesty rather than a security hole |

**Patch**

- [x] [Review][Patch] [D1] Adopt the membership provenance posture for create: add `HasCommandEventEvidence`, set it in `ApplyStatus` (EventsStored/EventsPublished, or Completed with `EventCount > 0`), and switch `ConfirmProjection` to the causal 3-arg `HasProjectionVersionAdvancement` with same-projection baselines [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:258]
- [x] [Review][Patch] [D2] Auto-reset tracking once the attempt is terminal so a differing submit starts a fresh attempt; only a non-terminal in-flight attempt blocks [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:308]
- [x] [Review][Patch] [D3] Persist attempt tracking across the circuit and pass `_snapshot.MessageId` on re-dispatch; a lost-tracking retry resolves to `unable to verify` rather than dispatching again [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:349]
- [x] [Review][Patch] [D4] Wire `Tenants.Create.Availability.Stale` and `.FirstTenantUnknown` into `UnavailableReason` and update the three workspace tests to assert the specific copy [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:178]
- [x] [Review][Patch] Indeterminate baseline-absence is recorded as "tenant present" and the command is dispatched anyway [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:428]
- [x] [Review][Patch] Detail evidence is trusted without checking its surface kind or freshness [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:247]
- [x] [Review][Patch] A failed evidence read collapses terminal Rejected/Degraded into UnableToVerify; the evidence block also runs on every refresh [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:401]
- [x] [Review][Patch] `Blocked` is a static factory, so the tracking guard destroys the tracking it protects and disables the recovery its copy names [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:121]
- [x] [Review][Patch] Missing test: the workspace→flow provenance wiring is unpinned — deleting `BaselineProjectionVersion` keeps the whole suite green [tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.cs:563]
- [x] [Review][Patch] A page past the end of a non-empty list reads as an authoritatively empty first-tenant list (`RequestCursor` never consulted) [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:411]
- [x] [Review][Patch] First-tenant exception ignores `TenantListSnapshot.Lifecycle`, so Rebuilding/Unavailable/LocalOnly still opens create [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:411]
- [x] [Review][Patch] An empty-string description can never confirm — a successful create stays ProjectionPending forever [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:243]
- [x] [Review][Patch] `SignalRNudge` still promotes RequestSent/Accepted into ProjectionPending — the only state the new gate trusts (membership siblings had this removed) [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:217]
- [x] [Review][Patch] `ApplyStatus` never clears `SafeMessageKey`, so a stale provenance reason renders under a later state [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:164]
- [x] [Review][Patch] The `UnableToVerify` path writes unproven evidence into the `LastConfirmed*` fields [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:280]
- [x] [Review][Patch] A `TenantAlreadyExists` rejection sets FocusTarget=Refresh while `CanRefresh` is false, moving focus to a disabled control [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:366]
- [x] [Review][Patch] The new provenance message renders outside the aria-live region, which announces only the state text [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:118]
- [x] [Review][Patch] Missing test: Accepted + matching evidence + advanced version must not confirm — restoring the old gate keeps the suite green [tests/Hexalith.Tenants.UI.Tests/State/TenantCreateCommandSnapshotTests.cs:39]
- [x] [Review][Patch] The retry test asserts `StatusCallCount` outside `WaitForAssertion` and never asserts messageId reuse — the AC4 test does not test AC4 [tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs:280]
- [x] [Review][Patch] `Localizer[key].Value` has no `ResourceNotFound` guard, so a raw resource key can render on a support-safe surface [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:216]
- [x] [Review][Patch] Spec metadata is self-contradictory: frontmatter `status: 'done'` vs sprint-status `review`, `review_loop_iteration: 0` with an empty Spec Change Log despite a recorded 2026-08-08 review, and Verification command 2 is not reproducible as written (exit 1, not 0 — the 7 UNDECLARED bumps belong to later `build(deps)` commits, not to 3.1, whose own commit is gitlink-clean) [_bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-create-tenant-with-projection-confirmation-plan.md:5]
- [x] [Review][Patch] A deferred-work evidence line misstates provenance — this story introduced the workspace-side `IsCommandSurfaceConnected` lookup and the parameter binding, not just "threaded the existing flag" [_bmad-output/initiative-tenants/deferred-work.md:31]
- [x] [Review][Patch] The create stub declares two all-optional `CreateTenantAsync` overloads; the non-interface one is dead and makes a single-argument call ambiguous [tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs:398]

**Deferred**

- [x] [Review][Defer] [D5] Create availability derives `IsAuthorized` from the list surface kind, not from `GlobalAdministratorsAuthorizationReflection`, so an `Indeterminate` reflection leaves create enabled [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:155] — deferred to Story 3.3: 3.3 is scoped exactly as the fail-closed availability guardrail; server/API remains the enforcement boundary, so this is UI honesty rather than a security hole
- [x] [Review][Defer] `AttemptStartedAtUtc` ships on a public record but is never read, and defaults via `DateTimeOffset.UtcNow` rather than an injected clock [src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs:111] — deferred, the audit-provenance branch it feeds is already recorded as deferred work
- [x] [Review][Defer] `ApplyProjectionEvidence` has no callers and bypasses `SetSnapshot`, so it would not honour the assertive-focus rule if wired [src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor:268] — deferred, belongs with the deferred SignalR nudge wiring
- [x] [Review][Defer] Baseline and evidence versions are read from different snapshot lineages (`_snapshot` vs `_lastConfirmedSnapshot`), so a failed post-create reload makes a genuinely successful create report UnableToVerify [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:965] — deferred, fail-closed direction and entangled with the provenance-gate decision above
- [x] [Review][Defer] `IsCommandSurfaceConnected` is a render-time service lookup with no subscription, duplicating an existing resolution in the same component [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:418] — deferred, pre-existing composition pattern already recorded in deferred-work.md

**Dismissed as noise (2)**

- Missing ULID validation on a caller-supplied `messageId` — true at `753f1ea`, already fixed at HEAD by `TryResolveMessageId` (`TenantCommandGateway.cs:944`, landed in `d3f74f5`).
- `epic-3-context.md` numeric constraints lack a traceable source — out of scope for a code review of this story's implementation.

## Spec Change Log

- 2026-08-21 -- Code review loop 1. Four layers ran (blind-hunter, edge-case-hunter, verification-gap,
  acceptance-auditor); 30 findings triaged to 5 decision-needed, 23 patch, 5 defer, 2 dismissed. All five
  decisions were resolved by the story owner and all 23 patches applied. The provenance gate was rebuilt on
  the membership posture (`HasCommandEventEvidence` + causal advancement + like-for-like projection
  baselines), the tracking guard now preserves its handle and auto-resets on a terminal attempt, attempt
  handles are retained per circuit, and the first-tenant/stale copy this story authored is now rendered.
  D5 (authorization reflection in create availability) was deferred to Story 3.3. UI suite 2117/2117.

## Design Notes

Create usually has no pre-submit tenant. Capture `BaselineTenantAbsent` + list `ProjectionVersion` (may be null on true first-tenant empty). Confirm only when authoritative evidence shows literal TenantId + submitted Name (+ Description via `GetTenant` when verifying full metadata) **and** either list/detail version advances past a non-empty baseline, or null-baseline first appearance from proven-absent baseline with a non-empty post-create version / qualifying audit provenance. If the tenant was present at baseline, never Confirm.

Prefer extending `TenantMembershipCommandProvenance` over duplicating opaque comparison. Do not add domain max-length validators unless Ask First approves. Deferred: AggregateIdentity lock, SignalR nudge wiring, mobile fail-closed / open-existing CTAs (`deferred-work.md`).

## Verification

**Commands:**
- `dotnet test tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --filter "FullyQualifiedName~TenantCreateCommandSnapshotTests|FullyQualifiedName~CreateTenantFlowTests|FullyQualifiedName~TenantCommandGatewayTests"` -- expected: matching tests pass (xUnit v3 executable fallback if MTP/VSTest hits)
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-create-tenant-with-projection-confirmation-plan.md` -- actual: exit 1, 7 UNDECLARED `references/` pointer moves. Not attributable to this story: `git diff --stat fa5ca55 753f1ead -- references/` is empty, so the story's own commit is gitlink-clean. The bumps belong to later commits in the widening `baseline_commit..HEAD` window -- `f5249d8`, `da06403`, `dd521d9`, `020b099a`, `de0881b4` are proper `build(deps)` commits; `d3f74f5` (`test:`), `cff62ce`/`5a2b90d` (`fix:`) and `acab0b5`/`40b14f8` (`build: sync`) bundled bumps into non-`build(deps)` commits. Re-run against `fa5ca55..753f1ead` to verify this story in isolation.

## Suggested Review Order

**Provenance-qualified confirmation**

- Confirm only after ProjectionPending with metadata match plus version advancement.
  [`TenantCreateCommandModels.cs:225`](../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs#L225)

- Missing provenance maps to UnableToVerify with localized SafeMessageKey.
  [`TenantCreateCommandModels.cs:280`](../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs#L280)

**Create flow admission and reconciliation**

- Reuse tracked attempts via status refresh; admit submit before baseline capture.
  [`CreateTenantFlow.razor:300`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor#L300)

- Fail-closed baseline absence capture and detail reconciliation paths.
  [`CreateTenantFlow.razor:428`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/CreateTenantFlow.razor#L428)

**Workspace gating and evidence**

- Empty-list-only Unknown freshness exception plus BFF surface wiring.
  [`TenantsWorkspace.razor:411`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor#L411)

- Evidence rows and ProjectionVersion come from the same list snapshot.
  [`TenantsWorkspace.razor:965`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor#L965)

**Gateway idempotency**

- Single CreateTenantAsync contract honors optional messageId reuse.
  [`ITenantCommandGateway.cs:7`](../../../../../src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs#L7)

- ResolveMessageId mint-or-reuse plus whitespace reject before submit.
  [`TenantCommandGateway.cs:40`](../../../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs#L40)

**Tests**

- Snapshot provenance and pre-existing baseline non-confirm cases.
  [`TenantCreateCommandSnapshotTests.cs:113`](../../../../../tests/Hexalith.Tenants.UI.Tests/State/TenantCreateCommandSnapshotTests.cs#L113)

- Flow whitespace, description/detail confirm, retry, and provenance copy.
  [`CreateTenantFlowTests.cs:95`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs#L95)

- Workspace first-tenant, non-empty Unknown, and disconnected BFF gating.
  [`TenantsWorkspaceTests.cs:563`](../../../../../tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.cs#L563)


## Accepted scope from the v6 epic

As an authorized global administrator,
I want to create a tenant through a projection-confirmed command flow,
So that the tenant becomes available only after the system proves its creation.

**Acceptance Criteria:**

**Given** an authorized global administrator opens the create-tenant flow from the Tenants workspace
**When** the form renders
**Then** Fluent controls collect required tenant id and name plus optional description with Tenants-owned localized labels, accessible descriptions, field validation, and stable selectors
**And** the caller-supplied tenant id remains a literal case-sensitive string that is never generated, trimmed, normalized, slugified, or parsed as a GUID or ULID.

**Given** tenant id or name is empty/whitespace, exceeds a domain boundary, or contains otherwise invalid input
**When** client or domain validation runs
**Then** the flow displays support-safe localized field guidance and sends no invalid command
**And** valid Unicode and reserved characters supported by the domain are preserved rather than silently transformed.

**Given** authorization reflection, command connectivity, lifecycle support, or creation eligibility is missing or indeterminate
**When** action availability is evaluated
**Then** the create action fails closed with a canonical inline unavailable reason and named recovery
**And** server-side API/domain authorization remains the enforcement boundary: tenant creation is global-administrator-only; non-global-administrator callers see `missing permission`, and a dispatched unauthorized request emits `InsufficientPermissionsRejection`, mapped by the UI to safe localized `InsufficientPermissions` text.

**Given** the authorization-scoped tenant list is authoritatively empty and its freshness is `unknown` only because the first-tenant projection has no persisted write timestamp
**When** an authorized global administrator otherwise satisfies validation, command connectivity, lifecycle support, and aggregate admission
**Then** the create action remains available under the documented first-tenant bootstrap exception rather than deadlocking initial creation
**And** `TenantAlreadyExists` remains the authoritative collision backstop; `unknown` freshness for a non-empty, ambiguous, unauthorized, or otherwise unproven list does not receive this exception.

**Given** valid eligible input
**When** the global administrator submits a deliberate attempt
**Then** the server-side gateway dispatches `CreateTenant(TenantId, Name, Description)` through fixed `POST /api/v1/commands` using the literal tenant id as aggregate identity and a client-generated ULID `messageId` as the idempotency key
**And** no browser backend call, invitation/bootstrap alias, new endpoint, reshaped command contract, or optimistic tenant row is introduced.

**Given** a creation attempt is submitted, refreshed, reconnected, or retried
**When** its identity and admission state are restored
**Then** the same logical attempt reuses its idempotency/correlation tracking and tenant-aggregate lock without double-dispatching
**And** unrelated aggregates may proceed while bulk create, concurrent same-tenant commands, and toast batching remain prohibited.

**Given** the literal tenant id already exists
**When** the backend returns `TenantAlreadyExists`
**Then** the lifecycle shows a safe localized rejection with refresh or open-existing-tenant recovery when authorized projection data is visible
**And** it is never represented as a NoOp, `already applied`, duplicate confirmation, or successful creation.

**Given** the command is accepted
**When** command status or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while the UI authoritatively re-queries the tenant detail or refreshed tenant list
**And** status completion, SignalR, submitted intent, or an optimistic client row cannot confirm creation.

**Given** authoritative tenant data is re-queried after submission
**When** creation reconciliation evaluates the result
**Then** `confirmed` requires the literal tenant to exist with the submitted metadata plus qualifying projection-version advancement or safe command-specific audit provenance beyond the pre-submit baseline
**And** unrelated projection changes cannot confirm and missing qualifying provenance becomes `unable to verify` rather than success.

**Given** projection confirmation refreshes the list or opens the created tenant
**When** navigation state updates
**Then** the row and detail values come only from authoritative projection data and existing search, filter, sort, cursor, selection, and scroll context remain recoverable
**And** the in-flight intent remains separate from last-confirmed projection state across rerender and reconnect.

**Given** validation failure, rejection, duplicate handling, timeout, transport failure, authorization loss, degraded status, or unconfirmable projection occurs
**When** lifecycle feedback renders
**Then** the support-safe state remains distinct with an appropriate refresh, retry status lookup, continue read-only, request permission, open existing tenant, inspect audit, or escalation path
**And** raw Problem Details, command payloads, tokens, correlations, metadata, ETags, cursors, stack traces, or PII are never rendered, copied, announced, logged, or serialized into component state.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, and reduced-motion use
**When** the form and inline lifecycle render
**Then** supported layouts preserve complete identity, validation, focus order, lock state, lifecycle, and recovery context while unsafe narrow layouts fail closed with a visible reason
**And** focus remains recoverable, progress uses polite intent, failure/blocking uses appropriate assertive intent, and success is announced only after projection confirmation.

**Given** English and French cultures
**When** form, validation, lifecycle, rejection, unavailable-reason, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify entry, fields, submit/cancel, lock, lifecycle states, and recoveries without depending on tenant text or color.

**Given** historical Story 2.1 implementation evidence
**When** this corrected Story 3.1 contract is verified
**Then** the existing gateway, create flow, lifecycle model, localization, and tests are retained where they satisfy the current contract
**And** historical completion does not waive fixed endpoint, aggregate locking, provenance-qualified confirmation, reconnect, support-safety, accessibility, or current evidence requirements.

**Given** the completed create-tenant flow
**When** focused contract, validation, authorization, existing-tenant rejection, idempotency, aggregate-lock, lifecycle, projection-provenance, navigation-context, reconnect, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** successful, rejected, duplicate, degraded, and unconfirmable scenarios pass with exact commands/results recorded
**And** no test accepts command acceptance, a pre-existing tenant, an unrelated projection change, or optimistic state alone as creation success.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-3-1-create-tenant-with-projection-confirmation.md)

## Prior builds

### 2-1-create-tenant-with-projection-confirmed-command-lifecycle.md

[Full prior build, review, and implementation history](../../../archive-v6/2-1-create-tenant-with-projection-confirmed-command-lifecycle.md)

## Acceptance Criteria

1. Given the Tenants UI host and read workspace exist, when an authorized operator opens the create tenant flow, then the form uses Tenants-owned localized labels, validation copy, accessible field semantics, stable selectors, and the shared FrontComposer/Fluent command surface, and the tenant id remains a caller-supplied string that is not parsed, generated, normalized, or reformatted as a GUID or ULID.
2. Given the operator submits a valid create tenant request, when the command is sent, then the browser calls only the server-side command gateway, the gateway submits through `POST /api/v1/commands`, and a client-generated `messageId` ULID is used as the idempotency key, with no new backend endpoint for preview, receipt, or command status.
3. Given the command has been submitted, when command-status polling or SignalR projection notifications occur, then SignalR is treated only as a freshness nudge, the UI re-queries the authoritative tenant projection, and the command becomes `confirmed` only after the re-query proves the tenant exists.
4. Given lifecycle feedback is rendered, when the command moves through request sent, accepted, projection pending, confirmed, rejected, failed, degraded, unable to verify, audit pending, or audit unavailable states, then those states remain distinct and accepted/projection-confirmed/audit-available are never collapsed into one success state.
5. Given the tenant id already exists, when the backend returns `TenantAlreadyExistsRejection`, then the command lifecycle shows a rejection with safe localized text and no Success styling, duplicate client-side state, raw payload, metadata, stack trace, token, correlation internals, or unsafe support reference.
6. Given authorization, freshness, validation, or lifecycle support is indeterminate, when the operator attempts to submit the create tenant command, then submission fails closed with a visible inline unavailable reason, focus remains recoverable, and the one-at-a-time command policy prevents concurrent command submission.
7. Given the command outcome is confirmed or cannot be verified, when the lifecycle panel renders the result, then it provides an honest audit/evidence handoff state such as audit pending, audit unavailable, or missing support, and that audit state is not represented as command success.
8. Given verification is run, then unit and component tests cover command gateway mapping, idempotency key creation, lifecycle state transitions, SignalR-as-nudge behavior, projection re-query confirmation, `TenantAlreadyExistsRejection`, fail-closed gating, no false Success, keyboard submission, focus behavior, live-region politeness, forced-colors-safe command state, stable selectors, and audit handoff states.

### Acceptance Criteria

All 8 ACs validated as implemented and backed by tests. No `[x]` task was found unimplemented.

### Findings and resolutions

- **MEDIUM (AC4) — fixed.** `TenantCreateCommandSnapshot.ConfirmProjection` forced `Accepted → ProjectionPending` whenever a re-query returned no evidence, collapsing two states AC4 requires to stay distinct (a `Received`/`Processing` command would render "projection pending" prematurely). Fixed to keep the status-derived state and only nudge `FocusTarget` to refresh. Regression test: `Accepted_status_stays_distinct_from_projection_pending_when_requery_has_no_evidence`.
- **MEDIUM (AC6) — fixed.** The model computed `TenantCommandFocusTarget` but the component never moved DOM focus, so on a fail-closed/rejected transition (where the submit button disables) focus could be lost. Wired focus to the lifecycle region (`tabindex="-1"`, `@ref`) via `SetSnapshot`, which moves focus only on assertive non-success transitions (blocked/rejected/failed/degraded/unable-to-verify) and never steals focus during routine polite progress. Regression test: `Lifecycle_region_is_focusable_so_fail_closed_focus_stays_recoverable`.
- **LOW (a11y) — fixed.** Inputs referenced `tenants-create-validation` via `aria-describedby` even when that element was not rendered (dangling IDREF). Made the references conditional. Regression test: `Validation_describedby_only_references_an_existing_validation_element`.
- **LOW — noted, not changed.** No automatic command-status polling / SignalR subscription; lifecycle progresses on manual Refresh. SignalR transport is a FrontComposer concern per the architecture boundary, and the nudge semantics are modelled and tested. Out of scope for this foundation story.
- **LOW — noted, not changed.** An eager status lookup immediately after acceptance can transiently render "unable to verify" if the status record is not yet queryable (404 race). This mapping is intentional and tested, and the Refresh recovery action resolves it.
- **LOW — noted, not changed.** The form uses raw HTML controls rather than Fluent UI components. This is consistent with the established Epic 1 pattern in `TenantsWorkspace.razor`; converting would diverge from the surrounding code and is not warranted here.

### Note on story-wide gate

The dev record cited unrelated `Hexalith.Tenants.Server.Tests` failures (missing `src/Hexalith.Tenants.AppHost/DaprComponents/pubsub.yaml`, stale deployment-readiness evidence). These are AppHost/docs gates outside this UI story's diff and the story's scope boundary forbids AppHost changes. They do not affect the Story 2.1 acceptance criteria and are recorded here as pre-existing.
