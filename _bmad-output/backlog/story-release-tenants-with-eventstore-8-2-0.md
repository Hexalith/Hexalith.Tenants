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
after: []
refined: false
hitl: true
risk: high
---

# Release Tenants with EventStore 8.2.0

## Description

**Published and independently compared. Handoff withheld under REQ-09.** [Tenants v8.3.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.1) uses EventStore 8.2.0. The generated routes distinguish caller denials from service failures. See the [redacted evidence and scan finding](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate) before considering [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md).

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

## Invariants & Boundaries

Keep both bootstrap flags explicitly false. Use isolated synthetic tests only. No live commands, deployment, reader fixture approval or hosted clearance. Keep the shared authorization behavior in EventStore. Leave Builds delivery and the hosted verifier to Hexalith.CiCd.

## References

- Failure — [Backlog/5, reader fixture verdict](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict)
- Admission — [EventStore generated HTTP checks](https://github.com/Hexalith/Hexalith.EventStore/blob/73f7c664e8323be142acf45e5019de3c5e33e31b/_bmad-output/initiative-eventstore/generated-rest-platform-authorization-result.md#verification--ac-proof) and [canonical scope](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract)
- Release — [Published SDK qualification](../../docs/development-route-catalog.md#published-sdk-qualification) and [membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)

## Notes

CiCd delivered [Builds 6.27.1](https://github.com/Hexalith/Hexalith.Tenants/commit/fcf4c3abef74c3245f40dbe54078d0d2c37b09d5) on 31 December 2026. Its [catalog](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/Directory.Packages.props) selects EventStore 8.2.0. The [producer declaration](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.1/Props/release-declarations.json) matches Backlog/10. The [independent release review](story-release-tenants-with-eventstore-8-2-0-result.md#review) matched the published artifacts. The separate CiCd duplicate scan failed. Keep hosted verification, reader handoff, deployment and bootstrap blocked.

High risk because a false refusal verdict can hide a service outage. Independently compare an authorized read against an unavailable gateway (503, one dispatch) with a catalog outage (503, zero dispatches).

## File List

CiCd moved the following gitlink after the story baseline. This change only synchronizes the checkout.

- `references/Hexalith.Builds`

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
