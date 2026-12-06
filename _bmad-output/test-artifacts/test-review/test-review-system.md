---
workflowType: 'testarch-test-review'
runScope: 'system'
runKey: 'system'
workflowStatus: 'completed'
stepsCompleted: ['step-01-load-context', 'step-02-discover-tests', 'step-03-quality-evaluation', 'step-03f-aggregate-scores', 'step-04-generate-report']
lastStep: 'step-04-generate-report'
lastSaved: '2026-12-06'
inputDocuments:
  - _bmad/config.toml
  - _bmad/custom/config.toml
  - .agents/skills/bmod-tea/knowledge/test-quality.md
  - .agents/skills/bmod-tea/knowledge/data-factories.md
  - .agents/skills/bmod-tea/knowledge/test-levels-framework.md
  - .agents/skills/bmod-tea/knowledge/selective-testing.md
  - .agents/skills/bmod-tea/knowledge/test-healing-patterns.md
  - .agents/skills/bmod-tea/knowledge/selector-resilience.md
  - .agents/skills/bmod-tea/knowledge/timing-debugging.md
  - .agents/skills/bmod-tea/knowledge/playwright-cli.md
  - .agents/skills/bmod-tea/knowledge/contract-testing.md
  - .agents/skills/bmod-tea/knowledge/pact-mcp.md
---

# Test Quality Review: Hexalith.Tenants suite

**Quality Score**: 0/100 (F - Critical Issues)
**Raw Deduction Score**: 0/100
**Score Cap**: 69/100
**Score Override Rule**: Highest severity CRITICAL caps effective score at 69: min(raw deduction score 0, 69) = 0.
**Review Date**: 2026-12-06
**Review Mode**: full-file
**Reviewer**: BMad

---

This is a static test-quality review. It does not measure test duration, run the suite, or establish requirements coverage. Use TEA `trace` to assess coverage.

## Executive Summary

**Overall Assessment**: Critical Issues
**Recommendation**: Block
**Verdict Rule**: Critical > 0 => Block (5 Critical).
**Context Basis**: none
**Context Waivers Applied**: 0
**Execution Mode**: subagent

### Key Strengths

- Several .NET tests assert specific projected state and persisted metadata, not just HTTP status. For example, `TenantProjectionEventHandlerTests.cs` verifies the projected configuration and exact event identity, and checks member removal against the prior state.
- Freshness tests use controllable `TimeProvider` implementations in `TenantQueryFreshnessTests.cs` and `TenantQueryHandlerETagTests.cs`, making time-based expectations repeatable.
- The audit performance harness checks exact rendered rows and fails on setup errors and missing measurement groups, not just latency thresholds.

### Advisory Observations

- If the browser lane is meant to adopt the enabled Playwright utility configuration, use TEA `framework` to resolve the package and fixture setup. This run does not deduct for an uninstalled package.
- Read the 0/100 as a suite-level deduction floor, not as the fraction of tests that provide useful signal. The oversized files by themselves exceed the deduction budget. Fix checks that cannot catch regressions before splitting files.

### Summary

Reviewed 338 test and validation sources and excluded 25 browser HTML harnesses and JSON conformance vectors. The score and recommendation cover only the reviewed files, so they do not represent every test artifact. The review combines corpus-wide static scanning with source inspection of candidate findings. The principal concern is false confidence from checks that can report success without verifying the expected behavior. Large test files amplify the whole-suite deductions. No runtime or browser trace evidence was collected.

---

## Quality Criteria Assessment

| Criterion | Status | Violations | Basis | Notes |
| --- | --- | ---: | --- | --- |
| Disabled or Focused Tests | ❌ FAIL | 1 | Absolute | Committed skip and focus checks |
| Hard Waits (sleep, waitForTimeout) | ❌ FAIL | 24 | Absolute | Only ordering waits, not bounded polling intervals |
| Determinism (assertions always run) | ❌ FAIL | 4 | Absolute + Applicability | Conditional branches, live-clock boundaries, and reachable assertions |
| Isolation (cleanup, no shared state) | ✅ PASS | 0 | Absolute | Unreset state and mocks asserted without invoking the system |
| Fixture Patterns | ⚠️ WARN | 38 | Applicability: domain setup or user interaction | Fixture setup and interaction fidelity |
| Data Factories | ⚠️ WARN | 38 | Applicability: domain payloads | Repeated inline setup where a focused factory can make intent clearer |
| Network-First Pattern | ⚠️ WARN | 2 | Applicability: navigation followed by data-dependent checks | Readiness signal before triggering navigation |
| Explicit Assertions | ❌ FAIL | 9 | Absolute | Checks that constrain results and await observed effects |
| Test Length (≤1000 lines) | ❌ FAIL | 40 | Absolute | Longest file 12,093 lines |
| Test Duration (≤1.5 min) | ➖ Not measured | - | Not measured | A static read cannot time a run |
| Flakiness Patterns | ❌ FAIL | 33 | Absolute + Applicability | Overlapping diagnostic view, not an additional deduction |
| Test grouping and focus | ⚠️ WARN | 16 | Absolute | See findings below |
| Selector resilience | ⚠️ WARN | 8 | Applicability: DOM selection | See findings below |
| Named domain values | ⚠️ WARN | 2 | Absolute | See findings below |

**Total Violations**: 5 Critical, 70 High, 59 Medium, 10 Low

**Convention Baseline**: unavailable: the full active test corpus is in the review set, leaving no independent sample

---

## Quality Score Breakdown

```text
Starting Score:          100
Critical Violations:     -5 × 10 = -50
High Violations:         -70 × 5 = -350
Medium Violations:       -59 × 2 = -118
Low Violations:          -10 × 1 = -10

Bonus Points:
  Comprehensive Fixtures: +0
  Data Factories:        +0
  Network-First:         +0
  Perfect Isolation:     +0
  All Test IDs:          +0
                         --------
Total Bonus:             +0

Raw Deduction Score:     0/100
Score Cap:               69/100 (CRITICAL)
Effective Score:         0/100
Grade:                   F
```

---

## Critical Issues (Must Fix)

### 1. Disabled test in AspireTopologyTests.cs

**Severity**: P0 (Critical)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/AspireTopologyTests.cs:395`
**Row**: C1

**Issue**: This case explicitly converts its own PublishFailed command result into a skip, omitting all persisted-projection and UI end-state assertions. Maintained CI uses --fail-skips on, so this is not evidence that CI accepts the regression, but ordinary runs can report a skip instead of a failed case.

**Fix**: Handle independently verified missing infrastructure in fixture setup and assert Completed for every submitted command in the case.

---

### 2. Tautological assertion in ScaffoldingSmokeTests.cs

**Severity**: P0 (Critical)
**Location**: `tests/Hexalith.Tenants.Contracts.Tests/ScaffoldingSmokeTests.cs:8`
**Row**: C3

**Issue**: Assert.True(true) cannot fail and adds a passing case without checking a contract, domain behavior, or integration outcome. The runner discovering the method is separate from the assertion.

**Fix**: Delete the scaffolding case after updating any deliberately maintained count, or replace it with a small real smoke assertion.

---

### 3. Tautological assertion in ScaffoldingSmokeTests.cs

**Severity**: P0 (Critical)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/ScaffoldingSmokeTests.cs:8`
**Row**: C3

**Issue**: Assert.True(true) cannot fail and adds a passing case without checking a contract, domain behavior, or integration outcome. The runner discovering the method is separate from the assertion.

**Fix**: Delete the scaffolding case after updating any deliberately maintained count, or replace it with a small real smoke assertion.

---

### 4. Tautological assertion in ScaffoldingSmokeTests.cs

**Severity**: P0 (Critical)
**Location**: `tests/Hexalith.Tenants.Server.Tests/ScaffoldingSmokeTests.cs:8`
**Row**: C3

