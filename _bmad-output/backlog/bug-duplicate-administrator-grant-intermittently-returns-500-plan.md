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
review: quick
review_source: pinned
lenses_ran: [quick]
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

### Hosted evidence

The [failed main job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) and [passing PR job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155471129652) used tree `aadb4a59afb331da309a366f865973e852cb2ef0`. Both logged 118 caught configuration failures. Only main logged an unhandled null reference. MVC selected `CommandsController.Submit` and logged an action duration of 0.3807 ms. The other 69 public submits took at least 2.7296 ms. No MediatR entry or rejection was logged for the failed request. The redacted log cannot distinguish binding, catalog acquisition, or another operation before pipeline logging.

The [earlier host change](https://github.com/Hexalith/Hexalith.Tenants/commit/761de34ecffe8bd9aec9275bfa389b5489187140) supplies an empty Dapr configuration. [Subsequent main CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50408951029) passed 790 ordinary tests, Dapr controls and five cold profiles. That run predates the [routing and denial checks](https://github.com/Hexalith/Hexalith.Tenants/commit/f694ecdbb841d26d4bc8033871b992ae72888466). The [current main job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50425032248/job/155584379859) stopped in the Hexalith.CiCd ownership guard with `Git object/anonymous source operation failed: cat-file` before compilation.

### Diagnostic control

The test on [resumed main](https://github.com/Hexalith/Hexalith.Tenants/commit/b7d8085fb6765fcd2a317f031f53154b4d536324) checked router receipt first. In a disposable copy, throw a synthetic null reference from `TenantOwnerCatalogTestStateStore.ReadAsync` when the deserialized state first has a committed activation. Run the focused command below. This stops platform lease acquisition before MediatR. The prior assertion reported only a missing route. With the observer the same run still fails (exit 2) and identifies HTTP 500 and `TenantOwnerCatalogTestStateStore.ReadAsync`. The synthetic exception message was absent. Discard the injected fault before normal verification.

This control demonstrates how to locate a future request failure. The original hosted cause remains unknown. BUG-05 still requires a reproduction of the actual fault and a passing regression after correction. BUG-06 has no proven external owner. Keep the release hold and use the failing operation from a real recurrence to direct the next investigation.

### File List

- `_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500-plan.md` tracks the investigation.
- `_bmad-output/initiative-tenants/deferred-work.md` retains the causal and hosted verification gaps from review.
- `tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs` checks status before route receipts, compares the response correlation header and body, and tests private diagnostic markers alongside the existing denial and rejection assertions.
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/TenantGatewayTestHost.cs` registers the observer only for the duplicate and the related tenant rejection theory.
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/GatewayRequestFailureProbe.cs` retains only the null reference's throwing type and method and declines handling.
- `references/Hexalith.FrontComposer`
- `references/Hexalith.Memories`
- `references/Hexalith.Platform`

## Completion Notes

The three reconciled pointers are inputs to reproducing the current main checkout. They were committed independently in the [main dependency reconciliation](https://github.com/Hexalith/Hexalith.Tenants/commit/4c49516425d043fd413633690e23f191d9e08e11) before resumption. This investigation requires no dependency update.

## Plan Change Log

Kept the change diagnostic. No production correction, dependency patch, request retry, or new acceptance gate.

## Review Triage Log

- High, open (BUG-05/06). The injected fault proves the diagnostic works. The original throwing operation and the owner of the fix remain unverified.
- High, open. Earlier green main CI predates these checks. Require the complete final main run before release.
- Medium, fixed (BUG-03). Raw JSON missed escaped identity and diagnostic text. A disposable check confirmed normalization detects both escaped markers in a nested field.
- Low, fixed. Added XML summaries and Allman braces to the grant tests.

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

### Local evidence

On the [failing revision](https://github.com/Hexalith/Hexalith.Tenants/commit/d33ea9a8dff7dbddda96925bb54eb88219d786ac), the focused test passed and the class passed 203/203 with 118 caught configuration failures. In a separate disposable MTP test, a loop invoked the original duplicate test 1,200 times with fresh hosts and stopped on any failed assertion. All 1,200 returned the required 409. A first-chance observer saw null references only in `DaprRateLimitConfigSync.LoadTenantIdsAsync`. No request operation failed.

On resumed main, the class passed 204/204 before edits. With the observer on the duplicate only, the class command above failed 1 of 204. The `TenantNotFoundRejection` row of `Commands_endpoint_returns_deterministic_problem_details_for_every_tenant_rejection` returned 500 instead of 404 on `UpdateTenant`. This was another unhandled null reference before MediatR, with zero rate-limit startup exceptions. Its throwing method was redacted. A disposable run observing all request handlers passed 204/204. Keep both cases instrumented without treating similar symptoms as proof of a shared cause.

Alternating the two cases in 1,600 fresh hosts produced the expected responses. Four more disposable test processes with `DOTNET_PROCESSOR_COUNT` set to 2, 4, 8 and 12 each passed 96 fresh-host requests rotating through the same two cases and duplicate tenant creation. These diagnostics used the original revision's dependency pointers and the current fixture with request observation enabled. They do not replace the ordinary tier.

The reviewed C# matched local commit `2e2f0b1eccb00f12682870f1a9a91b2be937abcc`. The focused test, 204/204 class cases, serialized Release build and 791/791 ordinary integration tests passed with zero skips. The ordinary TRX confirms denial before routing, duplicate 409 and removal 422/404. `python3 scripts/run-dapr-retry-qualification.py` passed all 15 normal checks and detected the expected four-call mutation. The story gitlink check passed with the three inherited changes declared.

Read-only `release_build.discover_projects` selected five approved packages and zero images on the source under test. A separate inventory check with the concurrent domain-host publisher opt-in selected the same packages plus `tenants` for `linux-x64`. That edit is outside the integration result. Publication, final main CI, hosted Folders and McpCli remain on hold.
