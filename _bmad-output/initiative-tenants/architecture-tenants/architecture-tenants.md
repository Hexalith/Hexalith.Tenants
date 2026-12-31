---
type: "architecture"
title: "Architecture Decision Document"
created: "2026-12-04"
stepsCompleted: [1, 2, 3, 4, 5, 6, 7, 8]
inputDocuments:
  - _bmad-output/initiative-tenants/architecture-tenants-2026-11-20/validation/2026-11-21/validation-report.md
  - _bmad-output/initiative-tenants/architecture-tenants-2026-11-20/validation/validation-report.md
  - _bmad-output/initiative-tenants/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-validation-2026-11-20.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/validation-report.md
  - _bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md
  # --- PRD (final) + process artifacts ---
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/.decision-log.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-a11y-l10n.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-audit-recovery.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-frontcomposer-depmap.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-operations-shell.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-phase-2-backlog.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-remove-user-journey.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-responsive-visual.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/reconcile-truth-state.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/review-adversarial.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/review-domain-fidelity.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/review-downstream-readiness.md
  - _bmad-output/initiative-tenants/prd-tenants-2026-06-02/review-rubric.md
  # --- UX (final spines) + process artifacts ---
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/DESIGN.md
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/EXPERIENCE.md
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/.working/prd-ux-digest.md
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/.decision-log.md
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/review-accessibility.md
  - _bmad-output/initiative-tenants/ux-tenants-2026-06-02/review-rubric.md
  # --- Implementation readiness ---
  - _bmad-output/initiative-tenants/implementation-readiness-report-2026-06-02/implementation-readiness-report-2026-06-02.md
  # --- Domain & UI specs (docs/) ---
  - docs/tenants-ui-frontcomposer-dependency-map.md
  - docs/tenants-ui-operations-shell-spec.md
  - docs/tenants-ui-truth-state-and-action-availability-spec.md
  - docs/tenants-ui-responsive-layout-and-visual-system-spec.md
  - docs/tenants-ui-remove-user-from-tenant-journey-spec.md
  - docs/tenants-ui-audit-evidence-and-compensating-recovery-spec.md
  - docs/tenants-ui-accessibility-localization-and-acceptance-evidence-spec.md
  - docs/tenants-ui-phase-2-story-backlog.md
  - docs/event-contract-reference.md
  - docs/compensating-commands.md
  - docs/cross-aggregate-timing.md
  - docs/idempotent-event-processing.md
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - docs/deployment-readiness.md
  - docs/quickstart.md
  - docs/demo.md
  - docs/sample-consuming-service-walkthrough.md
  # --- Project context (AI agent rules) ---
  - AGENTS.md
  - _bmad-output/initiative-tenants/initiative-tenants.md
  - docs/development-route-catalog.md
  - docs/tenant-configuration-read-policy.md
  - references/Hexalith.EventStore/_bmad-output/project-context.md
workflowType: 'architecture'
lastStep: 8
status: 'complete'
completedAt: '2026-06-03'
updatedAt: '2026-12-31'
architectureSpineStatus: 'final'
architectureRun: '_bmad-output/initiative-tenants/architecture-tenants-2026-11-20'
architectureSpineMerged: true
architectureSpineArchive: '_bmad-output/archive/planning-artifacts/architecture-tenants-2026-06-25'
project_name: 'Hexalith.Tenants'
user_name: 'Administrator'
date: '2026-06-02'
---

# Architecture Decision Document

> **Current McpCli disposition (Story 5.11 candidate):** The FrontComposer inspect/migrate compiler is retained K13 local tooling under merged AI.Tools plan 1.2.0. It requires no generic McpCli migration/diagnostic transport and is never counted retired.


**Approved McpCli course correction (2026-09-27):** `Hexalith.McpCli` is the target Hexalith-owned CLI/MCP surface for Tenants operations that pass contract enrollment and authorization. Any proprietary module CLI, MCP host, plug-in, or planned adapter described below is an obsolete migration source or historical design, not a new target. The module retains its domain, UI, and security semantics; replacement or approved withdrawal and parity evidence precede retirement. External development CLIs are unaffected.


## Canonical Architecture Spine

AD-1 through AD-15 govern Tenants UI composition and its contracts with the public API, the domain and downstream services. The [initiative](../initiative-tenants.md) defines the requirements and deployment handoff. The [decision log](../architecture-tenants-2026-11-20/.memlog.md) continues the [archived architecture run](../../archive/planning-artifacts/architecture-tenants-2026-06-25/.memlog.md).

### Design Paradigm

Tenants Management UI is a **FrontComposer-composed domain UI**: FrontComposer owns shell, page chrome, domain registration, and reusable UI primitives; Tenants owns tenant-domain surfaces, domain state vocabulary, server-side gateway composition, and support-safe user-facing domain copy. The event-sourced backend is inherited context rather than a second UI architecture.

### AD-1 - Tenants Is One FrontComposer Module Entry [ADOPTED]

- **Binds:** FR-1..FR-4, FR-18..FR-21, Operations Shell IA.
- **Prevents:** independently-built surfaces registering separate shell entries for All Tenants, My Tenants, Users, Global Administrators, or Audit.
- **Rule:** Tenants contributes exactly one shell navigation entry at `/tenants`; Tenants-domain sub-surfaces live as page-local tabs, scope modes, aliases, or contextual links inside the module workspace.

### AD-2 - Page-Local Tabs Own Tenants Sub-Surface Switching [ADOPTED]

- **Binds:** `/tenants`, `/tenants/my`, `/tenants/users`, tenant detail, global-administrator, and audit return flows.
- **Prevents:** shell navigation, route aliases, and return links from encoding incompatible information architecture.
- **Rule:** Register one shell entry at `/tenants`. Generate `/tenants/tenants` for All Tenants and My Tenants (`scope=mine`) and `/tenants/workspace-users` for user lookup. Honor legacy entry and tab aliases, including `/tenants/my` and `/tenants/users`. Normalize query state per surface and reset paging when its scope, filter, sort or page size changes. Ordinary list, My Tenants and lookup URLs may carry an opaque cursor. Search and search-fallback continuations stay in the circuit. Strip protected continuations from contextual audit return links. Detail, audit and global administration are contextual routes. Enable a tenant audit link only for an explicit, safe tenant with reliable current scope and authority and available audit-read capability. Tenant, date and category constrain the tenant audit query. User and command origins supply context hints and cannot establish exhaustive matches or command proof. [Workspace state](../../../src/Hexalith.Tenants.UI/State/TenantList/TenantWorkspaceState.cs)

### AD-3 - FrontComposer And Fluent Are The First UI Composition Surface [ADOPTED]

- **Binds:** all Razor components, UX-DR1..UX-DR33, and Fluent conformance tests.
- **Prevents:** raw interactive controls, duplicate page chrome, theme redefinition, and Tenants-owned generic UI infrastructure.
- **Rule:** use FrontComposer or Fluent UI Blazor V5 components before custom markup; custom CSS or raw semantic markup is allowed only for documented gaps not covered by FrontComposer or Fluent.

### AD-4 - Tenants Owns Domain Composition, Not Generic UI Infrastructure [ADOPTED]

- **Binds:** `Components/Tenants`, `Components/Users`, `State`, `Services`, and `Resources`.
- **Prevents:** generic grids, tabs, shell layout, theme primitives, or reusable command chrome being implemented inside Tenants.
- **Rule:** Tenants-specific components may encode tenant safety, freshness, audit, support-safety, and command behavior; reusable UI capability is a FrontComposer change or an approved fallback.

### AD-5 - Server-Side Gateways Are The Only Backend Egress [ADOPTED]

- **Binds:** query surfaces, command flows, auth token relay, and Memories search hydration.
- **Prevents:** browser-side backend calls, token exposure, component-to-HTTP coupling, and multiple transport paths for the same data.
- **Rule:** UI components never call Tenants, EventStore, or Memories directly; backend egress goes through `ITenantQueryGateway`, `ITenantCommandGateway`, and their server-side collaborators.

### AD-6 - Direct Tenants REST Reads Are The Read Transport [ADOPTED]

- **Binds:** FR-1..FR-9, FR-18, FR-20..FR-23, NFR-1, and NFR-3.
- **Prevents:** routing tenant reads through the EventStore generic query gateway or retired projection-actor paths that drop projection metadata.
- **Rule:** The server-side BFF sends caller-authorized reads to the generated `tenants-api` REST surface. Generated REST responses use camelCase JSON. The API forwards internally through EventStore to the Tenants handler. The BFF uses a separate EventStore client for command submission and status. Single-tenant detail, roster and audit use the canonical tenant in the route. Tenant list, user memberships and governance audit use `platform:tenants`. The administrator list and governance commands use `platform:global-administrators`. The catalog governs permissions and the domain verifies membership or persisted authority. [Public scope contract](../../../docs/production-auth-claim-contract.md) · [Route catalog](../../../src/Hexalith.Tenants.Contracts/Routing/TenantCatalogDeclarations.cs)
- **Roster existence:** Until successful creation, including rejection-only history, the handler returns missing for a global administrator and forbidden for an ordinary caller. Only an authorized read of a created tenant can return a successful empty roster. [Roster handler](../../../src/Hexalith.Tenants/Queries/Handlers/GetTenantUsersQueryHandler.cs)

### AD-7 - Projection-Confirmed Truth Is Shared Composition State [ADOPTED]

