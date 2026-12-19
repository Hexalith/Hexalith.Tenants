---
title: Reduce Tenants CI duration without losing product checks
type: refactor
ticket: ''
created: '2026-12-19'
status: built
baseline_revision: 54726cd7efb9bd702b4f767f4b5c08abf8416022
baseline_commit: 4badf959872d07b1d6fb83f4091bdaa7ca5baec6
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - _bmad-output/initiative-tenants/evidence/five-deferred-authority-and-read-bounds-validation-evidence.md
  - ../cicd/setup/README.md
  - ../cicd/docs/ordered-module-adoption.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

[The successful rerun](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50425032248) took 61m31s. Offline release controls occupied 8m58s, catalog guards took 7m53s and five isolated route jobs added 21m including queueing. Reduce repeated setup and idle time while preserving each product check.

Success means fewer process launches and shorter measured elapsed time on equivalent local workloads with all cases passing. Treat 30–35 minutes as a hosted target to reassess after central delivery.

## Boundaries & Constraints

- Keep all projects, cases, diagnostic assertions, coverage, dependency audits, real package tests, browser reads, timeouts, failure propagation and worker isolation. Keep solution builds serialized.
- Preserve the CiCd requirement that failing unit tests prevent integration. The current contract requires hosted custom jobs after main CI. Propose earlier scheduling after successful units and verified build reuse in CiCd. Only its owner can change the shared contract and deliver it.
- Keep production quotas, identities and authorization intact. No shared writable fixtures, credentials, publication, workflow dispatch, dependency changes, commits or pushes. Preserve existing work in both checkouts.

## I/O & Edge-Case Matrix

| Scenario | Expected result |
|---|---|
| An invalid SDK passes, produces a package, or returns another case’s error | The offending case fails individually. |
| A release fixture is mutated or a child fails | Other cases retain pristine inputs. The failed control still fails the suite. |
| The UI corpus is large, paged, shared or uncertain | All five existing quota gaps remain. |
| A build comes from another run, attempt or source | The proposed reuse contract rejects it. |

</frozen-after-approval>

## Code Map

- `scripts/run-product-unit-checks.sh` runs the five catalog tests before browser and package checks. `Directory.Build.targets` supplies the real guards.
- `tests/Hexalith.Tenants.Contracts.Tests/PartialReleaseRecoveryWorkflowTests.cs` runs two independent Python suites serially. Their Git fixtures bind execution identity to absolute paths.
- `scripts/run-product-integration.py` assigns DB4 to authenticated UI. `scripts/prepare-source-catalog-profile.py` verifies restored package and runtime evidence.
- `../cicd/tools/render.py` sets the main CI prerequisite. The pinned Linux preparation action always builds. Per-job browser setup is supported today.

## Tasks & Acceptance

- [x] In `tests/scripts/test_catalog_artifact_guards.py`, batch compatible MSBuild target evaluations in isolated temporary projects. Preserve per-case outcomes, real pack/build invocations and stale DLL checks. Exercise missing, duplicate and mismatched results.
- [x] In `tests/scripts/recovery_execution_fixture.py`, prepare immutable inputs once per suite. Copy into private roots and capture identity per case. Test isolation in `tests/scripts/test_partial_release_recovery.py`. Split the two xUnit facts into independent classes sharing the existing process helper. Retain the offline transports, fake clock and cleanup.
- [x] In `tests/Hexalith.Tenants.IntegrationTests/` use `Fixtures/AuthenticatedRouteState.cs`, `Fixtures/CatalogRedisBackend.cs` and `AuthenticatedTenantsUiRouteTests.cs` to identify a verified cold DB4 run with one or two seeds and no paging. In `tests/Hexalith.Tenants.UI.Tests/Browser/` test the decision in `authenticated-live-route-waits.test.mjs` and combine only the final three viewport groups in `validate-authenticated-live-routes.mjs` for that case. Retain the original cadence if both live test orders cannot be qualified.
- [x] Add `.github/actions/authenticated-http/action.yml` delegating to the existing route action. In a disposable CiCd checkout render and verify a `setup/Hexalith.Tenants.yml` patch separating four browser-free workers from authenticated UI. Preserve Node, TLS, Aspire, Dapr and reports. Save the tested delivery proposal under `../cicd/docs/proposals/tenants-ci-duration/` with the scheduling and reuse design. Keep the active release checkout's policy intact.

