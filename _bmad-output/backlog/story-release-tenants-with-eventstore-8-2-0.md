---
id: 11
type: story
title: Release Tenants with EventStore 8.2.2
baseline_commit: 25ce2e279a43bf75eb91c96e2839f6a76c1689f1
context:
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md
  - docs/development-route-catalog.md
  - docs/production-auth-claim-contract.md
  - docs/quickstart.md
after: [12, 13]
refined: false
hitl: true
risk: high
---

# Release Tenants with EventStore 8.2.2

## Description

**Closed `done` — REQ-09 hold lifted and handed off to Backlog/10 on 2 January 2027 (`076669e0`).** [Backlog/12](story-remove-duplicate-consumer-package-checks.md) and [Backlog/13](story-remove-duplicate-nuget-evidence-checks.md) are closed `done` on `71392ac4` ([scan 53292825433](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1), `0` Tenants duplicate pairs, `104/104` reviewed gaps accepted on controller `6d3930ce`). Immutable [Tenants v8.4.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (`da58cfe0`, built against `Builds v6.28.0` latest Hexalith packages with `references/Hexalith.EventStore` aligned in `c1c59ce4` to `EventStore 8.2.2` at `8661a6bb`) passed exact-source [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873), deciding [Scan 53311925473](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311925473/attempts/1), [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) acceptance (exit `0`), independent REQ-08 verification, and release-owner handoff to [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md). The original filename preserves links to the December receipt.

Both historical EventStore `8.2.0`-based receipts — December 31 [Tenants v8.3.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.1) (`d1bb6180`, [preserved verbatim](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate)) and January 2 immutable [Tenants v8.4.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.0) (`6d6aeadf`, [appended separately](story-release-tenants-with-eventstore-8-2-0-result.md#successor-release-v840-evidence-2-january-2027-utc)) — remain untouched and unused for this handoff. Publication, deciding scan, nightly acceptance, independent REQ-08 corroboration, and the release-owner handoff verdict selecting immutable `Tenants v8.4.1` (`da58cfe0`) + `EventStore 8.2.2` (`8661a6bb`) are recorded in [story-release-tenants-with-eventstore-8-2-0-result.md](story-release-tenants-with-eventstore-8-2-0-result.md#independent-req-08-corroboration--release-owner-handoff-verdict-v841--eventstore-822) (`076669e0`), lifting REQ-09 for [Backlog/10, hosted verification](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md).

## Requirements

- **REQ-01** WHEN CiCd delivers the corrected Builds catalog, the default Tenants Release build shall resolve the EventStore SDK and REST generator from 8.2.2 packages.
- **REQ-02** WHEN a caller lacks the required permission or supplies another valid platform scope against a healthy catalog, the generated API shall return 403 before dispatch.
- **REQ-03** WHEN authentication is absent, the generated API shall return 401 before dispatch.
- **REQ-04** WHEN an authenticated caller supplies malformed scope, the generated API shall return 400 before dispatch.
- **REQ-05** IF catalog authority is unavailable or the declaration differs from the compiled contract, THEN the generated API shall return 503 before dispatch.
- **REQ-06** WHEN admission succeeds, the generated API shall dispatch the request exactly once.
- **REQ-07** WHEN checking membership, the helper shall require an exact subject match across a complete, current, non-degraded traversal at one projection version.
- **REQ-08** WHEN exact-source CI and normal publication pass, Tenants Release shall record the immutable package and image evidence for independent hosted verification.
- **REQ-09** IF any check fails, remains unrun or identifies different artifacts, THEN Tenants Release shall withhold the handoff.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01 | Clean net11.0 Release restore in package mode with the delivered catalog | Match the producer to the [verified EventStore release](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite). Check API restore assets and compiler inputs for RestApi.Generators 8.2.2 and runtime references for Client, Contracts and ServiceDefaults 8.2.2. Reject overrides and project substitutes. |
| REQ-02–06 | Generated `GET /api/global-administrators` and synthetic `POST /api/global-administrators/user.alpha/set` against a capturing gateway | Use `global-administrators:read` and `global-administrators:set` respectively with `platform:global-administrators`. Expect 200 with a fixture marker and 202 respectively, one call each. Remove the route permission or substitute `platform:tenants` independently. Require 403 for each. Refusals must omit the marker, required permission and scope. Repeat the 401, 400 and 503 controls. Count zero calls for every refusal, including missing permission during catalog outage (503). |
| REQ-07 | Two synthetic pages, then the [reader membership controls](story-supply-the-matching-tenants-rest-reader.md#verification) | Confirm an exact second-page match. Reject case-only matches, missing continuation, invalid headers, stale, degraded or mixed-version pages even after a first-page match. Check the public route inventory excludes bootstrap. |
| REQ-08–09 | Full CI, normal nightly release and an independent reviewer | Match the tag, source SHA, CI and publish jobs, payload ID and SHA-256 to all five Tenants packages and distinct `tenants` and `tenants-api` Linux amd64 children. Record Contracts and Server archive hashes, embedded revisions and direct SDK pins. Compare the API child's dependency manifest and ServiceDefaults assembly with the 8.2.2 packages. Record UTC time, reviewer and redacted verdict. |

Verify: Repeat the two 403 cases between successful reads and compare gateway counts. Have the reviewer trace the generator to build evidence and the runtime SDK to the published API child.

## Remediation ownership

On 31 December 2026, [nightly 52972294344](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972294344) recorded [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059) and three successful CodeQL jobs. The read-only acceptance check for Hexalith.Tenants exited 1 on its own scan row and seven cross-module matches. Six unrelated module failures do not decide this handoff.

The [deciding scan 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1 at CiCd `33d284fc629d55a2d4e1b0f397afad559a03a40d`, covered Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`. Verified [hexalith-nightly-scan-1, artifact 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`. All seven Tenants pairs match the [preceding scan 52948714317](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52948714317/artifacts/18322762549). Both selected 32 Tenants files.

### January 1 evidence

- **Tenants packages.** [Consumer checks](story-remove-duplicate-consumer-package-checks.md#notes) and [NuGet evidence](story-remove-duplicate-nuget-evidence-checks.md#notes) remain blocked on REQ-08 and REQ-07 respectively. The two consumer hashes and the [seven-file patch digest](story-remove-duplicate-nuget-evidence-checks-result.md#verification--ac-proof) match [3c158299](https://github.com/Hexalith/Hexalith.Tenants/commit/3c158299dc4635c670df3b03f644054dce2eb9c0). The 117 direct tests passed. The [fresh pack and hook](story-remove-duplicate-nuget-evidence-checks-result.md#fresh-package-check) passed both validators, catalog discovery, 178 Python tests, 148 Node tests and Chromium checks. Contracts passed 878/878. Counts overlap. Package metadata used `9ae88df0`. The last shared check stopped on uncommitted inputs. The UI test owner should track the separate `Detail_lifecycle_actions_fail_closed_while_authorization_is_pending` timeout on the base. The retry passed 8,161/8,161.
- **Hexalith.CiCd.** [Issue #54](https://github.com/Hexalith/Hexalith.CiCd/issues/54) closed through [PR #55](https://github.com/Hexalith/Hexalith.CiCd/pull/55). The [owner's positive and negative pin tests](https://github.com/Hexalith/Hexalith.CiCd/blob/76a80b9adeaa8e2e7b25baf9e27c38ccb1d38c92/_bmad-output/initiative-cicd/issue-54-builds-pin-result.md) and [local replay](story-remove-duplicate-nuget-evidence-checks-result.md#central-blockers) support the fix. Controller `76a80b9a` resolved Builds 6.27.1 at `2d3665a6`. The Tenants CiCd gitlink still points to `33d284fc`. Require the actual central report to confirm the pin.
- **Tenants dependencies.** For each of the three stories, `python3 scripts/validate-story-gitlinks.py <story-file> --ref da78fa9a` passes. Without `--ref da78fa9a`, each exits 1 on nine undeclared pointers isolated in [079aeba1](https://github.com/Hexalith/Hexalith.Tenants/commit/079aeba14731b19d7045862eb9348609f4850e1f). The earlier ten-pointer repair report is obsolete. Only Backlog/11 also spans the declared Builds delivery. Review these as separate dependency work, preserve the story baselines and require a clean check for each new change.
- **Tenants Release.** [Nightly 53121334387](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53121334387), attempt 1, [dispatched](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53121334387/artifacts/18393832817) `9ae88df0`. [CI 53118057107](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53118057107/job/164486756319) passed coverage (1,970/2,000 lines and 266/266 branches), then `python3 scripts/run-product-integration.py --ordinary-only` exited 1. [Release 53121544690](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53121544690/job/164497729583) refused that source. [CI 53122295644](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53122295644) on `3c158299` was in progress at 10:04 UTC. Neither revision has a qualifying scan in the reviewed evidence.

**10:21 UTC update.** [CI 53122295644, attempt 1](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53122295644/job/164500097025) on `3c158299` checked out EventStore `0c789325`. The unit hook passed. At 10:20:51 UTC, `python3 scripts/run-product-integration.py --ordinary-only` exited 1. The log withholds the underlying exception. The latest [central scan](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284) still covers `d1bb6180`. Neither the five consumer matches (12, REQ-08) nor the two NuGet matches (13, REQ-07) have central clearance. Keep REQ-09 in force. A scan of `3c158299` cannot qualify the January 1 dispatch of `9ae88df0`.

### Discovery owners

The [December report](#remediation-ownership) had 209 errors. With the same controller, the repair replaced four consumer working-directory errors with three process errors (208). The corrected controller removed only the Builds probe on either input (208 on the release, **207 on the repair**). Of the 207, 204 persist unchanged. All 33 selected file hashes match the committed Git blobs at `3c158299`, including the added consumer test. The [local detector replay](story-remove-duplicate-nuget-evidence-checks-result.md#scan-evidence) reduced seven Tenants pairs to zero across 411 files. The remaining EventStore/Works pair is separate.

**54 under `scripts/` + 146 under UI Browser + 7 under `tests/integration/` = 207 open diagnostics across 17 files.** There are 201 distinct combinations of path, normalized diagnostic, statement and caller digests. Six repeated occurrences in the focus shell still count. Neither controller records any [accepted Tenants gaps](../../references/Hexalith.CiCd/docs/duplicate-scan.md#reviewed-coverage-gaps). CiCd owns scanner behavior across every row.

| Tenants owner | Count | Files and checks to preserve |
| --- | ---: | --- |
| Unit hook | 2 | `run-product-unit-checks.sh` lines 16 and 27. Trace all nine Python suites and the locked Chromium lookup. |
| Package validation | 5 | [Consumer processes](story-remove-duplicate-consumer-package-checks.md#notes) (3) and `verify-catalog-package-consumer.py` (2). Resolve the range helper and DLL directory. Retain private restore, archive hashes and catalog proof. |
| Catalog integration | 30 | `prepare-source-catalog-profile.py` (17, including wrapper 31 → analyzer 250), `run-product-integration.py` (4), `test_product_integration.py` (7), `test_platform_source_root.py` and `test_source_catalog_profile.py` (1 each). Trace imports, child environments, wrapper options and `GITHUB_ENV`. Preserve MSBuild generator provenance and profile isolation. |
| Performance | 17 | `run-product-nightly.sh` (16) and `test_performance_progress_hook.py` (1). Trace substitutions, conditions and fixture directory. Preserve daily execution, private Redis, progress ownership and cleanup refusals. |
| UI browser | 131 | `validate-tenants-focus-browser.sh` reports 51 unknown operands, 38 compound commands, 21 substitutions, 11 computed commands, 8 embedded interpreter inputs, one timeout and one unresolved script. Verify fixture binaries, DOM helpers, timeouts, mutations and cleanup. |
| UI browser | 15 | `authenticated-live-route-evidence.test.mjs` (3), `authenticated-live-route-waits.test.mjs` (2), `validate-authenticated-workspace-focus.mjs` (4), `workspace-focus-host-identity.mjs` (1) and its test (5). Trace imports, process arguments and environment. Prove the existing Playwright lock under `tests/performance/tenant-audit` for both Browser lockfile reports. |
| Dapr integration | 7 | `qualify-dapr-read-retries.py` reports four computed invocations and three environment errors. Preserve real HTTPS/mTLS, single-call 503, four-call retry mutation, slow success and deadline controls. |

### Next actions

The [January 2 review](tenants-release-review-2027-01-02.md#release-blocker-and-owner-actions) supersedes these January 1 actions.

1. **Tenants dependencies and integration.** Resolve the [host mismatch](#eventstore-host-check) in a separate reviewed dependency change aligning only the root EventStore gitlink to the 8.2.0 producer. Keep the mismatch refusal. After a clean Release build in a disposable workspace, run `python3 scripts/prepare-source-catalog-profile.py --shipping-runtime-evidence "$TMPDIR/runtime.json"`. Require matching generator, SDK, host and runtime evidence, then the ordinary tier and all five isolated profiles in full CI.
2. **Tenants source owners in parallel.** Start with `tests/scripts/$suite` and `$script_dir/validate-status-filter-label-browser.mjs` (line 898). The 33-file selection omits the nine suites, that helper and `dump-validation-dom.mjs`. Compare actual targets with selected paths and hashes. Correct ambiguous product calls in Tenants. Run the entire product hook and the integration and performance checks in their normal lanes. Recount newly reached sources and findings after each change. A lower count with missing targets fails.
3. **Hexalith.CiCd scanner owner.** For bounded calls discovery still cannot follow, Tenants should supply the [failed scan](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), controller and source revisions, path, diagnostic, statement and caller hashes, occurrence count, expected targets and minimal positive and unsafe variants. Start with the workspace-relative Playwright lookup and process wrappers. CiCd should return regression tests that discover every permitted target and still reject unsafe indirection, the controller revision and before/after selection. Tenants Release must reconcile every occurrence and any additions against the fresh report. No new exceptions.

For both stories, keep Tenants-specific validation in Tenants. Reuse shared Builds functionality where available. If common behavior needs a new shared capability, request it from Builds and await CiCd delivery before consuming it. Preserve all discovery paths, tests, audits, warning and coverage gates. No cosmetic rewrites to evade detection, exclusions, suppressions, new waivers, threshold changes or edits to centrally owned files or pins.

### EventStore host check

CI checked out EventStore `0c789325`, still pinned at Tenants `3c158299`. Both 8.2.0 Aspire and REST generator nuspecs match the Builds declaration at `73f7c664e8323be142acf45e5019de3c5e33e31b`. The CI log omits the underlying exception. Locally, `bash scripts/prepare-bootstrap-compatibility.sh --check` confirms the commit exists. The following independent check exits 1 with “The EventStore host checkout differs from the restored package producer.” Expect the declared SHA and exit 0 after alignment.

```sh
run-with-temp python3 -B - <<'PY'
import json, pathlib, runpy
root = pathlib.Path.cwd()
catalog = root / "references/Hexalith.Builds/Props/release-declarations.json"
pin = json.loads(catalog.read_text())["eventstore/8.2.0"]["commit"]
profile = runpy.run_path("scripts/prepare-source-catalog-profile.py")
print(profile["verified_host_revision"](root, {"revision": pin}))
PY
```

**January 1 isolated comparison.** Two disposable checkouts of `3c158299` used the same Builds and Platform revisions. Only the EventStore host differed. In each checkout, `dir` named its private root under `$TMPDIR`. Both builds passed with four warnings. The runtime check exited 1 at `0c789325` with the exact mismatch above. At `73f7c664` it exited 0 with matching 8.2.0 SDK and generator revisions and manifests for AppHost, domain, API and UI. This isolates a release blocker without attributing the redacted CI failure to a single cause.

```sh
dotnet build src/Hexalith.Tenants.AppHost/Hexalith.Tenants.AppHost.csproj -m:1 --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true --disable-build-servers
python3 -B scripts/prepare-source-catalog-profile.py --shipping-runtime-evidence "$dir/runtime.json"
```

The consumer suite passed 11 tests and the four NuGet evidence suites passed 117. Repeat verification on the reviewed dependency change, including the full product checks and central scan. These local results grant no hosted authority.

## Lifting the REQ-09 hold

Tenants Release may lift the hold only when **all** checks below agree on one immutable candidate. Keep the hold if any required check fails or is skipped, or if evidence is missing, stale or inconsistent.

1. **Prove the repairs.** Review both tickets' test evidence and the CiCd disposition. Require a clean package-mode Release build, both validators on the same fresh pack, full product checks, a passing `python3 references/Hexalith.Builds/check.py` and green exact-source CI. Repeat REQ-01–07 on the candidate. Keep both bootstrap flags false.
2. **Verify the deciding scan.** Use the [first qualifying scan](../../references/Hexalith.CiCd/docs/duplicate-scan.md#detector-and-reports) on main since the current nightly attempt started whose Tenants row matches the dispatch SHA. Capture the run, attempt, controller SHA, artifact name, ID and SHA-256. Require exactly one matching row, complete coverage under unchanged policy (jscpd 5.4.3, weak mode, 10 lines / 50 tokens), no run-level errors, no Builds probe failure and zero findings with Tenants at either endpoint. Reconcile all errors under the existing central policy. Require zero unresolved discovery errors after the controller’s reviewed-gap comparison. Without accepted gaps, require zero raw errors. Review any new test-boundary observations separately. A later clean scan cannot replace the deciding failure.
3. **Check nightly acceptance.** For the new normal nightly, run `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run <nightly-id> --module Hexalith.Tenants --receipt <receipt-path>`. Require exit 0 and a Tenants `pass` with matching scan, release, all required CodeQL jobs and delivery proof if a bump was pushed. Retain the receipt with the nightly run and attempt. A local scan or publication alone is insufficient.
4. **Bind the publication.** A changed Tenants SHA requires a newly published successor and fresh REQ-08 comparison. Match dispatch, CI, tag, publication source, payload, five packages, distinct host children and EventStore 8.2.2 proofs. Never combine a clean successor scan with v8.3.1 or v8.4.0 artifacts. Record the independent reviewer, UTC time, evidence links and release owner's explicit handoff verdict in a new redacted receipt. Preserve earlier receipts unchanged.

### Independent REQ-08 comparison prerequisites and release-owner handoff (EventStore 8.2.2 successor)

**Completed status (2 January 2027 UTC):**

- **Latest consumed Hexalith packages aligned & published as immutable `v8.4.1`:** `Builds v6.28.0` (`dd1b129a`) and `references/Hexalith.EventStore` (`c1c59ce4` → `8661a6bb`) resolve every consumed Hexalith dependency to its latest published NuGet.org release (`EventStore 8.2.2`, `Commons 3.0.10`, `PolymorphicSerializations 2.0.7`, `FrontComposer 6.6.2`, `Memories 4.7.0`, `McpCli 6.0.6`). Exact-source [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873), deciding [Scan 53311925473](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311925473/attempts/1), [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) acceptance (exit `0`), independent REQ-08 verification, and release-owner handoff verdict (`076669e0`) all passed for immutable `v8.4.1` (`da58cfe0`).
- **Validator stories closed & earlier receipts preserved:** [Backlog/12](story-remove-duplicate-consumer-package-checks-result.md) and [Backlog/13](story-remove-duplicate-nuget-evidence-checks-result.md) are `done` on `71392ac4` ([scan 53292825433](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) / `18464012248`, `0` Tenants duplicate pairs, `104/104` reviewed gaps accepted on `6d3930ce`, Nightly `53292272510` receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4...`). Both `v8.3.1` (`d1bb6180`) and `v8.4.0` (`6d6aeadf`) remain preserved verbatim as historical `EventStore 8.2.0` evidence and are excluded from this handoff.

**Independent REQ-08 comparison prerequisites (required on the new `EventStore 8.2.2`-based Tenants successor before human handoff sign-off):**

1. **Confirm exact-source CI, deciding scan, and nightly acceptance:** Verify green exact-source CI on the published successor SHA (CI `53304022873` if published from `da58cfe0`, or a new green CI run if `main` advances), the first qualifying central scan on `main` matching the nightly dispatch SHA (`0` Tenants duplicate pairs, `0` unresolved discovery errors under unchanged `jscpd 5.4.3` weak 10/50 policy), and `nightly_acceptance.py` exit `0` (`verdict: "pass"`, `reasons: []`) for the publishing nightly.
2. **Bind release provenance & all five NuGet.org packages:** Independently confirm the immutable Tenants tag, release ID, source SHA, CI and publish runs, audited ZIP ID and SHA-256, and `hexalith-package-publication.v1.json` manifest against all five NuGet.org packages (`Aspire`, `Client`, `Contracts`, `Server`, `Testing`; 30/30 content files excluding `.signature.p7s`, matching embedded commit, every direct `Hexalith.EventStore.*` dependency pinned to `8.2.2`, and every other direct Hexalith dependency pinned to the latest `Builds` catalog version).
3. **Cross-check both OCI graphs and EventStore `8.2.2` runtime/generator inputs:** Independently confirm distinct Linux `amd64` children (`tenants` and `tenants-api`) from the audited ZIP, and verify `tenants-api` `app/Hexalith.Tenants.Api.deps.json`, shipped `Client` (`0d8067cf...`), `Contracts` (`c708185c...`), and `ServiceDefaults` (`ed4fa88d...`) runtime DLLs, and compiler-only `RestApi.Generators` (`fb90bdd2...`) match immutable [EventStore v8.2.2](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) (`8661a6bb`).
4. **Confirm isolation and receipt integrity:** Confirm both `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`, and verify the December 31 `v8.3.1` receipt and January 2 `v8.4.0` evidence remain unchanged and unused.

**Release-owner handoff step (HITL — lifts REQ-09 only when recorded):**

- The human release owner reviews the independent REQ-08 comparison and new nightly acceptance receipt, explicitly selects the immutable `EventStore 8.2.2`-based Tenants successor paired with **`EventStore 8.2.2` (`8661a6bb`)**, and records the UTC timestamp, independent reviewer, and redacted handoff verdict in a new appended `EventStore 8.2.2` section of [story-release-tenants-with-eventstore-8-2-0-result.md](story-release-tenants-with-eventstore-8-2-0-result.md) before closing Backlog/11 `done` and authorizing [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). Automated verification alone neither lifts REQ-09 nor grants hosted, reader, deployment, or bootstrap approval.

Keep **11 → 10 → 5 → 6 → 7**. Lifting this hold allows only consideration for [hosted verification](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). Owner selection, a matching CiCd verifier and fresh pull-only attestation still precede dispatch. Keep the [reader, deployment, execution and downstream approvals](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#hosted-qualification-work) separate.

## Invariants & Boundaries

Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Use isolated synthetic tests only. No live commands, deployment, reader fixture approval or hosted clearance. Keep the shared authorization behavior in EventStore. Leave Builds delivery and the hosted verifier to Hexalith.CiCd.

## References

- Failure — [Backlog/5, reader fixture verdict](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict)
- Admission — [EventStore generated HTTP checks](https://github.com/Hexalith/Hexalith.EventStore/blob/73f7c664e8323be142acf45e5019de3c5e33e31b/_bmad-output/initiative-eventstore/generated-rest-platform-authorization-result.md#verification--ac-proof) and [canonical scope](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract)
- Release — [Published SDK qualification](../../docs/development-route-catalog.md#published-sdk-qualification) and [membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)

## Notes

Decision: 2027-01-02 — Backlog/11 closed `done` after immutable [Tenants v8.4.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (`da58cfe0`) passed exact-source push [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873), deciding [Scan 53311925473](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311925473/attempts/1), [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) acceptance (exit `0`, receipt SHA-256 `c41f0ba5...`), independent REQ-08 verification and corroboration, and release-owner handoff verdict (`076669e0`) selecting `Tenants v8.4.1` + `EventStore v8.2.2` (`8661a6bb`) for [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md). Historical `v8.3.1` and `v8.4.0` receipts remain preserved verbatim and unused. Both bootstrap flags remain `false`; sequence `11 → 10 → 5 → 6 → 7` stands.

Decision: 2027-01-02 — Use the latest published versions for all Hexalith packages: target **`EventStore 8.2.2` (`8661a6bb`)** alongside `Commons 3.0.10`, `PolymorphicSerializations 2.0.7`, `FrontComposer 6.6.2`, `Memories 4.7.0` and `McpCli 6.0.6` (all resolved by `Builds v6.28.0` with `references/Hexalith.EventStore` aligned in `c1c59ce4` and exact-source [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873) green on `da58cfe0`), paired with the forthcoming `EventStore 8.2.2`-based immutable Tenants successor. Reconciled Backlog/12 and Backlog/13 `done` on deciding scan `53292825433` (`18464012248`, `0` Tenants duplicate pairs, `104/104` reviewed gaps accepted on `6d3930ce`). Keep `v8.3.1` (`d1bb6180`) and `v8.4.0` (`6d6aeadf` / `EventStore 8.2.0`) preserved verbatim as historical evidence and excluded from handoff. Keep Backlog/11 in `review` (`built`) under REQ-09 until the new `8.2.2`-based successor passes deciding scan, normal nightly acceptance, independent REQ-08 comparison and explicit human release-owner handoff; keep both bootstrap flags `false` and preserve `11 → 10 → 5 → 6 → 7`.

Decision: 2027-01-01 — Keep the release in review under REQ-09. Run the [dependency correction and discovery work](#next-actions) in parallel. Both validator stories still gate the same successor. No change to completed work, approval boundaries or hosted prerequisites.

Decision: 2026-12-31 — Split remediation by validator because package consumption and archive integrity have different failure modes. Both tickets gate the outstanding release decision only. Leave the built receipt in review and the hosted chain blocked. Neither ticket closure nor resolution of the CiCd issue lifts REQ-09.

CiCd delivered [Builds 6.27.1](https://github.com/Hexalith/Hexalith.Tenants/commit/fcf4c3abef74c3245f40dbe54078d0d2c37b09d5) on 31 December 2026. Its [catalog](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/Directory.Packages.props) selects EventStore 8.2.0. The [producer declaration](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/release-declarations.json) matches Backlog/10. The [independent release review](story-release-tenants-with-eventstore-8-2-0-result.md#review) matched the published artifacts. The separate CiCd duplicate scan failed. Keep hosted verification, reader handoff, deployment and bootstrap blocked.

High risk because a false refusal verdict can hide a service outage. Independently compare an authorized read against an unavailable gateway (503, one dispatch) with a catalog outage (503, zero dispatches).

## Historical Builds delivery

CiCd moved the following gitlink after the story baseline. The table records the December delivery only.

- `references/Hexalith.Builds`

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |

## File List

The [January 2 review](tenants-release-review-2027-01-02.md) accounts for all gitlinks since the recorded baseline through `c1c59ce4` (`v8.4.1` at `da58cfe0`). CiCd delivered Builds in `dd1b129a` and separate maintenance in `079aeba1` and `90c70465` accounts for eight other changes; only Backlog/11 moves EventStore from `73f7c664` to the approved 8.2.2 producer at `8661a6bb` after `71392ac4`. Subsequent post-release maintenance synced the eight non-Builds/non-EventStore submodules in `87d0c52f`/`fd693db2`, and CiCd delivered Builds `53d21932` in `d367f6dd`.

- `references/Hexalith.AI.Tools`
- `references/Hexalith.Builds`
- `references/Hexalith.CiCd`
- `references/Hexalith.Commons`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`
- `references/Hexalith.McpCli`
- `references/Hexalith.Memories`
- `references/Hexalith.Platform`
- `references/Hexalith.PolymorphicSerializations`

| Gitlink | Baseline (`25ce2e27`) | At `c1c59ce4` (`v8.4.1` / `da58cfe0`) |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `c405d17cc717c9633e54697952d82ebb6586fb74` | `eca0d6a1e07af970a088993c08e509e3ab15fff0` |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `50bc1e26ce3771775bb7be1ad49bb38692de382a` |
| `references/Hexalith.CiCd` | `028108d4b5b24325815420162b3bc9be4aa81ee4` | `f64f13f4e76b166fb82c92cc1c6f68651be5259e` |
| `references/Hexalith.Commons` | `3890587da30ff441c5e7110f227e447a06186fdd` | `ea12d7d4710112ba518745ed1f45cd1a457b9c6e` |
| `references/Hexalith.FrontComposer` | `e2b038c8441cd9bb05641129e6ed50c62884ef17` | `d609d3da622fbf381807e7a2b1ae20fe873512d5` |
| `references/Hexalith.McpCli` | `7409a8b5b95130b6cad9e9f80235da65495c8be8` | `f228a9d7e271a094ad12ecdbb8ba9dcbcebb2fee` |
| `references/Hexalith.Memories` | `29f3715e0b50226860aee9042cc6d94f31338575` | `fb01f93cc2bf01ab5e0f816dc024b74a94d3bf36` |
| `references/Hexalith.Platform` | `e8bc84d5d911145fe6a9a0ffd00d24b7906d6835` | `3bfe61806006ffb907b5b9c7d316111f5bdb865a` |
| `references/Hexalith.PolymorphicSerializations` | `b7b163f776512fe9fcb21869839f6fe239a51340` | `38f5045e3645000190614cbb6fa73792e08559cd` |
| `references/Hexalith.EventStore` | `73f7c664e8323be142acf45e5019de3c5e33e31b` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |

| Gitlink | Baseline (`25ce2e27`) | At `d367f6dd` (post-release sync & CiCd delivery) |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `c405d17cc717c9633e54697952d82ebb6586fb74` | `388bb17388637d8740d273c1f708bfc170d9fd86` |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `53d21932f6253cf6ce6c85e779bed23add91091d` |
| `references/Hexalith.CiCd` | `028108d4b5b24325815420162b3bc9be4aa81ee4` | `e67bfdf34e90f20f702e5f0641d43180dfaa5c2d` |
| `references/Hexalith.Commons` | `3890587da30ff441c5e7110f227e447a06186fdd` | `4a7d005b0ec9a21b1f4b7a737fde46d7c57deedf` |
| `references/Hexalith.EventStore` | `73f7c664e8323be142acf45e5019de3c5e33e31b` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `references/Hexalith.FrontComposer` | `e2b038c8441cd9bb05641129e6ed50c62884ef17` | `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` |
| `references/Hexalith.McpCli` | `7409a8b5b95130b6cad9e9f80235da65495c8be8` | `ff7d5653111fdcbc5ace093bdc016d67b59cecf2` |
| `references/Hexalith.Memories` | `29f3715e0b50226860aee9042cc6d94f31338575` | `dba929ee665f6c26bbd843af99e0d90ae059ecbf` |
| `references/Hexalith.Platform` | `e8bc84d5d911145fe6a9a0ffd00d24b7906d6835` | `36eddf4c7f756239fc506956f00f7541c3a3b3a7` |
| `references/Hexalith.PolymorphicSerializations` | `b7b163f776512fe9fcb21869839f6fe239a51340` | `94b8487d7de4472d11fc7d0f8b6627422e11d2bc` |
