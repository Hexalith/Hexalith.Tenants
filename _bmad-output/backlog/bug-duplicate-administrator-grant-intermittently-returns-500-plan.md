---
title: 'Diagnose the intermittent duplicate administrator grant failure'
type: bugfix
ticket: 2
created: '2026-12-19'
status: built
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

The [failed main job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) and [passing PR job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155471129652) used tree `aadb4a59afb331da309a366f865973e852cb2ef0`. Both logged 118 caught `DaprRateLimitConfigSync.LoadTenantIdsAsync` configuration failures. Only main logged an unhandled `NullReferenceException` at 22:42:53.138 UTC: MVC selected `CommandsController.Submit`, logged `LuckyPennySoftware.MediatR.License` at `.1369868Z`, and exited the action in 0.3807 ms (`.1371250Z`) with no MediatR pipeline entry or rejection log. All other 69 public submits took at least 2.7296 ms.

The [earlier host change](https://github.com/Hexalith/Hexalith.Tenants/commit/761de34ecffe8bd9aec9275bfa389b5489187140) supplies an empty Dapr configuration. [Subsequent main CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50408951029) passed 790 ordinary tests, Dapr controls and five cold profiles before the [routing and denial checks](https://github.com/Hexalith/Hexalith.Tenants/commit/f694ecdbb841d26d4bc8033871b992ae72888466). [Main run 50425032248](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50425032248) passed on `b7d8085fb6765fcd2a317f031f53154b4d536324` after rerun. [Main run 50464886370](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50464886370) on `21f808fe5e86de31b64453e2e40ab34d03796c6c` stopped in Stage 1 (`guard owned CI/CD content`) before compilation.

### Root cause and owner (`Hexalith.EventStore`)

The intermittent HTTP 500 is an external thread-safety defect in **`Hexalith.EventStore.ServiceDefaults`** (published in `Hexalith.EventStore.Gateway` / `Hexalith.EventStore.ServiceDefaults` `7.2.0` at `946688d8e2aa177e9117d54c9eef52fb5dbe836a`, and still present on `Hexalith.EventStore` `408d10880f306baf910eb880ff862efcdfc9f656`), triggered during cold-start `CommandsController` activation by **`MediatR` `15.0.0`**. Zero `Hexalith.Tenants` production code executes on the failing path.

1. **First failing request operation:** `Microsoft.AspNetCore.Http.DefaultHttpRequest.get_HasFormContentType()` (`IL=0x0`, x86-64 R2R offset `0x45`: `cmp DWORD PTR [rdi], edi`) invoked by ASP.NET Core MVC model binding (`ControllerBinderDelegateProvider` -> `CompositeValueProvider.CreateAsync` -> `FormValueProviderFactory.CreateValueProviderAsync`), and identically `Microsoft.AspNetCore.Mvc.ModelBinding.QueryStringValueProviderFactory.CreateValueProviderAsync` (`DefaultHttpRequest.get_Query()`).
2. **Causal data race:**
   - `AddEventStore()` calls `AddEventStoreHttpHostSecurity()` -> `AddEventStoreReadDiagnosticsPrivacy()`, installing `RequestLogPrivacyOptionsFactory` -> `Extensions.GuardRequestDiagnostics` -> `Extensions.AllowsRequestDiagnostic(category, level, accessor)` (`references/Hexalith.EventStore/src/Hexalith.EventStore.ServiceDefaults/Extensions.cs:118`). On every `ILogger.Log(...)` call from any thread, `AllowsRequestDiagnostic` dereferences `accessor.HttpContext` and calls `ReadDiagnosticsPrivacy.IsProtectedExecution(context)` -> `DefaultHttpContext.get_Items()`, `DefaultHttpRequest.get_Path()`, and `DefaultHttpRequest.get_Method()`. ASP.NET Core `HttpContext`, `DefaultHttpRequest`, and `FeatureReferences<T>` are not thread-safe.
   - `AddEventStore()` also calls `AddMediatR(...)`, where `MediatR.Registration.ServiceRegistrar.AddRequiredServices` resets `MediatRServiceCollectionExtensions.LicenseChecked = false`. On every fresh host's first `CommandsController` request (both `TenantGatewayTestHost` and production `src/Hexalith.EventStore/Program.cs`), controller activation constructs `MediatR.Mediator`, which calls `MediatRServiceCollectionExtensions.CheckLicense` -> `Task.Factory.StartNew(() => ValidateLicense(...), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)` without `ExecutionContext.SuppressFlow()`.
   - That background OS thread inherits `IHttpContextAccessor.HttpContext` and calls `logger.LogWarning(...)` (`LuckyPennySoftware.MediatR.License`) concurrently with MVC model binding on the request thread.
   - On the request thread, `DefaultHttpRequest.get_HasFormContentType()` (or `get_Query()`) calls `FeatureReferences<FeatureInterfaces>.Fetch` -> `UpdateCached`, stores `new FormFeature(...)` / `new QueryFeature(...)` in `_features.Cache`, and calls `Collection.Set<TFeature>(...)`, incrementing `FeatureCollection._containerRevision`. Concurrently, the logging thread calls `AllowsRequestDiagnostic` -> `DefaultHttpRequest.get_Path()` / `get_Method()`, observes `Revision != Collection.Revision`, and executes `UpdateCached(flush: true)` -> `Cache = default;`, wiping `Cache.Form` / `Cache.Query` to `null` and caching only `Cache.Request`.
   - Back on the request thread, `UpdateCached` executes `IL_006C: ldobj` (`return *cached`), reads `null`, and returns `null` to `DefaultHttpRequest.get_HasFormContentType()`, faulting at offset `0x45` (`cmp DWORD PTR [rdi], edi`) with hardware `SIGSEGV` -> `NullReferenceException` -> `GlobalExceptionHandler` -> HTTP 500 in ~0.4–2 ms, before `CommandsController.Submit` body or MediatR executes.
3. **Owner fix recommendation (`Hexalith.EventStore`):** Keep `ReadDiagnosticsPrivacyScope` (`AsyncLocal<bool>`) for active request execution and detached async continuations after `accessor.HttpContext` becomes `null` (preserving `CanceledPipelineRestoresPrivacyAndInstrumentationScopes` and `RealProvidersOmitWholeReadSubtreesAndKeepUniformCompletion`), and replace `ReadDiagnosticsPrivacy.IsProtectedExecution(accessor.HttpContext)` inside `Extensions.AllowsRequestDiagnostic` with a thread-safe per-`HttpContext` lookup decoupled from `HttpContext.Features`/`Items`/`Request` — such as a `ConditionalWeakTable<HttpContext, object>` keyed by `HttpContext` reference identity, populated once on the request thread in `ReadDiagnosticsPrivacyStartupFilter` (and/or an `IHttpContextFactory` wrapper if pre-middleware protection or pooled-context cleanup on `Dispose` is desired). This eliminates all off-thread `HttpContext` feature access while preserving post-unwind Kestrel unhandled-exception redaction (`RealHostingFailureAfterPathRewriteOmitsProtectedException`), where `ReadDiagnosticsPrivacyScope` has already unwound and disposed while `accessor.HttpContext` remains set until Hosting disposes the context.

### Redacted reproducer for `Hexalith.EventStore`

Synthetic data only (no credentials, tokens, tenant/user IDs, or private diagnostics). Reference published `Hexalith.EventStore.ServiceDefaults` `7.2.0` on `net11.0` with `Microsoft.NET.Sdk.Web`:

```csharp
using System.Diagnostics;
using Hexalith.EventStore.ServiceDefaults;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var sw = Stopwatch.StartNew();
var services = new ServiceCollection();
services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(new NoOpLoggerProvider()));
services.AddEventStoreReadDiagnosticsPrivacy();
using var sp = services.BuildServiceProvider();

var accessor = sp.GetRequiredService<IHttpContextAccessor>();
var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("LuckyPennySoftware.MediatR.License");

for (int i = 0; i < 50_000; i++)
{
    var ctx = new DefaultHttpContext();
    ctx.Request.Method = "POST";
    ctx.Request.Path = "/api/v1/commands";
    ctx.Request.ContentType = "application/json";
    accessor.HttpContext = ctx;

    using var ready = new ManualResetEventSlim(false);
    using var go = new ManualResetEventSlim(false);
    var bg = Task.Factory.StartNew(() =>
    {
        ready.Set();
        go.Wait();
        for (int j = 0; j < 200; j++)
        {
            try { logger.LogWarning("Synthetic license warning"); }
            catch (NullReferenceException) { /* background logging thread can also fault on get_Items/get_Path */ }
        }
    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    ready.Wait();
    go.Set();
    try
    {
        _ = ctx.Request.HasFormContentType;
        _ = ctx.Request.Query;
    }
    catch (NullReferenceException ex)
    {
        Console.WriteLine($"Reproduced on iteration {i} in {sw.ElapsedMilliseconds} ms: {ex}");
        break;
    }
    finally
    {
        bg.GetAwaiter().GetResult();
        accessor.HttpContext = null;
    }
}

sealed class NoOpLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => NoOpLogger.Instance;
    public void Dispose() { }
    private sealed class NoOpLogger : ILogger
    {
        public static readonly NoOpLogger Instance = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }
    }
}
```

- **Published `Hexalith.EventStore.ServiceDefaults` `7.2.0` (`AddEventStoreReadDiagnosticsPrivacy`):** Compiles cleanly and throws `System.NullReferenceException` on the request thread within 17–38 ms (`DefaultHttpRequest.get_HasFormContentType()` / `FormFeature.get_HasFormContentType()` -> `DefaultHttpContext.get_Items()`).
- **Control (combining `ReadDiagnosticsPrivacyScope` `AsyncLocal<bool>` with a `ConditionalWeakTable<HttpContext, object>` marker and zero `HttpContext.Features`/`Items`/`Request` reads from the logger filter):** 0 failures across 2,000 iterations in 511 ms, and confirms post-unwind suppression remains active after the `AsyncLocal` scope clears while `accessor.HttpContext` is still set (clearing once `accessor.HttpContext = null`).
- **Hosted run link:** [Main job 50399478167 / 155497907645](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) (step 16, 22:42:53.136–.138 UTC).

### Tenants boundary and diagnostic probe (BUG-01 through BUG-06)

Because investigation proved the defect belongs to `Hexalith.EventStore.ServiceDefaults` (BUG-06), no Tenants production code, dependency pin, Gateway diagnostics policy, or test-masking workaround was introduced. The diagnostic `GatewayRequestFailureProbe` and hardened BUG-01..BUG-04 contract checks from commit `2e2f0b1eccb00f12682870f1a9a91b2be937abcc` remain intact: 403 denial with zero routed commands (BUG-04), 409 `application/problem+json` conflict with exact ProblemDetails fields, header/body correlation parity, normalized JSON leak redaction (BUG-01..BUG-03), last-admin 422, and absent-admin 404.

### File List

- `_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500.md` records the proven external cause and independent evidence in `## Notes` (BUG-06).
- `_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500-plan.md` records the proven root cause, independent evidence, self-contained redacted EventStore reproducer, and remaining release gates.
- `_bmad-output/initiative-tenants/deferred-work.md` tracks the external `Hexalith.EventStore` fix and final main CI release gate.
- `tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs` checks status before route receipts, compares the response correlation header and body, and tests private diagnostic markers alongside the existing denial and rejection assertions.
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/TenantGatewayTestHost.cs` registers the observer only for the duplicate and the related tenant rejection theory.
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/GatewayRequestFailureProbe.cs` retains only the null reference's throwing type and method and declines handling.
- `references/Hexalith.Builds`
- `references/Hexalith.FrontComposer`
- `references/Hexalith.Memories`
- `references/Hexalith.Platform`

## Completion Notes

Root cause is established outside `Hexalith.Tenants` (BUG-06): `Hexalith.EventStore.ServiceDefaults` (`Extensions.AllowsRequestDiagnostic` -> `ReadDiagnosticsPrivacy.IsProtectedExecution(accessor.HttpContext)`) races ASP.NET Core MVC model binding when `MediatR` `15.0.0`'s `CheckLicense` background thread (or any request-scoped background logger) logs via `ILogger`. A self-contained redacted 17–38 ms reproducer and a thread-safe `ReadDiagnosticsPrivacyScope` + `ConditionalWeakTable<HttpContext, object>` fix control (preserving post-unwind Kestrel exception redaction) are documented above and in the bug ticket's `## Notes` for the `Hexalith.EventStore` owner.

The four inherited submodule pointers (`FrontComposer`, `Memories`, `Platform` from the [main dependency reconciliation](https://github.com/Hexalith/Hexalith.Tenants/commit/4c49516425d043fd413633690e23f191d9e08e11), and `Builds` from [Hexalith.CiCd delivery](https://github.com/Hexalith/Hexalith.Tenants/commit/85e3da6467576bae5903807c2336cd95478421d0)) were committed independently on `main`. This investigation requires no dependency update, production change, or failure mask in Tenants.

Remaining release gates before hosted Folders 5.13 or McpCli Story 6.1:
1. Deliver the `Hexalith.EventStore.ServiceDefaults` fix (or record explicit joint risk acceptance/version selection in `EventStore #455`).
2. Pass full normal main CI on the final release candidate SHA (ordinary integration, Dapr retry controls, and all five cold profiles: `rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`).
3. Run central nightly release publication, verify Contracts/Server archive SHA-256 hashes and Linux `amd64` container child digests (`tenants` + Gateway), and record the redacted delegated bootstrap proof in `EventStore #455`.

## Plan Change Log

Established the exact external root cause in `Hexalith.EventStore.ServiceDefaults` (`Extensions.AllowsRequestDiagnostic`) raced by `MediatR` 15.0.0 (`CheckLicense`), proved causality with a self-contained redacted reproducer and `ReadDiagnosticsPrivacyScope` + `ConditionalWeakTable<HttpContext, object>` control, documented the cause and evidence in the ticket's `## Notes` (BUG-06), updated this plan's deferred-work records, and closed the Tenants-side investigation without modifying Tenants production code, patching dependencies, or masking failures.

## Review Triage Log

- High, patched (BUG-06, `_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500.md:43,75-81`). Ticket `## Notes` still stated the request exception and hosted failure were unexplained while the plan closed under BUG-06; appended dated `2026-12-19` root-cause and independent-evidence notes to the ticket while preserving historical notes.
- High, patched (`_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500-plan.md:51`). Verified in `ReadDiagnosticsPrivacyStartupFilter.cs:22-45` and `ReadDiagnosticsPrivacyTests.cs:29-124` that `ReadDiagnosticsPrivacyScope` disposes on middleware unwind while `RealHostingFailureAfterPathRewriteOmitsProtectedException` requires post-unwind suppression via `accessor.HttpContext`; replaced the `AsyncLocal`-only recommendation with `ReadDiagnosticsPrivacyScope` + `ConditionalWeakTable<HttpContext, object>` keyed by reference identity and verified a 2,000-iteration + post-unwind control (511 ms, 0 failures).
- Medium, patched (`_bmad-output/initiative-tenants/deferred-work.md:6053-6058`). Both entries added by this plan in `e5d3b39f` still claimed the throwing method was unknown and misstated `50425032248`; updated those two entries to match the proven `Hexalith.EventStore.ServiceDefaults` owner handoff and current main CI status without editing older ledger entries.
- Medium, patched (`_bmad-output/backlog/bug-duplicate-administrator-grant-intermittently-returns-500-plan.md:57-88`). Reproducer snippet omitted `NoOpLoggerProvider` and `using` directives; replaced with a self-contained compiling snippet verified to reproduce `NullReferenceException` in 17–38 ms on published `Hexalith.EventStore.ServiceDefaults` `7.2.0`.
- High, deferred (external owner: `Hexalith.EventStore`, BUG-05/06). Root cause is proven in `Hexalith.EventStore.ServiceDefaults` (`Extensions.AllowsRequestDiagnostic` reading `accessor.HttpContext` from background logging threads such as `MediatR` `15.0.0` `CheckLicense`). Self-contained redacted reproducer and thread-safe control provided to the EventStore owner; no Tenants production change or workaround.
- High, deferred (release gate). Require full green main CI on the final release candidate SHA (including ordinary integration, Dapr retry controls, and all five cold profiles) after EventStore owner resolution/decision in `#455`.
- Medium, fixed (BUG-03, earlier pass). Raw JSON missed escaped identity and diagnostic text. A disposable check confirmed normalization detects both escaped markers in a nested field.
- Low, fixed (earlier pass). Added XML summaries and Allman braces to the grant tests.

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

Read-only `release_build.discover_projects` selected five approved packages and zero images on the earlier source under test; on current `HEAD` (`2150d615fc9f0bce88c40ccbb1209f1df630c108`, after `3508e4a0` container opt-in), read-only `release_build.discover_projects` via `ci_pipeline.prepare_config` selects the five approved packages (`Aspire`, `Client`, `Contracts`, `Server`, `Testing`) plus `src/Hexalith.Tenants/Hexalith.Tenants.csproj` (`container='tenants'`, `framework='net11.0'`, `runtimes=('linux-x64',)`).

On resumed investigation against the unmodified Release `Hexalith.Tenants.IntegrationTests.dll` binary, zero-perturbation `DOTNET_STARTUP_HOOKS` `FirstChanceException` captures reproduced the live HTTP 500 across multiple unrelated tests (`Commands_endpoint_returns_403_when_global_admin_exact_permission_is_missing`, `Commands_endpoint_returns_202_when_jwt_uses_supported_source_claim_shape` `tenant_id` and `tid` rows, `SetTenantConfiguration`, `AddUserToTenant` role escalation, `RemoveUserFromTenant`, `EnableTenant`, and `BoundBootstrapRefusesForgedAuthorityBeforeEffects`) always immediately after `LuckyPennySoftware.MediatR.License`. Captures pinpointed `Microsoft.AspNetCore.Http.DefaultHttpRequest.get_HasFormContentType()` (`IL=0x0`, x86-64 R2R offset `0x45`: `cmp DWORD PTR [rdi], edi` after `FeatureReferences.Fetch` returned `null`) and `QueryStringValueProviderFactory.CreateValueProviderAsync` (`DefaultHttpRequest.get_Query()`). Live `HttpContextAccessor.HttpContext` inspection inside the first-chance handler proved `Ctx.Features` already contained `IFormFeature` and `IQueryFeature` (`Revision=23`) while `DefaultHttpRequest._features.Cache` had `Form=null` and `Query=null` with only `Request=HttpRequestFeature` cached. A disposable `DetectingFeatureCollection` wrapper on `IHttpContextFactory` deterministically caught concurrent cross-thread feature access from `MediatRServiceCollectionExtensions.CheckLicense` -> `Logger.Log` -> `Hexalith.EventStore.ServiceDefaults.Extensions.AllowsRequestDiagnostic` -> `ReadDiagnosticsPrivacy.IsProtectedExecution` -> `DefaultHttpContext.get_Items()` / `DefaultHttpRequest.get_Path()` / `get_Method()`. The standalone redacted reproducer against published `Hexalith.EventStore.ServiceDefaults` `7.2.0` compiled cleanly and threw `NullReferenceException` on the request thread within 17–38 ms (`DefaultHttpRequest.get_HasFormContentType()` / `FormFeature.get_HasFormContentType()` -> `DefaultHttpContext.get_Items()`); a thread-safe control combining `ReadDiagnosticsPrivacyScope` (`AsyncLocal<bool>`) with a `ConditionalWeakTable<HttpContext, object>` marker (zero `HttpContext.Features`/`Items`/`Request` access from the logger filter) passed 2,000/2,000 iterations in 511 ms while preserving post-unwind Kestrel unhandled-exception suppression.

On clean `run-with-temp` checkouts of `HEAD` (`2150d615fc9f0bce88c40ccbb1209f1df630c108`) with this plan file: an initial pass reproduced the unpatched EventStore `7.2.0` race once in `CommandApiRuntimeIntegrationTests` (203/204; `Commands_endpoint_returns_404_problem_details_for_missing_UpdateTenant` returned 500 `NullReferenceException` right after `LuckyPennySoftware.MediatR.License` in `2.4365ms`). A full clean pass then passed every verification command: Release build (`0` errors, `6` pre-existing Aspire obsolete warnings), duplicate grant 409 (`1/1`), denial before routing (`1/1`), removal 422/404 (`2/2`), `CommandApiRuntimeIntegrationTests` (`204/204`, `0` skipped), `python3 scripts/run-product-integration.py --ordinary-only` (`791/791`, `0` skipped), and `python3 scripts/validate-story-gitlinks.py` (`RESULT: PASS`, exit `0`, declaring the three inherited pointers `FrontComposer`, `Memories`, `Platform`). Publication, final main CI, hosted Folders and McpCli remain on hold.
