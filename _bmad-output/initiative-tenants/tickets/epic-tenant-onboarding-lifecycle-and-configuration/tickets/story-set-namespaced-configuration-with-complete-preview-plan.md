---
ticket: 5
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-3-5-set-namespaced-configuration-with-complete-preview.md
baseline_revision: d5ce92881019d3deca20b5fe03b84f86489dd062
title: 'Set Namespaced Configuration with Complete Preview'
created: '2026-08-26'
baseline_commit: 'd5ce92881019d3deca20b5fe03b84f86489dd062'
review_loop_iteration: 0
followup_review_recommended: true
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-3-context.md'
  - '{project-root}/docs/tenants-ui-truth-state-and-action-availability-spec.md'
warnings:
  - oversized
deferred:
  - summary: >-
      The pre-existing global-administrator superseded-snapshot test depends on test execution order.
    evidence: |-
      The baseline-to-worktree range does not modify GlobalAdministratorsPage or GlobalAdministratorsPageTests. Running the single test with `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -method "Hexalith.Tenants.UI.Tests.Components.GlobalAdministratorsPageTests.Grant_requery_does_not_confirm_from_a_superseded_snapshot"` fails because the superseded snapshot confirms, while the prescribed serial full-suite command passes all 2,446 tests. This demonstrates pre-existing shared-state or ordering dependence outside Story 3.5.
    location: >-
      tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:2682
    severity: medium
---


<intent-contract>

## Intent

**Problem:** The historical set-configuration flow can render raw current values, accepts a full key without a distinct reflected namespace control, generates attempt identity inside the gateway, loses pending ownership on remount, and confirms from a matching value without causal projection advancement. These gaps can leak sensitive data, double-dispatch ambiguous attempts, or label pre-existing state as a new success.

**Approach:** Preserve Story 3.3 availability and the fixed command/read endpoints, but bind a redacted ten-fact preview to fresh BFF authority and an ordered projection baseline. Dispatch once with a retained message id, reconcile through aggregate-aware status plus exact redacted proof, and retain only support-safe attempt evidence across rerender/remount.

## Boundaries & Constraints

**Always:** Preserve literal case-sensitive tenant ids, namespace prefixes, key suffixes, and values; validate the composed full key at 256 characters and value at 1024; require every set mutation to preview; keep last-confirmed configuration visible; authorize before key lookup; lock one command per tenant; keep accepted, projected, already-applied, and audit states distinct; use Fluent UI V5, EN/FR whole strings, stable selectors, and support-safe diagnostics.

**Block If:** A new endpoint, domain-contract or aggregate change, submodule edit, raw-value persistence outside the active form/dispatch boundary, or product decision about a preview bypass becomes necessary.

**Never:** Write or revert `sprint-status.yaml`; expose raw values in preview, lifecycle, recovery, audit handoff, announcements, logs, snapshots, selectors, or diagnostics; infer namespace grants from client claims or visible rows; optimistically mutate configuration; confirm from acceptance, SignalR, an unchanged/pre-existing projection, or unrelated projection movement; broaden into Story 3.6 removal.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Eligible change | Reflected prefix `billing`, suffix `mode`, non-identical value, current baseline | Show ten redacted facts; dispatch `billing.mode` once with retained id; confirm only after exact match and ordered version advancement | Pending evidence stays pending, then becomes unable to verify at the bounded terminal path |
| Already applied | Fresh authoritative baseline proves the same composed key/value | Report `already applied` without dispatch and without success/audit-proof language | If exact comparison is unavailable, fail closed instead of assuming NoOp |
| Interrupted attempt | Timeout, ambiguous transport result, refresh, rerender, or remount | Adopt the same tenant/key fingerprint/message id and aggregate lease; reconcile without redispatch | Explicit terminal abandon or bounded expiry releases ownership with unable-to-verify copy |
| Unsafe input/evidence | Invalid prefix/key/value, revoked scope, stale preview, disabled tenant, unsafe viewport, or missing support | Preserve last-confirmed rows and block before dispatch with localized reason/recovery | Never disclose hidden key existence, raw value, payload, correlation, or internal metadata |

</intent-contract>

## Code Map

- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor` -- current full-key form, locally assembled preview, unretained dispatch, status refresh, and non-causal confirmation; replace these focused seams while preserving safe validation/exit behavior.
- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor.css` -- responsive/focus rules; repair isolated-form selectors and remove legacy `--accent-fill-rest` while keeping Refresh/Cancel outside the hidden form.
- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/TenantConfigurationManagement.razor` and `Components/Pages/TenantDetailPage.razor` -- availability, launcher ownership, SignalR/route-safe refresh, aggregate lease, and remount adoption boundaries.
- `src/Hexalith.Tenants.UI/Services/Gateways/{ITenantsBffComposition,TenantsBffComposition,ITenantQueryGateway,TenantQueryGateway}.cs` and `State/TenantDetail/TenantConfigurationProjectionProof.cs` -- authorize and assemble a redacted preview/baseline; return exact-match proof with projection version, never a raw value oracle.
- `src/Hexalith.Tenants.UI/Services/Gateways/{ITenantCommandGateway,TenantCommandGateway,UnavailableTenantCommandGateway}.cs` -- add explicit tracked set dispatch and verify message plus aggregate identity during status reconciliation.
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs`, new `TenantSetConfigurationCommandSnapshot.cs`, and new `TenantSetConfigurationAttemptTracker.cs` -- extract the set reducer, retain a value fingerprint/message/baseline/deadline, merge evidence monotonically, and reuse ordered version comparison.
- `src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs` and `Resources/TenantsResources*.resx` -- circuit-local tracker registration and support-safe EN/FR preview/lifecycle/recovery copy.
- `src/Hexalith.Tenants.Contracts/Commands/SetTenantConfiguration.cs`, `src/Hexalith.Tenants.Server/Aggregates/TenantAggregate.cs`, and validator -- read-only evidence: existing command, NoOp, limits, authorization, disabled-tenant rejection, and event behavior are sufficient.

## File List

- `_bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-set-namespaced-configuration-with-complete-preview-plan.md`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`
- `src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor`
- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor`
- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor.css`
- `src/Hexalith.Tenants.UI/Components/Tenants/Configuration/TenantConfigurationManagement.razor`
- `src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs`
- `src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx`
- `src/Hexalith.Tenants.UI/Resources/TenantsResources.resx`
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantCommandGateway.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantQueryGateway.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantsBffComposition.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantCommandGateway.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantsBffComposition.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/UnavailableTenantCommandGateway.cs`
- `src/Hexalith.Tenants.UI/Services/Gateways/UnavailableTenantQueryGateway.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantLifecycleProjectionVersion.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationAttemptTracker.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationCommandSnapshot.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationCurrentState.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationIntent.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationPreview.cs`
- `src/Hexalith.Tenants.UI/State/TenantCommands/TenantSetConfigurationValueFingerprint.cs`
- `src/Hexalith.Tenants.UI/State/TenantDetail/TenantConfigurationProjectionProof.cs`
- `tests/Hexalith.Tenants.UI.Tests/Components/SetTenantConfigurationFlowTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsBffCompositionTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/State/TenantSetConfigurationAttemptTrackerTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/State/TenantSetConfigurationCommandSnapshotTests.cs`
- `tests/Hexalith.Tenants.UI.Tests/TenantConfigurationEndToEndTests.cs`

The reviewed baseline-to-head range also contains previously committed umbrella dependency-alignment moves for `references/Hexalith.EventStore` and `references/Hexalith.FrontComposer`; this review preserved those root pointers and did not modify submodule content.

## Tasks & Acceptance

**Execution:**
- [x] `Services/Gateways/*BffComposition*.cs`, `State/TenantDetail/TenantConfigurationProjectionProof.cs`, and query gateway files -- produce one authorization-scoped redacted preview/proof carrying tenant, scope, key reference, current-state classification, freshness/lifecycle, and ordered version.
- [x] `State/TenantCommands/TenantSetConfiguration{CommandSnapshot,AttemptTracker}.cs` and command gateway files -- retain one safe logical attempt, use caller-supplied message identity, validate aggregate-aware status, and require causal projection proof or exact zero-event NoOp proof.
- [x] `Components/Tenants/Configuration/{SetTenantConfigurationFlow,TenantConfigurationManagement}.razor*` and `Components/Pages/TenantDetailPage.razor` -- implement Fluent prefix/key/value input, immutable complete preview, guarded preflight/dispatch/reconciliation, remount/SignalR behavior, focus, responsive refusal, and lease release.
- [x] `Extensions/TenantsUiServiceCollectionExtensions.cs` and `Resources/TenantsResources*.resx` -- register state and localize every visible/support-safe outcome with parity.
- [x] `tests/Hexalith.Tenants.UI.Tests/{Components,Services/Gateways,State,Localization}/**` and `TenantConfigurationEndToEndTests.cs` -- cover every matrix row, causal/version failures, races/remounts, aggregate exclusivity, sensitive-value absence, ten selectors, EN/FR, focus, forced colors, and 767/768 responsive behavior.

