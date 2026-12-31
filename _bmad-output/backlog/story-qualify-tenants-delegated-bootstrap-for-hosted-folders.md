---
id: 1
type: story
title: Qualify Tenants delegated bootstrap for hosted Folders
baseline_commit: 47c6ba14c40ece15e0aa968c73eb772370e3bae9
context:
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - docs/quickstart.md
after: [2]
refined: true
hitl: true
risk: high
---

# Qualify Tenants delegated bootstrap for hosted Folders

## Description

**Qualification withheld on 31 December 2026.** [EventStore 8.2.0 publication is verified](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite). The [reader failed two refusal checks](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict). [Tenants 8.3.1 was published](story-release-tenants-with-eventstore-8-2-0-result.md#release-inventory). The failed CiCd scan keeps the handoff on hold. Keep both bootstrap flags disabled.

**Replanned on 27 December 2026 to `Tenants 8.3.0` + `EventStore 8.1.0` (Tenants and Gateway first; Folders deferred until an EventStore `8.1.0` Folders release lands).** The [historical 20 December 2026 Option B1 local diagnostic](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes) stopped before startup: all five fresh pulls required authentication, four cached images matched, and Gateway was absent. No bootstrap was submitted and no live event 2008 handles exist. The board's review state describes that earlier local work only.

## Release decision

**No replacement approved.** The December 27 decision below records the failed reader’s original cohort. Only a fresh owner decision and passing proof for the replacement may go to EventStore #455.

### December 27 release history

**Superseding qualification cohort (27 December 2026 owner decision): `Tenants 8.3.0` + `EventStore 8.1.0` first, with `Folders` verified once an EventStore `8.1.0` Folders release lands.** This decision supersedes Option B1 (`Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`, recorded historically in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445)). Both `Tenants v8.3.0` and `EventStore v8.1.0` are immutable releases with passing exact-SHA CI and Release runs; `Tenants v8.3.0` publishes both `tenants` and `tenants-api` directly, and `EventStore v8.1.0` publishes `eventstore` with `ReadDiagnosticsPrivacyScope` (resolving the BUG-06 cold-start `AllowsRequestDiagnostic` race). The planned [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) handoff remains withheld.