**Acceptance Criteria**

- When the local suites finish, the report shall compare elapsed times and process counts against the same source baseline.
- When a route worker runs, it shall retain its original database, test scope and diagnostic artifacts.
- When the optimized live profile runs, all 25 browser cases shall pass in both test orders without rate-limit failures.
- When the setup proposal renders, all five profile IDs shall occur exactly once with Chromium installed only for authenticated UI among route workers.

## Implementation Notes

### Measured results

The initial baseline and candidate ran in separate disposable copies of the original revision on the same host with matching pinned dependencies. Paired, untraced runs supply elapsed time. Separate runs under process tracing count successful program launches. All original Python case names and outcomes matched in both comparisons.

| Suite | Passing cases before → after | Elapsed seconds before → after | Launches before → after |
|---|---:|---:|---:|
| Catalog guards | 5 → 7 | 449.628 → 166.854 | 404 → 151 |
| Recovery | 45 → 46 | 297.373 → 293.986 | 24,062 → 23,470 |
| Artifact verification | 33 → 33 | 70.613 → 68.669 | 5,105 → 4,657 |
| Sum of separate scripts | 83 → 86 | 817.615 → 529.510 | 29,571 → 28,278 |

The catalog suite evaluated 263 isolated cases in ten serialized batches. The number of dotnet launches fell from 367 to 114. Both runs launched the compiler 14 times and the package verifier 11 times. The three scripts together took 35.2% less time with 4.4% fewer launches. These sums do not predict hosted wall time. Tracing changed elapsed times substantially, including a slower recovery suite at 593.903s versus 555.094s.

Both full Release Contracts runs passed 877/877 with zero skips. TRX shows the two offline suites starting together in separate processes. Their combined interval fell from 844.611s to 734.514s. Full traced Contracts elapsed time rose from 2,290.934s to 2,303.067s while launches fell from 68,394 to 67,354. No overall project speedup was established.

### Final checks after review

The updated catalog suite passed all eight tests in 192.853s, including all five original tests and a new deadline test. The original suite took 523.997s on the same host. That is a 63.2% reduction in this local comparison. The runs overlapped but started at different times. The initial paired comparison above preceded the deadline test and private package output correction. The first repeat omitted `Directory.Solution.targets` from the disposable copy. The missing input was restored from the baseline before its foreign-package test and the entire candidate was rerun. The incomplete candidate run is excluded.

Both offline scripts passed again with all 79 tests. A separate untraced Release Contracts run passed 877/877 with zero skips in 6m 50s. The TRX start times for the two release suites differed by 0.05 ms. The focused integration and browser checks passed again. The regenerated v6.22.1 workflow had zero built-in actionlint errors. Optional ShellCheck and Pyflakes executables were absent.

### Safeguards and delivery