**Issue**: Assert.True(true) cannot fail and adds a passing case without checking a contract, domain behavior, or integration outcome. The runner discovering the method is separate from the assertion.

**Fix**: Delete the scaffolding case after updating any deliberately maintained count, or replace it with a small real smoke assertion.

---

### 5. No assertion in AuditAvailabilityStateTests.cs

**Severity**: P0 (Critical)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:581`
**Row**: C4

**Issue**: The test configures interop to throw, calls the lifecycle hook, and checks neither invocation nor resulting state. Removing the focus call entirely leaves this test passing without ever exercising the configured exception.

**Fix**: Record and assert that the configured focus operation was invoked exactly once, then explicitly verify its completion and any intended resulting state.

---

## Recommendations (Should Fix)

### 1. Hard wait in AuthenticatedTenantsRouteTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/AuthenticatedTenantsRouteTests.cs:491`
**Row**: H1

**Issue**: A timed pause separates seed commands from the measured read without establishing the relevant admission ready condition.

**Fix**: Use independently isolated admission state or a bounded readiness signal for exhausted seed activity.

---

### 2. Hard wait in TenantBootstrapHostedServiceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapHostedServiceTests.cs:740`
**Row**: H1

**Issue**: The test waits 50 ms and checks an HTTP flag even if the startup continuation has not yet run. A delayed dispatch after this sample would pass the test.

**Fix**: Await a bounded startup-worker completion or cancellation acknowledgment, then assert no send.

---

### 3. Hard wait in validate-authenticated-administrator-dialogs.mjs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-administrator-dialogs.mjs:998`
**Row**: H1

**Issue**: The dialog detach is awaited, but the delayed focus return is sampled after 75 ms regardless of whether the focus handoff has completed.

**Fix**: Wait for the launcher or its focus delegate to become the active element within a bounded assertion.

---

### 4. Hard wait in validate-authenticated-live-routes.mjs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:40`
**Row**: H1

**Issue**: A fixed minute serializes browser groups whether or not admission capacity is replenished. Window changes or competing traffic break the assumption.

**Fix**: Use a fresh quota partition per group or an observable bounded admission-readiness check.

---

### 5. Hard wait in validate-authenticated-live-routes.mjs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:251`
**Row**: H1

**Issue**: The browser scroll is followed by 50 ms of sleep before measuring the pinned cells. The elapsed time is not evidence that the final scroll geometry is observable.

**Fix**: Wait for the intended scroll position and sample geometry in a render callback after it is reached.

---

### 6. Hard wait in workspace-focus-host-identity.test.mjs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/workspace-focus-host-identity.test.mjs:80`
**Row**: H1

**Issue**: The assembly write and process startup must appear in the intended order to the identity validator, but the arbitrary delay does not make the filesystem/procfs timestamps deterministic.

**Fix**: Set a known old file modification time and assert the observed ordering explicitly.

---

### 7. Hard wait in GlobalAdministratorCorrectionPanelTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorCorrectionPanelTests.cs:1406`
**Row**: H1

**Issue**: A 50 ms pause assumes remount-side asynchronous work has finished before checking the tracked message and rendered retry state.

**Fix**: Await a test-controlled completion of the remount operation or a specific completion state.

---

### 8. Hard wait in GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:934`
**Row**: H1

**Issue**: After completing the suspended resolve, the test sleeps before confirming the restricted state is unchanged. The state already matched before the continuation ran.

**Fix**: Use a continuation-finished signal from the old authorization path, then verify the restricted UI.

---

### 9. Hard wait in GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:993`
**Row**: H1

**Issue**: The released stale authorization resolve can still be queued when the restricted header is checked. A late commit can be missed after the 250 ms sample.

**Fix**: Observe completion of the superseded resolve and its renderer continuation before asserting sign-out state.

---

### 10. Hard wait in GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:7834`
**Row**: H1

**Issue**: A timer is used to keep the confirming projection behind the SignalR notification, so an overloaded runner can reverse the ordering and make the result timing-dependent.

**Fix**: Gate the confirming task explicitly until the test observes the notification and releases the held read.

---

### 11. Hard wait in GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:8571`
**Row**: H1

**Issue**: The test samples an unchanged query count 250 ms after interaction rather than establishing that the retry generation has finished.

**Fix**: Await the retry and renderer completion through a specific observable hook before verifying no read.

---

### 12. Hard wait in GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:9199`
**Row**: H1

**Issue**: A released subscription callback races a fixed timer before the unsubscribe assertion. Cleanup can be correct and run later under load.

**Fix**: Wait for the unsubscribe call using an explicit completion signal.

---

### 13. Hard wait in RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:747`
**Row**: H1

**Issue**: The test samples already-matching expiry state after 250 ms without observing completion of the released continuation. An invalid reopen after the sample would be missed.

**Fix**: Capture and await the original interaction task or its domain completion callback after releasing the gate.

---

### 14. Hard wait in RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1319`
**Row**: H1

**Issue**: A pending preview is released after changing the surface scope, but the no-dispatch assertion can run before the unawaited submission continuation processes the late preview.

**Fix**: Use SubmitAsync and await the action after releasing the preview, then assert there was no dispatch.

---

### 15. Hard wait in RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1359`
**Row**: H1

**Issue**: A granted lease arrives after freshness changes. The test samples the expected release after 50 ms instead of synchronizing with the completion of late lease handling.

**Fix**: Signal lease release from the fixture and await it with a deadline before asserting the final state.

---

### 16. Hard wait in RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1467`
**Row**: H1

**Issue**: The UnableToVerify state can already satisfy the checks while the released acceptance remains unprocessed. The 50 ms sleep cannot prove that acceptance does not revive the attempt.

**Fix**: Await the original submit flow after releasing acceptance, then verify the expired terminal state.

---

### 17. Hard wait in RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1509`
**Row**: H1

**Issue**: The sleep is neither tied to acceptance nor needed for the following wait on correlation identity. It makes the test wait a fixed time even when the signal is already present.

**Fix**: Remove the bare timer and keep the bounded correlation and refresh-control assertions.

---

### 18. Hard wait in TenantDetailSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:924`
**Row**: H1

**Issue**: Two held reads are released, then the current view is checked after 50 ms. If both previous-tenant continuations are still queued, the existing empty and unavailable state can pass without checking stale-response rejection.

**Fix**: Await a completion signal for the prior tenant read continuations and renderer before asserting the current view.

---

### 19. Hard wait in TenantDetailSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:2372`
**Row**: H1

**Issue**: A timer stands in for completion of the first authorization response after the newer denial. The disabled control already satisfies the subsequent assertion before the delayed response is applied.

**Fix**: Await old-authorization and UI dispatcher completion, then assert the denial is still visible.

---

### 20. Hard wait in TenantDetailSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:8172`
**Row**: H1

**Issue**: The timeout scenario waits 150 ms for a nominal 100 ms CTS to fire. Under executor contention there is no guarantee the callback has run before the assertion.

**Fix**: Await a signal registered on the token, or use a deterministic fake-clock timeout.

---

### 21. Hard wait in TenantListSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1641`
**Row**: H1

**Issue**: Completion of the mock result task is followed by a fixed pause before reading the already-valid cursor. This does not prove that the page continuation applied or ignored the result.

**Fix**: Await the returned paging action or an explicit application-level completion signal before checking cursor state.

---

### 22. Hard wait in TenantQueryGatewayTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:6979`
**Row**: H1

**Issue**: The result depends on separate fake calls overlapping within a 40 ms delay window, so scheduling contention can reduce measured overlap without a production concurrency change.

**Fix**: Use test-driven dispatch and completion gates with a deadline so both too-small and too-large concurrency limits fail deterministically.

---

### 23. Hard wait in TenantCorrectionAttemptTrackerTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionAttemptTrackerTests.cs:258`
**Row**: H1