**Acceptance Criteria:**
- Given eligible reflected scope and fresh preview evidence, when a non-identical value is confirmed, then exactly one fixed-route command is dispatched and success appears only from the exact postcondition plus qualifying post-baseline provenance.
- Given identical, stale, unauthorized, disabled, incomplete, narrow, interrupted, or unconfirmable conditions, when the flow evaluates or reconciles, then it preserves last-confirmed truth, exposes a precise safe recovery, and never leaks or falsely confirms.
- Given keyboard, screen-reader, forced-colors, English/French, SignalR, refresh, route, and remount use, when the flow changes state, then focus, live-region intent, selectors, retained ownership, and accepted/projected/audited distinctions remain truthful.

## Spec Change Log

- 2026-08-27: Hardened the retained set-command lifecycle after formal review: ambiguous dispatches now reconcile by stable identity, stale or canceled preview evidence fails closed, dispatch ownership survives expiry/abandon races, status/projection evidence merges monotonically, fingerprints are process-keyed and strict, and outer page/authorization/race coverage proves the complete path. Declared the two ambient root gitlink movements included in the reviewed baseline range.

## Review Triage Log

### 2026-08-27 — Review pass
- intent_gap: 0
- bad_spec: 0
- patch: 17: (high 13, medium 4, low 0)
- defer: 1: (high 0, medium 1, low 0)
- reject: 5: (high 1, medium 3, low 1)
- addressed_findings:
  - `[high]` `[patch]` Prevented expiry or abandonment from releasing aggregate ownership while a tracked dispatch is still running, then evaluated expiry only after transport settles.
  - `[high]` `[patch]` Made ambiguous submission snapshots retain a usable correlation identity and proved remount reconciliation reaches confirmation without redispatch.
  - `[high]` `[patch]` Bound preview completeness to the current form intent so a retained terminal preview cannot enable submission after the raw value is cleared or changed.
  - `[high]` `[patch]` Rechecked current availability after submit-time preview awaits so freshness, viewport, or policy changes block before lease acquisition and dispatch.
  - `[high]` `[patch]` Kept the retained set flow mounted across policy loss while hiding no-longer-authorized rows and remove actions.
  - `[high]` `[patch]` Distinguished stored/published event evidence from completed NoOp evidence and rejected completed statuses with absent or negative event counts.
  - `[high]` `[patch]` Made snapshot and tracker status merging lifecycle-monotonic so stale processing observations cannot regress projection or publish-failure evidence.
  - `[high]` `[patch]` Replaced reversible low-entropy SHA-256 value fingerprints with process-keyed HMAC-SHA-256 and strict UTF-8 encoding.
  - `[high]` `[patch]` Replaced same-tick deterministic message identities with validated random ULIDs while preserving per-attempt reuse.
  - `[high]` `[patch]` Converted provider cancellation into support-safe unavailable or ambiguous evidence instead of allowing an uncaught cancellation to tear down the circuit.
  - `[high]` `[patch]` Added tenant-detail page coverage for preview, one tracked dispatch, aggregate-aware status, advanced exact proof, and confirmed rendering.
  - `[high]` `[patch]` Added non-owner and absent-member preview tests that prove authorization resolves before any configuration dictionary lookup.
  - `[high]` `[patch]` Added held-preview race coverage for freshness and tenant-route changes, proving the captured prior intent cannot dispatch.
  - `[medium]` `[patch]` Replaced prohibited substring-based `ToString` safety assertions with one exact support-safe diagnostic contract so the evidence gate and suite pass.
  - `[medium]` `[patch]` Restored executable key-shape coverage for edge whitespace, format characters, non-ASCII separators, astral format characters, valid interior ASCII spaces, and invalid UTF-16 values.
  - `[medium]` `[patch]` Corrected global-administrator initial focus to the required namespace field and added an exact focus-target assertion.
  - `[medium]` `[patch]` Declared and documented the reviewed range's existing EventStore and FrontComposer root gitlink movements so story provenance validation is complete.