- Guard parser tests refused missing, duplicate and foreign results, a successful invalid case, wrong diagnostics and unexpected output packages. Recovery tests mutated copied inputs, forced a capture failure and checked that a later private checkout remained pristine.
- All 88 focused Release corpus and Redis tests, 14 product integration runner tests and five browser wait tests passed. These include the deny cases for shared seeds, paging, unverified profiles and missing qualification. The browser validator syntax check passed.
- `RUNNER_TEMP=$TMPDIR python3 scripts/run-product-integration.py --profile authenticated-ui` exited 1 after package and host verification with `ValueError: The catalog profile requires a supported shared CI job identity.` Neither live order could be qualified locally. The approved fallback keeps all five existing waits. The two-order 25-case trial remains a prerequisite for enabling the shorter cadence.
- The [CiCd proposal](../../../cicd/docs/proposals/tenants-ci-duration/README.md) records the setup patch, both owner renders and rollback. Builds v6.22.0 and v6.22.1 each passed render and check. Only authenticated UI kept Chromium among the five profiles. All other 67 rendered files were byte-identical. The receipt example accepted one matching sample and rejected 20 faulty variants, including changed or missing source, run and attempt.
- The HTTP wrapper is dormant until central delivery. Earlier scheduling and verified artifact reuse need shared contract changes. Active workflows and setup are unchanged. During verification another process included the initial owner proposal in CiCd revision `d9d45962`.

### Concurrent workspace changes

Another process rebased the checkout during implementation. The original starting revision in `baseline_revision` and its local equivalent `2150d615` share tree `79a69492038f1f2fd7a959fbd7beba1090bd3460`. The gitlink check uses the publication branch's actual starting point in `baseline_commit`.

### Gitlink verification

The shared checkout initially failed the gitlink check because CiCd, EventStore and Platform had advanced independently. After confirming that each working tree was clean, I checked out the revisions already pinned by Tenants in detached HEAD mode. Each submodule's `main` branch retains its newer commit. The parent index stayed unchanged. The gitlink check passed in both the shared checkout and the disposable candidate with no pointer changes.

## Plan Change Log

After review, the user authorized committing and pushing the changes. The product branch starts at freshly fetched Tenants `origin/main` revision `4badf959`. That base already includes the central Builds v6.22.1 delivery and the two changes from local main. Only the CI optimization files were carried forward. The branch does not change any gitlink.

## Review Triage Log

| Finding | Verdict | Evidence and disposition |
|---|---|---|
| Catalog timeouts | medium, patch | The batch process used one 60-second timeout for up to 32 cases. The original lifecycle checks had 120 seconds each and the host and alias checks had 60 seconds each. Restored both deadlines per case and confirmed that output alone cannot reset the countdown. |
| Catalog package paths | low, patch | The task inherited MSBuild environment properties while the package assertion inspected only the private project tree. Directed package output into that tree and verified that nested unexpected packages fail. |
| External gitlinks | medium, plan record only | The validator treats path-only bullets as owned even when the introduction excludes them. Removed those declarations so unexpected movement remains visible. No dependency change is authorized. |
| New corpus test | low, patch | The new public asynchronous test lacked XML documentation and the Async suffix required by the baseline. Added both and reran all 57 tests in the class. |

## Design Notes

Reuse the route action to avoid duplicating test and upload logic. Deliver the wrapper before enabling it in CiCd. Specify source, run, attempt, SDK, package and digest checks for transferred build outputs. Retain separate Dapr and Redis lifetimes. Measure runner time separately from wall time.

## Verification

Run disposable checks with `run-with-temp` and keep build products inside its private workspace. Check the AppHost baseline with `aspire run` and `aspire describe` before implementation.

- `python3 -B tests/scripts/test_catalog_artifact_guards.py -v` and both offline scripts `test_partial_release_recovery.py` and `test_release_artifact_verification.py` in the same folder. Compare all existing outcomes.
- `dotnet test --project tests/Hexalith.Tenants.Contracts.Tests/Hexalith.Tenants.Contracts.Tests.csproj --configuration Release --fail-skips on` with TRX timing.
- `node --test tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-waits.test.mjs`, `python3 -B scripts/tests/test_product_integration.py -v` and `python3 scripts/run-product-integration.py --profile authenticated-ui` with a fresh provisioned backend per order.
- In the isolated owner copy run `uv run --locked --script --python 3.12 tools/render.py` then repeat with `--check`. Inspect the scoped diff and verify unrelated outputs remain identical.
- `git diff --check` and `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/plan-reduce-tenants-ci-duration.md` must pass.