**Issue**: A fixed delay assumes the expiration watcher had an opportunity to evaluate the changed clock. The lock assertion already succeeds before a late watcher runs.

**Fix**: Inject the scheduler or TimeProvider and explicitly advance one watcher tick before checking lock retention.

---

### 24. Hard wait in qualify-dapr-read-retries.py

**Severity**: P1 (High)
**Location**: `tests/integration/qualify-dapr-read-retries.py:96`
**Row**: H1

**Issue**: The negative component checks run after a fixed pause, even though absence before initialization completes is not evidence of component isolation.

**Fix**: Wait for an observable sidecar initialization-complete event before asserting the component inventory.

---

### 25. Shape-only assertion in InMemoryTenantProjectionConformanceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Testing.Tests/Projections/InMemoryTenantProjectionConformanceTests.cs:128`
**Row**: H10

**Issue**: The only assertion accepts any non-null projection for the requested ID. A projection with the wrong name or initial state still passes the TenantCreated application test.

**Fix**: Assert the resulting tenant ID, name and initial lifecycle state from the event contract.

---

### 26. Shape-only assertion in GlobalAdministratorAuditProofLookupTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/GlobalAdministratorAuditProofLookupTests.cs:285`
**Row**: H10

**Issue**: The four checks establish presence of keys only. A registry that returns the wrong retained correction for a queried receipt still passes.

**Fix**: Assert the returned original/corrective pair or exact correction identity for each queried reference.

---

### 27. Wall-clock fixture in AuthenticatedRouteCorpusTokenTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteCorpusTokenTests.cs:22`
**Row**: H2

**Issue**: Issuance and assertions use multiple live-clock reads to define the expected 10- and 30-minute expirations. A clock adjustment during setup changes the permitted result independently of token construction.

**Fix**: Pass a fixed TimeProvider into the issuer and assert the resulting expiry against the fixed issue time.

---

### 28. Wall-clock fixture in AuthenticatedRouteCorpusTokenTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteCorpusTokenTests.cs:100`
**Row**: H2

**Issue**: Old and future metadata are generated from live time and judged later. Their time relation is the reason the credential must be refused, so a moving clock can change the case meaning.

**Fix**: Use a fixed clock for both the metadata fixture and the refusal decision.

---

### 29. Wall-clock fixture in TenantBootstrapBoundCommandTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapBoundCommandTests.cs:179`
**Row**: H2

**Issue**: The fixture creates not-before and expiry windows from real clock reads for the explicit expired and valid cases. The expected security decision then depends on when validation reads its clock.

**Fix**: Use one fixed clock for signing timestamps and validation so pre-expiry and post-expiry cases are exact.

---

### 30. Wall-clock fixture in SetTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/SetTenantConfigurationFlowTests.cs:897`
**Row**: H2

**Issue**: The exercised expiry boundary is built from a new UtcNow read rather than the captured attempt timestamp. Clock shifts can keep the requested expiry from crossing the real retention bound.

**Fix**: Advance from the snapshot attempt timestamp by the configured retention limit, or use one fixed test clock for both operations.

---

### 31. Oversize suite: TenantDetailSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 12,093 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 32. Oversize suite: GlobalAdministratorsPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:1`
**Row**: H5

**Issue**: This test source contains 10,628 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 33. Oversize suite: TenantQueryGatewayTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:1`
**Row**: H5

**Issue**: This test source contains 9,450 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 34. Oversize suite: TenantAuditPageTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs:1`
**Row**: H5

**Issue**: This test source contains 6,414 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 35. Oversize suite: RemoveTenantMemberFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantMemberFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 5,350 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 36. Oversize suite: TenantLifecycleActionAvailabilityTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantLifecycleActionAvailabilityTests.cs:1`
**Row**: H5

**Issue**: This test source contains 4,320 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 37. Oversize suite: GlobalAdministratorCorrectionPanelTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorCorrectionPanelTests.cs:1`
**Row**: H5

**Issue**: This test source contains 4,213 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 38. Oversize suite: TenantCommandGatewayTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs:1`
**Row**: H5

**Issue**: This test source contains 3,742 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 39. Oversize suite: CorrectionStartPanelTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/CorrectionStartPanelTests.cs:1`
**Row**: H5

**Issue**: This test source contains 3,403 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 40. Oversize suite: CommandApiRuntimeIntegrationTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs:1`
**Row**: H5

**Issue**: This test source contains 3,235 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 41. Oversize suite: TenantsProjectionActorTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantsProjectionActorTests.cs:1`
**Row**: H5

**Issue**: This test source contains 3,087 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 42. Oversize suite: TenantListSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 3,056 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 43. Oversize suite: TenantAggregateTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Aggregates/TenantAggregateTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,780 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 44. Oversize suite: TenantsUiCompositionTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,558 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 45. Oversize suite: TenantsApiGeneratedControllerTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,470 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 46. Oversize suite: EditTenantMetadataFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/EditTenantMetadataFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,391 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 47. Oversize suite: PackageGovernanceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Contracts.Tests/PackageGovernanceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,231 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 48. Oversize suite: CreateTenantFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,166 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 49. Oversize suite: TenantConfigurationReadPolicyTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Configuration/TenantConfigurationReadPolicyTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,116 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 50. Oversize suite: TenantsWorkspaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 2,015 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 51. Oversize suite: RemoveTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,913 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 52. Oversize suite: TenantBootstrapHostedServiceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapHostedServiceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,867 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 53. Oversize suite: TenantConformanceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Testing.Tests/Conformance/TenantConformanceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,841 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 54. Oversize suite: TenantRetainedCommandFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantRetainedCommandFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,794 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 55. Oversize suite: TenantsRestQueryClientTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,756 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 56. Oversize suite: TenantsBffCompositionTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsBffCompositionTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,649 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 57. Oversize suite: TenantProjectionHandlerTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionHandlerTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,352 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 58. Oversize suite: ChangeTenantMemberRoleFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/ChangeTenantMemberRoleFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,329 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 59. Oversize suite: validate-authenticated-administrator-dialogs.mjs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-administrator-dialogs.mjs:1`
**Row**: H5

**Issue**: This test source contains 1,320 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 60. Oversize suite: AddTenantMemberFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AddTenantMemberFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,296 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 61. Oversize suite: TenantReadRefreshSubscriptionTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/TenantReadRefreshSubscriptionTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,251 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 62. Oversize suite: GetTenantAuditQueryHandlerTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Queries/GetTenantAuditQueryHandlerTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,213 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 63. Oversize suite: AuditAvailabilityStateTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,202 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 64. Oversize suite: SetTenantConfigurationFlowTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/SetTenantConfigurationFlowTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,178 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 65. Oversize suite: AuditEvidenceReceiptTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,107 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 66. Oversize suite: UserMembershipLookupSurfaceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/UserMembershipLookupSurfaceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,100 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 67. Oversize suite: GlobalAdministratorCorrectionSnapshotTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorCorrectionSnapshotTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,099 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 68. Oversize suite: ProjectionWriteConformanceTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,017 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 69. Oversize suite: DaprEndToEndTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/DaprEndToEndTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,009 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 70. Oversize suite: EventPublicationConfigurationTests.cs

**Severity**: P1 (High)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Configuration/EventPublicationConfigurationTests.cs:1`
**Row**: H5

**Issue**: This test source contains 1,007 lines, above the 1,000-line file limit.

**Fix**: Split the suite into files by behavior and extract reusable setup into focused fixture helpers. Keep each new test file at or below 1,000 lines.

---