## Design Notes

Store only an ordinal value fingerprint after dispatch. The authorized query boundary compares the current raw value to that fingerprint and returns `match + projection version`; neither the proof object nor retained snapshot contains the value. Compose `prefix + "." + non-empty suffix` once without trimming or case conversion.

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Release --no-restore -warnaserror -m:1 -nr:false` -- expected: zero warnings/errors.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -noLogo -noColor -parallel none` -- expected: all UI tests pass.
- `dotnet build Hexalith.Tenants.slnx --configuration Release --no-restore -warnaserror -m:1 -nr:false` -- expected: solution builds cleanly.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-set-namespaced-configuration-with-complete-preview-plan.md` -- expected: no undeclared gitlink movement.

## Auto Run Result

Status: done

### Summary

Completed the formal review and hardened the complete namespaced set-configuration path. The flow now preserves one safe logical attempt through dispatch, remount, policy/freshness changes, ambiguous outcomes, status reconciliation, and exact causal projection proof without retaining or rendering raw values.

### Files Changed

- The exact reviewed baseline range is declared under `## File List`, including the story specification and the two preserved ambient root gitlinks.
- `SetTenantConfigurationFlow.razor`, `TenantConfigurationManagement.razor`, and the tenant-detail page wiring implement retained ownership, fail-closed preview/race handling, truthful recovery, and complete outer-page reconciliation.
- The set-command snapshot, tracker, preview/intent/proof, and fingerprint state files implement stable random identity, monotonic evidence, strict process-keyed fingerprints, and causal confirmation.
- The command/query/BFF gateway files and UI registration compose authorization-first preview/proof reads and caller-owned tracked dispatch over the existing fixed routes.
- English/French resources and Fluent scoped styling provide support-safe whole-string validation, state, focus, responsive, and forced-colors behavior.
- Gateway, reducer, component, page, localization, and end-to-end-style tests cover the accepted, already-applied, unauthorized, stale, interrupted, remounted, route-changed, and unconfirmable matrix.

### Review Findings

- Patches applied: 17 (high 13, medium 4, low 0).
- Items deferred: 1 pre-existing medium-severity test-order dependency, recorded in frontmatter.
- Items rejected: 5 (high 1, medium 3, low 1), covering broader hosted/gateway interpretations or recommendations contradicted by repository policy and the implemented UI-slice contract.
- Follow-up review recommendation: `true`; high-severity patches independently require follow-up. Weighted medium/low score: `3 × 4 + 1 × 0 = 12`.

### Verification

- `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Release --no-restore -warnaserror -m:1 -nr:false` — passed with 0 warnings and 0 errors.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -noLogo -noColor -parallel none` — passed 2,446 tests with 0 failures and 0 skips.
- `dotnet build Hexalith.Tenants.slnx --configuration Release --no-restore -warnaserror -m:1 -nr:false` — passed with 0 warnings and 0 errors.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-set-namespaced-configuration-with-complete-preview-plan.md` — passed; both baseline-range root gitlink movements are declared.
- `git diff --check` — passed with no whitespace errors.

### Residual Risks

- The prescribed repository verification is green. A live Aspire browser/assistive-technology pass was not available because the detached AppHost exited after a clean build and initial resource startup; page-level bUnit coverage verifies the production composition boundary instead.
- The unrelated global-administrator isolated-test ordering dependency is preserved as a structured deferred item and does not affect the passing serial repository gate.


## Accepted scope from the v6 epic

As an authorized tenant user,
I want to set a namespaced configuration key and value through a complete preview,
So that configuration changes remain scoped, deliberate, projection-confirmed, and safe from sensitive-value disclosure.

**Acceptance Criteria:**

**Given** an authorized user opens the set-configuration flow from an eligible tenant configuration surface
**When** the form renders
**Then** Fluent controls collect authorized namespace/prefix, key, and value while preserving last-confirmed configuration, tenant identity, status, and freshness context
**And** no out-of-scope namespace, hidden key existence, sensitive value, generated CRUD form, or raw interactive control is disclosed.

**Given** tenant id, namespace/prefix, key, or value is invalid or the full key/value exceeds domain limits
**When** validation runs
**Then** localized field guidance blocks preview or submission, including the supported maximum full-key length of 256 and value length of 1024
**And** valid literal key/value input is not silently normalized while support-unsafe values are never echoed into validation summaries, announcements, logs, or copied feedback.

