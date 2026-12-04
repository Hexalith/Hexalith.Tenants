---
ticket: 3
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-3-3-lifecycle-and-configuration-availability-guardrail.md
baseline_revision: b2b80941df874c2ee6772ca316841c480e0e493b
title: 'Lifecycle and Configuration Availability Guardrail'
created: '2026-08-22'
baseline_commit: 'b2b80941df874c2ee6772ca316841c480e0e493b'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-3-context.md'
  - '{project-root}/docs/tenants-ui-truth-state-and-action-availability-spec.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Four-action eligibility is fragmented across lifecycle state, configuration Razor, and submit flows. Gates are conflated, configuration lacks per-action results, and viewport/admission wiring can falsely expose high-impact actions.

**Approach:** Add a pure four-action kernel, compose safe evidence through the BFF/detail page, and render stable results before existing previews. The guardrail evaluates only; existing flows own commands.

## Boundaries & Constraints

**Always:** Evaluate each action independently; preserve literal identifiers and last-confirmed data; require server-reflected lifecycle authority and TenantOwner/global-administrator authority plus namespace scope for configuration; distinguish preview entry from confirmation readiness; use the six canonical reasons with deterministic precedence. Keep same-state, disabled-tenant, and missing-key outcomes separate from infrastructure failures. Unknown viewport/evidence fails closed; `refreshing` needs a current baseline, while `aging` may proceed with visible friction when other evidence qualifies.

**Ask First:** Changing FrontComposer or another submodule, adding an endpoint/command contract, or making audit proof mandatory where the consuming action declares it not required.

**Never:** Submit a command, acquire an aggregate lease, create attempt lifecycle state, infer authority from client claims/visibility, expose hidden namespaces or raw values, optimistically mutate projection truth, or absorb create/metadata/membership command work.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Eligible action | Current qualifying evidence, safe viewport, complete preview facts, free aggregate | Eligible result opens only its dedicated preview flow | No command attempt is created |
| Evidence failure | Indeterminate authority, stale/degraded data, missing support/preview/proof, busy aggregate, or unsafe viewport | Only affected action is blocked with canonical reason and recovery | Preserve last-confirmed data; disclose no internals |
| Domain-state block | Same-state lifecycle, disabled configuration, or proven missing remove key | Block with safe expected outcome | Never present success/NoOp or reveal unauthorized key existence |
| Set/remove context | Incomplete key/value or out-of-scope key | Confirmation remains blocked while safe input stays editable | Permission/readiness reason; no dispatch |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants.UI/State/TenantDetail/TenantLifecycleAvailability.cs` -- replace the lifecycle-only multi-type reducer with the shared kernel; preserve fail-closed ordering and same-state outcome behavior.
- `src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpact*.cs` -- one type per file for action/stage, six reasons, evidence, result, domain outcome, and pure evaluator.
- `src/Hexalith.Tenants.UI/Services/Configuration/{TenantConfigurationPrincipalEvidence,TenantConfigurationReadPolicyResolution,TenantConfigurationSafeComposer}.cs` and `State/TenantDetail/TenantConfigurationManagementContext.cs` -- carry TenantOwner/global-admin evidence separately from ordinal prefix scope.
- `src/Hexalith.Tenants.UI/Services/Gateways/ITenantsBffComposition.cs` and `TenantsBffComposition.cs` -- compose typed safe authorization/preview readiness from current circuit principal and sanitized authoritative detail; no new route.
- `src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor` -- supply distinct support, admission, preview/proof, baseline, and observed FrontComposer viewport inputs; stop hard-coding readiness.
- `src/Hexalith.Tenants.UI/Components/Tenants/{Lifecycle,Configuration}` -- render per-action results and retain existing preview/submit owners.
- `src/Hexalith.Tenants.UI/Resources/TenantsResources*.resx` -- whole-string resources with named-placeholder parity.
- `tests/Hexalith.Tenants.UI.Tests/{State,Components,Services}` -- gate matrix, authority/scope, viewport, accessibility, localization, support-safety, and zero-dispatch coverage.

## File List

- `references/Hexalith.Builds`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpact*.cs` and `TenantLifecycleAvailability.cs` -- implement immutable staged evaluation; split public types by file.
- [x] `src/Hexalith.Tenants.UI/Services/Configuration/*` and `src/Hexalith.Tenants.UI/Services/Gateways/*BffComposition.cs` -- compose role, scope, preview, and support evidence.
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor` -- wire capabilities, admission, baseline, and observed viewport without acquiring a lease.
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/{Lifecycle,Configuration}` and `src/Hexalith.Tenants.UI/Resources/TenantsResources*.resx` -- render accessible results and gate existing previews.
- [x] `tests/Hexalith.Tenants.UI.Tests/{State,Components,Services}` and `_bmad-output/initiative-tenants/archive-v6/sprint-status.yaml` -- cover the matrix and track implementation/review.

