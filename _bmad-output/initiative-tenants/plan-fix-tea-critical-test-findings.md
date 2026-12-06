---
title: 'Fix critical findings from the TEA suite review'
type: bugfix
ticket: ''
created: '2026-12-06'
status: built
baseline_revision: 'e8bbeaa6e6a48f59041e36d9799ea1288ce7cc43'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - _bmad-output/test-artifacts/test-review/test-review-system.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Three scaffolding tests always pass, one Aspire scenario skips after a failed command, and one disposal test can pass without running the faulting operation.

**Approach:** Remove unconditional tests. Replace the integration placeholder with a runnable assertion on the real host's liveness response without changing the existing test-count gate. Keep fixture preconditions and require command completion after submission. Verify the disposed audit status line received exactly one focus call and that handling its configured exception completed.

**Success signal:** No placeholder tests remain, the new host check and focus theory pass with no skips, and the Aspire scenario treats failed command publication as a test failure. No runtime or CI configuration changes.

</frozen-after-approval>

## Implementation Notes

The fix is test-only and mechanical across six files. The existing report-formatting diff is unrelated, so it remains separate. Follow-up timing and file-size findings are outside this first fix.

- Removed the three unconditional scaffold cases. The new in-process development liveness check replaces the integration case one-for-one without changing the configured 671-test minimum.
- The Aspire test now asserts the real terminal status instead of skipping after `PublishFailed`. Existing fixture prerequisite handling and projection assertions remain in place.
- The audit focus test observes exactly one call for the rendered state line while it is still pending. It then completes the interop with the configured exception and verifies that the lifecycle call handles it.
- The isolated AppHost baseline reached healthy for `tenants` and was stopped. Release verification uses `run-with-temp`. For source-relative tests and the Aspire fixture, place artifacts two levels below the disposable root and link the checkout’s source directories and solution marker there. Run against disposable Redis and keep the overridden component YAML in a separate directory so Dapr does not watch the test logs.

## Plan Change Log

## Review Triage Log

- Patched the focus test after review showed that an invocation-only assertion could still pass if the operation was not awaited. After exceptional completion, the test also verifies no later focus retry occurred.
- Patched the new liveness check to use a documented PascalCase async name and Allman brace.
- No change to legacy bootstrap conflict classification. The fixture verifies bootstrap authority separately, and treating an unrelated conflict as already bootstrapped predates the create-publication skip. That helper is outside the present check.

## Verification

- Run focused Release `dotnet test --project` checks for the Contracts and Server neighbors, the audit availability component class, the integration health class, and the named live Aspire scenario. Use `--fail-skips on` for each and report any infrastructure blocks separately.
- Check the diff and run `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/plan-fix-tea-critical-test-findings.md`.

**Observed results:**

- Release `EventSerializationTests` passed 64/64.
- Release `TenantAggregateTests.CreateTenant_with_no_prior_state_produces_TenantCreated` passed 1/1.
- Release `AuditAvailabilityStateTests` passed 69/69 with its source-relative layout preserved. The first run using a flat artifact directory exposed existing file-relative checks; the corrected run had no failures or skips.
- Release `HealthEndpointsTests` passed 6/6 in-process.
- Live verification used `run-with-temp` and disposable Redis with copied Dapr component YAML. The command `dotnet test --project tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj --configuration Release --artifacts-path "$TMPDIR/layout/artifacts" --filter-method Hexalith.Tenants.IntegrationTests.AspireTopologyTests.Aha_moment_demo_revokes_sample_access_from_tenant_events --minimum-expected-tests 1 --fail-skips on` exited 2. `AspireTopologyFixture.InitializeAsync` timed out after four minutes waiting for `tenants` `/alive` to return HTTP 200. One fixture failure, zero skips. The scenario did not reach command submission or execute the changed assertion.
- `git diff --check` and the story gitlink declaration check passed. No CI thresholds or skip gates changed.
