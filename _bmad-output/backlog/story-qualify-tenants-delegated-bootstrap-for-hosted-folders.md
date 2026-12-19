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
refined: false
hitl: true
risk: high
---

# Qualify Tenants delegated bootstrap for hosted Folders

## Description

**Blocked before dispatch, 18 December 2026.** Tenants Release must demonstrate delegated bootstrap on published artifacts. Tenants, Gateway and Folders owners must agree on the exact releases in [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) before hosted Folders 5.13 can use them.

## Release decision

**No supported successor pair is established.** The [proposed combination](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7805806764) of Gateway 7.1.0, Tenants 8.1.3 and Folders 2.7.0 passed package restore but fails the proof contract. The [8.1.3 payload](https://github.com/Hexalith/Hexalith.Tenants/blob/793d805d7220fc0e40f8d4bedcd371bd480e9927/src/Hexalith.Tenants/Authorization/ProofPayload.cs) omits the signed `bound-stream-read` purpose [required by Gateway 7.1.0](https://github.com/Hexalith/Hexalith.EventStore/blob/dd6675c3b4fb612bd29273fde91205a95ca1d435/src/Hexalith.EventStore.Client/Gateway/BoundStreamReadProof.cs#L94-L98). The [Gateway 6.0.0 diagnostic](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7771792394) covers different artifacts.

| Published evidence | Finding |
| --- | --- |
| [Latest Tenants release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) | Both downloaded 8.1.3 packages identify source `793d805d7220fc0e40f8d4bedcd371bd480e9927`. These hashes identify only the rejected baseline. |
| [Hexalith.Tenants.Contracts 8.1.3](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/index.json) | Archive SHA-256 `45d27f13b1d229d2b6e1bdd8457170497660e6c6e5a2acaff4394f0ebb18597f` |
| [Hexalith.Tenants.Server 8.1.3](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/index.json) | Archive SHA-256 `313c4ed359fb46a104db13eec18baadaa01405df96b9f3e788f10a3e0a7d22a7` |
| [Gateway 7.1.0 owner receipt](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474) | Jérôme Piquot published source `dd6675c3b4fb612bd29273fde91205a95ca1d435`, Linux amd64 child `registry.hexalith.com/eventstore@sha256:63c149575698a4821cd7bc2890106c0d2e9a98935c5535d749b4e625a43a1d1b`. Publication is resolved. Successor compatibility remains unproved. |

The [SDK issuer fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558) replaces local signing with `BoundStreamReadProof.Issue`. The [bootstrap fix](https://github.com/Hexalith/Hexalith.Tenants/commit/4282f5b88c25252744caeee3c06bebb9be8603d5) issues a boolean development administrator claim and tests identity bindings. [Gateway alignment](https://github.com/Hexalith/Hexalith.Tenants/commit/608690695ed2b9c5c67705ce88fa21a48ec38c69) selects [7.2.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v7.2.0) at `946688d8e2aa177e9117d54c9eef52fb5dbe836a`. Its release lists no containers. The two feature changes since 8.1.3 suggest 8.2.0 under the [release rules](https://github.com/Hexalith/Hexalith.Builds/blob/b3f1e2a9c67a0c974a022697707aab8cfb7a3247/Github/lib/release_version.py#L42-L47). This forecast grants no release or compatibility approval.

The two Gateway revisions have identical `BoundStreamReadProof` and `BoundWorkloadCommandProof` source. Keep 7.1.0 as the first compatibility question. Shared proof code alone cannot establish runtime support. Independent registry checks with `skopeo inspect --raw docker://registry.hexalith.com/eventstore:7.2.0` and the same command for `eventstore:7.1.0` and `tenants:8.1.3` returned `authentication required`. Use the 7.1.0 owner receipt above.

## Blockers and handoff for EventStore #455

**18 December 2026, 22:44 UTC — Main failed.** [Run 50399478167](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167/job/155497907645) checked out `d33ea9a8dff7dbddda96925bb54eb88219d786ac`. The guard, Release build, unit tests and shared integration stage passed. The ordinary integration hook failed on a duplicate administrator grant. The earlier merge-header failure is superseded.

| Evidence | Ordinary integration | rest | persisted | anonymous-ui | authenticated-ui | catalog-owner |
| --- | --- | --- | --- | --- | --- | --- |
| [Main](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167) | 789 passed, 1 failed | Skipped | Skipped | Skipped | Skipped | Skipped |
| [PR #91](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515) | 790 passed | [Passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155489326656) | [Passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155489326604) | [Passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155489326706) | [Passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155489326599) | [Passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50391711515/job/155489326711) |

The PR job checked out merge revision `f86e8150e65087c03f16450fd1a3d88b18b48335`. Its Git tree matches main. The PR supplies diagnostic evidence only. No route ran on the failed push.

### Order of work

1. **Tenants integration maintainers** — Resolve the [intermittent 500 on a duplicate administrator grant](bug-duplicate-administrator-grant-intermittently-returns-500.md#implementation-prompt). Keep the 409 contract and every gate. Confirm the result on main.
2. **Tenants Release with Hexalith.CiCd** — Before source freeze, include the [domain host](../../src/Hexalith.Tenants/Hexalith.Tenants.csproj) in the normal release by setting its product-owned `HexalithPublishContainer` to `true`. Confirm evaluated inventory includes `tenants` for `linux-x64` and exactly the five approved packages. At the failed SHA, [Builds v6.22.0 discovery](https://github.com/Hexalith/Hexalith.Builds/blob/b3f1e2a9c67a0c974a022697707aab8cfb7a3247/Github/lib/release_build.py#L139-L179) selected five packages and zero images. `EnableContainer=true` enables SDK builds. The publisher selector is empty. The delivered `registry: false` governs [pull credentials in CI](https://github.com/Hexalith/Hexalith.Builds/blob/b3f1e2a9c67a0c974a022697707aab8cfb7a3247/Github/lib/ci_environment.py#L816-L822). Leave central configuration untouched.
3. **Tenants Release** — Require full green main CI, including all five profiles, on the final SHA. Use the central nightly release and verify the resulting public tag and package archives. If an immutable zero-image release already exists, request the [protected exact-source backfill](https://github.com/Hexalith/Hexalith.Builds/blob/b3f1e2a9c67a0c974a022697707aab8cfb7a3247/Github/lib/container_backfill.py#L72-L126) from CiCd. Tenants currently lacks its caller. Supply the actual version without `v`, release SHA, `src/Hexalith.Tenants/Hexalith.Tenants.csproj`, repository `tenants` and runtime `linux-x64`. Preserve the release and packages.
4. **Registry owner** — Link the publication run. Resolve the version tag with approved registry access, verify the index digest and select its Linux amd64 child. Pull by child digest, verify platform and OCI source, version and revision against the release and both nuspecs. Return the immutable child reference separately from the index. No successor digest is available yet.
5. **Gateway Release, Tenants and Jérôme Piquot for Folders** — Agree in [#455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) on the exact candidate before changing pins. Recheck the audited package closure and run the isolated delegated proof below against those published artifacts. Attach the redacted receipt before hosted 5.13 dispatch. [Folders 2.7.1](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.1) needs separate approval to replace 2.7.0.

### Reply prepared for EventStore #455

> **Tenants Release to Gateway Release, @jpiquot and Folders Operations — hold hosted 5.13.** [Tenants main CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50399478167) failed before the five route jobs. The [Tenants 8.1.3 payload](https://github.com/Hexalith/Hexalith.Tenants/blob/793d805d7220fc0e40f8d4bedcd371bd480e9927/src/Hexalith.Tenants/Authorization/ProofPayload.cs) lacks the [signed stream-read purpose](https://github.com/Hexalith/Hexalith.EventStore/blob/dd6675c3b4fb612bd29273fde91205a95ca1d435/src/Hexalith.EventStore.Client/Gateway/BoundStreamReadProof.cs#L94-L98). We have no qualified successor, verified successor image or delegated receipt yet.
>
> Gateway Release, can you support a Tenants successor built against SDK 7.2.0 on the [published Gateway 7.1.0 child](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474)? If 7.2.0 is required, please name its owner and link its exact-source publication, index and verified Linux amd64 child. Confirm the signed callback and delegated authority bindings for the agreed pair.
>
> Tenants Release will return the version, SHA, green CI, publication links, Contracts and Server archive hashes, verified child digest and dated redacted proof of completed bootstrap, current authority, scoped membership and denial controls. Please record joint approval against those exact artifacts.
>
> Folders Operations, confirm the matching receiver, workers and UI digests for 2.7.0 or identify the exact replacement. Link UI startup, the approved provider fixture, seeded locked workspace, ACL task and worker projection readiness. After approval, link hosted 5.13 and its durable readbacks here. Keep McpCli Story 6.1 blocked through hosted 5.13, enrollment-level 5.14, dependency review and release-bound approvals.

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
| REQ-01–03 | Restore published packages and pull by digest in an isolated hosted lane | Run URLs, UTC time, reviewer, exact versions, both package hashes, matching nuspec commits and OCI labels. Record `registry.hexalith.com/tenants` and Gateway child references separately from OCI indexes. All successor fields are pending. |
| REQ-04 | Fresh store, `Tenants:BootstrapGlobalAdminEnabled` and `Tenants:BootstrapBoundWorkloadEnabled` enabled, validated `sub` equal to `Tenants:BootstrapGlobalAdminUserId` and target, JSON boolean `global_admin=true`, `global-administrators:bootstrap` | One internal `BootstrapGlobalAdmin` at `platform:global-administrators`. Verify separate `tenants` workload assertion for `eventstore:command-submit`, exact signed command restricted to `global-administrators` and Dapr channel authentication. Match message and correlation to terminal `Completed`. |
| REQ-04 | Native `eventstore:stream-read` with paired RSA keys, caller `tenants`, domains limited to `tenants,global-administrators`, exact scope, purpose and freshness | Record successful authoritative stream verification and final metadata check. With `global-administrators:read`, scoped `GET /api/global-administrators` confirms the same subject on a current, non-degraded projection with one version across all pages before tenant creation. |
| REQ-05–06 | Mismatched actor, string administrator flag, unconfirmed membership on a global-only command or unauthenticated callback | Record refusal and unchanged durable state for the denied command. |
| REQ-04–06 | Missing or wrong stream-read purpose, unavailable authority or stale projection | Fail closed. A prior bootstrap may have persisted. Neither HTTP 202 nor an already-bootstrapped rejection establishes membership. Recover read-only with the original IDs without resubmitting bootstrap. |

Verify: Compare the release records to the hosted receipt and independently repeat the authorized membership read. Record comparison outcomes only. Omit credentials, keys, tokens, personal identifiers, raw metadata and cursors.

## Downstream holds

**Jérôme Piquot and Folders Operations** retain [hosted 5.13](https://github.com/Hexalith/Hexalith.Folders/blob/bad9a6eadd1f9620019db58db388e4ed965e9d49/docs/operations/mcpcli-folders-upstream-handoff.md#hosted-story-513-preflight-2026-12-18). Confirm receiver, workers, UI startup, registry access, signed callback profile, ACL task, projection readiness and approved locked provider fixture. Link the signed schema-v3 run, authorization before admission, replay/conflict/expiry checks, unchanged seeded state after agent/service denials and persisted human effects with exact file readback on both routes.

**Folders and McpCli owners** retain [Story 6.1 enrollment](https://github.com/Hexalith/Hexalith.McpCli/blob/82e8ebfdc86d27f9f46ecbb121550d28263c77e0/_bmad-output/initiative-mcpcli/tickets/epic-replace-and-retire-the-folders-cli-and-mcp-server/epic-replace-and-retire-the-folders-cli-and-mcp-server.md#story-61-owner-handoff) until hosted 5.13, enrollment-level 5.14, production and AppHost dependency review, and release-bound inventory, vector and companion-plan hash approvals pass.

## References

- [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) · [Bootstrap recovery](../../docs/production-auth-readiness.md#explicit-bootstrap-recovery) · [Membership verification](../../docs/quickstart.md#verify-configured-administrator-membership)

## Notes

Decision: 2026-12-18 — Resolve the duplicate-grant failure before accepting release CI. GitHub Releases and the Contracts and Server NuGet indexes still end at 8.1.3. Keep hosted dispatch and McpCli implementation blocked. No completed plan changes.

Unknown: Which exact published Tenants and Gateway versions will the owners approve, and which publication run will deliver each Linux amd64 image?

Decision: 2026-12-18 — Keep this high-risk administrator authority check separate from the completed UI initiative. As an additional control, confirm verified removal denies the next global-only request while preserving independent tenant permissions. No authorization exceptions, dependency changes or McpCli implementation.