**Acceptance Criteria:**
- Given any one evidence input is unknown or fails, when four actions are evaluated, then only affected actions fail closed with the evidence-honest canonical reason and recovery.
- Given same-state lifecycle, disabled configuration, or an authorized proven-missing key, when availability renders, then safe domain context is visible without success, disclosure, or submission.
- Given all entry/confirmation inputs qualify, when an action is used, then only its existing complete-preview flow opens and the guardrail creates no attempt state or gateway call.
- Given mobile/indeterminate viewport and EN/FR assistive use, when slots render, then mutation stays read-only and identity, status, freshness, action, reason, and recovery remain associated through stable selectors and whole strings.

### Review Findings

- [x] [Review][Decision] 3 undeclared submodule gitlink bumps in review range — resolved: DECLARED. `references/Hexalith.Builds`, `references/Hexalith.EventStore`, `references/Hexalith.FrontComposer` added to the File List above; `scripts/validate-story-gitlinks.py` now PASSes.
- [x] [Review][Patch] Domain outcome leaks into infrastructure-failure block reasons [src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactActionAvailabilityEvaluator.cs:21] — fixed: `DomainOutcome` now requires confirmed `Authority` (+ `NamespaceScope` for `TenantDisabled`) itself, and is computed only after the read-trustworthiness gates (surface/freshness/projection-lifecycle/tenant status), so it never accompanies `StaleData` or `MissingPermission`, but can still legitimately accompany a later command-readiness block (viewport/admission/preview/proof) once the fact itself is confirmed.
- [x] [Review][Patch] Domain-outcome text renders twice in the lifecycle reason block [src/Hexalith.Tenants.UI/Components/Tenants/Lifecycle/TenantLifecycleActionAvailability.razor:96] — fixed: removed the redundant `<small>` element; `HighImpactReason`'s `SafeMessageKey` already carries the domain-outcome sentence in the only case it's legitimately shown.
- [x] [Review][Patch] `data-reason-category` can disagree with the rendered reason text [src/Hexalith.Tenants.UI/Components/Tenants/Lifecycle/TenantLifecycleActionAvailability.razor:94] — fixed: added a `ReasonCategory` helper mirroring `HighImpactReason`'s command-surface special case.
- [x] [Review][Patch] `HighImpactFlowNotReady` conflates invalid target state with unsafe-viewport/busy-admission, giving misleading recovery copy [src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactActionAvailabilityEvaluator.cs:105] — fixed: split into its own `StaleData`-reported gate, consistent with how other malformed-evidence checks in this evaluator are reported.
- [x] [Review][Patch] New French resx strings are missing required diacritics [src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx] — fixed: corrected ~30 new strings across both resx and their bUnit test expectations.
- [x] [Review][Patch] Dead `tenantStatus` parameter discarded in both `ResolveAuthority` overloads [src/Hexalith.Tenants.UI/Services/Configuration/TenantConfigurationSafeComposer.cs:1673] — documented: added a comment on the members-based overload (matching the existing one on the safe-model overload) explaining lifecycle status never gates mutation authority itself.
- [x] [Review][Patch] Narrow-viewport `display:none` rules deleted without restoring the accessibility guard they existed for [src/Hexalith.Tenants.UI/Components/Tenants/Configuration/RemoveTenantConfigurationFlow.razor.css, src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor.css] — fixed: restored both deleted rules.
- [x] [Review][Patch] Duplicated ternary branch in target-state computation [src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor:361] — fixed: simplified using the existing `configurationAction` flag.
- [x] [Review][Patch] `ITenantsBffComposition` default reauthorization overload discards `Members`, and the only test double relies on that default, masking a regression the story exists to prevent [src/Hexalith.Tenants.UI/Services/Gateways/ITenantsBffComposition.cs:82, tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:5721] — fixed: `StubTenantsBffComposition` now overrides the `TenantDetail`-based overload directly, capturing the sanitized detail; the page-integration test asserts `Members` were threaded through.
- [x] [Review][Patch] `TenantConfigurationManagementContext.Available(...)` defaults `authorityState` to `TenantOwner` when omitted; only test call sites omit it [src/Hexalith.Tenants.UI/State/TenantDetail/TenantConfigurationManagementContext.cs:85] — documented: added a remark clarifying production always passes an explicit value and the default is a test-compilation convenience only.
- [x] [Review][Patch] `TenantHighImpactSupportEvidence` doc comment claims action-specific support, but production derives it from one shared connectivity flag for all four actions [src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactSupportEvidence.cs] — fixed: corrected the doc comment to describe current composition accurately.

