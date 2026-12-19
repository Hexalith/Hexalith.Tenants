---
id: 2
type: bug
title: Duplicate administrator grant intermittently returns 500
baseline_commit: d33ea9a8dff7dbddda96925bb54eb88219d786ac
covers: []
context:
  - docs/event-contract-reference.md
  - docs/production-auth-claim-contract.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
after: []
refined: false
hitl: false
risk: high
severity: P1
---

# Duplicate administrator grant intermittently returns 500

## Description

Tenants integration maintainers own this release blocker. The isolated Gateway test sometimes reports an internal failure for a duplicate `SetGlobalAdministrator` grant. The caller needs a safe conflict response. The failure blocks [delegated bootstrap qualification](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision). It does not demonstrate a failed bootstrap or a production outage.

## Reproduction

1. Use [the failing main revision](https://github.com/Hexalith/Hexalith.Tenants/commit/d33ea9a8dff7dbddda96925bb54eb88219d786ac), Ubuntu, SDK 11.0.100, Release packages and the published Gateway 7.2.0. Run the focused check below, then the class and the ordinary integration tier on a prepared runner.
2. The test submits an authenticated human grant to `POST /api/v1/commands` at `platform:global-administrators` with the set permission and boolean administrator claim. The router and status store model a rejected duplicate.
3. Expect `409 Conflict`. [Main job, step 16](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) instead returned `HttpStatusCode.InternalServerError` at line 1755. The [ordinary TRX](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/artifacts/17273918617) records 789 passed, one failed, zero skipped.

## Cause hypothesis

At 22:42:53 UTC the Gateway global exception handler mapped an unhandled `NullReferenceException` in the submit pipeline to 500. The request produced no MediatR entry or domain rejection log. The handler redacted the throwing frame. The TRX identifies the assertion only. Isolate the first failing call between authenticated submission and command handling, including the platform catalog lease and test doubles.

The Dapr substitute supplies no configuration response. The background rate-limit reader dereferences that response, catches the exception and uses defaults. Both main and the [passing PR job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155471129652) logged that fallback 118 times. The source trees match. Eliminating this warning alone cannot prove the request failure fixed.

## Acceptance criteria

- **BUG-01** WHEN the router rejects a duplicate administrator grant, the Gateway shall return HTTP 409 with `application/problem+json`.
- **BUG-02** WHEN returning the conflict, the Gateway shall preserve the ProblemDetails fields in the verification table.
- **BUG-03** WHEN returning the conflict, the Gateway shall omit success language, target identity and private diagnostics.
- **BUG-04** IF the caller lacks authorization, THEN the Gateway shall refuse the command before routing.
- **BUG-05** WHEN proposing a correction, maintainers shall demonstrate the failing condition with a regression check that passes after correction.
- **BUG-06** IF investigation proves no Tenants change is necessary, THEN maintainers shall document the cause and independent evidence in Notes.

## Verification

| Input | Expected observation |
| --- | --- |
| Authorized duplicate, alone and in the suite | Status 409, title `Global Administrator Already Exists Rejection`, type `https://hexalith.io/problems/domain-rejections/global-administrator-already-exists-rejection`, matching `reasonCode` slug, `correlationId`, fully qualified `GlobalAdministratorAlreadyExistsRejection` in `rejectionType`. No `AlreadyApplied`, success text, target ID or exception details. |
| Missing authority | Denial with zero routed commands. |
| Hosted release candidate | Link green main CI including ordinary integration, Dapr retry controls and all five route jobs. A focused pass or a cleared startup warning leaves this gate open. |

## Implementation prompt

```text
Work in Hexalith.Tenants on _bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500.md only. Read AGENTS.md and the required baseline. Check for an existing correction before editing, including the gateway-host work at 761de34e. Preserve concurrent changes.

Compare failing main run 50399478167 with passing PR run 50391711515. Use an isolated run-with-temp workspace, the pinned Release packages and these checks from the module root.

p=tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj
dotnet test "$p" --configuration Release --filter-method Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests.Commands_endpoint_returns_409_problem_details_for_duplicate_SetGlobalAdministrator_without_success_copy --fail-skips on
dotnet test "$p" --configuration Release --no-build --filter-class Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests --fail-skips on

Trace the first request-side exception in the isolated TenantGatewayTestHost with synthetic data. Record only the component and failing operation. Distinguish the caught Dapr configuration fallback from the HTTP failure. Compare the duplicate grant with adjacent rejection tests. Prove causality before changing the smallest owning Tenants surface. If the defect belongs to EventStore or CiCd, return a redacted reproducer and run link to that owner. Never patch a dependency or mask a failure. Preserve authorization, 409 assertions, redaction, audits, coverage, shutdown and all test gates.

Run the full maintained integration check on a prepared runner (python3 scripts/run-product-integration.py --ordinary-only after the normal Release build and environment setup). Require normal main CI including Dapr controls and rest, persisted, anonymous-ui, authenticated-ui and catalog-owner on the resulting SHA. Report evidence, unresolved risks and exact blockers. Do not change release configuration, publish, dispatch hosted Folders or start McpCli.
```

## References

- Contract — [Rejection table](../../docs/event-contract-reference.md#rejection-table)
- Test — [Duplicate administrator response](https://github.com/Hexalith/Hexalith.Tenants/blob/d33ea9a8dff7dbddda96925bb54eb88219d786ac/tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs#L1720-L1771)
- Gateway — [Exception mapping](https://github.com/Hexalith/Hexalith.EventStore/blob/946688d8e2aa177e9117d54c9eef52fb5dbe836a/src/Hexalith.EventStore/ErrorHandling/GlobalExceptionHandler.cs) and [background fallback](https://github.com/Hexalith/Hexalith.EventStore/blob/946688d8e2aa177e9117d54c9eef52fb5dbe836a/src/Hexalith.EventStore/Configuration/DaprRateLimitConfigSync.cs#L152-L194)

## Notes

On 18 December 2026, 500 consecutive duplicate submissions on `d33ea9a8` passed the 409 contract in a disposable diagnostic test. The ordinary integration run on `761de34e` passed all 790 tests with zero skips and logged no null-reference exceptions. The new Dapr configuration response removes the startup exception. The original request exception remains unexplained. No retry was added to the test or CI.

Local check, 2026-12-18 — On a disposable copy of `d33ea9a8` with its pinned references and Release packages, the focused test passed (1/1). The full command API runtime class passed (203/203, zero skipped). The hosted failure remains unexplained at the throwing line. The later fixture change at `761de34e` supplies an empty Dapr configuration response and was absent from both local checks.

Decision: 2026-12-18 — High risk because a misleading administrator outcome blocks release. Also check that removing the last administrator still returns 422 and removing an absent administrator returns 404.

Root cause and independent evidence, 2026-12-19 (BUG-06) — Investigation proved no `Hexalith.Tenants` production change is necessary. Zero Tenants production code executes on the failing path. The intermittent HTTP 500 is a thread-safety defect in **`Hexalith.EventStore.ServiceDefaults`** (shipped in published `7.2.0` at `946688d8e2aa177e9117d54c9eef52fb5dbe836a` and still present on `Hexalith.EventStore` `408d10880f306baf910eb880ff862efcdfc9f656`), triggered during cold-start `CommandsController` activation by **`MediatR` `15.0.0`**:

- **First failing request operations:** `Microsoft.AspNetCore.Http.DefaultHttpRequest.get_HasFormContentType()` (`IL=0x0`, x86-64 R2R offset `0x45`: `cmp DWORD PTR [rdi], edi`, and `FormFeature.get_HasFormContentType()` -> `DefaultHttpContext.get_Items()`) and `Microsoft.AspNetCore.Mvc.ModelBinding.QueryStringValueProviderFactory.CreateValueProviderAsync` (`DefaultHttpRequest.get_Query()`), invoked by MVC model binding before `CommandsController.Submit` body or MediatR executes.
- **Causal mechanism:** `AddEventStoreReadDiagnosticsPrivacy()` installs `Extensions.AllowsRequestDiagnostic`, which runs on every `ILogger.Log(...)` call from any thread and reads `accessor.HttpContext` via `ReadDiagnosticsPrivacy.IsProtectedExecution(context)` (`DefaultHttpContext.get_Items()`, `DefaultHttpRequest.get_Path()`, `DefaultHttpRequest.get_Method()`). During fresh-host `CommandsController` activation, `MediatR` `15.0.0` `Mediator..ctor` -> `CheckLicense` starts a `TaskCreationOptions.LongRunning` thread without `ExecutionContext.SuppressFlow()`; that thread inherits `IHttpContextAccessor.HttpContext` and logs `LuckyPennySoftware.MediatR.License` concurrently with MVC model binding, racing non-thread-safe `FeatureReferences<FeatureInterfaces>.UpdateCached` (`Cache = default`) and causing `Fetch` to return `null` (`NullReferenceException` -> `GlobalExceptionHandler` -> HTTP 500 in ~0.4–2.4 ms).
- **Independent evidence:**
  - Hosted comparison: Failing [main job 50399478167/155497907645](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) and passing [PR job 50391711515/155471129652](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155471129652) shared tree `aadb4a59afb331da309a366f865973e852cb2ef0` and both logged 118 caught `DaprRateLimitConfigSync` startup exceptions; only main logged `LuckyPennySoftware.MediatR.License` (22:42:53.1369868Z) immediately followed by 0.3807 ms action exit (`.1371250Z`) and unhandled `NullReferenceException`. Subsequent `761de34e` removed the unrelated Dapr startup warning only.
  - Zero-perturbation `DOTNET_STARTUP_HOOKS` `FirstChanceException` captures against unmodified Release `Hexalith.Tenants.IntegrationTests.dll` reproduced the exact post-`MediatR.License` NRE across 8 unrelated tests, proving `Ctx.Features` already contained `IFormFeature` and `IQueryFeature` (`Revision=23`) while `DefaultHttpRequest._features.Cache` had `Form=null` and `Query=null`.
  - A disposable `DetectingFeatureCollection` wrapper on `IHttpContextFactory` deterministically caught the exact cross-thread call stack from `MediatRServiceCollectionExtensions.CheckLicense` -> `Logger.Log` -> `Extensions.AllowsRequestDiagnostic` -> `ReadDiagnosticsPrivacy.IsProtectedExecution`.
  - A self-contained synthetic reproducer against published `Hexalith.EventStore.ServiceDefaults` `7.2.0` (recorded in [the investigation plan](bug-duplicate-administrator-grant-intermittently-returns-500-plan.md)) reproduces `NullReferenceException` in 17–38 ms; a thread-safe `ReadDiagnosticsPrivacyScope` (`AsyncLocal<bool>`) + `ConditionalWeakTable<HttpContext, object>` control passes 2,000/2,000 iterations in 511 ms while preserving post-unwind Kestrel unhandled-exception privacy.
- **Preserved Tenants verification & remaining release gates:** On clean `run-with-temp` checkouts of `2150d615fc9f0bce88c40ccbb1209f1df630c108` (preserving BUG-01..BUG-04 contract tests and `GatewayRequestFailureProbe` from `2e2f0b1e` with no Tenants production edits, dependency patches, or failure masking), an initial class run reproduced the unpatched EventStore `7.2.0` race once (`203/204`, `Commands_endpoint_returns_404_problem_details_for_missing_UpdateTenant`), and a clean verification run passed Release build (`0` errors), duplicate 409 (`1/1`), denial before routing (`1/1`), removal 422/404 (`2/2`), `CommandApiRuntimeIntegrationTests` (`204/204`), ordinary integration (`791/791`, `0` skipped), and `validate-story-gitlinks.py` (`PASS`). Release publication, hosted Folders 5.13, and McpCli Story 6.1 remain blocked on: (1) `Hexalith.EventStore.ServiceDefaults` owner resolution/decision in `EventStore #455`, (2) full green main CI on the final release candidate SHA (ordinary integration, Dapr retry controls, and all five cold profiles), and (3) central nightly release publication and artifact verification.