### 71. Workspace focus check relies on readiness observed after navigation

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-workspace-focus.mjs:178`
**Row**: M1

**Issue**: The administrator focus scenario navigates without a readiness observer. It then waits for network idleness and rendered controls, which need not establish that the authorized administrator UI is ready to handle native input in an attached Blazor circuit.

**Fix**: Arm a readiness probe before navigation for the authorized interactive administrator state, and await it before sending native focus and keyboard input.

---

### 72. Initial audit timing starts observing after navigation

**Severity**: P2 (Medium)
**Location**: `tests/performance/tenant-audit/audit-performance.spec.ts:319`
**Row**: M1

**Issue**: The initial-ready measurement navigates through DOMContentLoaded before it installs the painted-row observation in assertRows. If the expected grid is already painted by then, the recorded timestamp is the paint after the observer starts, not the earliest ready paint.

**Fix**: Register the initial readiness probe before navigation. Let the probe record the expected stable grid state in the new document, then retain the exact-row and pager assertions.

---

### 73. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `samples/Hexalith.Tenants.Sample.Tests/Endpoints/AccessCheckEndpointsTests.cs:258`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 5 times across 5 test methods (lines 258, 279, 303). There are 1 other repeated literal forms in this file, including UserAddedToTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 74. Repeated inline UserAddedToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Client.Tests/Handlers/TenantProjectionEventHandlerTests.cs:139`
**Row**: M2

**Issue**: The same inline UserAddedToTenant payload is built 4 times across 4 test methods (lines 139, 157, 278). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named UserAddedToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 75. Repeated inline AddUserToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/DaprEndToEndTests.cs:241`
**Row**: M2

**Issue**: The same inline AddUserToTenant payload is built 3 times across 3 test methods (lines 241, 278, 320). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named AddUserToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 76. Repeated inline BootstrapGlobalAdmin fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Aggregates/GlobalAdministratorsAggregateTests.cs:58`
**Row**: M2

**Issue**: The same inline BootstrapGlobalAdmin payload is built 8 times across 6 test methods (lines 58, 73, 100). There are 3 other repeated literal forms in this file, including GlobalAdministratorSet, SetGlobalAdministrator, RemoveGlobalAdministrator. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named BootstrapGlobalAdmin test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 77. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Aggregates/TenantAggregateTests.cs:169`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 30 times across 30 test methods (lines 169, 217, 304). There are 24 other repeated literal forms in this file, including TenantDisabled, RemoveTenantConfiguration, AddUserToTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 78. Repeated inline GlobalAdministratorSet fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/GlobalAdministratorProjectionHandlerTests.cs:30`
**Row**: M2

**Issue**: The same inline GlobalAdministratorSet payload is built 6 times across 6 test methods (lines 30, 157, 173). There are 2 other repeated literal forms in this file. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named GlobalAdministratorSet test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 79. Repeated inline GlobalAdministratorSet fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/GlobalAdministratorReadModelTests.cs:14`
**Row**: M2

**Issue**: The same inline GlobalAdministratorSet payload is built 5 times across 4 test methods (lines 14, 23, 35). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named GlobalAdministratorSet test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 80. Repeated inline GlobalAdministratorSet fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionDispatcherTests.cs:99`
**Row**: M2

**Issue**: The same inline GlobalAdministratorSet payload is built 3 times across 3 test methods (lines 99, 137, 158). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named GlobalAdministratorSet test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 81. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs:78`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 3 times across 3 test methods (lines 78, 349, 755). There are 1 other repeated literal forms in this file, including UserAddedToTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 82. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantAuditProjectionTests.cs:53`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 3 times across 3 test methods (lines 53, 68, 119). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 83. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantAuditReadModelTests.cs:95`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 3 times across 3 test methods (lines 95, 206, 215). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 84. Repeated inline UserAddedToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantIndexProjectionTests.cs:29`
**Row**: M2

**Issue**: The same inline UserAddedToTenant payload is built 3 times across 3 test methods (lines 29, 49, 94). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named UserAddedToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 85. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantIndexReadModelTests.cs:51`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 12 times across 12 test methods (lines 51, 98, 132). There are 6 other repeated literal forms in this file, including UserAddedToTenant, TenantDisabled. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 86. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionHandlerTests.cs:101`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 6 times across 6 test methods (lines 101, 125, 182). There are 2 other repeated literal forms in this file, including UserAddedToTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 87. Repeated inline UserAddedToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionTests.cs:25`
**Row**: M2

**Issue**: The same inline UserAddedToTenant payload is built 3 times across 3 test methods (lines 25, 47, 90). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named UserAddedToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 88. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/TenantReadModelTests.cs:43`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 7 times across 7 test methods (lines 43, 54, 66). There are 3 other repeated literal forms in this file, including TenantDisabled, UserAddedToTenant, TenantConfigurationSet. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 89. Repeated inline CreateTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Testing.Tests/Conformance/TenantConformanceTests.cs:453`
**Row**: M2

**Issue**: The same inline CreateTenant payload is built 40 times across 40 test methods (lines 453, 474, 497). There are 13 other repeated literal forms in this file, including DisableTenant, AddUserToTenant, TenantDisabled. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named CreateTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 90. Repeated inline CreateTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Testing.Tests/Fakes/InMemoryTenantServiceTests.cs:103`
**Row**: M2

**Issue**: The same inline CreateTenant payload is built 17 times across 16 test methods (lines 103, 126, 150). There are 5 other repeated literal forms in this file, including DisableTenant, AddUserToTenant, EnableTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named CreateTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 91. Repeated inline TenantCreated fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Testing.Tests/Projections/InMemoryTenantProjectionTests.cs:63`
**Row**: M2

**Issue**: The same inline TenantCreated payload is built 8 times across 8 test methods (lines 63, 76, 92). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantCreated test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 92. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AddTenantMemberFlowTests.cs:152`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 4 times across 4 test methods (lines 152, 209, 250). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 93. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/ChangeTenantMemberRoleFlowTests.cs:42`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 22 times across 22 test methods (lines 42, 71, 101). There are 1 other repeated literal forms in this file. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 94. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/CorrectionStartPanelTests.cs:1473`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 6 times across 6 test methods (lines 1473, 1634, 1899). There are 1 other repeated literal forms in this file. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 95. Repeated inline TenantSummary fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs:1004`
**Row**: M2

**Issue**: The same inline TenantSummary payload is built 6 times across 6 test methods (lines 1004, 1051, 1364). There are 1 other repeated literal forms in this file, including TenantDetail. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantSummary test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 96. Repeated inline SetGlobalAdministrator fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:7193`
**Row**: M2

**Issue**: The same inline SetGlobalAdministrator payload is built 3 times across 3 test methods (lines 7193, 7297, 7383). There are 1 other repeated literal forms in this file, including RemoveGlobalAdministrator. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named SetGlobalAdministrator test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 97. Repeated inline AddUserToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/MemberCommandExplanationTests.cs:252`
**Row**: M2

**Issue**: The same inline AddUserToTenant payload is built 3 times across 3 test methods (lines 252, 287, 321). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named AddUserToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 98. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantMemberFlowTests.cs:336`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 34 times across 34 test methods (lines 336, 410, 435). There are 3 other repeated literal forms in this file, including RemoveUserFromTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 99. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:6917`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 8 times across 7 test methods (lines 6917, 7155, 7234). There are 7 other repeated literal forms in this file, including TenantSummary. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 100. Repeated inline TenantSummary fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/GeneratedTenantsSurfaceTests.cs:131`
**Row**: M2

**Issue**: The same inline TenantSummary payload is built 5 times across 5 test methods (lines 131, 203, 246). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantSummary test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 101. Repeated inline AddUserToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs:2232`
**Row**: M2

**Issue**: The same inline AddUserToTenant payload is built 5 times across 5 test methods (lines 2232, 2256, 2278). There are 5 other repeated literal forms in this file, including SetGlobalAdministrator, RemoveUserFromTenant, CreateTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named AddUserToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 102. Repeated inline TenantSummary fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:243`
**Row**: M2