**Given** server/BFF-reflected namespace ownership or authorization scope cannot be proven
**When** configuration availability is evaluated
**Then** the action fails closed with the canonical `missing permission` reason and request-permission or escalation recovery
**And** client-only claims, entered prefixes, visible rows, or absence from the authorized projection cannot establish scope or reveal whether hidden keys exist.

**Given** validation, freshness, authorization, tenant lifecycle, aggregate admission, command support, or preview support is stale, missing, unknown, or indeterminate
**When** the user prepares a change
**Then** set configuration remains unavailable with the applicable canonical inline reason and named recovery
**And** a disabled tenant is handled through the safe `TenantDisabled` outcome without overwriting last-confirmed configuration.

**Given** Story 3.3 reports the action eligible
**When** the BFF assembles the consequence preview
**Then** it supplies all ten configuration-specific items: tenant identity, authorized namespace/prefix, key, current known state, intended effect, authoritative freshness, recovery path, audit expectation, authorization/scope evidence, and known consequences versus known unknowns
**And** the preview uses redacted support-safe fields, introduces no new backend endpoint, and blocks confirmation if any required item is missing.

**Given** every eligible set operation is evaluated in v1
**When** preview policy is applied
**Then** the complete consequence preview is required regardless of an assumed low-risk key classification
**And** no low-risk bypass is added unless a later Product/UX/Architecture decision defines classification, user-facing reasons, tests, and phasing impact.

**Given** the complete preview is displayed
**When** the user reviews, cancels, presses Escape, or explicitly confirms
**Then** cancel and Escape dispatch nothing, focus remains complete and returns to the launching control, and confirmation cannot occur accidentally or through a casual primary action
**And** the raw submitted value is not repeated in preview, lifecycle, audit-handoff, recovery, or announcement copy.

**Given** the last-confirmed authoritative projection already contains the exact full key and value
**When** the flow reconciles before submission or a domain NoOp
**Then** it reports `already applied` and dispatches no unnecessary new attempt where the current baseline is sufficient
**And** it never presents the NoOp as projection-confirmed success, rejection, or an audit-proven change.

**Given** preview data remains current and the authorized user confirms a non-identical change
**When** the server-side gateway submits
**Then** it dispatches `SetTenantConfiguration(TenantId, Key, Value)` through fixed `POST /api/v1/commands` with the retained idempotent attempt id in the literal tenant aggregate scope
**And** the aggregate lock prevents overlapping metadata, membership, lifecycle, or configuration commands for that tenant while unrelated aggregates remain usable.

**Given** the domain key-count, key-length, or value-length limits are exceeded, permission is lost, the tenant is missing/disabled, or another rejection occurs
**When** the BFF maps the response
**Then** `ConfigurationLimitExceeded` or the applicable safe canonical rejection is shown with localized field/recovery guidance and last-confirmed data remains unchanged
**And** raw values, Problem Details, payloads, tokens, correlations, claims, metadata, ETags, cursors, stack traces, or PII are not disclosed.

**Given** a set command is accepted
**When** status polling or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while the BFF authoritatively re-queries and safely compares the matching tenant, full key, and submitted value
**And** status completion, SignalR, form intent, or optimistic table content cannot confirm the change.

**Given** authoritative configuration data is re-queried after a non-NoOp submission
**When** reconciliation evaluates the result
**Then** `confirmed` requires the exact key/value postcondition plus projection-version advancement or safe command-specific audit provenance beyond the pre-submit baseline
**And** the comparison occurs without exposing the raw value, unrelated projection changes cannot confirm, and insufficient evidence becomes `unable to verify`.

**Given** command status proves zero emitted events and authoritative data still proves the exact pre-existing key/value
**When** post-submit reconciliation completes
**Then** the flow reports `already applied` rather than confirmed success
**And** if exact authoritative comparison is impossible it reports `unable to verify` instead of assuming a NoOp or success.

**Given** projection and audit evidence become available independently
**When** lifecycle feedback renders
**Then** accepted, projection-pending, confirmed, already-applied, audit-pending, audit-delayed, audit-unavailable, and missing-support states remain distinct with applicable recovery
**And** this story fabricates neither an Audit Evidence Receipt nor `audit available` without an authorized evidence source.