## Spec Change Log

- 2026-08-22: Declared `references/Hexalith.Builds`, `references/Hexalith.EventStore`, and `references/Hexalith.FrontComposer` in the File List above. These 3 submodule pointer bumps (from commit `536e5c33`, layered on top of this story's `d81b9b3a`) were flagged UNDECLARED by `scripts/validate-story-gitlinks.py` during code review; declared per the code-review decision rather than reverted, since they carry dependency updates this story's implementation and test run built and verified against.

## Design Notes

Domain outcomes are orthogonal to blocker precedence. Model preview/proof as `NotRequired`, `Ready`, or `Missing`. Observe FrontComposer viewport changes from an initially unknown state; its Desktop default is not measurement evidence.

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj -c Release --no-restore -warnaserror -m:1 -nr:false` -- expected: zero warnings/errors.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -class '*TenantHighImpactActionAvailabilityTests'` plus focused BFF/component classes -- expected: all matrix and zero-dispatch tests pass; use the xUnit v3 executable fallback if project-level filtering is unavailable.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/tickets/epic-tenant-onboarding-lifecycle-and-configuration/tickets/story-lifecycle-and-configuration-availability-guardrail-plan.md` -- expected: no undeclared gitlink movement.

## Suggested Review Order

**Availability kernel**

- Start with deterministic staged evaluation, canonical precedence, and exhaustive fail-closed validation.
  [`TenantHighImpactActionAvailabilityEvaluator.cs:17`](../../../../../src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactActionAvailabilityEvaluator.cs#L17)

- See how typed lifecycle evidence preserves compatibility without weakening the kernel.
  [`TenantLifecycleAvailability.cs:50`](../../../../../src/Hexalith.Tenants.UI/State/TenantDetail/TenantLifecycleAvailability.cs#L50)

- Confirm only measured, known non-phone tiers become safe evidence.
  [`TenantHighImpactViewportObservation.cs:28`](../../../../../src/Hexalith.Tenants.UI/State/TenantDetail/TenantHighImpactViewportObservation.cs#L28)

**Evidence composition**

- Review the BFF boundary separating lifecycle authority, configuration role, scope, and preview.
  [`ITenantsBffComposition.cs:103`](../../../../../src/Hexalith.Tenants.UI/Services/Gateways/ITenantsBffComposition.cs#L103)

- Follow page-level composition of freshness, admission, support, viewport, and target evidence.
  [`TenantDetailPage.razor:361`](../../../../../src/Hexalith.Tenants.UI/Components/Pages/TenantDetailPage.razor#L361)

- Verify sanitized membership reauthorization tolerates malformed null members and fails closed.
  [`TenantConfigurationSafeComposer.cs:241`](../../../../../src/Hexalith.Tenants.UI/Services/Configuration/TenantConfigurationSafeComposer.cs#L241)

**Lifecycle UI and confirmation**

- Check exact tenant/action correlation and evidence-derived lifecycle rendering.
  [`TenantLifecycleActionAvailability.razor:299`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Lifecycle/TenantLifecycleActionAvailability.razor#L299)

- Inspect submit-time authority re-resolution before activity, lease, attempt, or dispatch.
  [`TenantLifecycleCommandFlow.razor:413`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Lifecycle/TenantLifecycleCommandFlow.razor#L413)

**Configuration UI and outcomes**

- Review null-safe evidence resolution plus stable reason and recovery associations.
  [`TenantConfigurationManagement.razor:260`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/TenantConfigurationManagement.razor#L260)

- Confirm reauthorization correlation and AlreadyApplied precedence for set commands.
  [`SetTenantConfigurationFlow.razor:310`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/SetTenantConfigurationFlow.razor#L310)

- Confirm authorized disappearance becomes KeyNotFound without leaking unproven existence.
  [`RemoveTenantConfigurationFlow.razor:302`](../../../../../src/Hexalith.Tenants.UI/Components/Tenants/Configuration/RemoveTenantConfigurationFlow.razor#L302)

- See the safe no-dispatch snapshot retained for proven missing targets.
  [`TenantCreateCommandModels.cs:1680`](../../src/Hexalith.Tenants.UI/State/TenantCommands/TenantCreateCommandModels.cs#L1680)

**Verification and localized surfaces**

- Inspect undefined-domain, preview, proof, aging, and refreshing kernel coverage.
  [`TenantHighImpactActionAvailabilityTests.cs:256`](../../../../../tests/Hexalith.Tenants.UI.Tests/State/TenantHighImpactActionAvailabilityTests.cs#L256)

- Follow real Fluxor store dispatch through scoped observation and page eligibility.
  [`TenantDetailSurfaceTests.cs:129`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs#L129)

- Review complete lifecycle preview, reauthorization, correlation, and EN/FR rendering tests.
  [`TenantLifecycleActionAvailabilityTests.cs:549`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/TenantLifecycleActionAvailabilityTests.cs#L549)

- Check evidence-aware set success and AlreadyApplied zero-dispatch behavior.
  [`SetTenantConfigurationFlowTests.cs:127`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/SetTenantConfigurationFlowTests.cs#L127)

- Check evidence-aware remove success and authorized-missing zero-dispatch behavior.
  [`RemoveTenantConfigurationFlowTests.cs:145`](../../../../../tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs#L145)

- Verify matching TenantOwner reauthorization and runtime-null member handling.
  [`TenantsBffCompositionTests.cs:180`](../../../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsBffCompositionTests.cs#L180)

- Compare whole-string refreshing facts in both shipped cultures.
  [`TenantsResources.resx:3885`](../../../../../src/Hexalith.Tenants.UI/Resources/TenantsResources.resx#L3885)


## Accepted scope from the v6 epic

As an authorized tenant operator,
I want to see whether lifecycle and configuration actions are available and why they may be blocked,
So that high-impact controls never appear casual, incomplete, or falsely available.

**Acceptance Criteria:**

**Given** a tenant detail surface has authoritative tenant, configuration, and authorization context
**When** high-impact action availability is evaluated
**Then** enable, disable, set configuration, and remove configuration are calculated separately from server-reflected permission, tenant lifecycle, projection freshness, namespace scope, command support, aggregate admission, preview readiness, and viewport safety
**And** an unknown or indeterminate input fails only the affected action closed with a canonical localized reason.

**Given** authorization reflection is missing, stale, or indeterminate
**When** lifecycle or configuration action slots render
**Then** the action remains unavailable with the visible `missing permission` reason and request-permission or escalation recovery
**And** client-side claims, visible rows, or hidden controls are never treated as authorization enforcement.

**Given** tenant or configuration provenance is stale, unknown, degraded, or being refreshed without a current qualifying baseline
**When** action availability is calculated
**Then** the affected actions remain unavailable with the visible `stale data` reason and refresh or continue-read-only recovery
**And** last-confirmed status and configuration remain visible without optimistic mutation.

**Given** the fixed command endpoint, command lifecycle, aggregate admission, or required status/re-query support is unavailable
**When** an action slot renders
**Then** it shows the visible `missing lifecycle support` reason and no command submission path
**And** no raw connectivity, endpoint, correlation, transport, or platform-internal detail is disclosed.

**Given** the BFF cannot assemble every required item of a complete support-safe consequence preview
**When** enable, disable, set configuration, or remove configuration availability is evaluated
**Then** the action remains unavailable with the visible `missing consequence preview` reason naming the missing safe input and an appropriate refresh or escalation path
**And** partial preview content never enables submission or implies lower risk.

**Given** an additional proof prerequisite is explicitly required but unavailable for an affected action
**When** availability is evaluated
**Then** the action uses the canonical `missing audit proof` reason without conflating proof capability with projection confirmation
**And** the guardrail does not invent an audit receipt, proof endpoint, or completed audit state.

**Given** an aggregate command is active, complete high-impact context cannot fit the current form factor, or another approved readiness gate is unresolved
**When** action availability is calculated
**Then** the affected action shows `high-impact flow not ready` with an inline explanation and wait, continue-read-only, or escalation recovery
**And** mobile and unsafe narrow layouts remain read-only for lifecycle and configuration mutation.

**Given** the tenant is already active or already disabled
**When** lifecycle availability is evaluated
**Then** the matching enable or disable action is unavailable and safe text identifies `TenantLifecycleStateAlreadySet` as the expected domain rejection
**And** the same-state case is never shown as success, `already applied`, a completable confirmation flow, or an optimistic lifecycle transition.

**Given** authoritative status shows the tenant is disabled
**When** action availability is evaluated
**Then** eligible global administrators may reach only the enable flow after all high-impact gates pass, while tenant-scoped metadata, membership, and configuration mutations remain unavailable because disabled-tenant commands reject as `TenantDisabled`
**And** disabled status remains explicitly an eventually-consistent availability signal rather than hard deletion.

**Given** a configuration key is outside the caller's authorized namespace, required key/value context is incomplete, or an authoritative key lookup proves the removal target is absent
**When** configuration availability is evaluated
**Then** set/remove controls fail closed with the applicable canonical permission, stale-data, or high-impact-readiness reason and safe domain-outcome context such as `ConfigurationKeyNotFound`
**And** hidden namespaces, sensitive values, exhaustive key existence, or inferred permission details are not disclosed.

**Given** all inputs for an action are current and eligible
**When** its guardrail result is rendered
**Then** the action may open its dedicated complete preview flow but Story 3.3 itself performs no lifecycle or configuration command submission
**And** it never renders submitted, accepted, confirmed, audit-available, or other attempt lifecycle states without an actual command attempt.

**Given** keyboard, screen-reader, forced-colors, high-contrast, reduced-motion, desktop, tablet, or mobile use
**When** action slots and reasons render
**Then** current tenant identity, status, freshness, action name, visible hover-independent reason, and recovery remain associated and keyboard reachable
**And** availability and risk never depend on tooltip, color, icon, disabled-control semantics, placement, or pointer interaction alone.

**Given** English and French cultures
**When** action labels, canonical reasons, domain-outcome context, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify every action, eligibility state, reason, freshness fact, and recovery without depending on tenant/key text or color.

**Given** historical Story 3.1 and configuration-view implementation evidence
**When** this corrected Story 3.3 guardrail is verified
**Then** the existing lifecycle availability model and visible blocked-state patterns are retained and extended to configuration where they satisfy the current contract
**And** obsolete categorical blocking of reversible lifecycle control is replaced by the current approved gate evaluation without weakening fail-closed behavior.

**Given** the completed availability guardrail
**When** focused authorization, freshness, lifecycle support, preview completeness, proof prerequisite, aggregate admission, same-state lifecycle, disabled tenant, namespace scope, missing key, responsive, localization, accessibility, support-safety, and component tests run
**Then** each action's eligible and blocked combinations pass with visible canonical reasons and no accidental submission path
**And** no test enables an action from indeterminate data, partial preview, client-only authority, or unsafe viewport context.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-3-3-lifecycle-and-configuration-availability-guardrail.md)

## Prior builds

### 3-1-tenant-lifecycle-command-availability-and-blocked-state-guardrail.md

[Full prior build, review, and implementation history](../../../archive-v6/3-1-tenant-lifecycle-command-availability-and-blocked-state-guardrail.md)

## Acceptance Criteria

1. Given a tenant detail surface is loaded for a caller who may have global administrator authority, when lifecycle action availability is evaluated, then the UI uses server-side authorization reflection, tenant lifecycle state, freshness, command-surface readiness, and platform-wide governance gate status to determine availability, and indeterminate authorization, unknown freshness, missing lifecycle support, or unresolved high-impact governance fails closed.
2. Given tenant lifecycle control is blocked by platform-wide destructive-action policy, when the enable or disable action slot renders, then the action is unavailable with a visible localized `UnavailableActionReason`, and no lifecycle command can be submitted from the UI.
3. Given the tenant is already active or already disabled, when lifecycle action availability is computed, then same-state commands are represented as unavailable or expected rejection states, and the UI names `TenantLifecycleStateAlreadySet` as the safe localized domain outcome when applicable.
4. Given the tenant projection is stale, degraded, unknown, unauthorized, or disabled, when lifecycle controls are displayed, then the current projection truth remains visible with no optimistic transition, and the UI does not imply the tenant is enabled or disabled until the projection proves it.
5. Given lifecycle controls are high-impact, when the page is viewed on mobile or any viewport that cannot preserve full safety context, then enable and disable actions are unavailable with a visible reason, and safety-critical status, freshness, and tenant identity remain visible.
6. Given this story is complete, when verification is run, then unit/component tests cover authorization reflection, command/governance gate blocking, same-state availability, stale/unknown freshness, mobile fail-closed behavior, and no command submission while blocked.
7. Given accessibility verification is run, then component or Playwright coverage verifies inline reasons, keyboard reachability, forced-colors rendering, live-region behavior, stable selectors such as `data-testid="tenants-lifecycle-unavailable-reason"`, and support-safe blocked-state copy.