**Issue**: The same inline TenantSummary payload is built 18 times across 18 test methods (lines 243, 1666, 3559). There are 7 other repeated literal forms in this file, including SetTenantConfiguration, GlobalAdministratorSummary, TenantMember. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantSummary test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 103. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsBffCompositionTests.cs:126`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 4 times across 4 test methods (lines 126, 1050, 1070). There are 2 other repeated literal forms in this file. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 104. Repeated inline ListTenantsQuery fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs:156`
**Row**: M2

**Issue**: The same inline ListTenantsQuery payload is built 33 times across 33 test methods (lines 156, 262, 299). There are 4 other repeated literal forms in this file, including GetTenantQuery, GetTenantUsersQuery, GetGlobalAdministratorsQuery. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named ListTenantsQuery test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 105. Repeated inline AddUserToTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantAddMemberCommandSnapshotTests.cs:46`
**Row**: M2

**Issue**: The same inline AddUserToTenant payload is built 7 times across 7 test methods (lines 46, 68, 89). There are 1 other repeated literal forms in this file, including TenantMember. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named AddUserToTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 106. Repeated inline ChangeUserRole fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantChangeRoleCommandSnapshotTests.cs:72`
**Row**: M2

**Issue**: The same inline ChangeUserRole payload is built 7 times across 7 test methods (lines 72, 94, 109). There are 1 other repeated literal forms in this file, including TenantMember. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named ChangeUserRole test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 107. Repeated inline CreateTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantCreateCommandSnapshotTests.cs:100`
**Row**: M2

**Issue**: The same inline CreateTenant payload is built 9 times across 9 test methods (lines 100, 120, 160). There are 1 other repeated literal forms in this file, including TenantSummary. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named CreateTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 108. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveMemberCommandSnapshotTests.cs:20`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 14 times across 13 test methods (lines 20, 100, 117). There are 2 other repeated literal forms in this file, including RemoveUserFromTenant. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 109. Repeated inline UpdateTenant fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantUpdateMetadataCommandSnapshotTests.cs:60`
**Row**: M2

**Issue**: The same inline UpdateTenant payload is built 5 times across 5 test methods (lines 60, 85, 107). There are 2 other repeated literal forms in this file. Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named UpdateTenant test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 110. Repeated inline TenantMember fixture payload

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/State/TenantUsersSnapshotTests.cs:18`
**Row**: M2

**Issue**: The same inline TenantMember payload is built 5 times across 5 test methods (lines 18, 152, 174). Shared defaults will drift independently as the contracts or representative fixtures change.

**Fix**: Extract a named TenantMember test-data factory or fixture preset for the shared defaults, keeping the fields under test explicit as overrides. Extract other repeated payloads by feature only where it improves the arrange step.

---

### 111. Profile-switch theory asserts unrelated contracts

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.AppHost.Tests/AppHostSecurityResourceGraphTests.cs:161`
**Row**: M3

**Issue**: The case-insensitive profile switch theory also checks run mode and sample exclusion, the Dapr receiver configuration, bootstrap and bound-command environment, and logging defaults. Those settings can regress independently, but the same switch parsing case reports each failure.

**Fix**: Keep the CLI/environment/casing matrix focused on profile and worker flag resolution, and move topology, bootstrap/authorization and diagnostics into separate profile contract tests.

---

### 112. Progress checkpoint test also exercises unrelated browser diagnostics

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-evidence.test.mjs:19`
**Row**: M3

**Issue**: The atomic-progress test checks checkpoint retention and phase validation, Unix file permissions, and a separate Chromium exercise of focus diagnostics. These concerns use distinct systems under test and a focus regression reports as an atomic-checkpoint failure.

**Fix**: Separate checkpoint retention and refusal, Unix permissions, and synthetic browser focus diagnostics into named cases.

---

### 113. Ungrouped suite in authenticated-live-route-evidence.test.mjs

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-evidence.test.mjs:19`
**Row**: M4

**Issue**: Three or more test bodies are registered at the top level, with no suite name in the runner output to distinguish live-route checkpoints, focus restoration, and failure diagnostics.

**Fix**: Use node:test describe to group the cases under checkpoint, focus restoration, and failure diagnostics suites.

---

### 114. Ungrouped suite in authenticated-live-route-waits.test.mjs

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-waits.test.mjs:26`
**Row**: M4

**Issue**: Three or more test bodies are registered at the top level, with no suite name in the runner output to distinguish virtual-clock readiness, combined navigation budgets, and real-browser timing.

**Fix**: Use node:test describe to group the virtual-clock cases and the real-browser timing case under named readiness suites.

---

### 115. Ungrouped suite in published-frontcomposer-evidence.test.mjs

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/published-frontcomposer-evidence.test.mjs:10`
**Row**: M4

**Issue**: Three or more test bodies are registered at the top level, with no suite name in the runner output to distinguish package provenance, structured capture comparison, and mutation controls.

**Fix**: Use node:test describe to group the package provenance and stable-capture comparison cases under named suites.

---

### 116. Ungrouped suite in validate-deferred-native-speech.test.mjs

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-deferred-native-speech.test.mjs:11`
**Row**: M4

**Issue**: Three or more test bodies are registered at the top level, with no suite name in the runner output to distinguish trial selection and acknowledgement timeout.

**Fix**: Use node:test describe to group trial-selection cases separately from acknowledgement cases.

---

### 117. Ungrouped suite in prepare-run.test.mjs

**Severity**: P2 (Medium)
**Location**: `tests/performance/tenant-audit/prepare-run.test.mjs:15`
**Row**: M4

**Issue**: Three or more test bodies are registered at the top level, with no suite name in the runner output to distinguish baseline selection and fallback eligibility.

**Fix**: Use node:test describe to group baseline selection and fallback eligibility under named suites.

---

### 118. Configuration expiry checks race the renderer

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1063`
**Row**: M6

**Issue**: The test discards the Task returned by the bUnit renderer dispatch for the expired configuration attempt, then immediately asserts the snapshot state. A queued render action can leave the assertions reading the previous state or its exception unobserved.

**Fix**: Make the test return an async Task and await cut.InvokeAsync before reading the snapshot.

---

### 119. Configuration abandonment checks race the renderer

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs:1091`
**Row**: M6

**Issue**: The test discards the Task returned by the bUnit renderer dispatch for the live configuration attempt, then immediately asserts the snapshot state. A queued render action can leave the assertions reading the previous state or its exception unobserved.

**Fix**: Make the test return an async Task and await cut.InvokeAsync before reading the snapshot.

---

### 120. Lifecycle expiry checks race the renderer

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantLifecycleActionAvailabilityTests.cs:1929`
**Row**: M6

**Issue**: The test discards the Task returned by the bUnit renderer dispatch for the expired lifecycle attempt, then immediately asserts the snapshot state. A queued render action can leave the assertions reading the previous state or its exception unobserved.

**Fix**: Make the test return an async Task and await cut.InvokeAsync before reading the snapshot.

---

### 121. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/AuthenticatedTenantsUiRouteTests.cs:147`
**Row**: M7

**Issue**: LiveBrowserMeasuresResponsiveForcedColorsAndRestoresContextualAuditBackFocus reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Extract the child process start, bounded consumption and kill/wait cleanup into a browser-qualification fixture method; keep the evidence assertions in this test.

---

### 122. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.IntegrationTests/SnapshotPerformanceTests.cs:82`
**Row**: M7

**Issue**: ColdStartRehydration_CompletesWithin30Seconds_With500KEvents reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move per-tenant seed task scheduling and semaphore release into a named fixture helper so the test reads as seed, evict, measure and verify.

---

### 123. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapReceiptTests.cs:53`
**Row**: M7

**Issue**: ActualDeliveryReceiptPreservesOwnedBytesAndRefusesSubstitution reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Separate begin-rejection and completion-rejection scenarios into theories and keep the shared file fixture and cleanup outside the branch nesting.

---

### 124. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs:292`
**Row**: M7