**Given** refresh, rerender, circuit reconnect, retry, or duplicate interaction occurs during input, preview, or command tracking
**When** state is restored
**Then** the flow preserves only the necessary support-safe preview baseline, intended key reference, last-confirmed configuration, attempt identity, aggregate lock, and honest lifecycle without double-dispatching
**And** stale preview data blocks confirmation and raw sensitive values are not leaked through persisted rendered state or diagnostics.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** form, preview, lifecycle, and recovery render
**Then** supported layouts preserve tenant/scope context, all ten preview items, labels, errors, focus order, lock state, no-color-only feedback, and dedicated live-region intent while mobile/unsafe widths fail closed visibly
**And** routine progress and `already applied` are polite, blockers/failures are appropriately assertive, and success is announced only after qualified projection confirmation.

**Given** English and French cultures
**When** form, preview, validation, NoOp, rejection, lifecycle, unavailable-reason, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify fields, all ten preview items, confirm/cancel, lock, lifecycle states, and recoveries without depending on namespace/key/value text or color.

**Given** historical Story 3.3 implementation evidence
**When** this corrected Story 3.5 contract is verified
**Then** existing configuration read behavior, set flow, gateway, preview, state model, localization, redaction, and tests are retained where they satisfy the current contract
**And** historical completion does not waive preview-for-every-mutation, aggregate locking, provenance-qualified confirmation, reconnect, sensitive-value support safety, accessibility, or current evidence requirements.

**Given** the completed set-configuration flow
**When** focused namespace authorization, validation limits, preview completeness, identical-value NoOp, disabled tenant, `ConfigurationLimitExceeded`, idempotency, aggregate-lock, lifecycle, projection-provenance, audit handoff, reconnect, localization, accessibility, responsive, sensitive-value, support-safety, and E2E tests run
**Then** change, already-applied, safe refusal, duplicate, degraded, and unconfirmable scenarios pass with exact commands/results recorded
**And** no test accepts partial preview, raw-value disclosure, command acceptance, a pre-existing value as new success, or unrelated projection activity as completion.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-3-5-set-namespaced-configuration-with-complete-preview.md)

## Prior builds

### 3-3-set-tenant-configuration-key-value-with-consequence-preview.md

[Full prior build, review, and implementation history](../../../archive-v6/3-3-set-tenant-configuration-key-value-with-consequence-preview.md)

## Acceptance Criteria

1. Given an authorized user opens the set-configuration flow for a tenant, when the form renders, then it requires namespace, key, and value input within domain limits and authorized prefix scope, and labels, validation, warnings, and unavailable reasons use Tenants-owned localized whole strings.
2. Given validation, freshness, authorization, lifecycle, and preview support are eligible, when the user prepares a configuration change, then the UI renders the approved inline Consequence Preview fallback unless a confirmed shared `FC-CNS` component exists, and the preview blocks submission when required content, freshness, authorization, or scope data is unavailable.
3. Given the submitted key/value is identical to the current projection value, when the command flow resolves, then the UI shows `already applied` as a NoOp state, and it does not show projection-confirmed Success or create optimistic local state.
4. Given the value exceeds domain limits or violates namespace scope, when validation or the domain returns `ConfigurationLimitExceeded` or a scoped rejection, then the UI shows safe localized field or rejection text, and it does not expose the raw value, backend payload, metadata, stack trace, token, or internal correlation id.
5. Given the user submits an eligible configuration change, when command status or SignalR notification arrives, then SignalR is treated only as a freshness nudge and the configuration is shown as changed only after authoritative tenant projection re-query, and accepted, pending, confirmed, rejected, failed, degraded, unable-to-verify, and audit states remain distinct.
6. Given the tenant is disabled, stale, unknown, degraded, or authorization-indeterminate, when set-configuration availability is evaluated, then the action fails closed with visible inline reason, and the last-confirmed configuration remains visible without being overwritten by in-flight intent.
7. Given this story is complete, when verification is run, then unit/component tests cover namespace authorization, validation limits, preview blocking, identical-value NoOp, `ConfigurationLimitExceeded`, disabled/stale/unknown gating, projection-confirmed update, and audit handoff.
8. Given accessibility verification is run, then Playwright or component tests verify keyboard form operation, focus return, live-region politeness, forced-colors status rendering, stable selectors, and no sensitive-value exposure.
