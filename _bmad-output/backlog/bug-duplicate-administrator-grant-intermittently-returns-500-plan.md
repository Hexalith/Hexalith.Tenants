---
title: 'Diagnose the intermittent duplicate administrator grant failure'
type: bugfix
ticket: 2
created: '2026-12-19'
status: in-progress
baseline_revision: bf31a7efac8991f7169dd1b263eae1cb1a3b42b3
baseline_commit: bf31a7efac8991f7169dd1b263eae1cb1a3b42b3
route: oneshot
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - docs/event-contract-reference.md
  - docs/production-auth-claim-contract.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The [duplicate grant](bug-duplicate-administrator-grant-intermittently-returns-500.md) intermittently returned HTTP 500 in the isolated Gateway. Establish the first failing request operation using synthetic data, prove the condition with a failing regression before correcting its owner, and preserve the safe 409 conflict and denial before routing (BUG-01 through BUG-06).

Compare the hosted runs and existing correction. Keep the published Gateway, authorization, diagnostics policy and maintained checks intact. Provide a redacted reproducer to the owner if the cause is outside Tenants. Report remaining release gates without publishing, dispatching or implementing McpCli.

</frozen-after-approval>

## Implementation Notes

A focused investigation and small HTTP contract test or fixture correction should fit the direct route. An incorrect administrator result carries high risk. Keep the causal finding separate from the background configuration fallback.

## Plan Change Log

## Review Triage Log

## Verification

Run in a private `run-with-temp` copy with SDK 11.0.100 and pinned Release packages.

```bash
p=tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj
class=Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests
dotnet test "$p" --configuration Release --filter-method "${class}.Commands_endpoint_returns_409_problem_details_for_duplicate_SetGlobalAdministrator_without_success_copy" --fail-skips on
dotnet test "$p" --configuration Release --no-build --filter-class "$class" --fail-skips on
dotnet build Hexalith.Tenants.slnx --configuration Release -m:1
python3 scripts/run-product-integration.py --ordinary-only
python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500-plan.md
```

Check denial with zero routes, 409 fields and redaction, last-admin 422 and absent-admin 404. Require main CI on final source including Dapr controls and all five cold profiles. Evaluate publishing inventory read-only.