**Issue**: TenantIndex_RetryExhaustion_FailsObservably_WithoutClaimingSuccessAsync reaches 5 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the secret-scan assertion into one named diagnostic assertion helper, flatten null filtering and retain every formatted-message and structured-state check.

---

### 125. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs:446`
**Row**: M7

**Issue**: TenantDetail_RetryExhaustion_FailsObservably_WithoutClaimingSuccessAsync reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the secret-scan assertion into one named diagnostic assertion helper, flatten null filtering and retain every formatted-message and structured-state check.

---

### 126. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs:579`
**Row**: M7

**Issue**: Audit_RetryExhaustion_FailsObservably_WithSupportSafeBoundedDiagnosticsAsync reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the secret-scan assertion into one named diagnostic assertion helper, flatten null filtering and retain every formatted-message and structured-state check.

---

### 127. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs:466`
**Row**: M7

**Issue**: FinalizationContainsDispatcherTeardownButPreservesLiveFailures reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the deeply nested setup or dispatch operation into a named helper, keeping the scenario-specific act and assertions visible in the test.

---

### 128. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs:94`
**Row**: M7

**Issue**: AsyncConsistencyRenderUsesOneActionEvidenceSnapshot reaches 5 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the deeply nested setup or dispatch operation into a named helper, keeping the scenario-specific act and assertions visible in the test.

---

### 129. Deeply nested test body

**Severity**: P2 (Medium)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs:11450`
**Row**: M7

**Issue**: Finite_subscription_deadline_releases_detail_gate_and_explicit_refresh_recovers reaches 4 nested statement blocks below its method body. A reader must track nested fixture scopes, callbacks or branches before determining which outcome is checked.

**Fix**: Move the deeply nested setup or dispatch operation into a named helper, keeping the scenario-specific act and assertions visible in the test.

---

### 130. Dialog flow depends on generated member anchor ID

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-administrator-dialogs.mjs:935`
**Row**: L1

**Issue**: The remove-member browser flow locates the roster row by a generated member anchor ID instead of the published member identity test ID. This is setup for opening the dialog, not a check of the anchor itself.

**Fix**: Filter the row by the test ID for member identity and exact seeded user value, then open its existing remove-action test ID.

---

### 131. Freshness check is coupled to a styling class

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:103`
**Row**: L1

**Issue**: The diagnostic capture uses the presentation class truth-state-badge--current to locate the freshness badge. TruthStateBadge already emits a named img role and a test-id hook, so a visual class rename changes readiness without changing the user-visible state.

**Fix**: Scope by existing freshness-badge test ID and assert its localized accessible name, or locate the named state image by role within the intended row.

---

### 132. Freshness check is coupled to a styling class

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:155`
**Row**: L1

**Issue**: The list readiness uses the presentation class truth-state-badge--current to locate the freshness badge. TruthStateBadge already emits a named img role and a test-id hook, so a visual class rename changes readiness without changing the user-visible state.

**Fix**: Scope by existing freshness-badge test ID and assert its localized accessible name, or locate the named state image by role within the intended row.

---

### 133. Roster readiness uses presentation anchor ID

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:158`
**Row**: L1

**Issue**: Detail readiness selects a generated member anchor ID despite the rendered row and user identity exposing stable test IDs. A DOM ID change for focus routing will break this check even with the correct roster present.

**Fix**: Scope by tenants-member-row and filter by the exact identity in tenants-member-user-id. Keep the generated anchor checks only in scenarios specifically verifying focus restoration.

---

### 134. Freshness check is coupled to a styling class

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:159`
**Row**: L1

**Issue**: The detail readiness uses the presentation class truth-state-badge--current to locate the freshness badge. TruthStateBadge already emits a named img role and a test-id hook, so a visual class rename changes readiness without changing the user-visible state.

**Fix**: Scope by existing freshness-badge test ID and assert its localized accessible name, or locate the named state image by role within the intended row.

---

### 135. Freshness check is coupled to a styling class

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:171`
**Row**: L1

**Issue**: The membership readiness uses the presentation class truth-state-badge--current to locate the freshness badge. TruthStateBadge already emits a named img role and a test-id hook, so a visual class rename changes readiness without changing the user-visible state.

**Fix**: Scope by existing freshness-badge test ID and assert its localized accessible name, or locate the named state image by role within the intended row.

---

### 136. Freshness check is coupled to a styling class

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:436`
**Row**: L1

**Issue**: The audit Back source readiness uses the presentation class truth-state-badge--current to locate the freshness badge. TruthStateBadge already emits a named img role and a test-id hook, so a visual class rename changes readiness without changing the user-visible state.

**Fix**: Scope by existing freshness-badge test ID and assert its localized accessible name, or locate the named state image by role within the intended row.

---

### 137. Audit benchmark locates metadata by CSS class

**Severity**: P3 (Low)
**Location**: `tests/performance/tenant-audit/audit-performance.spec.ts:303`
**Row**: L1

**Issue**: The performance suite reads audit pagination metadata by CSS layout class although the same section is an accessibly named region. A class rename prevents collecting benchmark metadata without changing pagination.

**Fix**: Select the named audit region using getByRole with the localized section title, or expose a dedicated stable metadata hook.

---

### 138. Mobile audit-entrypoint boundary is unnamed

**Severity**: P3 (Low)
**Location**: `tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs:476`
**Row**: L6

**Issue**: The mobile audit entrypoint rule embeds 768 directly in an assertion. It is the breakpoint boundary rather than a disposable viewport fixture value, but no name identifies which responsive contract it represents.

**Fix**: Name the audit-entrypoint mobile width boundary and derive the at-boundary probe from that local test contract.

---

### 139. Initial audit row-stability window is unnamed

**Severity**: P3 (Low)
**Location**: `tests/performance/tenant-audit/audit-performance.spec.ts:321`
**Row**: L6

**Issue**: The measured initial load overrides the painted-row validator with a bare 350 milliseconds. This is the required initial-load row-stability window, not a phase timeout or performance threshold, and the call site does not state why it differs from the 150 ms default.

**Fix**: Name the local initial row-stability window in milliseconds and document why the initial load needs the longer observation.

---

## Decision

**Recommendation**: Block

---

## Reviewed Files