| December 27 published evidence | Finding |
| --- | --- |
| [Tenants release `v8.3.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) | Immutable release published `2026-12-27T19:54:14Z` from [`af1710e947f07d5ce9246f918215cc526302d271`](https://github.com/Hexalith/Hexalith.Tenants/commit/af1710e947f07d5ce9246f918215cc526302d271) via [Release `52159776151`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151) (`publish` job [`161293150669`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/job/161293150669), audited payload `17996026881` `sha256:aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24`) after green exact-SHA [Main CI `52153999707`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707) (`ci / Build and tests` plus all five profiles: `rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`). Ships all 5 NuGet packages and **both** `tenants` and `tenants-api` containers. |
| [Hexalith.Tenants.Contracts 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/index.json) | Archive SHA-256 `8a62d33af4da1462619fcbbebe77d66335c697cae28e0d791ca3710f3e4eed2e`; nuspec commit `af1710e947f07d5ce9246f918215cc526302d271`; depends on `Hexalith.EventStore.Contracts` `8.1.0`. |
| [Hexalith.Tenants.Server 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/index.json) | Archive SHA-256 `dde3ec8f821dc4e0edd4eb2e3f6f3d6c3e2f421c2294749cb0bf168fb8bb1592`; nuspec commit `af1710e947f07d5ce9246f918215cc526302d271`; depends on `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `8.1.0`. |
| [EventStore release `v8.1.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.1.0) | Immutable release published `2026-12-27T15:07:01Z` from [`9a7bdde3d0a35aca1f08101754628cdf54eaeacf`](https://github.com/Hexalith/Hexalith.EventStore/commit/9a7bdde3d0a35aca1f08101754628cdf54eaeacf) via [Release `52123890191`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191) (`publish` job [`161181959744`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191/job/161181959744), audited payload `17981629945` `sha256:206cf261c5133ef49d4a5c0647fb14489073e407a227ed252f2d811e281cf56b`) after green exact-SHA [Main CI `52120616177`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52120616177). Ships all 14 NuGet packages and `eventstore` container; includes `ReadDiagnosticsPrivacyScope`. |
| Container child digests (`tenants:8.3.0`, `tenants-api:8.3.0`, `eventstore:8.1.0`) | [Backlog/9 passed for these artifacts alone](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#hosted-verification-receipt). |
| Folders (on EventStore `8.1.0`) | Deferred: latest released [Folders `v2.7.5`](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.5) (`cda8b6ce`) pins EventStore `7.6.0`. Verify a matching EventStore `8.1.0` Folders release separately once published; keep Folders 5.13/5.14 and McpCli 6.1 held until both gates pass. |

### Superseded Option B1 historical record

**Historically approved Option B1 (recorded in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445)): `Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`.** Retained below for audit history only; superseded on 2026-12-27 because `v8.2.0` lacked a published `tenants-api` image and `v8.3.0` + `EventStore 8.1.0` now ship all required Tenants and Gateway images natively. The earlier [proposed combination](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7805806764) of Gateway 7.1.0, Tenants 8.1.3 and Folders 2.7.0 remains rejected because the [8.1.3 payload](https://github.com/Hexalith/Hexalith.Tenants/blob/793d805d7220fc0e40f8d4bedcd371bd480e9927/src/Hexalith.Tenants/Authorization/ProofPayload.cs) omits the signed `bound-stream-read` purpose [required by Gateway 7.1.0](https://github.com/Hexalith/Hexalith.EventStore/blob/dd6675c3b4fb612bd29273fde91205a95ca1d435/src/Hexalith.EventStore.Client/Gateway/BoundStreamReadProof.cs#L94-L98); the [Gateway 6.0.0 diagnostic](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7771792394) covers different artifacts.

| Published evidence | Finding |
| --- | --- |
| [Tenants release `v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) | Published `2026-12-19T18:16:59Z` from [`8e5b12d4081e4c1ce9695d299fd028054745fcda`](https://github.com/Hexalith/Hexalith.Tenants/commit/8e5b12d4081e4c1ce9695d299fd028054745fcda) via [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) (`publish` job [`155888377148`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148), audited payload artifact `17319498101` `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`) after green exact-SHA [Main CI `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675). Ships all 5 approved NuGet packages (`Aspire`, `Client`, `Contracts`, `Server`, `Testing`) and `tenants` container. |
| [Hexalith.Tenants.Contracts 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/index.json) | Archive SHA-256 `11f7f79b4caca09a65f98b7a305fb399f53a07d934ca9f8f846f227354276a69`; nuspec commit `8e5b12d4081e4c1ce9695d299fd028054745fcda`; depends on `Hexalith.EventStore.Contracts` `7.2.0`. |
| [Hexalith.Tenants.Server 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/index.json) | Archive SHA-256 `a4874c1064ac9efb19303eaf515583d223ddff817688c6c802f93374017d791a`; nuspec commit `8e5b12d4081e4c1ce9695d299fd028054745fcda`; depends on `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `7.2.0`. |
| `registry.hexalith.com/tenants:8.2.0` | Verified `2026-12-19` by digest pull: OCI index `sha256:746dccadbb1897798b7b51f8e899827bceed1b455a35c4f7418dbc304941a182`; immutable `linux/amd64` child `registry.hexalith.com/tenants@sha256:7e1255eb85cdd245079928a03683fce7acf3f302f36be6e57a8533d85e356a4a`. Verified OCI labels: `source=https://github.com/Hexalith/Hexalith.Tenants`, `version=8.2.0`, `revision=8e5b12d4081e4c1ce9695d299fd028054745fcda`, `created=2026-12-19T16:36:14Z`, base `mcr.microsoft.com/dotnet/aspnet:11.0-alpine`. |
| [Gateway 7.1.0 owner receipt](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474) | Jérôme Piquot published source `dd6675c3b4fb612bd29273fde91205a95ca1d435`, immutable `linux/amd64` child `registry.hexalith.com/eventstore@sha256:63c149575698a4821cd7bc2890106c0d2e9a98935c5535d749b4e625a43a1d1b` (live manifest verified `2026-12-19`). Zero `src/` diff vs `7.2.0` in `BoundStreamReadProof`, `BoundWorkloadCommandProof`, `Authorization`, or `ServiceDefaults`. |
| [Folders release `v2.7.1`](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.1) | Published `2026-12-18T08:50:52Z` from `75342a54011f8f8ba99233d3da3db410c17a18c5` (Release run `50255485042`); `Hexalith.Folders` & `Hexalith.Folders.Contracts` `2.7.1` pin directly to `Hexalith.EventStore` `7.1.0`. Verified `linux/amd64` children (all labels `source=https://github.com/Hexalith/Hexalith.Folders`, `version=2.7.1`, `revision=75342a54011f8f8ba99233d3da3db410c17a18c5`, `created=2026-12-18T08:37:17Z`): `hexalith-folders-server@sha256:4e14e00d1ce08c589ef3bbbb06b48fbdccf03d0f37562657c6473385eaa41170` (index `sha256:5dd2b5b2...`), `hexalith-folders-ui@sha256:6a846c417c0e61f51b9daba3c708bd76199a30e1736fc448877f541886cf2848` (index `sha256:879d7c1d...`), `hexalith-folders-workers@sha256:1b8a19cefdaceb5b5d929df20aa7cec27cd8ddb0ea784e48cbcc05b032a54291` (index `sha256:ce641dee...`). |
| [Rejected Tenants `v8.1.3` baseline](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) | Source `793d805d7220fc0e40f8d4bedcd371bd480e9927`; Contracts SHA-256 `45d27f13b1d229d2b6e1bdd8457170497660e6c6e5a2acaff4394f0ebb18597f`; Server SHA-256 `313c4ed359fb46a104db13eec18baadaa01405df96b9f3e788f10a3e0a7d22a7`. Rejected for omitting signed `bound-stream-read` purpose. |

Tenants `v8.2.0` (`8e5b12d4`) includes the [SDK issuer fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558) (`BoundStreamReadProof.Issue`), the [bootstrap fix](https://github.com/Hexalith/Hexalith.Tenants/commit/4282f5b88c25252744caeee3c06bebb9be8603d5) (boolean development administrator claim and identity bindings), [Gateway 7.2.0 alignment](https://github.com/Hexalith/Hexalith.Tenants/commit/608690695ed2b9c5c67705ce88fa21a48ec38c69) and [host source match](https://github.com/Hexalith/Hexalith.Tenants/commit/8e5b12d4081e4c1ce9695d299fd028054745fcda), [domain-host container enrollment](https://github.com/Hexalith/Hexalith.Tenants/commit/3508e4a09c2851b500292c4529772c2e8635ee43) (`HexalithPublishContainer=true`), and [release CodeQL fixes](https://github.com/Hexalith/Hexalith.Tenants/commit/261d1143d69d8e4283b78116f0f5207ac0921165). EventStore [7.2.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.2.0), [7.3.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.3.0), and [7.4.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.4.0) (`713f7c77`, run `50512611575`) all published zero containers and left `AllowsRequestDiagnostic` unpatched; remediation was tracked asynchronously on EventStore while Option B1 was active (resolved in `EventStore v8.1.0`, which ships `ReadDiagnosticsPrivacyScope` and the `eventstore` container).

## Handoff and execution status for EventStore #455

**19 December 2026 — Option B1 artifact receipts and joint risk acceptance posted in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445).** [PR #94](https://github.com/Hexalith/Hexalith.Tenants/pull/94) (`4badf959872d07b1d6fb83f4091bdaa7ca5baec6`) closed [duplicate administrator grant 500](bug-duplicate-administrator-grant-intermittently-returns-500.md#notes) under BUG-06 with zero Tenants production changes, proving the external cold-start `Hexalith.EventStore.ServiceDefaults` `Extensions.AllowsRequestDiagnostic` logging race with `MediatR` `15.0.0` `CheckLicense` (reproducer and thread-safe control recorded in [the investigation plan](bug-duplicate-administrator-grant-intermittently-returns-500-plan.md#redacted-reproducer-for-hexalitheventstore); subsequently fixed in `EventStore v8.1.0` via `ReadDiagnosticsPrivacyScope`).

- **Tenants `v8.2.0` exact-SHA CI, publication, and digest status:** [Main CI `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) passed on `8e5b12d4081e4c1ce9695d299fd028054745fcda` across `ci / Build and tests` and all five cold profiles (`rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`). [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) published [`v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) with all five approved NuGet packages and `registry.hexalith.com/tenants:8.2.0`, whose `linux/amd64` child (`sha256:7e1255eb...`) and OCI labels were verified by digest pull on `2026-12-19` alongside `Gateway 7.1.0` (`sha256:63c14957...`) and all three `Folders 2.7.1` `linux/amd64` children.

| Evidence | Ordinary integration & build | rest | persisted | anonymous-ui | authenticated-ui | catalog-owner |
| --- | --- | --- | --- | --- | --- | --- |
| [Main `50399478167`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167) (`d33ea9a8`, reproducer evidence) | 789 passed, 1 failed (`AllowsRequestDiagnostic` race) | Skipped | Skipped | Skipped | Skipped | Skipped |
| [Main `50469675291`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50469675291) (`261d1143`, post-CodeQL & container opt-in) | Passed | Passed | Passed | Passed | Passed | Passed |
| [Main `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) (`8e5b12d4`, published `v8.2.0` SHA) | Passed | Passed | Passed | Passed | Passed | Passed |
| [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) (`8e5b12d4`, `v8.2.0` publish) | Passed (5 NuGet packages + `tenants:8.2.0` child `sha256:7e1255eb...` verified; CodeQL & nightly hook green) | — | — | — | — | — |

### Hosted qualification work

Decision: 2026-12-27 — Superseded Option B1 with **`Tenants 8.3.0` + `EventStore 8.1.0`** (Tenants and Gateway first; Folders verified separately once an EventStore `8.1.0` Folders release lands). Dropped [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) as obsolete, kept built [Backlog/4](story-verify-option-b1-artifacts-in-the-hosted-lane.md) as historical Option B1 evidence, and opened [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md) unblocked to verify the published `Tenants 8.3.0` (`tenants` and `tenants-api`) and `EventStore 8.1.0` (`eventstore`) artifacts. Deployment now requires receipts from Backlog/3, Backlog/9, and Backlog/5.

| Story | Accountable owner | Required handoff |
| --- | --- | --- |
| [3 · Bound bootstrap without Dapr replay](story-authorize-bound-bootstrap-without-dapr-replay.md) *(done)* | Tenants implementation | Tested receiver authorization, readiness, command domain and receiver counts under failure. |
| [4 · Verify Option B1 artifacts](story-verify-option-b1-artifacts-in-the-hosted-lane.md) *(historical, superseded)* | Registry and Release Operations | Retained Option B1 receipt only; does not carry over to `Tenants 8.3.0` + `EventStore 8.1.0`. |
| [8 · Immutable Tenants 8.2.0 API artifact](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) *(dropped)* | Registry Operations and Tenants Release | Dropped as obsolete because `Tenants v8.3.0` publishes `tenants-api:8.3.0` natively. |
| [9 · Tenants 8.3.0 and EventStore 8.1.0](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md) *(done)* | Registry and Release Operations | Historical artifact receipt only. |
| [11 · Release Tenants with EventStore 8.2.0](story-release-tenants-with-eventstore-8-2-0.md) *(built, handoff withheld)* | Tenants Release | [Release evidence](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate) identifies both hosts. REQ-09 blocks handoff to Backlog/10. |
| [10 · Fresh hosted verification](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md) *(blocked)* | Registry and Release Operations | After 11, owner selection and a [matching verifier](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch), obtain new pull-only confirmation, verify both releases, packages and all three children, and obtain fresh clearance. |
| [5 · Matching REST reader](story-supply-the-matching-tenants-rest-reader.md) | Tenants Release and Operations | After 10 and separate fixture approval, repeat all checks on the exact API child. Require Operations acceptance. |
| [6 · Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md) | Hosted Operations and identity administrators | After 3, 5 and 10, attest fresh store, deployed artifacts matching both new receipts, enrolled identities, keys, channels, callbacks and effective policies with bootstrap disabled. |
| [7 · Hosted authority proof and receipt](story-prove-hosted-delegated-authority-and-record-the-receipt.md) | Tenants operator, independent reviewer and authorized release owner | After 6 and separate execution authorization, run REQ-04–06 including verified removal and independent tenant access. Return the dated redacted [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) comment permalink recording the new owner decision and proof receipt for review. |

Keep this story open until the reviewer verifies the passing receipt against the release decision and matrix below. Missing evidence, a failed control or drift keeps both downstream stories blocked. The local tests and recovery simulations cannot satisfy the hosted gate.

## Requirements

- **REQ-01** WHEN proposing a successor, Tenants Release shall link passing CI and publication runs for one full source SHA containing both fixes.
- **REQ-02** WHEN publishing, Tenants Release shall record the exact version, repository SHA and downloaded archive SHA-256 for each Contracts and Server package.
- **REQ-03** WHEN selecting images, release owners shall verify each Linux amd64 child digest against its package version and source revision.
- **REQ-04** WHEN bootstrap completes, Tenants shall prove current persisted authority for the configured delegated subject on the agreed Gateway.
- **REQ-05** IF a submitted command fails identity or proof validation, THEN the Gateway or receiver shall reject it without durable changes.
- **REQ-06** IF evidence is incomplete or artifacts change, THEN release owners shall withhold qualification pending verification of the exact combination.

## Verification

| Case | Input | Required redacted evidence in #455 |
| --- | --- | --- |
| REQ-01–03 | Restore published packages and pull by digest in an isolated hosted lane | Supply [Backlog/10 evidence](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#verification) for the exact pair, plus the passing Backlog/5 reader receipt. Record the fresh owner decision and REQ-04–06 proof in [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455). Keep the separate Folders release gate. |
| REQ-04 | Fresh store, `Tenants:BootstrapGlobalAdminEnabled` and `Tenants:BootstrapBoundWorkloadEnabled` enabled, validated `sub` equal to `Tenants:BootstrapGlobalAdminUserId` and target, JSON boolean `global_admin=true`, `global-administrators:bootstrap` | One internal `BootstrapGlobalAdmin` at `platform:global-administrators`. Verify separate `tenants` workload assertion for `eventstore:command-submit`, exact signed command restricted to `global-administrators` and Dapr channel authentication. Match message and correlation to terminal `Completed`. |
| REQ-04 | Native `eventstore:stream-read` with paired RSA keys, caller `tenants`, domains limited to `tenants,global-administrators`, exact scope, purpose and freshness | Record successful authoritative stream verification and final metadata check. With `global-administrators:read`, scoped `GET /api/global-administrators` confirms the same subject on a current, non-degraded projection with one version across all pages before tenant creation. |
| REQ-05–06 | Mismatched actor, string administrator flag, unconfirmed membership on a global-only command or unauthenticated callback | Record refusal and unchanged durable state for the denied command. |
| REQ-04–06 | Missing or wrong stream-read purpose, unavailable authority or stale projection | Fail closed. A prior bootstrap may have persisted. Neither HTTP 202 nor an already-bootstrapped rejection establishes membership. Recover read-only with the original IDs without resubmitting bootstrap. |

Verify: Compare the release records to the hosted receipt and independently repeat the authorized membership read. Record comparison outcomes only. Omit credentials, keys, tokens, personal identifiers, raw metadata and cursors.

## Downstream holds

**Folders 5.13 and McpCli 6.1 remain blocked.** A passing hosted receipt clears only the Tenants prerequisite. Each downstream owner retains the additional gates below.

**Jérôme Piquot and Folders Operations** retain [hosted 5.13](https://github.com/Hexalith/Hexalith.Folders/blob/bad9a6eadd1f9620019db58db388e4ed965e9d49/docs/operations/mcpcli-folders-upstream-handoff.md#hosted-story-513-preflight-2026-12-18). Confirm receiver, workers, UI startup, registry access, signed callback profile, ACL task, projection readiness and approved locked provider fixture. Link the signed schema-v3 run, authorization before admission, replay/conflict/expiry checks, unchanged seeded state after agent/service denials and persisted human effects with exact file readback on both routes.

**Folders and McpCli owners** retain [Story 6.1 enrollment](https://github.com/Hexalith/Hexalith.McpCli/blob/82e8ebfdc86d27f9f46ecbb121550d28263c77e0/_bmad-output/initiative-mcpcli/tickets/epic-replace-and-retire-the-folders-cli-and-mcp-server/epic-replace-and-retire-the-folders-cli-and-mcp-server.md#story-61-owner-handoff) until hosted 5.13, enrollment-level 5.14, production and AppHost dependency review, and release-bound inventory, vector and companion-plan hash approvals pass.

## References

- Auth — [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) · [Bootstrap recovery](../../docs/production-auth-readiness.md#explicit-bootstrap-recovery) · [Membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)
- External root cause (BUG-06) — [Duplicate administrator grant 500](bug-duplicate-administrator-grant-intermittently-returns-500.md#notes) · [Redacted EventStore ServiceDefaults reproducer](bug-duplicate-administrator-grant-intermittently-returns-500-plan.md#redacted-reproducer-for-hexalitheventstore)

## Notes

Decision: 2026-12-18 — Resolve the duplicate-grant failure before accepting release CI. GitHub Releases and the Contracts and Server NuGet indexes still end at 8.1.3. Keep hosted dispatch and McpCli implementation blocked. No completed plan changes.

Decision: 2026-12-18 — Keep this high-risk administrator authority check separate from the completed UI initiative. As an additional control, confirm verified removal denies the next global-only request while preserving independent tenant permissions. No authorization exceptions, dependency changes or McpCli implementation.

Decision: 2026-12-19 — Accepted and closed [backlog/2](bug-duplicate-administrator-grant-intermittently-returns-500.md) under BUG-06 after [PR #94](https://github.com/Hexalith/Hexalith.Tenants/pull/94) (`4badf959`) proved the external `Hexalith.EventStore.ServiceDefaults` `AllowsRequestDiagnostic` logging race with `MediatR` `15.0.0` `CheckLicense`; domain-host container enrollment (`HexalithPublishContainer=true`) is already merged at [3508e4a0](https://github.com/Hexalith/Hexalith.Tenants/commit/3508e4a09c2851b500292c4529772c2e8635ee43). Replanned this story's blocker, order of work and EventStore `#455` handoff around the redacted reproducer and exact unblock gates (EventStore fix or explicit joint risk/version decision, green final-SHA main CI, nightly release with verified package hashes and `linux/amd64` container child digests, and redacted delegated proof receipt). Keep hosted Folders 5.13 and McpCli Story 6.1 blocked.

Decision: 2026-12-19 — Replanned `backlog/1` after Tenants [`v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (`8e5b12d4`) published with green exact-SHA CI ([`50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675)), green Release ([`50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804)), all five NuGet packages (`Contracts` SHA-256 `11f7f79b4caca09a65f98b7a305fb399f53a07d934ca9f8f846f227354276a69`, `Server` SHA-256 `a4874c1064ac9efb19303eaf515583d223ddff817688c6c802f93374017d791a`, both pinned to EventStore SDK `7.2.0`) and the `tenants` container, while EventStore `#455` still has no triage or compatibility reply and EventStore [`v7.4.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.4.0) (`713f7c77`) still ships zero containers and no `AllowsRequestDiagnostic` fix. Updated the candidate evidence, order of work, blocked status and prepared `#455` handoff comment to reflect `v8.2.0`; keep hosted Folders 5.13 and McpCli Story 6.1 blocked. No completed initiative or `backlog/2` files were modified.

Decision: 2026-12-19 — Adopted **Option B1 (`Tenants 8.2.0` + verified `Gateway 7.1.0` child + `Folders 2.7.1`)** as the target qualification combination after verifying zero `src/` diff between EventStore `7.1.0` and `7.2.0` in `BoundStreamReadProof`, `BoundWorkloadCommandProof`, `Authorization`, and `ServiceDefaults` and verifying `Hexalith.Folders` / `Hexalith.Folders.Contracts` `2.7.1` pin directly to `Hexalith.EventStore` `7.1.0`. Propose explicit joint risk acceptance in `#455` for the fail-closed cold-start `AllowsRequestDiagnostic` logging race while EventStore fixes `ServiceDefaults` and container publishing asynchronously. Keep `backlog/1` as one standalone high-risk story with `REQ-01`–`REQ-06` and the verified-removal control unchanged; collect the authenticated `tenants:8.2.0` `linux/amd64` child digest first, then post one complete `#455` handoff.

Decision: 2026-12-19 — Verified by authenticated digest pull and OCI label inspection `registry.hexalith.com/tenants:8.2.0` (index `sha256:746dccad...`, `linux/amd64` child `sha256:7e1255eb...`, `version=8.2.0`, `revision=8e5b12d4081e4c1ce9695d299fd028054745fcda`), live `Gateway 7.1.0` child (`sha256:63c14957...`), and all three `Folders 2.7.1` `linux/amd64` children (`server` `sha256:4e14e00d...`, `ui` `sha256:6a846c41...`, `workers` `sha256:1b8a19ce...`, all `version=2.7.1`, `revision=75342a54011f8f8ba99233d3da3db410c17a18c5`), and posted the complete Option B1 owner approval and artifact receipt in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445). Cleared the open unknown, unblocked `backlog/1`, and marked it refined and ready for isolated delegated bootstrap proof execution; hosted Folders 5.13 and McpCli Story 6.1 remain held until the proof receipt lands.

Decision: 2026-12-20 — Split the remaining work after local preflight stopped. Start the approved Dapr implementation independently of registry access and reader sourcing. Keep the completed diagnostic plan and closed duplicate-grant investigation unchanged. Preserve Tenants 8.2.0 with EventStore SDK 7.2.0, Gateway 7.1.0 and Folders 2.7.1 unless owners explicitly supersede Option B1 and reverify the replacement. The 7.4.0 alignment on main does not change this decision.

Decision: 2026-12-27 — Owner superseded Option B1 with **`Tenants 8.3.0` + `EventStore 8.1.0`** to qualify Tenants and Gateway first, deferring Folders artifact verification until an EventStore `8.1.0` Folders release lands. Dropped [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) because `Tenants v8.3.0` already publishes `tenants-api:8.3.0`; opened unblocked [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md); repointed Backlog/5 (`after: [9]`) and Backlog/6 (`after: [3, 5, 9]`). Left built Backlog/1 and Backlog/4 plans and done Backlog/2 and Backlog/3 untouched. Keep Folders 5.13/5.14 and McpCli 6.1 held until both the Tenants+Gateway `#455` receipt and a matching EventStore `8.1.0` Folders release pass.

Decision: 2026-12-28 — Preserve the December 27 decision and receipts. The failed reader prevents handoff. Only verified EventStore publication permits preparing a replacement and opening the Tenants upgrade story. Fresh hosted and reader approvals must precede deployment. Folders 5.13/5.14 and McpCli 6.1 retain all separate holds.

Decision: 2026-12-31 — Open Backlog/11 for the matching release and require it before Backlog/10. EventStore 8.2.0 is a candidate only. No previous approval transfers. Keep the reader, preflight, execution, EventStore #455 and downstream holds in place.

## File List

The December 27 replan updates this story's release decision, hosted work table, and notes without modifying its built plan or any repository dependencies.

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) covers `47c6ba14` through `af1710e9`. All pointer changes in range belong to separate repository maintenance, CiCd deliveries, and release syncs through `v8.3.0`. These recorded targets authorize no dependency changes.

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

| Gitlink | Baseline | Recorded target |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `9b62c93c8df579ed61d963e6738237b73eca3f86` | `709344a401a184f6c8b7c22073cf72ec957b4886` |
| `references/Hexalith.Builds` | `b3f1e2a9c67a0c974a022697707aab8cfb7a3247` | `4abb324547789db4f304f0a56fda67b3f90f1866` |
| `references/Hexalith.CiCd` | `5107346211979715b81931f6533a0dddebf3dba5` | `e35be0d4a455a0e338b759aa7295623d631954ce` |
| `references/Hexalith.Commons` | `090c56b3c3c1ca9ae4702d04e9c2d95dc6417ded` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` |
| `references/Hexalith.EventStore` | `946688d8e2aa177e9117d54c9eef52fb5dbe836a` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` |
| `references/Hexalith.FrontComposer` | `40b22f640c287f15b719870c4c2c123a27ce37b7` | `c5452b1d325d2df32677649a430eb75595533c2b` |
| `references/Hexalith.McpCli` | `82e8ebfdc86d27f9f46ecbb121550d28263c77e0` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` |
| `references/Hexalith.Memories` | `83d50937d470028ebfa6896e2c9f1fe91d06957d` | `a276183a4dcd3d92202ba6265d991620ff904448` |
| `references/Hexalith.Platform` | `fa4daf9260dec90721a64889d56fa4e27bee9a60` | `576d6c5b7fe237a3176a74459b602c9fd758045d` |
| `references/Hexalith.PolymorphicSerializations` | `9687f6317386c2d12a268e8048d9e77da0b811f1` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` |

### Subsequent repository maintenance

The replan changes no dependencies. These separate deliveries extend the inventory to the planning baseline.

| Gitlink | At `af1710e9` | At `ecd9ccd5` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `4abb324547789db4f304f0a56fda67b3f90f1866` | `1d72b6423af72badf922eec5fa673f1051e550dd` |
| `references/Hexalith.CiCd` | `e35be0d4a455a0e338b759aa7295623d631954ce` | `46bd00d6f63725e1a44f13649f7eb2baa4cff30e` |
| `references/Hexalith.EventStore` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | `bc45a64fec0dfa7cf2330331adc5b58e789517df` |
| `references/Hexalith.FrontComposer` | `c5452b1d325d2df32677649a430eb75595533c2b` | `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` |
| `references/Hexalith.Memories` | `a276183a4dcd3d92202ba6265d991620ff904448` | `308dc8ab0a88e68e186660bd35fc0051d97fab59` |
| `references/Hexalith.Platform` | `576d6c5b7fe237a3176a74459b602c9fd758045d` | `699e58078831535134ff8c99ce4693928df799fd` |

Prior repository maintenance from `ecd9ccd5` to `25ce2e27` accounts for the following gitlinks. This replan changes no dependencies.

| Gitlink | At `ecd9ccd5` | At `25ce2e27` |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `709344a401a184f6c8b7c22073cf72ec957b4886` | `c405d17cc717c9633e54697952d82ebb6586fb74` |
| `references/Hexalith.CiCd` | `46bd00d6f63725e1a44f13649f7eb2baa4cff30e` | `028108d4b5b24325815420162b3bc9be4aa81ee4` |
| `references/Hexalith.Commons` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` | `3890587da30ff441c5e7110f227e447a06186fdd` |
| `references/Hexalith.EventStore` | `bc45a64fec0dfa7cf2330331adc5b58e789517df` | `73f7c664e8323be142acf45e5019de3c5e33e31b` |
| `references/Hexalith.FrontComposer` | `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` | `e2b038c8441cd9bb05641129e6ed50c62884ef17` |
| `references/Hexalith.McpCli` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` | `7409a8b5b95130b6cad9e9f80235da65495c8be8` |
| `references/Hexalith.Memories` | `308dc8ab0a88e68e186660bd35fc0051d97fab59` | `29f3715e0b50226860aee9042cc6d94f31338575` |
| `references/Hexalith.Platform` | `699e58078831535134ff8c99ce4693928df799fd` | `e8bc84d5d911145fe6a9a0ffd00d24b7906d6835` |
| `references/Hexalith.PolymorphicSerializations` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` | `b7b163f776512fe9fcb21869839f6fe239a51340` |

CiCd delivered Builds 6.27.1 separately in `fcf4c3ab`. The current checkout uses its EventStore 8.2.0 catalog.

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