- **Binds:** truth badges, command lifecycle panels, list/detail/member/audit/global-administrator surfaces, and command flows.
- **Prevents:** optimistic success, per-surface state vocabularies, and collapsing `accepted`, `confirmed`, and `audit available`.
- **Rule:** Every actionable surface uses shared truth, freshness, lifecycle, audit and authorization types. SignalR and status can trigger a projection re-query. AD-12 defines what confirms a command.
- **Audit availability.** `Available` requires a complete, support-safe receipt matched to the attempt. `Pending`, `Delayed`, `Unavailable` and `MissingSupport` describe distinct outcomes without verified proof. Render command confirmation independently. [Audit availability enum](../../../src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditAvailabilityState.cs)
- **Tenant list.** `TenantListSurfaceKind` governs the list presentation. Show access denial, an empty authorized list, an empty filtered list and a search page without visible authorized hits as distinct outcomes. [List enum](../../../src/Hexalith.Tenants.UI/State/TenantList/TenantListSurfaceKind.cs) · [Shared presentation](../../../src/Hexalith.Tenants.UI/Components/Shared/ListSurfaceStates.razor)

### AD-8 - Freshness Comes From EventStore Read-Model Metadata [ADOPTED]

- **Binds:** action availability, list states, badges, and stale/degraded behavior.
- **Prevents:** duplicate Tenants freshness enums, `ServedAt` as projection age, search results as freshness proof, or 304 responses being treated as recovery without metadata.
- **Rule:** On a 200 or 304, validate projection provenance and freshness. A 304 can reuse the cached row for the same authorized request only with a matching strong ETag, a usable projection version and consistent, non-degraded metadata. A valid stale 304 can display that row as stale.
- **Conditional reads.** Accept projection lifecycle `Current` or `Stale` when consistent with the other headers. If lifecycle is absent, use a definite `IsStale` value from the projection-backed response. Reject a 304 with malformed or conflicting evidence or with lifecycle `Rebuilding`, `Degraded`, `Unavailable` or `LocalOnly`. `ServedAt` records response time. [REST client](../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantsRestQueryClient.cs) · [304 regression cases](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs#L1111)
- **Write eligibility.** Stale, unknown, contradictory or degraded evidence blocks high-impact preview, dispatch and delivery retry. During a UI refresh, lifecycle and configuration controls require a current baseline and current projection lifecycle. The first-create exception allows unknown freshness only for a verified global administrator on an authoritatively empty first tenant list with no first-write timestamp. Other eligibility checks still apply. [High-impact action evaluator](../../../src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactActionAvailabilityEvaluator.cs)

### AD-9 - Domain Copy And Support Safety Stay Tenants-Owned [ADOPTED]

- **Binds:** receipts, consequence previews, rejection text, copy actions, and resource files.
- **Prevents:** shell-owned domain wording, fragment-assembled localization, and unsafe data leaking into rendered output.
- **Rule:** Tenants owns whole-string localized domain copy. Parameterized resources use indexed .NET composite formatting, with the same meaning for each argument index in every culture. A copy control receives only the exact value and identifier kind positively approved by its authorized surface. The BFF maps receipts and previews to support-safe fields before display.
- **Open audit conformance issue.** The [PRD](../prd-tenants-2026-06-02/prd-tenants-2026-06-02.md#L363) excludes proof-only fields from rendered component inputs. The [query gateway](../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs#L1272-L1289) retains command correlation and aggregate sequence only for `UserRemovedFromTenant`. The [audit page](../../../src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor#L222) passes those rows to the server-side grid. The [serialization test](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs#L1073-L1109) checks JSON redaction. It does not establish compliance at the component boundary. No browser disclosure was established.
- **Configuration:** Apply deployment display policy in the BFF before browser-facing composition. Every key must match the exact display-safe set. Ordinary callers also require an ordinal prefix grant. Administrators bypass only the prefix check. Missing or malformed policy withholds configuration for everyone. The authorized API preserves the full consumer contract. [Configuration read policy](../../../docs/tenant-configuration-read-policy.md)

### AD-10 - Memories Is Search-As-Index-Only [ADOPTED]

- **Binds:** FR-1 cross-set tenant search and tenant-list search states.
- **Prevents:** adding a Tenants/EventStore list-filter endpoint, rendering row truth from Memories, or blocking the tenant list on search outage.
- **Rule:** Memories supplies candidate tenant IDs. The BFF deduplicates, reads each eligible row from Tenants under caller authority and sorts the visible page deterministically. Fill the page and require one additional authorized row before enabling Next. Each load may examine up to 1,000 raw positions, including replay and lookahead. Reaching the budget without resolving the page or encountering an operational hydration gap discards the partial search and shows the labelled authorized-list fallback. Missing, forbidden and filtered hits reveal no paging signal.
- **Index maintenance.** Only the sample host registers `MemoriesSearchIndexEventPublisher` for `TenantCreated`, `TenantUpdated`, `TenantDisabled` and `TenantEnabled`. It publishes `SearchIndexEntryChanged` to `memories-events` as an upsert keyed by `(tenants-index, tenantId)`. Each search-enabled deployment owner must connect these lifecycle events to an active publisher and verify that a created tenant and its subsequent rename reach the index and appear through authorized BFF search. AppHost can start Memories independently of the sample. A reachable but stale index can omit candidates. [Sample registration](../../../samples/Hexalith.Tenants.Sample/Program.cs) · [Publisher](../../../samples/Hexalith.Tenants.Sample/Handlers/MemoriesSearchIndexEventPublisher.cs) · [AppHost composition](../../../src/Hexalith.Tenants.AppHost/Program.cs)
- **Continuation:** Protect the fixed-window start and consumed-result count with the platform cursor codec. Bind it to caller, index, normalized search, status, sort, direction and page size. Replay a partial window from its fixed start. Keep continuations server-side and restart at page one with notice on invalidation. The index can change between pages. The privacy bound covers rendered rows and pager for equal authorized results within budget. [Read-safety decision](../evidence/dw-117-118-127-599-618-validation-evidence.md)

### AD-11 - UI Conformance Tests Are Architectural Guardrails [ADOPTED]

- **Binds:** UI tests, route smoke tests, localization parity, selector stability, and support safety.
- **Prevents:** accidental drift from FrontComposer/Fluent composition, raw controls, unsupported routes, or unsafe rendered output.
- **Rule:** every UI surface change updates focused bUnit/conformance coverage; guards are not loosened without an explicit approved story.

### AD-12 - Command Flows Share One FrontComposer Command Posture [ADOPTED]

- **Binds:** FR-10..FR-17, FR-19, FR-24..FR-25, and CP-2..CP-8.
- **Prevents:** independent command flows choosing optimistic success, concurrent submits, bulk action, toast batching, or bypassing preview and gating.
- **Rule:** Admit one active command per interactive circuit and aggregate. A pending command holds its aggregate lease while unrelated aggregates may proceed. FrontComposer supplies the shared controls. Tenants checks admission for rendering, dispatch and eligible delivery retry.
- **Unresolved attempts.** Continue tracking the original message until terminal evidence or an operation-specific end to local tracking. A membership projection timeout changes the displayed outcome to `UnableToVerify`. Add-member, change-role and remove-member keep the lease and the original recovery handle, including across read-only navigation. [Membership recovery](../../../docs/quickstart.md#ui-membership-projection-wait)
- **Ending local tracking.** Enable, disable, set-configuration and remove-configuration can release their own lease on explicit abandonment or expiry of their bounded retention period. Set-configuration holds its lease while the local dispatch is running, even if its retention window expires. Remove-configuration invalidates outstanding local work before releasing its lease so a late completion cannot affect a newer attempt. The remote outcome stays unknown. [Set-configuration release](../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor) · [Remove-configuration release](../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/RemoveTenantConfigurationFlow.razor)
- **Recovery after release.** Ending local tracking neither cancels nor resends the remote command. Authorized reads and audit remain available subject to their own evidence rules. A late result belongs to the original attempt. Before a subsequent write, obtain current authoritative evidence for that action, repeat its admission checks and review a new preview wherever required. Give the new attempt its own message ID. [Lifecycle decision](../tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-disable-or-enable-tenant-with-complete-preview-plan.md) · [Configuration set](../tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-set-namespaced-configuration-with-complete-preview-plan.md) · [Configuration removal](../tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-remove-configuration-key-with-complete-preview-plan.md)
- **Confirmation.** Require the command-specific postcondition on an authoritative read and qualifying evidence beyond the pre-submit baseline. Use `already applied` only when the operation explicitly defines that outcome and authoritative evidence establishes it. Examples include an authorized same-role NoOp and a `UserNotInTenant` removal rejection followed by a fresh read proving the target is absent. Both describe the observed state without attributing a change to this attempt. [Removal rejection and re-query](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveMemberCommandSnapshotTests.cs)
- **Metadata edits.** `UpdateTenant` emits `TenantUpdated` even for identical metadata. If the submitted values already matched the baseline, confirmation requires matching tenant detail and qualifying audit evidence attributable to this attempt. Without that audit evidence, matching values and an unrelated version advance leave the outcome `unable to verify`. [Metadata confirmation](../../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantUpdateMetadataCommandSnapshot.cs) · [Same-value regression cases](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantUpdateMetadataCommandSnapshotTests.cs)
- **Membership changes.** For an add, role change or removal, require a current authoritative tenant detail read showing the intended result. The tracked attempt must have event evidence (`EventsStored`, `EventsPublished` or completion with a positive event count). Preserve that evidence across later status reads. A completion with no event count cannot establish it alone. Use the [shared membership check](../../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantMembershipCommandProvenance.cs) for ordered advancement beyond the captured baseline, including its one-way transition from a legacy version to a tenant sequence. A regression or arbitrary change between opaque versions cannot confirm a write. [Regression cases](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantAddMemberCommandSnapshotTests.cs#L80-L99)
- **Removal confirmation.** The [removal snapshot](../../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantRemoveMemberCommandSnapshot.cs#L314-L339) also requires the projection to reach the committed sequence for this attempt. When the baseline is ordered, the committed sequence must exceed it. Verify the receipt separately.
- **High-impact actions.** Before opening the preview, dispatching or retrying delivery, recheck caller authority, projection freshness under AD-8, input validity, required gateway capabilities, circuit and aggregate admission, and a measured viewport that can show the complete safety context. For lifecycle and configuration controls, check reflected authority first. When it is missing or indeterminate, show the permission reason and withhold tenant freshness, state and domain outcomes. At dispatch and retry, also match the reviewed preview to the current target and consequences. Phone layouts are read-only for these actions. An unknown or unsafe measurement, including after resize, blocks the write and displays the reason. Authorized read-only triage and status lookup remain available. [Responsive requirements](../prd-tenants-2026-06-02/prd-tenants-2026-06-02.md) · [Member removal](../../../src/Hexalith.Tenants.UI/Components/Tenants/Members/RemoveTenantMemberFlow.razor) · [Administrator controls](../../../src/Hexalith.Tenants.UI/Components/Pages/GlobalAdministratorsPage.razor)
- **Recovery:** First-member bootstrap requires an active tenant with no prior membership. Restoring an owner on a previously populated, ownerless tenant requires a global administrator. Removing the last tenant owner carries a warning and additional confirmation. Independently, verified global-administrator standing of the target member also requires elevated confirmation, even when other owners remain. Show unresolved platform standing as unknown. The removal changes tenant membership only. Removing platform authority is a separate governance command, and the domain prohibits removing the last global administrator. [Member removal requirements](../../../docs/tenants-ui-remove-user-from-tenant-journey-spec.md#32-cases-requiring-elevated-friction)
- **Proof:** For a correction, verify the exact attempt and its committed sequence. Confirm only when a fresh, ordered projection of the same aggregate reaches or exceeds that sequence and shows the intended effect. Keep the original receipt. Tenant correction reports `MissingSupport` for pairing and clears the pair. Governance may link two receipts only after reauthorization in the originating circuit and independent protected evidence for the source and corrective attempt. For member removal, show the tenant, target and current role with the other seven [required preview facts](../../../docs/tenants-ui-remove-user-from-tenant-journey-spec.md#21-preview-content-enumerated-exactly). Require proof capability before dispatch and stable, complete evidence for the exact attempt and sequence before exposing the receipt. A confirmed local change can outlive an inconclusive audit read. [Correction contracts and acceptance](../prd-tenants-2026-06-02/prd-tenants-2026-06-02.md)

### AD-13 - The UI Host Is Domain-Owned; Orchestration Is Platform-Owned [ADOPTED]

- **Binds:** deployment, local orchestration, auth/service references, and containerization.
- **Prevents:** moving Tenants domain UI into FrontComposer, shipping it as a NuGet package, adding Dockerfiles, expanding a repository-owned AppHost/Aspire surface, or duplicating shared hosting and ServiceDefaults infrastructure.
- **Rule:** `src/Hexalith.Tenants.UI` is a publishable app/container owned by this repository; distributed orchestration belongs to a platform/composing host. The existing `src/Hexalith.Tenants.AppHost` is transitional legacy to migrate or remove and must not gain shared hosting plumbing.

### AD-14 - Production Operations And Scaling Are Platform-Governed [ADOPTED]

- **Binds:** NFR-1..NFR-5, container deployment, configuration, secrets, health, telemetry, and replica count.
- **Prevents:** embedding secrets, treating UI memory as durable truth, shipping bespoke observability, or scaling InteractiveServer with incompatible key/session/cursor assumptions.
- **Rule:** externalize configuration and secrets; consume shared health, telemetry, and non-root SDK-container defaults; keep persistent truth outside the UI host; and do not scale InteractiveServer beyond one replica until shared DataProtection, circuit/session routing, and cursor durability are verified. Both public REST and domain hosts require valid Production OIDC at startup. Run the four hosted route suites on one Tenants revision with its shipping packages. Require independent evidence for the catalog owner profile.
- **Executable host provenance.** In disposable package-mode CI, select the EventStore host commit declared by Builds for the shipping EventStore version. Require that checkout to match the producer commit in the restored `Hexalith.EventStore.Aspire` package. Verify the AppHost package hash against the restore. For AppHost, domain, API and UI, record each runtime target, manifest SHA-256 and verified package identities. [Host selection](../../../scripts/prepare-bootstrap-compatibility.sh) · [Package and runtime verification](../../../scripts/prepare-source-catalog-profile.py)

### AD-15 - Downstream Access Requires a Verified Consumer Checkpoint [ADOPTED]

- **Binds:** FR-12, NFR-2 and NFR-3, access-enforcing subscribers and membership revocation.
- **Prevents:** a consumer granting protected access from an incomplete history after a delayed removal or restart.
- **Rule:** Each enforcing consumer reads a durable, shared, consumer-owned checkpoint for the tenant. On a sequence gap, withhold usable state, recover from authorized stream history and persist recovered state and sequence together with optimistic concurrency. Commit only contiguous progress. On a conflicting write, reload and retry without regressing the sequence. Acknowledge a delivery only after its outcome is durable. Check the authenticated subject and required role against a healthy snapshot of an active tenant. If the snapshot is unavailable or behind a known required sequence, deny or defer protected work. A healthy snapshot covers the observed prefix. Local UI confirmation describes Tenants only. The sample's membership and configuration readouts are Development-only. [Consumer integration contract](../../../docs/idempotent-event-processing.md)

### Conformance and qualification, 20 November 2026

**Updated 30 December 2026.** The table lists current checks. The dated results below apply only to the candidates tested.

The direct REST client and protected search cursor implement the July transport and paging decisions. Platform ownership of orchestration remains the target. The repository AppHost still composes the local topology. The standalone UI still lacks shared health and OpenTelemetry wiring. Keep it single-replica pending verified shared Data Protection, circuit routing and cursor durability.

Both the public REST and domain hosts validate Production OIDC before serving. Require an HTTPS authority and discovery, expected issuer and audience, and an explicit asymmetric signing algorithm. Development signing keys are refused in Production. The UI host uses server-side OIDC sign-in and relays the caller's token. [Production authentication settings](../../../docs/production-auth-readiness.md)

| Qualification check | Owner | Acceptance evidence |
| --- | --- | --- |
| Hosted release qualification | Release owner | Require `rest` (cold bootstrap and authenticated REST), `persisted` (worker-backed delivery and persisted state), `anonymous-ui` (access denial) and `authenticated-ui` (authorized browser flows) on the same candidate and shipping package set. Verify the EventStore producer, restored packages and runtime manifests as required by AD-14. |
| Catalog ownership | Tenants integration owner | Run the separate `catalog-owner` profile. The [owner test](../../../tests/Hexalith.Tenants.IntegrationTests/SourceCatalogOwnerProfileTests.cs#L25-L49) checks the committed catalog across four hosts. It also checks bootstrap, persisted effects and REST reads. Record this evidence separately from the four hosted route results. [Profile registry](../../../scripts/run-product-integration.py#L24-L28) · [Qualification guide](../../../docs/development-route-catalog.md#L89) |
| First access-enforcing consumer | Consumer deployment owner | Demonstrate authorized history access, durable shared state and correct access after a delayed removal and restart. |
| Deployed identity | Deployment owner | Verify real issuer, audience, discovery TLS, ingress and key rotation. Record redacted evidence. |
| Tenant-index capacity | Deployment owner | Measure index size, write contention and update latency at representative load. Preserve the same index version for equivalent replayed state. Revisit partitioning when deployed measurements justify it. |

**November evidence.** All four hosted route suites passed for Tenants `9196587b`, including their package provenance checks. [Candidate evidence](../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md)

The September audit-grid reference run passed for 500 entries and 50-row pages. The approved p75/p95 budgets are 2.5/4.0 seconds for initial render, 1.5/3.0 seconds for results and 200/500 milliseconds for feedback. Qualify the release candidate on the dedicated environment and repeat after relevant audit query, BFF, grid or paging changes. The audit-grid result and tenant-index capacity check measure different workloads. [Performance contract](../tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md) · [November audit](../sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md) · [Open owner checks](../archive-v6/sprint-status.yaml)

### Deferred Decisions

- Tenants UI can offer an all-users inventory only after the API provides an authorization-scoped query.
- Replace approved fallbacks when FrontComposer ships reusable equivalents.
- Expose freshness `aging` only when EventStore provides the necessary projection metadata on the wire.
- Revisit multi-replica cursor durability when shared DataProtection/cursor durability lands.
- Remove the repository-owned AppHost when a platform/composing host owns the full Tenants topology.
- Claim RTL/WCAG 2.2 only after the pinned Fluent/FrontComposer behavior is verified.
- Tenants UI must obtain separate approval and an audited display policy before revealing sensitive values. AD-9 governs current configuration display.

## Project Context Analysis

### Requirements Overview

**Functional Requirements — 25 FRs across 9 feature groups, in 3 build phases.**
The PRD defines FR-1..FR-25 as **UI composition over an already-built event-sourced
backend** (no backend endpoints, no contract reshaping). They collapse into two
construction patterns:
- **Read/projection surfaces** (FR-1..FR-9, FR-18; audit-read FR-20..FR-23) — compose
  six REST read categories through the FrontComposer/DataGrid composition: cursor
  pagination (never offset/limit), conditional ETag reads with verified freshness, and authorization-scoped results.
  Phase 2a was the original read-only milestone. Later phases delivered permission-gated commands.
- **Custom command flows** (FR-10..FR-17, FR-19, FR-24..FR-25) — *not generated CRUD*;
  each dispatches `POST /api/v1/commands` and tracks an async
  `accepted → projection-confirmed → audit-available` lifecycle, with server-side BFF-assembled
  Consequence Previews and Audit Evidence Receipts (no new backend endpoints).
Phasing: **2a/MVP** (read: FR-1..9, FR-18) → **2b** (first commands: FR-10/11/13/14)
→ **2c** (high-impact + audit + recovery: FR-12/15/16/17/19/20–25). Epic 5 now provides
backing stories for FR-20..FR-25, including the flat audit DataGrid, support-safe receipts,
audit availability, tenant correction and independently verified governance proof (AD-12). Epic 4
Stories 4.2 and 4.3 now provide FR-19 global-administrator grant/remove command support in the
fixed `global-administrators` scope.

**Non-Functional Requirements — the honesty contract is the architecture driver.**
- **NFR-3 Reliability/consistency (defining):** eventually-consistent, event-sourced;
  projection is the source of truth; correct under at-least-once delivery + projection
  lag; under Blazor InteractiveServer the UI re-derives truth from server-side BFF reads and
  never resurrects optimistic success.
- **NFR-2 Security/authorization:** server-enforced at API (L1) + domain RBAC (L2); the
  UI **reflects, never enforces**, and must stay safe even if it misjudges; role-scoping
  derived from authenticated scope, operation permissions and authoritative membership or governance state.
- **NFR-1 Performance/freshness:** cursor pagination + conditional requests (ETag/304);
  the approximately one-second warm tenant-read target is provisional. The September audit-specific budgets and candidate qualification are recorded above.
- **NFR-4 Observability/testability:** stable automation selectors/component contracts —
  never keyed on row text or color.
- **NFR-5 No data-store edits:** corrections are forward compensating commands only.
On top sits the **CP-1..CP-10 interaction contract** (five truth dimensions, fail-closed
gating, non-collapse invariant, SignalR-nudge-only, consequence-preview-before-
destruction, asymmetric high-risk, correct-forward-never-undo, canonical-vocabulary-
verbatim) — translating directly into a **shared typed UI truth-state model**.

**Scale & Complexity:**
- Primary domain: **Web frontend** — a Blazor InteractiveServer domain UI composed on the
  **Hexalith.FrontComposer** shell, consuming an event-sourced CQRS backend over
  REST + DAPR/SignalR. .NET 11 and Fluent UI Blazor 5.1.0.
- Complexity level: **HIGH.** Drivers: eventual-consistency correctness as the core
  thesis; a 5-dimension truth-state model with casing-significant canonical vocabularies
  for badges, lifecycle, feedback, reasons, freshness and audit (AD-7) and a strict
  non-collapse invariant, role-scoped authorization, FrontComposer dependencies,
  accessibility, localization, responsive controls and support-safe evidence.
- Implemented architectural surface: the **Blazor InteractiveServer UI host** plus shell
  composition, query and command gateways, typed lifecycle/truth snapshots,
  authorization reflection, localization, and domain UI components over FrontComposer.

### Technical Constraints & Dependencies

- **Consume-only backend (fixed):** six read categories (`GET /api/tenants`,
  `/api/tenants/{tenantId}`, `/api/tenants/{tenantId}/users`, `/api/users/{userId}/tenants`,
  `/api/tenants/{tenantId}/audit`, `/api/global-administrators`, with governance audit at `/api/global-administrators/audit`) + `POST /api/v1/commands` +
  `GET /api/v1/commands/status/{messageId}`. The server-side BFF assembles receipts and previews
  from approved read-model fields without adding endpoints.
- **FrontComposer owns shared UI.** Per repo domain-
  boundary policy, missing shared UI capability belongs in FrontComposer, not Tenants.
  The June 5 Story 1.0 spike recorded that `FC-LYT`, `FC-CMD`,
  `FC-CNC`, `FC-A11Y`, `FC-L10N`, and `FC-DOC` had shared contracts; `FC-TBL` is available
  with a resolved Tenants boundary; `FC-AUD` and `FC-CNS` remain covered by Product/UX-approved fallbacks;
  `FC-TOK` remains a missing shared capability covered by Tenants' canonical vocabulary
  and verified Fluent semantic/icon mapping until a shared token contract exists. The
  FC-AUD/FC-CNS/FC-CNC fallbacks are Product/UX-approved (2026-06-03 - see the
  Fallback Approval Record, `fallback-approval-record-2026-06-03.md`). `FC-TBL` does
  not provide cursor pagination, safety-column pinning, or the distinct tenant-list
  presentations required by AD-7. Story 1.2 resolved the Epic 1 path by composing a Tenants-specific
  `TenantDataGrid` from Fluent/FrontComposer primitives while keeping generic reusable
  cursor/pinning/list-state capability as a FrontComposer concern.
- **Fluent UI Blazor 5.1.0** — exact token/component/ARIA names
  verified against the pinned package at build; none asserted available without check.
- **Build baseline, 30 December 2026.** Tenants targets `net11.0`. [global.json](../../../global.json) selects SDK 11.0.101 with latest-patch roll-forward. The [AppHost](../../../src/Hexalith.Tenants.AppHost/Hexalith.Tenants.AppHost.csproj#L1) selects Aspire AppHost SDK 17.0.2. Source debugging is opt-in.
- **Package selection.** [Tenants build properties](../../../Directory.Build.props) import the Builds catalog for EventStore, McpCli, FrontComposer, Memories and PolymorphicSerializations. For each candidate, verify its recorded Builds revision and restored packages. The [catalog at the reviewed gitlink](https://github.com/Hexalith/Hexalith.Builds/blob/1d72b6423af72badf922eec5fa673f1051e550dd/Props/Directory.Packages.props) selects EventStore 8.1.0, McpCli 6.0.6, FrontComposer 6.6.2 and Memories 4.6.0. A different local checkout cannot establish the shipped versions.
- **Runtime evidence.** Record the Dapr runtime and CLI versions exercised by each candidate. The [November validation](../architecture-tenants-2026-11-20/validation/2026-11-21/validation-report.md) describes the earlier catalog and hosted runs.
- **Identity.** Canonical public tenant IDs are 1–64 ASCII letters, digits or hyphens, with alphanumeric endpoints. Normalize to lowercase without trimming. User IDs retain their literal identity. Duplicate canonical grants, malformed grants and the reserved public tenant `system` fail closed. The client supplies the operation’s declared scope. The receiving service verifies it against the catalog. Internal stream identities stay private. [Identity and scope rules](../../../docs/production-auth-claim-contract.md)

- **Async, eventually-consistent integration:** commands return `202` + correlationId;
  confirmation requires the command-specific evidence in AD-12. DAPR pub/sub is at-least-once;
  **SignalR projection notifications are freshness nudges only.**
- **Cursors:** opaque, protected and scope-bound (AD-2 and AD-10); multi-replica
  durability is an open backend gap (Epic 11) — UI must handle cursor invalidation.
- **Auth/claims:** Use the authenticated subject, catalog permissions, canonical tenant grants and persisted domain authority. A global-administrator role hint alone cannot grant access. Production bearer validation at both hosts follows AD-14.

- **Repo/build conventions:** `.slnx` only; central package versions; no copyright headers;
  `ConfigureAwait(false)`; xUnit v3 + Shouldly (+ bunit/Playwright); SDK containers (no
  Dockerfiles); Conventional Commits.
- **UI host placement — resolved by AD-13:** `src/Hexalith.Tenants.UI` is a domain
  presentation host owned by this repository. Distributed orchestration belongs to a
  platform/composing host; the existing repository AppHost is transitional and must not
  accumulate shared AppHost, Aspire, ServiceDefaults, or generic hosting capability.

### Cross-Cutting Concerns Identified

1. **Truth-state / honesty model (CP-1..CP-4)** — one shared client model behind every
   surface; never collapse `accepted`/`confirmed`/`audit available`; never show
   unconfirmed success.
2. **Authorization reflection (CP-9 / NFR-2)** — every actionable element reflects server
   auth, fail-closed; the UI is never the gate.
3. **Freshness & eventual consistency (NFR-3)** — ETag/304 + projection-as-truth + Blazor
   InteractiveServer circuit-reconnect re-derivation.
4. **Support-safety / privacy (§10)** — no tokens, payloads, correlation-ids, raw metadata,
   or PII in any surface/log/receipt/copy; safe localized rejection text only.
5. **Accessibility.** Retain WCAG 2.1 AA, non-color cues, live-region announcements and a way to complete or exit every workflow, including fallback flows. WCAG 2.2 remains conditional. See [process patterns](#process-patterns) for the open announcement decision.
6. **Localization** — Tenants owns whole-string domain resources with indexed composite-format arguments. FrontComposer owns shell copy (AD-9).
7. **Canonical state vocabularies (CP-10)** — verbatim, casing-significant; a single shared
   enumeration source across components.
8. **Command lifecycle & idempotency** — `messageId` idempotency key; async confirm;
   eligible retries reuse the message ID. Tenants enforces admission per circuit and aggregate (AD-12).
9. **FrontComposer dependency & fallback governance** — the build-readiness gate this
   architecture must convert into an actionable resolution + sequencing plan.
10. **Testability/automation (NFR-4)** — stable selectors/component contracts pervade all
    components.

## Starter Template Evaluation

### Primary Technology Domain

.NET 11 Blazor web application (interactive, server-rendered) — a domain UI composed on the
**Hexalith.FrontComposer** shell with **Microsoft Fluent UI Blazor v5**, consuming the existing
Tenants/EventStore REST + DAPR/SignalR backend. The implemented host is
`src/Hexalith.Tenants.UI`; the starter evaluation below is retained as decision history.

### Starter Options Considered

This is not a "pick a JS starter" decision; the ecosystem dictates the stack. Three
foundations were evaluated, grounded in the initialized submodules:

1. **New Blazor host composing the FrontComposer Shell** *(recommended)* — satisfies the PRD/UX
   "Operations Shell = FrontComposer shell" mandate and the repo domain-boundary policy (shared
   UI lives in FrontComposer, not Tenants). The Shell provides shell layout (FC-LYT), navigation
   from registered domain manifests, the projection DataGrid (FC-TBL), command dispatch, and
   theming. Typed Tenants state remains domain-owned under AD-4 and AD-7. FC-LYT readiness is closed.
2. **Standalone Fluent UI Blazor app, no FrontComposer Shell** (the `EventStore.Admin.UI`
   pattern) — technically viable, but contradicts the Operations-Shell requirement and the
   boundary policy; retained only as the **constrained fallback** if FC-LYT never resolves.
3. **Generic `dotnet new blazor`, no FrontComposer** — rejected; fails the composition mandate
   and would re-implement shared shell scaffolding inside Tenants.

The June selection used the EventStore InteractiveServer reference hosts and a prerelease Fluent build. The current Tenants host uses the catalog versions above. `Hexalith.FrontComposer.Cli` provides local inspect/migrate tooling. Operator capabilities require a decorated contract, enrollment and authorization in McpCli. Hard deletion is outside the UI and has no approved operator enrollment.

### Selected Starter: `src/Hexalith.Tenants.UI` Blazor host composing the FrontComposer Shell

**Rationale for Selection:**
It is the only foundation that satisfies the "Operations Shell within a FrontComposer shell"
requirement and the domain-boundary policy. Epic 1 reuses FrontComposer shell/layout contracts and
uses Tenants-specific read components where FC-TBL does not meet cursor/safety-state needs, while
inheriting Fluent v5 + theming + manifest-driven navigation instead of rebuilding them in Tenants.
The implementation mirrors the proven EventStore reference UIs for host bootstrap, auth, and
backend access. (Option 2 remains a historical fallback path.)

**Historical initialization command** *(the host is now implemented):*

```bash
# from repo root: create the Blazor Web App host, then wire FrontComposer + Fluent
dotnet new blazor -n Hexalith.Tenants.UI -o src/Hexalith.Tenants.UI \
  --interactivity Server -f net10.0
# then: add to Hexalith.Tenants.slnx; reference Tenants.Client (+ a ServiceDefaults);
# add FrontComposer.Shell + Fluent UI Blazor packages (versions via Directory.Packages.props);
# compose the shell in MainLayout and register the Tenants domain manifest.
```

> The implemented host uses Blazor InteractiveServer (`AddInteractiveServerComponents` and
> `AddInteractiveServerRenderMode`). No package versions go in `.csproj` files; versions stay in
> central `Directory.Packages.props`.

**Architectural Decisions Provided by Starter:**

**Language & Runtime:** C# / .NET 11 (`net11.0`, [SDK selection](../../../global.json)), `Microsoft.NET.Sdk.Web`;
Nullable + ImplicitUsings + `TreatWarningsAsErrors` + `ConfigureAwait(false)` per repo props.

**UI / Styling:** Microsoft Fluent UI Blazor v5 (`5.1.0`) from the central package catalog; semantic theme roles, no bespoke palette; Fluent type ramp /
shapes / elevation. Tenants references the centrally selected Fluent package; tokens/ARIA verified
against the pinned package at build. UI uses FrontComposer or Fluent v5 components, never raw
`<button>/<input>/<select>/<textarea>`, and expresses page/section layout and spacing through
Fluent layout primitives (`FluentStack`/`FluentGrid`) and Fluent design tokens rather than
component-local layout/typography CSS. Raw semantic landmarks (`<header>/<section>/<nav>`),
description/bullet lists, and `<a>` nav links remain the documented fallback where Fluent v5 has
no equivalent (governance allowlist in `DomainUiFluentConformanceTests`). See
`sprint-change-proposal-2026-06-18-fluent-only-components-and-styles.md`.

**Shell / Composition:** Hexalith.FrontComposer.Shell — shell layout (FC-LYT), navigation from
registered domain manifests, projection DataGrid (FC-TBL), command dispatch and theming.
The [UI host](../../../src/Hexalith.Tenants.UI/Program.cs#L25-L30) calls `AddHexalithFrontComposerQuickstart`
and registers `TenantsFrontComposerDomain` through `AddHexalithDomain`.

**State Management:** typed immutable Tenants snapshots and lifecycle models under `State/`;
FrontComposer owns shell state, while Tenants owns domain truth state under AD-4 and AD-7.

**Backend access.** The BFF relays the caller through the generated REST API for reads and through the separately configured EventStore command/status endpoint for mutations. AD-6 and AD-8 govern scope and freshness.

**Testing:** bunit (component) + Playwright (E2E) + xUnit v3 + Shouldly; NFR-4 stable automation
selectors are first-class.

**Hosting:** project added to `Hexalith.Tenants.slnx`; the current repository AppHost remains
transitional local wiring while a platform/composing host becomes the owner of tenants,
eventstore, memories, identity, and UI references. SDK container support
(`EnableContainer`, `ContainerRepository=tenants-ui`), no Dockerfile.

**Foundation decisions (resolved in step-4 — Decisions):**
- **Render mode** — resolved to **InteractiveServer**. Earlier UX material assumed Blazor Auto
  (prerender→Server→WASM+reconnect), but the ecosystem reference UIs use InteractiveServer and
  Epic 1 implemented `AddInteractiveServerComponents` / `AddInteractiveServerRenderMode`.
- **Use the Shell vs. fallback custom layout** — tied to FC-LYT readiness.
- **Backend transport** — AD-6 records the implemented Dapr read path and separate command gateway.

Story 1.1 delivered the host and workspace bootstrap.

## Core Architectural Decisions

### Decision Priority Analysis

**Critical Decisions (made — block implementation):**
- **D1 Runtime model:** Blazor **InteractiveServer** + a **server-side BFF** in the UI host.
- **D2 Command confirmation.** Track the accepted command under its original message ID. Status, refresh or a projection notification can trigger an authoritative re-query. Confirm only when command-specific evidence satisfies AD-12.

- **D3 FrontComposer posture.** FrontComposer supplies layout and shared command controls. Tenants owns command-specific feedback, projection proof and the aggregate-scoped gate.
  FC-AUD/FC-CNS are delivered via the **approved fallbacks**
  (flat audit DataGrid, inline consequence text).
- **D4 Localization ownership:** **Tenants-owned** whole-string `.resx` keys; inherit only
  shell-chrome strings from `FcShellResources`.

**Important Decisions (made — cascade from D1–D4):**
- **D5 Truth-state model:** shared typed immutable truth/lifecycle snapshots plus a
  casing-faithful **canonical-vocabulary library**; no specific state framework is required.
- **D6 Freshness.** The server classifies the persisted projection write time (`IReadModelFreshness.ProjectedAt`) using configurable age thresholds. An idle projection can age without delivery lag. The BFF combines the wire stale flag with separate projection-lifecycle evidence under AD-8. The stale flag maps aging to current. `Refreshing` is a UI state.
- **D7 Authorization reflection:** **server-side** claims→action-availability service.
- **D8 Support-safety:** **server-side** receipt/preview/redaction assembly.
- **D9 Cursors:** opaque and scope-bound. Ordinary workspace paging can round-trip its cursor in the URL. Keep search and search-fallback continuations in circuit state. On invalidation reload page one.
- **D10 UI host placement:** **`src/Hexalith.Tenants.UI`** in the Tenants repo, governed by AD-13.

**Deferred Decisions (post-MVP, with rationale):**
- The warm tenant-read target awaits product acceptance. Story 5.1 owns the approved audit-specific budgets.
- Freshness threshold tuning (product/ops input; code defaults stay conservative and config-owned).
- RTL shipping (Open Q#6), WCAG 2.2 confirmation (against the pinned Fluent build),
  and any future sensitive-value reveal. AD-9 governs display of approved configuration keys.

### Data Architecture

No database decision — the UI **owns no datastore** and never writes one (NFR-5); it consumes
existing projections only.
- **Read access:** a typed query gateway in the BFF covering the six REST read categories, using the
  `Hexalith.Tenants.Client`/`.Contracts` DTOs (`PaginatedResult<T>`, `TenantSummary`,
  `TenantDetail`, `TenantMember`, `UserTenantMembership`, `TenantAuditEntry`).
  - **Transport:** `TenantsRestQueryClient` invokes `tenants-api` through Dapr. The generated REST controller uses the authenticated internal EventStore path. The UI consumes the exact REST routes and conditional metadata in AD-6 and AD-8. [BFF registrations](../../../src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs)

- **Freshness and caching (D6).** The server issues conditional reads. The BFF applies AD-8 to both the stale flag and the projection lifecycle before reusing a cached result or enabling an action. The badge uses the shared freshness states and the UI's transient refreshing state.
- **Cursors (D9):** opaque and scope-bound. Ordinary workspace links can round-trip an opaque cursor. Search continuations stay in the circuit; on invalidation re-query page 1 with an honest "list refreshed" notice; multi-replica
  durability treated as **not-yet-guaranteed** (backend Epic 11).
- **Client read-model:** typed server-side UI snapshots are the runtime cache; the re-queried
  projection is authoritative; **last-confirmed projection is retained separately from
  in-flight intent** (non-collapse, CP-3).

### Authentication & Security

- **UI sign-in.** When OIDC is configured, FrontComposer supplies the InteractiveServer authentication bridge and relays the signed-in user's access token server-side. Both bearer-protected hosts enforce their Production startup contract (AD-14).
- **Authorization reflection (D7).** The UI derives availability from the trusted subject, operation-specific permissions, projection facts and current scope. The receiving service verifies the request and the domain enforces authority. Indeterminate authority blocks the action.

- **Support-safety (D8):** NarrativePayload→receipt assembly, consequence-preview assembly, and
  rejection→text mapping all run in the BFF; only safe, localized, **redacted** projections reach
  the browser. Never client-side: tokens, payloads, correlation-ids, raw metadata, PII, stack
  traces. Domain rejections (RFC 7807 at the boundary) map to safe localized strings via a
  Tenants-owned catalog keyed by each rejection's safe reason code.

### API & Communication Patterns

- **Backend transport:** server-to-server from the BFF to direct Tenants REST query endpoints
  and the EventStore command endpoint, with AppHost/DAPR service discovery. **No new backend
  endpoints.** Query reads must not use the generic EventStore query gateway (AD-6).
- **Command dispatch:** `POST /api/v1/commands` with a client-generated **`messageId` (ULID)**
  idempotency key. Tenant-management commands use `platform:tenants` and governance commands use
  `platform:global-administrators` with the exact catalog permission and target aggregate. Acceptance returns `202` + `correlationId`.
- **Tracked status (D2).** Look up the original message ID under its platform scope. For an ordinary lookup require the tracked correlation. Verify the message and aggregate before treating an aggregate-specific status as belonging to the attempt. The gateway accepts an ordinary status with an omitted tenant, domain or numeric status code when the other checks pass. An explicitly conflicting field invalidates the match.
- **Governance recovery and correction proof.** To recover a missing correlation for global administration, require the original message ID, internal tenant, governance domain, fixed aggregate and a nonblank returned correlation. To use a committed sequence as correction evidence, require verified identity and explicit matching tenant, domain and aggregate, completed status with its matching numeric code, and a positive event count no greater than the positive committed sequence. An ordinary status observation can trigger a re-query. Confirmation still requires the projection and operation-specific evidence in AD-12. [Command gateway](../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs) · [Incomplete-scope regression](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs#L2102)

- **Submission recovery.** Use the operation-specific rejection when the gateway identifies one. For `TenantAlreadyExists`, refresh the list or open the visible tenant. A bare HTTP 409 on membership submission with no delivery-uncertainty signal is a failed submission. A bare 409 alone supplies no tracking reference or basis for resending the command. An eligible retry after ambiguous delivery uses the original `messageId` and repeats the admission checks in AD-12. [Gateway classifications](../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs) · [Membership cases](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs)
- **Status recovery.** Once a tracking reference exists, look up the original `messageId` under the same authorized scope. HTTP 409 from that GET leaves the status unknown. A successful, identity-matched status response carrying the verified reason `ConcurrencyConflict` directs the operator to retry status lookup. [Command gateway](../../../src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs)
- **Tenant search.** `MemoriesClient.SearchAsync` returns candidate IDs in `ScoredResult.SourceUri`. The BFF hydrates eligible rows through the authorized Tenants detail read. AD-10 governs lifecycle-event publication, paging and fallback. The [Memories integration handoff](../memories-search-index-handoff-2026-06-21.md) records the provider contract.

### Frontend Architecture

- **Render mode:** Blazor **InteractiveServer**; components kept render-mode-agnostic where
  practical to preserve a future Auto option. Root composes `FluentProviders` + the FrontComposer
  shell. InteractiveServer supersedes the earlier UX assumption of Auto.
- **Shell composition:** compose `Hexalith.FrontComposer.Shell` and register exactly one
  `/tenants` shell entry. The workspace owns Tenants and Users tabs/scope modes; tenant detail,
  Global Administrators, and Audit remain contextual or policy-gated routes (AD-1 and AD-2).
  Story 1.2 resolved the FC-TBL caveat with Tenants-specific grid/table components while generic
  reusable grid capability remains FrontComposer-owned.
- **Truth-state model (D5).** Components use the shared, casing-faithful types for badge, lifecycle, feedback, reason, freshness and audit outcomes. Preserve the distinction between accepted, projection-confirmed and audit-available. AD-7 defines receipt and list presentation. Degraded and unverifiable results cannot announce success.
- **Routing:** shell-managed routes + deep-linkable tenant detail; selection/filters/scroll
  preserved across navigation.
- **Localization (D4).** Tenants owns whole-string domain `.resx` resources and supplies ordered arguments through `IStringLocalizer`. FrontComposer supplies `FcShellResources` for shell chrome.

### Infrastructure & Deployment

- **UI host and orchestration.** Tenants publishes the InteractiveServer SDK container `tenants-ui`. The repository AppHost currently wires the UI, public API, domain, EventStore, Memories and identity provider. AD-13 assigns long-term topology ownership to the composing platform.
- **Identity and operations.** Configure the UI's OIDC client separately from the REST and domain hosts' bearer validation. Shared health and telemetry integration on the standalone UI and the scaling evidence in AD-14 are outstanding.
- **Release.** Keep the four shipping-package route results and the mandatory `catalog-owner` result distinct. Apply AD-14 and verify the [host selection for each profile](../../../scripts/prepare-source-catalog-profile.py#L389-L405). Local builds, unit suites and restored manifests provide separate evidence.

### Decision Impact Analysis

**Implementation Sequence (historical build order):**
1. Bootstrap the UI host, shell composition, auth, BFF gateways, typed truth-state foundation,
   and canonical vocabulary.
2. Add read surfaces for FR-1..FR-9 and FR-18.
3. Add initial command flows for FR-10/11/13/14.
4. Add high-impact, audit, and recovery flows for FR-12/15-17/19/20-25.

The BFF implements AD-6. Use the [qualification table](#conformance-and-qualification-20-november-2026) for required checks and the [initiative handoff](../initiative-tenants.md#deployment-handoff) for deployment status.

**Cross-Component Dependencies:**
The **typed truth-state model**, **canonical-vocabulary library**, **BFF query/command gateway**,
**authorization-reflection service**, and **support-safety/redaction layer** are shared foundations
every surface depends on → built first. Story 1.0 recorded the June FrontComposer integration baseline. Tenants applies the per-circuit, per-aggregate admission rule in AD-12. The FC-AUD/FC-CNS/FC-CNC fallback **approvals are secured**
(2026-06-03 - see `fallback-approval-record-2026-06-03.md`). The `FC-TBL` caveat is resolved for
Tenants by Story 1.2 with Tenants-specific `TenantDataGrid` composition; reusable grid enhancement
remains FrontComposer-owned future work.

**Action items this architecture surfaces:**
- ✅ Product/UX approval for the **FC-AUD flat-audit**, **FC-CNS inline-consequence**, and
  **FC-CNC one-at-a-time** fallbacks — **secured 2026-06-03** (see `fallback-approval-record-2026-06-03.md`);
  the hybrid posture's fallback premise is confirmed.
- ✅ Record the **June FC-LYT / FC-CMD / FC-CNC baseline** with the FrontComposer team (Story 1.0)
  (2026-06-05; see `_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/evidence/story-1-0-spike-note-2026-06-05.md`).
- ✅ Resolve the **FC-TBL grid decision** before Story 1.2 tenant-list implementation — closed by
  Story 1.2 with Tenants-specific grid/table composition.
- ✅ Use string tenant and user IDs, InteractiveServer and the Users workspace tab for lookup.
  Member rows also offer contextual navigation to Users (AD-2).

## Implementation Patterns & Consistency Rules

### Pattern Categories Defined

**Critical conflict points:** ~10 areas where agents building surfaces could diverge — most
dangerously the **canonical state vocabularies**, **localization keys**, **automation selectors**,
the **tenant-list presentations**, and the **command-confirmation flow**. C# language/style is **not
re-stated** here — it is governed by [repository guidance](../../../AGENTS.md) (file-scoped namespaces, Allman,
`_camelCase` fields, `I`-prefix, `Async` suffix, namespace=folder, no copyright headers,
`ConfigureAwait(false)`, central package versions, `.slnx` only) and inherited verbatim.

### Naming Patterns

**Backend contract.** Bind to the backend-owned routes, DTOs, enums and rejection types in `Hexalith.Tenants.Client` and `.Contracts`. C# DTO properties use PascalCase. Generated REST responses use camelCase, as in the list response fragment `{"items":[{"tenantId":"tenant-alpha"}]}`. Preserve the declared enum names and treat `TenantId` and `UserId` according to their domain identity rules. [Generated-controller contract test](../../../tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs#L156)

**Razor components:** `PascalCase.razor`, one per file. Implemented shared/domain primitives include
`TruthStateBadge`, `AuditEvidenceReceipt`, `TenantDataGrid`, and `AuditDataGrid`; command flows are
named by domain intent. Folders are organized by actual surface: route components under
`Components/Pages/`, tenant surfaces under `Components/Tenants/`, user lookup/self-audit under
`Components/Users/`, and domain reusable views under `Components/Shared/`.

**State models:** `{Area}Snapshot` or `{Area}State` immutable records with explicit transition
methods; request and result models remain surface-specific while shared truth, freshness,
lifecycle, and audit vocabularies remain canonical across surfaces.

**Localization keys (D4).** Use dotted PascalCase keys under `Tenants.` and localize each message as a whole string. The English resource `Tenants.Configuration.Set.Description` reads `Prepare a scoped configuration change for tenant {0} with projection confirmation.` The Razor call `@Localizer["Tenants.Configuration.Set.Description", Context.TenantId]` supplies the tenant ID at index zero. Translations can reorder indexed arguments while preserving their meanings. [English resources](../../../src/Hexalith.Tenants.UI/Resources/TenantsResources.resx) · [French resources](../../../src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx) · [Configuration flow](../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor#L18)

**Automation selectors (NFR-4):** every interactive element/status carries
a kebab-case `data-testid` built from `tenants-`, the surface and the element — `tenants-tenant-list-row`,
`tenants-remove-user-confirm`, `tenants-truth-badge`. **Never** key a test on row text or color.

### Structure Patterns

```
src/Hexalith.Tenants.UI/
├── Components/            # Razor — by surface
│   ├── Pages/             # workspace, detail, audit, global-admin, and compatibility routes
│   ├── Tenants/           # tenant, member, configuration, lifecycle, and audit flows
│   ├── Users/             # my-tenants and user-membership lookup panels
│   ├── Shared/            # domain reusable views and truth-state primitives
│   └── Layout/            # FrontComposer shell composition
├── State/                # typed immutable snapshots and lifecycle/truth models by surface
├── Services/             # BFF gateways (query/command), authorization-reflection,
│                         #   support-safety/redaction, freshness, SignalR client
├── Resources/            # Tenants-owned .resx (D4)
└── Program.cs _Imports.razor wwwroot/js/
tests/Hexalith.Tenants.UI.Tests/   # bUnit + xUnit v3; {Class}Tests.cs (plural)
```

Tests live in a **separate `*.UI.Tests` project** (repo convention, never co-located); Playwright
E2E in its own tier.

### Format Patterns

- **Canonical state tokens (CP-10):** consumed from typed enums/records under `State/` and localized
  through `Resources/`, never hand-typed at call sites.
  Casing is significant — badge `audit pending` vs state-machine `audit_pending` stay distinct; **no
  agent unifies them**. The library is the single source.
- **Timestamps.** Show absolute times. Localize formatting except for audit grid and receipt timestamps, which use invariant `yyyy-MM-dd HH:mm:ss UTC` after UTC conversion. Localize the surrounding labels. Conversion cannot repair missing or invalid wire evidence. [Approved audit rules](../../../docs/tenants-ui-audit-evidence-and-compensating-recovery-spec.md#L42-L47)
- **Identifiers.** Display tenant and user IDs as strings. Copy the complete approved literal only after the authorized surface approves its kind and value (AD-9). Public tenant routes use the canonical tenant ID (AD-6).
- **Truth-state shape:** every status = `{ token + freshness + absolute-timestamp + accessible-name }`;
  color never the sole carrier (icon + text always present).

### Communication Patterns

- **State discipline:** immutable snapshots and pure transition methods; I/O stays in server-side
  BFF gateways/composition services. The **non-collapse invariant is enforced by the state model** —
  `accepted`, `confirmed`, and `audit available` are distinct fields and never overwrite the last
  confirmed projection with in-flight intent.
- **Command confirmation (D2).** A status update, refresh or notification can trigger an authoritative re-query. Apply the operation-specific rules in AD-12. For membership changes require the postcondition, tracked event evidence and ordered projection progress. Removal also requires reaching the committed sequence. An identical metadata edit also requires audit proof for this attempt (AD-12). Corrections require the fresh, ordered projection of the same aggregate to reach the verified attempt's committed sequence and show its intended effect. Receipt availability follows its own proof contract (AD-12).
- **Idempotency.** Allocate one ULID `messageId` per command attempt and reuse it for an eligible delivery retry and status lookup. Correlation is protected matching evidence and remains server-side.

### Process Patterns

- **Tenant-list presentation.** Render `Ready` rows and route `Loading`, `Empty`, `FilteredEmpty`, `Error`, `Unauthorized`, `Stale`, `Degraded` and `SearchPageEmpty` through the shared list-state presentation (AD-7). Offer reset for filtered results, refresh for stale data, and the available actions for degraded data. A search page with no visible hits says nothing about the complete tenant list.
- **Preview eligibility.** Validate inputs, authority and freshness before opening any consequence preview. For high-impact actions, apply AD-12 at preview, dispatch and delivery retry. Recheck measured viewport safety after resize and display the reason whenever required safety context cannot fit.
- **Error and rejection handling.** Select a localized reason and a named recovery action for each failure under the API recovery rules. Offer forward corrections. Keep undo, rollback, hidden edits, raw problem details, payloads and stack traces out of operator-facing recovery copy.
- **Live-region politeness.** Use announcement intent independently of color or visual severity. Use assertive announcements for rejection, failure, inability to verify and destructive blockers. Use polite announcements for routine progress. Never announce success before projection confirmation.
- Product and UX still need to resolve the [announcement rule for degraded reads](#architecture-validation-and-handoff).
- **Focus:** every modal/preview traps focus; `Esc`/cancel is a **safe non-committing** escape; focus
  **returns to the launching control** on close/cancel/submit/failure.

### Enforcement Guidelines

**All AI agents MUST:**
- Use the typed canonical state enums/records verbatim (casing-significant) — never hand-type a
  token or unify badge vs state-machine forms.
- Route every backend call through a **BFF gateway**; never call the API from the browser or place
  tokens/payloads client-side.
- Apply D2 and AD-12 before announcing confirmation. A notification alone cannot confirm an attempt.
- Localize via Tenants `.resx` whole-string keys; never assemble fragments.
- Give interactive elements stable, surface-specific test IDs such as `tenants-remove-user-confirm`.
- Render the typed list outcomes in AD-7 and apply AD-12 to action availability and recovery.

**Pattern Enforcement:** bUnit checks distinct list and audit outcomes and accessible cues beyond color. Playwright
asserts the required acceptance scenarios (stale projection, rejected command, unknown
confirmation, audit unavailable, last-owner warning, permission-missing, command accepted but still
projection-pending, focus escape/cancel no-commit, and data unavailable but not authorization-denied)
keyed on `data-testid`; a guard test fails any surface that references a raw state literal instead of
the Vocabulary library. Command-flow tests must show that a retained attempt blocks siblings on the same aggregate while another aggregate can proceed. Exercise the operation-specific release and recovery rules in AD-12.
Record shared pattern changes here and keep the [repository guidance](../../../AGENTS.md) consistent.

### Pattern Examples

**Good:** `badge.Token = TruthState.Freshness.Stale;` + `Localizer["Tenants.Freshness.Stale"]` +
`data-testid="tenants-tenant-list-stale"`; command shows `confirmed` only after the re-query supplies the evidence required by AD-12.

**Anti-patterns:** typing `"audit_pending"` inline; merging `accepted` and `confirmed` into one
"success"; `string.Format` over localized fragments; `Ulid.TryParse(tenantId)`; a grid showing
`empty` for an error; announcing "Saved!" on `accepted`; a browser-side `HttpClient` to
`/api/tenants` carrying the bearer token.

## Project Structure & Boundaries

### Complete Project Directory Structure

```text
tenants/
├── Hexalith.Tenants.slnx
├── src/
│   ├── Hexalith.Tenants.AppHost/             # transitional local wiring; migrate to composing host
│   ├── Hexalith.Tenants.Api/                 # generated public REST host
│   ├── Hexalith.Tenants/                     # domain service host and query handlers
│   ├── Hexalith.Tenants.Client/              # domain client contracts
│   ├── Hexalith.Tenants.Contracts/           # DTOs, enums, commands, and events
│   ├── Hexalith.Tenants.Server/              # aggregates and domain projections
│   └── Hexalith.Tenants.UI/                  # InteractiveServer domain presentation host
│       ├── Composition/                      # one FrontComposer domain registration and /tenants entry
│       ├── Components/
│       │   ├── Pages/                        # workspace and contextual routes
│       │   ├── Tenants/                      # tenant-domain surfaces and command flows
│       │   ├── Users/                        # my-tenants and user lookup panels
│       │   ├── Shared/                       # tenant-domain reusable view components
│       │   └── Layout/                       # FrontComposer shell composition only
│       ├── Services/
│       │   ├── Gateways/                     # only backend egress from the UI host
│       │   └── SupportSafety/                # rendered/copy safety classification
│       ├── State/                            # typed snapshots and lifecycle/truth models
│       ├── Resources/                        # Tenants-owned EN/FR domain copy
│       └── Program.cs                        # InteractiveServer, FrontComposer, Fluent, auth, BFF wiring
└── tests/
    └── Hexalith.Tenants.UI.Tests/            # bUnit, conformance, gateway, and state coverage
```

### Architectural Boundaries

**API boundary.** Only server-side gateways and their collaborators contact the backend.
They invoke caller-scoped Tenants REST reads (AD-6), EventStore command submission and status
lookup, and Memories candidate search (AD-10). Only Tenants reads establish row truth.
Projection notifications trigger re-query only. The browser never calls those services directly
or receives the backend bearer token.

**Component boundary:** components render typed snapshots and may call the injected BFF
composition/gateway contracts; they never create backend clients or call Tenants, EventStore, or
Memories directly. Shared components remain pure views over typed state.

**Service boundary:** gateways, authorization-reflection, freshness, support-safety/redaction, and
rejection-text all run **server-side** in the circuit; this is where redaction happens, so nothing
unsafe (tokens, payloads, correlation-ids, PII, stack traces) can cross into the rendered DOM (D8/§10).

**Data boundary:** the UI owns **no datastore**; the re-queried projection is the source of truth;
typed UI snapshots are an ephemeral cache; **last-confirmed projection is held separately from
in-flight intent** (non-collapse). D9 distinguishes ordinary opaque workspace cursors from circuit-held search continuations.

**FrontComposer boundary:** Tenants composes the Shell with one `/tenants` entry and page-local
workspace navigation. It consumes FrontComposer layout, registration, and reusable primitives and
**never re-implements** a missing FC capability — those are contracts (FC-LYT/FC-CMD/FC-CNC) or
approved fallbacks (FC-AUD/FC-CNS), per the domain-boundary policy.

### Requirements to Structure Mapping

Paths below are relative to [the UI host](../../../src/Hexalith.Tenants.UI/). AD-3 through AD-5 and AD-11 apply across all surfaces.

| Feature group (FRs) | Main component or folder | Governing decisions | Phase |
|---|---|---|---|
| 7.1 Discovery & Triage (FR-1..4) | `Components/Pages/TenantsWorkspace.razor`, `Components/Users/` | AD-1, AD-2, AD-6, AD-10 | 2a |
| 7.2 Detail & Config view (FR-5..7) | `Components/Pages/TenantDetailPage.razor`, `Components/Tenants/TenantConfigurationView.razor` | AD-6, AD-8, AD-9 | 2a |
| 7.3 Member & Access review (FR-8..9) | `Components/Tenants/Members/MemberAccessReview.razor` | AD-6, AD-7, AD-8 | 2a |
| 7.4 Member & Role mgmt (FR-10..12) | `Components/Tenants/Members/` — `AddTenantMemberFlow`, `ChangeTenantMemberRoleFlow`, `RemoveTenantMemberFlow` | AD-7, AD-8, AD-12, AD-15 | 2b/2c |
| 7.5 Lifecycle (FR-13..15) | `Components/Tenants/CreateTenantFlow.razor`, `Components/Tenants/Metadata/EditTenantMetadataFlow.razor`, `Components/Tenants/Lifecycle/` | AD-8, AD-12 | 2b/2c |
| 7.6 Configuration mgmt (FR-16..17) | `Components/Tenants/Configuration/` — `SetTenantConfigurationFlow`, `RemoveTenantConfigurationFlow` | AD-8, AD-9, AD-12 | 2c |
| 7.7 Global-admin governance (FR-18..19) | `Components/Pages/GlobalAdministratorsPage.razor`, `State/GlobalAdministrators/` | AD-6, AD-8, AD-12 | 2a/2c |
| 7.8 Audit trail & evidence (FR-20..23) | `Components/Pages/TenantAuditPage.razor`, `Components/Tenants/Audit/` | AD-2, AD-7, AD-9 | 2c |
| 7.9 Compensating recovery (FR-24..25) | `Components/Tenants/Audit/` — `CorrectionStartPanel`, `TenantCorrectionStartPanel`, `GlobalAdministratorCorrectionPanel` and `State/TenantAudit/` | AD-7, AD-9, AD-12 | 2c |

**Cross-cutting concerns → location:** truth/lifecycle/audit models → `State/`; query and command
egress → `Services/Gateways/`; support safety → `Services/SupportSafety`; localization →
`Resources/`; live-region/focus accessibility → `Components/Shared` and the focused flow components.

### Integration Points

**Internal communication:** component/panel → server-side BFF gateway or composition service →
immutable snapshot transition → component re-render. SignalR remains a re-query nudge only.

**External integrations:** direct Tenants REST query API, EventStore command API and SignalR hub,
Memories search index, and Keycloak/OIDC — all reached server-side through AppHost-wired references.

```mermaid
flowchart LR
    Browser --> UI["Tenants UI / server-side BFF"]
    UI -->|conditional read| API["tenants-api"]
    API -->|caller-authorized query| ES["EventStore"]
    UI -->|command or status| ES
    UI -->|search| Memories["Memories search index"]
    Memories -->|candidate IDs only| UI
    ES --> Domain["Tenants handlers and projections"]
    Domain -->|committed events| Consumer["Consumer-owned checkpoint"]
    Consumer -->|repair from authorized history| ES
```

Command acceptance starts tracking. The UI re-queries the authoritative projection to confirm the expected effect. Receipt availability requires its own evidence. An enforcing consumer separately verifies its checkpoint (AD-15).

### File Organization Patterns

- **Configuration:** `appsettings*.json` (UI host); AppHost supplies the UI OIDC client, API/domain bearer settings and service references; no secrets in the repo.
- **Source:** by surface under `Components/`; shared view in `Components/Shared/`; logic split across
  `State/` (typed snapshots/lifecycle) and `Services/` (server-side BFF and safety concerns).
- **Tests.** Focused component and gateway checks live in `tests/Hexalith.Tenants.UI.Tests`. Tenants owns the integration fixtures that start and stop its local Aspire topology and daprd for cold bootstrap, authenticated routes and failure injection. The fixtures consume EventStore diagnostics from the selected package family. AD-13 governs production orchestration. The dedicated browser benchmark lives in `tests/performance/tenant-audit`. [Integration project](../../../tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj) · [Aspire harness](../../../tests/Hexalith.Tenants.IntegrationTests/Fixtures/TenantsAspireHarness.cs)
- **Assets.** The UI consumes Fluent static web assets, scoped component styles and host scripts under `wwwroot/js/`.

### Development Workflow Integration

- **Dev server.** Follow the local quickstart with full `dapr init`, then launch the transitional Tenants AppHost with `aspire run`. For local runs the AppHost configures its private mTLS Sentry, placement and scheduler. A slim installation requires separately provisioned state-store, pub/sub and control-plane prerequisites. `EnableKeycloak=false` selects local symmetric-key JWT with a configured signing key. [Quickstart](../../../docs/quickstart.md) · [AppHost](../../../src/Hexalith.Tenants.AppHost/Program.cs)
- **Build:** `.slnx` restore/build (`-warnaserror`); per-project `dotnet test`; coverage gates as configured.
- **Deployment:** SDK container (`ContainerRepository=tenants-ui` → `registry.hexalith.com/tenants-ui`),
  no Dockerfile; ships as an **image, not a NuGet package** (unlike the 5 libraries).

## Architecture Validation and Handoff

**Approved for Tenants on 31 December 2026.** The requester approved the 30 December architecture revision and the [independent writer and operator authority design](../../../docs/decisions/independent-writer-and-operator-authority.md#status). The open conformance questions and deployment checks below still require separate decisions or evidence.

The canonical decisions cover all 25 functional requirements across Phases 2a–2c. Direct REST reads, protected search continuation and aggregate-scoped command admission are implemented. Use the [PRD](../prd-tenants-2026-06-02/prd-tenants-2026-06-02.md) and [addendum](../prd-tenants-2026-06-02/addendum.md) for acceptance. The [initiative handoff](../initiative-tenants.md#deployment-handoff) records the deployment checks and the skipped performance job on the December 4 release.

| Remaining architecture question | Closure condition |
| --- | --- |
| Server-component audit data (AD-9) | Tenants UI must keep [removal proof matching](../../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantRemoveMemberCommandSnapshot.cs#L438-L446) server-side and pass only approved fields to the grid, or obtain explicit approval to revise the boundary. Verify component inputs, rendered output, announcements, clipboard, serialization and logs separately. |
| Degraded reads | [Experience guidance](../ux-tenants-2026-06-02/EXPERIENCE.md#L152) and the [list presenter](../../../src/Hexalith.Tenants.UI/Components/Shared/ListSurfaceStates.razor#L71-L73) also treat degraded results as assertive. The [PRD](../prd-tenants-2026-06-02/prd-tenants-2026-06-02.md#L353) and [accessibility specification](../../../docs/tenants-ui-accessibility-localization-and-acceptance-evidence-spec.md#L82) omit degradation alone. Product and UX must agree on the rule for degraded reads before changing shared controls or their acceptance tests. |
| UI operations and topology (AD-13/14) | Migrate local composition to its platform owner and verify shared health/telemetry. Verify shared keys, circuit routing and cursor durability before adding replicas. |
| Causal receipt pairing (AD-12) | Keep tenant pairing unavailable until a protected contract can establish a deterministic original/correction link. Governance pairing has its own delivered contract. |
| Product acceptance | Product and Release still own the proposed SM-6 observation method. A cohort with no observed command journeys provides no false-success rate. RTL and WCAG 2.2 claims require evidence on the candidate's actual UI packages. |

Runtime sign-off awaits evidence for the first enforcing consumer, deployed identity and tenant-index capacity on the confirmed deployment. Apply the [audit-grid performance contract](../tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md) to each qualifying candidate. Keep [hosted delegated bootstrap and enrollment](../initiative-tenants.md#notes) on their separate qualification path.