- samples/Hexalith.Tenants.Sample.Tests/Endpoints/AccessCheckEndpointsTests.cs
- samples/Hexalith.Tenants.Sample.Tests/Endpoints/TenantConfigurationEndpointsTests.cs
- samples/Hexalith.Tenants.Sample.Tests/Handlers/MemoriesSearchIndexEventPublisherTests.cs
- samples/Hexalith.Tenants.Sample.Tests/Handlers/SampleLoggingEventHandlerTests.cs
- samples/Hexalith.Tenants.Sample.Tests/Registration/SampleRegistrationTests.cs
- samples/Hexalith.Tenants.Sample.Tests/Registration/SampleSubscriptionHostTests.cs
- samples/Hexalith.Tenants.Sample.Tests/ScaffoldingSmokeTests.cs
- scripts/tests/test_performance_progress_hook.py
- scripts/tests/test_platform_source_root.py
- scripts/tests/test_product_integration.py
- scripts/tests/test_source_catalog_profile.py
- tests/Hexalith.Tenants.AppHost.Tests/AppHostSecurityResourceGraphTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/DaprComponentOverrideTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/LocalDaprIdentityTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/MemoriesSecretStoreResourceGraphTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/SourceAuthorityBackpressureTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/SourceAuthorityEnrollmentTests.cs
- tests/Hexalith.Tenants.AppHost.Tests/SourceAuthorityInvocationBudgetTests.cs
- tests/Hexalith.Tenants.Client.Tests/Handlers/TenantProjectionEventConsumerProductionPathTests.cs
- tests/Hexalith.Tenants.Client.Tests/Handlers/TenantProjectionEventHandlerTests.cs
- tests/Hexalith.Tenants.Client.Tests/Projections/DurableTenantProjectionStoreTests.cs
- tests/Hexalith.Tenants.Client.Tests/Projections/InMemoryTenantProjectionStoreTests.cs
- tests/Hexalith.Tenants.Client.Tests/Projections/TenantLocalStateCasingTests.cs
- tests/Hexalith.Tenants.Client.Tests/Projections/TenantProjectionTransitionTests.cs
- tests/Hexalith.Tenants.Client.Tests/Registration/TenantDurableProjectionRegistrationTests.cs
- tests/Hexalith.Tenants.Client.Tests/Registration/TenantServiceCollectionExtensionsTests.cs
- tests/Hexalith.Tenants.Client.Tests/ScaffoldingSmokeTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/CiQualityGateScriptTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/Commands/CommandContractRestMetadataTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/EnumFailSafeTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/EventSerializationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/McpCliConformanceVectorTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/McpCliDecorationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/NamingConventionTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PackageGovernanceTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PartialReleasePublicationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PartialReleaseRecoveryTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PartialReleaseRecoveryWorkflowTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PartialReleaseVerificationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/PublishedTenantCatalogTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/Queries/QueryContractNamingTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/Queries/QueryDtoSerializationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/Queries/QueryRestMetadataTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/ReleaseApiImageVerificationTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/ScaffoldingSmokeTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/SolutionStructureTests.cs
- tests/Hexalith.Tenants.Contracts.Tests/TenantCatalogTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AspireTopologyBootstrapTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AspireTopologyTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AspireTopologyTlsDiagnosticsTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuditStreamPersistenceTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteCorpusTokenTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteEvidenceTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteFixtureIsolationTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedRouteReadServicesTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedTenantsRouteTests.cs
- tests/Hexalith.Tenants.IntegrationTests/AuthenticatedTenantsUiRouteTests.cs
- tests/Hexalith.Tenants.IntegrationTests/BootstrapResourceFailureDiagnosticsTests.cs
- tests/Hexalith.Tenants.IntegrationTests/CatalogRedisBackendTests.cs
- tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.BootstrapCatalogReadiness.cs
- tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.BoundWorkload.cs
- tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.NativeAuthority.cs
- tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs
- tests/Hexalith.Tenants.IntegrationTests/DaprEndToEndTests.cs
- tests/Hexalith.Tenants.IntegrationTests/DomainServiceEndpointsTests.cs
- tests/Hexalith.Tenants.IntegrationTests/GracefulDegradationTests.cs
- tests/Hexalith.Tenants.IntegrationTests/HealthEndpointsTests.cs
- tests/Hexalith.Tenants.IntegrationTests/ProjectionReplayIntegrityTests.cs
- tests/Hexalith.Tenants.IntegrationTests/ScaffoldingSmokeTests.cs
- tests/Hexalith.Tenants.IntegrationTests/SnapshotPerformanceProgressTests.cs
- tests/Hexalith.Tenants.IntegrationTests/SnapshotPerformanceTests.cs
- tests/Hexalith.Tenants.IntegrationTests/SourceCatalogOwnerProfileTests.cs
- tests/Hexalith.Tenants.IntegrationTests/SourceCatalogRedisEndpointTests.cs
- tests/Hexalith.Tenants.IntegrationTests/StatelessRestartTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantOwnerSourceGatewayTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiGatewayHandlerTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiGatewayResilienceTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiProductionAuthenticationTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiReadinessTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiSecurityTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsApiStructuralTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsAspireLifecycleTests.cs
- tests/Hexalith.Tenants.IntegrationTests/TenantsUiRouteSmokeTests.cs
- tests/Hexalith.Tenants.Server.Tests/Aggregates/GlobalAdministratorsAggregateTests.cs
- tests/Hexalith.Tenants.Server.Tests/Aggregates/TenantAccessRecoveryTests.cs
- tests/Hexalith.Tenants.Server.Tests/Aggregates/TenantAggregateTests.cs
- tests/Hexalith.Tenants.Server.Tests/Architecture/StatelessHostStateTests.cs
- tests/Hexalith.Tenants.Server.Tests/Authorization/TenantClaimContractTests.cs
- tests/Hexalith.Tenants.Server.Tests/Authorization/TenantOwnerSourceRuntimeTests.cs
- tests/Hexalith.Tenants.Server.Tests/Authorization/TenantOwnerSourceTargetTests.cs
- tests/Hexalith.Tenants.Server.Tests/Authorization/TenantsGlobalAdministratorAuthorityTests.cs
- tests/Hexalith.Tenants.Server.Tests/Authorization/TenantsGlobalAdministratorVerifierTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapAppReadinessDispatchTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapAppReadinessTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapBoundCommandTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapCommandTransportTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapHostedServiceTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapReadinessBudgetTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapReceiptTests.cs
- tests/Hexalith.Tenants.Server.Tests/Bootstrap/TenantBootstrapRedirectTests.cs
- tests/Hexalith.Tenants.Server.Tests/CommandPipeline/CommandPipelineIntegrationTests.cs
- tests/Hexalith.Tenants.Server.Tests/CommandPipeline/GlobalAdminCommandEnvelopeTests.cs
- tests/Hexalith.Tenants.Server.Tests/CommandPipeline/TenantSubmitCommandValidatorTests.cs
- tests/Hexalith.Tenants.Server.Tests/Configuration/AuthenticationConfigurationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Configuration/BootstrapConfigurationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Configuration/EventPublicationConfigurationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Configuration/SnapshotConfigurationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/AhaMomentDemoDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/CompensatingCommandsDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/CrossAggregateTimingDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/DeploymentReadinessDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/EventContractReferenceDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/QuickstartDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Documentation/SampleConsumingServiceWalkthroughDocumentationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/GlobalAdministratorProjectionHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/GlobalAdministratorProjectionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/GlobalAdministratorReadModelTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionDispatcherTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/ProjectionWriteConformanceTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/ReadModelFreshnessTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantAccessRecoveryProjectionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantAuditOwnershipTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantAuditProjectionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantAuditReadModelTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantIndexProjectionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantIndexProjectionVersionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantIndexReadModelTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionIndexAuthorityTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantProjectionTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantReadModelTests.cs
- tests/Hexalith.Tenants.Server.Tests/Projections/TenantsProjectionActorTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/EnvelopePagingQueryHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/GetGlobalAdministratorsQueryHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/GetTenantAuditClrFilterTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/GetTenantAuditQueryHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/GetTenantCreationEvidenceTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/GetUserTenantsPayloadTargetTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/StandardTenantQueryPaginationTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantOwnerAuthorityQueryHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryCursorCodecTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryFreshnessTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryHandlerETagTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryHandlerGlobalAdminClaimTests.NativeAuthority.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryHandlerGlobalAdminClaimTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryPaginationPayloadParserTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryPaginationPolicyTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryResultTests.cs
- tests/Hexalith.Tenants.Server.Tests/Queries/TenantReadAuthorityQueryHandlerTests.cs
- tests/Hexalith.Tenants.Server.Tests/Routing/TenantCatalogParityTests.cs
- tests/Hexalith.Tenants.Server.Tests/Routing/TenantIntentDeclarationTests.cs
- tests/Hexalith.Tenants.Server.Tests/ScaffoldingSmokeTests.cs
- tests/Hexalith.Tenants.Server.Tests/Telemetry/ProjectionDispatcherTelemetryTests.cs
- tests/Hexalith.Tenants.Server.Tests/Telemetry/TenantTelemetryTests.cs
- tests/Hexalith.Tenants.Server.Tests/Telemetry/TenantsProjectionActorTelemetryTests.cs
- tests/Hexalith.Tenants.Server.Tests/Validators/AddUserToTenantValidatorTests.cs
- tests/Hexalith.Tenants.Server.Tests/Validators/ChangeUserRoleValidatorTests.cs
- tests/Hexalith.Tenants.Server.Tests/Validators/RemoveTenantConfigurationValidatorTests.cs
- tests/Hexalith.Tenants.Server.Tests/Validators/SetTenantConfigurationValidatorTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Conformance/TenantConformanceTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Fakes/InMemoryTenantServiceTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Fakes/Story62ProductionAggregateParityTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Helpers/TenantIsolationTestHelpersTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Helpers/TenantTestHelpersTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Projections/InMemoryTenantProjectionConformanceTests.cs
- tests/Hexalith.Tenants.Testing.Tests/Projections/InMemoryTenantProjectionTests.cs
- tests/Hexalith.Tenants.Testing.Tests/ScaffoldingSmokeTests.cs
- tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-evidence.test.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-waits.test.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/published-frontcomposer-evidence.test.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/test-deferred-nvda-observer.py
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-administrator-dialogs.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-audit-layout.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-detail-audit-return.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-live-routes.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-navigation-focus.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-authenticated-workspace-focus.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-deferred-handoff.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-deferred-native-speech.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-deferred-native-speech.test.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-status-filter-label-browser.mjs
- tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh
- tests/Hexalith.Tenants.UI.Tests/Browser/workspace-focus-host-identity.test.mjs
- tests/Hexalith.Tenants.UI.Tests/CommandFlowGuardConformanceTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AddTenantMemberFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AuditAvailabilityStateTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AuditDataGridCorrectionTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceEntryPointTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/AuditReadAuthorityBoundaryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/ChangeTenantMemberRoleFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/CommandFlowAuditDenialTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/CommandRecoveryExplanationTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/CorrectionStartPanelTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/CreateTenantFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/EditTenantMetadataFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorCorrectionPanelIdentityTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorCorrectionPanelRecoveryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorCorrectionPanelTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageRecoveryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTeardownTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.DeferredGrant.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.FiniteBounds.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.FocusBrowserFixtures.cs
- tests/Hexalith.Tenants.UI.Tests/Components/GlobalAdministratorsPageTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/ListSurfaceStatesTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/MemberCommandExplanationTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/MembershipProjectionWaitTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/MembershipRefreshIntentTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/MyTenantsSurfaceTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/PageLayoutDeclarationTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/ProjectionLifecycleStatusTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.OwnAdmission.cs
- tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantConfigurationFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantMemberFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/SetTenantConfigurationFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/StatusBadgeContractTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/StatusFilterLabelRenderingTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/SupportSafeCopyButtonTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/SupportSafetyBoundaryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantCorrectionStartPanelTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.AuditProbePending.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.AuthorizationRefresh.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.BadgeContract.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.CancellationLifetime.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.EarlyMembershipNudge.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.EarlyMembershipNudgeBoundaries.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.MemberFocus.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.RetainedConfigurationReturn.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantDomIdentityRenderingTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantHighImpactAvailabilityComponentTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantLifecycleActionAvailabilityTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantLifecycleProjectionCategoryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantRetainedCommandFlowTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TenantsRouterTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/TruthStateBadgeTests.cs
- tests/Hexalith.Tenants.UI.Tests/Components/UserMembershipLookupSurfaceTests.cs
- tests/Hexalith.Tenants.UI.Tests/DomainUiFluentConformanceTests.cs
- tests/Hexalith.Tenants.UI.Tests/GeneratedTenantsSurfaceTests.cs
- tests/Hexalith.Tenants.UI.Tests/Host/TenantsUiHostBoundaryTests.cs
- tests/Hexalith.Tenants.UI.Tests/LocalizerDoubleParityTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Configuration/TenantConfigurationReadPolicyTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/AuditStreamIsolationTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/GlobalAdministratorAuditProofLookupTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/GlobalAdministratorsProjectionLoaderTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayRecoveryTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantCommandGatewayTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.Deadlines.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.ReadSafety.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantSearchCursorTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsBffCompositionTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TrackedGatewayContractTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/Gateways/UnavailableTenantQueryGatewayTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/TenantReadRefreshSubscriptionTests.cs
- tests/Hexalith.Tenants.UI.Tests/Services/TenantUiOperationPolicyTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/CursorHistoryTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorActionAvailabilityTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorCorrectionSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorGrantCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorIdentityDisplayTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorRemoveCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/GlobalAdministratorsSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAddMemberCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAggregateCommandAdmissionGateTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditAvailabilityStateTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditAvailabilityTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditNarrativeTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditNavigationSafetyTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditReceiptTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantAuditSupportSafetyTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantChangeRoleCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandActivityCoordinatorTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandAuditStatesTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandAuthoritativeProofTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandFlowGuardTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandSafeMessageTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCommandTemporaryLookupTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionAttemptCallerTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionAttemptTrackerTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionPreviewSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionStartIntentTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCreateAuditReturnStateTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantCreateCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantDomIdentityTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantHighImpactActionAvailabilityTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantLifecycleAttemptTrackerTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantLifecycleAvailabilityTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantLifecycleCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantLifecycleMaintenanceTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantLifecycleProjectionVersionTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantListSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantMembershipCommandProvenanceTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantMembershipProjectionWaitTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantMembershipStatusRefreshDrainTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantProofScopeTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveConfigurationAttemptTrackerTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveConfigurationCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveMemberCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantRetainedCommandAttemptTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantSetConfigurationAttemptTrackerTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantSetConfigurationCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantUpdateMetadataCommandSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantUsersSnapshotTests.cs
- tests/Hexalith.Tenants.UI.Tests/State/TenantWorkspaceStateTests.cs
- tests/Hexalith.Tenants.UI.Tests/SupportSafetyEvidenceGateTests.cs
- tests/Hexalith.Tenants.UI.Tests/TenantConfigurationEndToEndTests.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.AsyncOwnership.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.AuthorityInvalidation.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.ConsumerAcceptance.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.ConsumerLifecycle.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.CreateReturnFocus.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.FiniteBounds.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.ReadSafety.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.SoftRefresh.cs
- tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.cs
- tests/integration/qualify-dapr-read-retries.py
- tests/performance/tenant-audit/audit-performance.spec.ts
- tests/performance/tenant-audit/prepare-run.test.mjs
- tests/scripts/test_bootstrap_handoff.py
- tests/scripts/test_catalog_artifact_guards.py
- tests/scripts/test_catalog_package_consumer.py
- tests/scripts/test_create_synthetic_tenant.py
- tests/scripts/test_dapr_read_policy_evidence.py
- tests/scripts/test_eventstore_cohort_compilation.py
- tests/scripts/test_hosted_package_profile.py
- tests/scripts/test_nuget_dependency_ranges.py
- tests/scripts/test_partial_release_recovery.py
- tests/scripts/test_release_artifact_verification.py
- tests/scripts/test_release_validation_context.py
- tests/scripts/test_tenant_audit_source_provenance.py
- tests/scripts/test_validate_changed_story_gitlinks.py

## Review Context

none

## Excluded From Review Set

- tests/Hexalith.Tenants.UI.Tests/Browser/command-form-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/global-administrator-grant-focus-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/global-administrator-remove-focus-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/global-correction-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/status-badges-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/tenant-correction-preview-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/tenant-correction-start-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/tenant-identity-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/tenant-live-admission-browser-validation.html — format not scorable by the ledger
- tests/Hexalith.Tenants.UI.Tests/Browser/tenants-focus-browser-validation.html — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/add-user-to-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/change-user-role.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/create-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/disable-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/enable-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/get-tenant-audit.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/get-tenant-users.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/get-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/get-user-tenants.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/list-tenants.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/refresh-tenant-access.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/remove-tenant-configuration.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/remove-user-from-tenant.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/set-tenant-configuration.json — format not scorable by the ledger
- tests/conformance-vectors/mcpcli-v1/update-tenant.json — format not scorable by the ledger
