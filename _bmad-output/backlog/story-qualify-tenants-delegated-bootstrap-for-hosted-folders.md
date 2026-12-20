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

**Hosted qualification withheld, 20 December 2026.** The [completed local diagnostic](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes) stopped before startup. All five fresh pulls required authentication, four cached images matched and Gateway was absent. The matching REST reader, effective route and retry policies, isolated store and enrolled identities remain unverified. No bootstrap was submitted and no live event 2008 handles exist. The board's review state describes the local work only.

## Release decision

**Approved qualification combination (Option B1, recorded in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445)): `Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`.** All REQ-01–03 package hashes and `linux/amd64` container child digests are verified by pull and OCI label inspection. These are prior owner receipts. Repeat the comparisons on the isolated runner. Only a passing hosted proof and its redacted receipt in `#455` satisfy the Tenants gate. The earlier [proposed combination](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7805806764) of Gateway 7.1.0, Tenants 8.1.3 and Folders 2.7.0 remains rejected because the [8.1.3 payload](https://github.com/Hexalith/Hexalith.Tenants/blob/793d805d7220fc0e40f8d4bedcd371bd480e9927/src/Hexalith.Tenants/Authorization/ProofPayload.cs) omits the signed `bound-stream-read` purpose [required by Gateway 7.1.0](https://github.com/Hexalith/Hexalith.EventStore/blob/dd6675c3b4fb612bd29273fde91205a95ca1d435/src/Hexalith.EventStore.Client/Gateway/BoundStreamReadProof.cs#L94-L98); the [Gateway 6.0.0 diagnostic](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7771792394) covers different artifacts.

| Published evidence | Finding |
| --- | --- |
| [Tenants release `v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) | Published `2026-12-19T18:16:59Z` from [`8e5b12d4081e4c1ce9695d299fd028054745fcda`](https://github.com/Hexalith/Hexalith.Tenants/commit/8e5b12d4081e4c1ce9695d299fd028054745fcda) via [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) (`publish` job [`155888377148`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148), audited payload artifact `17319498101` `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`) after green exact-SHA [Main CI `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675). Ships all 5 approved NuGet packages (`Aspire`, `Client`, `Contracts`, `Server`, `Testing`) and `tenants` container. |
| [Hexalith.Tenants.Contracts 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/index.json) | Archive SHA-256 `11f7f79b4caca09a65f98b7a305fb399f53a07d934ca9f8f846f227354276a69`; nuspec commit `8e5b12d4081e4c1ce9695d299fd028054745fcda`; depends on `Hexalith.EventStore.Contracts` `7.2.0`. |
| [Hexalith.Tenants.Server 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/index.json) | Archive SHA-256 `a4874c1064ac9efb19303eaf515583d223ddff817688c6c802f93374017d791a`; nuspec commit `8e5b12d4081e4c1ce9695d299fd028054745fcda`; depends on `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `7.2.0`. |
| `registry.hexalith.com/tenants:8.2.0` | Verified `2026-12-19` by digest pull: OCI index `sha256:746dccadbb1897798b7b51f8e899827bceed1b455a35c4f7418dbc304941a182`; immutable `linux/amd64` child `registry.hexalith.com/tenants@sha256:7e1255eb85cdd245079928a03683fce7acf3f302f36be6e57a8533d85e356a4a`. Verified OCI labels: `source=https://github.com/Hexalith/Hexalith.Tenants`, `version=8.2.0`, `revision=8e5b12d4081e4c1ce9695d299fd028054745fcda`, `created=2026-12-19T16:36:14Z`, base `mcr.microsoft.com/dotnet/aspnet:11.0-alpine`. |
| [Gateway 7.1.0 owner receipt](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474) | Jérôme Piquot published source `dd6675c3b4fb612bd29273fde91205a95ca1d435`, immutable `linux/amd64` child `registry.hexalith.com/eventstore@sha256:63c149575698a4821cd7bc2890106c0d2e9a98935c5535d749b4e625a43a1d1b` (live manifest verified `2026-12-19`). Zero `src/` diff vs `7.2.0` in `BoundStreamReadProof`, `BoundWorkloadCommandProof`, `Authorization`, or `ServiceDefaults`. |
| [Folders release `v2.7.1`](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.1) | Published `2026-12-18T08:50:52Z` from `75342a54011f8f8ba99233d3da3db410c17a18c5` (Release run `50255485042`); `Hexalith.Folders` & `Hexalith.Folders.Contracts` `2.7.1` pin directly to `Hexalith.EventStore` `7.1.0`. Verified `linux/amd64` children (all labels `source=https://github.com/Hexalith/Hexalith.Folders`, `version=2.7.1`, `revision=75342a54011f8f8ba99233d3da3db410c17a18c5`, `created=2026-12-18T08:37:17Z`): `hexalith-folders-server@sha256:4e14e00d1ce08c589ef3bbbb06b48fbdccf03d0f37562657c6473385eaa41170` (index `sha256:5dd2b5b2...`), `hexalith-folders-ui@sha256:6a846c417c0e61f51b9daba3c708bd76199a30e1736fc448877f541886cf2848` (index `sha256:879d7c1d...`), `hexalith-folders-workers@sha256:1b8a19cefdaceb5b5d929df20aa7cec27cd8ddb0ea784e48cbcc05b032a54291` (index `sha256:ce641dee...`). |
| [Rejected Tenants `v8.1.3` baseline](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) | Source `793d805d7220fc0e40f8d4bedcd371bd480e9927`; Contracts SHA-256 `45d27f13b1d229d2b6e1bdd8457170497660e6c6e5a2acaff4394f0ebb18597f`; Server SHA-256 `313c4ed359fb46a104db13eec18baadaa01405df96b9f3e788f10a3e0a7d22a7`. Rejected for omitting signed `bound-stream-read` purpose. |

Tenants `v8.2.0` (`8e5b12d4`) includes the [SDK issuer fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558) (`BoundStreamReadProof.Issue`), the [bootstrap fix](https://github.com/Hexalith/Hexalith.Tenants/commit/4282f5b88c25252744caeee3c06bebb9be8603d5) (boolean development administrator claim and identity bindings), [Gateway 7.2.0 alignment](https://github.com/Hexalith/Hexalith.Tenants/commit/608690695ed2b9c5c67705ce88fa21a48ec38c69) and [host source match](https://github.com/Hexalith/Hexalith.Tenants/commit/8e5b12d4081e4c1ce9695d299fd028054745fcda), [domain-host container enrollment](https://github.com/Hexalith/Hexalith.Tenants/commit/3508e4a09c2851b500292c4529772c2e8635ee43) (`HexalithPublishContainer=true`), and [release CodeQL fixes](https://github.com/Hexalith/Hexalith.Tenants/commit/261d1143d69d8e4283b78116f0f5207ac0921165). EventStore [7.2.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.2.0), [7.3.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.3.0), and [7.4.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.4.0) (`713f7c77`, run `50512611575`) all published zero containers and left `AllowsRequestDiagnostic` unpatched; remediation is tracked asynchronously on EventStore while Option B1 proceeds on verified published images.

## Handoff and execution status for EventStore #455

**19 December 2026 — Option B1 artifact receipts and joint risk acceptance posted in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445).** [PR #94](https://github.com/Hexalith/Hexalith.Tenants/pull/94) (`4badf959872d07b1d6fb83f4091bdaa7ca5baec6`) closed [duplicate administrator grant 500](bug-duplicate-administrator-grant-intermittently-returns-500.md#notes) under BUG-06 with zero Tenants production changes, proving the external cold-start `Hexalith.EventStore.ServiceDefaults` `Extensions.AllowsRequestDiagnostic` logging race with `MediatR` `15.0.0` `CheckLicense` (reproducer and thread-safe control recorded in [the investigation plan](bug-duplicate-administrator-grant-intermittently-returns-500-plan.md#redacted-reproducer-for-hexalitheventstore); tracked asynchronously on EventStore).

- **Tenants `v8.2.0` exact-SHA CI, publication, and digest status:** [Main CI `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) passed on `8e5b12d4081e4c1ce9695d299fd028054745fcda` across `ci / Build and tests` and all five cold profiles (`rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`). [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) published [`v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) with all five approved NuGet packages and `registry.hexalith.com/tenants:8.2.0`, whose `linux/amd64` child (`sha256:7e1255eb...`) and OCI labels were verified by digest pull on `2026-12-19` alongside `Gateway 7.1.0` (`sha256:63c14957...`) and all three `Folders 2.7.1` `linux/amd64` children.

| Evidence | Ordinary integration & build | rest | persisted | anonymous-ui | authenticated-ui | catalog-owner |
| --- | --- | --- | --- | --- | --- | --- |
| [Main `50399478167`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167) (`d33ea9a8`, reproducer evidence) | 789 passed, 1 failed (`AllowsRequestDiagnostic` race) | Skipped | Skipped | Skipped | Skipped | Skipped |
| [Main `50469675291`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50469675291) (`261d1143`, post-CodeQL & container opt-in) | Passed | Passed | Passed | Passed | Passed | Passed |
| [Main `50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) (`8e5b12d4`, published `v8.2.0` SHA) | Passed | Passed | Passed | Passed | Passed | Passed |
| [Release `50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) (`8e5b12d4`, `v8.2.0` publish) | Passed (5 NuGet packages + `tenants:8.2.0` child `sha256:7e1255eb...` verified; CodeQL & nightly hook green) | — | — | — | — | — |

### Hosted qualification work

Decision: 2026-12-20 — Source the reader in Backlog/8 before testing it in Backlog/5. Deployment still requires the three receipts from Backlog/3, Backlog/4 and Backlog/5.

| Story | Accountable owner | Required handoff |
| --- | --- | --- |
| [3 · Bound bootstrap without Dapr replay](story-authorize-bound-bootstrap-without-dapr-replay.md) | Tenants implementation | Tested receiver authorization, readiness, command domain and receiver counts under failure. Can start locally. |
| [4 · Fresh artifact verification](story-verify-option-b1-artifacts-in-the-hosted-lane.md) | Registry and Release Operations | Authenticated runner, exact package closure and five fresh child pulls with matching OCI labels. |
| [8 · Immutable API artifact](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) | Registry Operations and Tenants Release | Check for an existing match first. Supply approved `tenants-api` 8.2.0 provenance. Any new publication requires separate authorization. |
| [5 · Matching REST reader](story-supply-the-matching-tenants-rest-reader.md) | Tenants Release and Tenants contract verification | After 8, verify the approved bytes and scoped GET behavior on a separate fixture. |
| [6 · Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md) | Hosted Operations and identity administrators | After 3–5, attest fresh store, deployed artifacts, enrolled identities, keys, channels, callbacks and effective policies with bootstrap disabled. |
| [7 · Hosted authority proof and receipt](story-prove-hosted-delegated-authority-and-record-the-receipt.md) | Tenants operator, independent reviewer and authorized release owner | After 6, run REQ-04–06 including verified removal and independent tenant access. Return the dated redacted [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) comment permalink for review. |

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
| REQ-01–03 | Restore published packages and pull by digest in an isolated hosted lane | Run URLs, UTC time, reviewer, exact versions, both package hashes, matching nuspec commits and OCI labels for **Option B1 (`Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`)**. All artifact receipts (Tenants `8.2.0` CI `50507449675`, Release `50511871804`, Contracts `11f7f79b...`, Server `a4874c10...`, `tenants:8.2.0` child `sha256:7e1255eb...` + index `sha256:746dccad...`; Gateway `7.1.0` child `sha256:63c14957...`; Folders `2.7.1` server/UI/workers children + OCI labels) are verified and posted in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445); isolated restore/pull lane run and REQ-04–06 proof receipt remain to execute. |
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

- [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) · [Bootstrap recovery](../../docs/production-auth-readiness.md#explicit-bootstrap-recovery) · [Membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)
- External root cause (BUG-06) — [Duplicate administrator grant 500](bug-duplicate-administrator-grant-intermittently-returns-500.md#notes) · [Redacted EventStore ServiceDefaults reproducer](bug-duplicate-administrator-grant-intermittently-returns-500-plan.md#redacted-reproducer-for-hexalitheventstore)

## Notes

Decision: 2026-12-18 — Resolve the duplicate-grant failure before accepting release CI. GitHub Releases and the Contracts and Server NuGet indexes still end at 8.1.3. Keep hosted dispatch and McpCli implementation blocked. No completed plan changes.

Decision: 2026-12-18 — Keep this high-risk administrator authority check separate from the completed UI initiative. As an additional control, confirm verified removal denies the next global-only request while preserving independent tenant permissions. No authorization exceptions, dependency changes or McpCli implementation.

Decision: 2026-12-19 — Accepted and closed [backlog/2](bug-duplicate-administrator-grant-intermittently-returns-500.md) under BUG-06 after [PR #94](https://github.com/Hexalith/Hexalith.Tenants/pull/94) (`4badf959`) proved the external `Hexalith.EventStore.ServiceDefaults` `AllowsRequestDiagnostic` logging race with `MediatR` `15.0.0` `CheckLicense`; domain-host container enrollment (`HexalithPublishContainer=true`) is already merged at [3508e4a0](https://github.com/Hexalith/Hexalith.Tenants/commit/3508e4a09c2851b500292c4529772c2e8635ee43). Replanned this story's blocker, order of work and EventStore `#455` handoff around the redacted reproducer and exact unblock gates (EventStore fix or explicit joint risk/version decision, green final-SHA main CI, nightly release with verified package hashes and `linux/amd64` container child digests, and redacted delegated proof receipt). Keep hosted Folders 5.13 and McpCli Story 6.1 blocked.

Decision: 2026-12-19 — Replanned `backlog/1` after Tenants [`v8.2.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (`8e5b12d4`) published with green exact-SHA CI ([`50507449675`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675)), green Release ([`50511871804`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804)), all five NuGet packages (`Contracts` SHA-256 `11f7f79b4caca09a65f98b7a305fb399f53a07d934ca9f8f846f227354276a69`, `Server` SHA-256 `a4874c1064ac9efb19303eaf515583d223ddff817688c6c802f93374017d791a`, both pinned to EventStore SDK `7.2.0`) and the `tenants` container, while EventStore `#455` still has no triage or compatibility reply and EventStore [`v7.4.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.4.0) (`713f7c77`) still ships zero containers and no `AllowsRequestDiagnostic` fix. Updated the candidate evidence, order of work, blocked status and prepared `#455` handoff comment to reflect `v8.2.0`; keep hosted Folders 5.13 and McpCli Story 6.1 blocked. No completed initiative or `backlog/2` files were modified.

Decision: 2026-12-19 — Adopted **Option B1 (`Tenants 8.2.0` + verified `Gateway 7.1.0` child + `Folders 2.7.1`)** as the target qualification combination after verifying zero `src/` diff between EventStore `7.1.0` and `7.2.0` in `BoundStreamReadProof`, `BoundWorkloadCommandProof`, `Authorization`, and `ServiceDefaults` and verifying `Hexalith.Folders` / `Hexalith.Folders.Contracts` `2.7.1` pin directly to `Hexalith.EventStore` `7.1.0`. Propose explicit joint risk acceptance in `#455` for the fail-closed cold-start `AllowsRequestDiagnostic` logging race while EventStore fixes `ServiceDefaults` and container publishing asynchronously. Keep `backlog/1` as one standalone high-risk story with `REQ-01`–`REQ-06` and the verified-removal control unchanged; collect the authenticated `tenants:8.2.0` `linux/amd64` child digest first, then post one complete `#455` handoff.

Decision: 2026-12-19 — Verified by authenticated digest pull and OCI label inspection `registry.hexalith.com/tenants:8.2.0` (index `sha256:746dccad...`, `linux/amd64` child `sha256:7e1255eb...`, `version=8.2.0`, `revision=8e5b12d4081e4c1ce9695d299fd028054745fcda`), live `Gateway 7.1.0` child (`sha256:63c14957...`), and all three `Folders 2.7.1` `linux/amd64` children (`server` `sha256:4e14e00d...`, `ui` `sha256:6a846c41...`, `workers` `sha256:1b8a19ce...`, all `version=2.7.1`, `revision=75342a54011f8f8ba99233d3da3db410c17a18c5`), and posted the complete Option B1 owner approval and artifact receipt in [`#455#issuecomment-7873118445`](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445). Cleared the open unknown, unblocked `backlog/1`, and marked it refined and ready for isolated delegated bootstrap proof execution; hosted Folders 5.13 and McpCli Story 6.1 remain held until the proof receipt lands.

Decision: 2026-12-20 — Split the remaining work after local preflight stopped. Start the approved Dapr implementation independently of registry access and reader sourcing. Keep the completed diagnostic plan and closed duplicate-grant investigation unchanged. Preserve Tenants 8.2.0 with EventStore SDK 7.2.0, Gateway 7.1.0 and Folders 2.7.1 unless owners explicitly supersede Option B1 and reverify the replacement. The 7.4.0 alignment on main does not change this decision.
