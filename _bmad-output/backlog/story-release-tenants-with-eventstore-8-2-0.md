---
id: 11
type: story
title: Release Tenants with EventStore 8.2.0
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

# Release Tenants with EventStore 8.2.0

## Description

**Published and independently compared. Handoff withheld under REQ-09.** [Tenants v8.3.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.1) uses EventStore 8.2.0. Preserve the [original release evidence](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate). Tenants Release needs both validator repairs, CiCd's Builds disposition and fresh acceptance evidence before handing a candidate to [Backlog/10, hosted verification](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md).

## Requirements

- **REQ-01** WHEN CiCd delivers the corrected Builds catalog, the default Tenants Release build shall resolve the EventStore SDK and REST generator from 8.2.0 packages.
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
| REQ-01 | Clean net11.0 Release restore in package mode with the delivered catalog | Match the producer to the [verified EventStore release](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite). Check API restore assets and compiler inputs for RestApi.Generators 8.2.0 and runtime references for Client, Contracts and ServiceDefaults 8.2.0. Reject overrides and project substitutes. |
| REQ-02–06 | Generated `GET /api/global-administrators` and synthetic `POST /api/global-administrators/user.alpha/set` against a capturing gateway | Use `global-administrators:read` and `global-administrators:set` respectively with `platform:global-administrators`. Expect 200 with a fixture marker and 202 respectively, one call each. Remove the route permission or substitute `platform:tenants` independently. Require 403 for each. Refusals must omit the marker, required permission and scope. Repeat the 401, 400 and 503 controls. Count zero calls for every refusal, including missing permission during catalog outage (503). |
| REQ-07 | Two synthetic pages, then the [reader membership controls](story-supply-the-matching-tenants-rest-reader.md#verification) | Confirm an exact second-page match. Reject case-only matches, missing continuation, invalid headers, stale, degraded or mixed-version pages even after a first-page match. Check the public route inventory excludes bootstrap. |
| REQ-08–09 | Full CI, normal nightly release and an independent reviewer | Match the tag, source SHA, CI and publish jobs, payload ID and SHA-256 to all five Tenants packages and distinct `tenants` and `tenants-api` Linux amd64 children. Record Contracts and Server archive hashes, embedded revisions and direct SDK pins. Compare the API child's dependency manifest and ServiceDefaults assembly with the 8.2.0 packages. Record UTC time, reviewer and redacted verdict. |

Verify: Repeat the two 403 cases between successful reads and compare gateway counts. Have the reviewer trace the generator to build evidence and the runtime SDK to the published API child.

## Remediation ownership

On 31 December 2026, [nightly 52972294344](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972294344) recorded [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059) and three successful CodeQL jobs. The read-only acceptance check for Hexalith.Tenants exited 1 on its own scan row and seven cross-module matches. Six unrelated module failures do not decide this handoff.

The [deciding scan 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1 at CiCd `33d284fc629d55a2d4e1b0f397afad559a03a40d`, covered Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`. Verified [hexalith-nightly-scan-1, artifact 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`. All seven Tenants pairs match the [preceding scan 52948714317](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52948714317/artifacts/18322762549). Both selected 32 Tenants files.

| Owner | Required return |
| --- | --- |
| Tenants package maintainers | [12 · Five consumer matches](story-remove-duplicate-consumer-package-checks.md) and [13 · Two NuGet evidence matches](story-remove-duplicate-nuget-evidence-checks.md) can proceed independently. Supply executable regressions and before/after scan evidence for each pair. |
| Hexalith.CiCd | [Issue #54 · Builds identity](https://github.com/Hexalith/Hexalith.CiCd/issues/54) tracks `references/Hexalith.Builds: pinned-source probe failed: invalid module repository identity`. The delivered gitlink and checkout both match Builds 6.27.1 at `2d3665a65ca6647b57537dffa4351f0e4e8e659d`. Require the owner disposition, controller revision, positive and negative pin checks and a fresh scan free of this error. |
| Tenants Release | Reconcile all 209 diagnostics, including the Builds probe. The increase from 208 comes from the MSBuild analyzer call through the wrapper at `scripts/prepare-source-catalog-profile.py:250`. Retain the analyzer proof. Assign source defects to their maintainers and scanner defects to CiCd with run links. Unresolved coverage blocks handoff. |

For both stories, keep Tenants-specific validation in Tenants. Reuse shared Builds functionality where available. If common behavior needs a new shared capability, request it from Builds and await CiCd delivery before consuming it. Preserve all discovery paths, tests, audits, warning and coverage gates. No cosmetic rewrites to evade detection, exclusions, suppressions, new waivers, threshold changes or edits to centrally owned files or pins.

## Lifting the REQ-09 hold

Tenants Release may lift the hold only when **all** checks below agree on one immutable candidate. Keep the hold if any required check fails or is skipped, or if evidence is missing, stale or inconsistent.

1. **Prove the repairs.** Review both tickets' test evidence and the CiCd disposition. Require a clean package-mode Release build, both validators on the same fresh pack, full product checks, a passing `python3 references/Hexalith.Builds/check.py` and green exact-source CI. Repeat REQ-01–07 on the candidate. Keep both bootstrap flags false.
2. **Verify the deciding scan.** Use the [first qualifying scan](../../references/Hexalith.CiCd/docs/duplicate-scan.md#detector-and-reports) on main since the current nightly attempt started whose Tenants row matches the dispatch SHA. Capture the run, attempt, controller SHA, artifact name, ID and SHA-256. Require exactly one matching row, complete coverage under unchanged policy (jscpd 5.4.3, weak mode, 10 lines / 50 tokens), no run-level errors, no Builds probe failure and zero findings with Tenants at either endpoint. Account for all discovery errors under the existing central policy. No unaccepted errors may remain. A later clean scan cannot replace the deciding failure.
3. **Check nightly acceptance.** For the new normal nightly, run `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run <nightly-id> --module Hexalith.Tenants --receipt <receipt-path>`. Require exit 0 and a Tenants `pass` with matching scan, release, all required CodeQL jobs and delivery proof if a bump was pushed. Retain the receipt with the nightly run and attempt. A local scan or publication alone is insufficient.
4. **Bind the publication.** A changed Tenants SHA requires a newly published successor and fresh REQ-08 comparison. Match dispatch, CI, tag, publication source, payload, five packages, distinct host children and EventStore 8.2.0 proofs. Never combine a clean successor scan with v8.3.1 artifacts. Record the independent reviewer, UTC time, evidence links and release owner's explicit handoff verdict in a new redacted receipt. Preserve earlier receipts unchanged.

Keep **11 → 10 → 5 → 6 → 7**. Lifting this hold allows only consideration for [hosted verification](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). Owner selection, a matching CiCd verifier and fresh pull-only attestation still precede dispatch. Keep the [reader, deployment, execution and downstream approvals](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#hosted-qualification-work) separate.

## Invariants & Boundaries

Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Use isolated synthetic tests only. No live commands, deployment, reader fixture approval or hosted clearance. Keep the shared authorization behavior in EventStore. Leave Builds delivery and the hosted verifier to Hexalith.CiCd.

## References

- Failure — [Backlog/5, reader fixture verdict](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict)
- Admission — [EventStore generated HTTP checks](https://github.com/Hexalith/Hexalith.EventStore/blob/73f7c664e8323be142acf45e5019de3c5e33e31b/_bmad-output/initiative-eventstore/generated-rest-platform-authorization-result.md#verification--ac-proof) and [canonical scope](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract)
- Release — [Published SDK qualification](../../docs/development-route-catalog.md#published-sdk-qualification) and [membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)

## Notes

Decision: 2026-12-31 — Split remediation by validator because package consumption and archive integrity have different failure modes. Both tickets gate the outstanding release decision only. Leave the built receipt in review and the hosted chain blocked. Neither ticket closure nor resolution of the CiCd issue lifts REQ-09.

CiCd delivered [Builds 6.27.1](https://github.com/Hexalith/Hexalith.Tenants/commit/fcf4c3abef74c3245f40dbe54078d0d2c37b09d5) on 31 December 2026. Its [catalog](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/Directory.Packages.props) selects EventStore 8.2.0. The [producer declaration](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/release-declarations.json) matches Backlog/10. The [independent release review](story-release-tenants-with-eventstore-8-2-0-result.md#review) matched the published artifacts. The separate CiCd duplicate scan failed. Keep hosted verification, reader handoff, deployment and bootstrap blocked.

High risk because a false refusal verdict can hide a service outage. Independently compare an authorized read against an unavailable gateway (503, one dispatch) with a catalog outage (503, zero dispatches).

## File List

CiCd moved the following gitlink after the story baseline. This change only synchronizes the checkout.

- `references/Hexalith.Builds`

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
