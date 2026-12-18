---
id: 1
type: story
title: Qualify Tenants delegated bootstrap for hosted Folders
baseline_commit: 47c6ba14c40ece15e0aa968c73eb772370e3bae9
context:
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - docs/quickstart.md
after: []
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

1. **Tenants Release, first action.** Take [main run 50375854534](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50375854534/job/155414475606) to Hexalith.CiCd for merge validation guidance. Stage 1 rejected the generated PR #90 merge header at `fde3d34450f3cda02516f186d109f3132ab4c137` with `subject-empty` and `type-empty`. Restore, build, tests and routes never ran. Validate the full resulting commit message with the pinned checker before the next merge. Require green hosted CI on the actual release SHA. Preserve history and every gate.
2. **Tenants integration maintainers.** [PR #90](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915) at `47338a3e9bfa3667cc58d701ad7508368e388e2a` passed the build and test job after authenticated Dapr callback changes. Its tree matches the merge. [Persisted](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419072003) passed [seven tests](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/artifacts/17261329643) but one process outlived the shutdown deadline. Resolve its lifetime. [REST](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419071935) and [catalog-owner](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419072083) failed Git transport during preparation. Both UI profiles were still running at 20:12 UTC. Require all five profiles on the release revision. The additional local denial tests through `47c6ba14` have no release evidence.
3. **Tenants Release with CiCd.** Confirm domain image publication before freezing source. The delivered profile sets `registry: false`. Release evaluation shows `EnableContainer=true` but an empty [publisher selector](https://github.com/Hexalith/Hexalith.Builds/blob/b3f1e2a9c67a0c974a022697707aab8cfb7a3247/Github/lib/release_build.py#L143) `HexalithPublishContainer`. Arrange supported publication or exact-source backfill. Return the evidence below from the central release process.
4. **Gateway Release and Tenants, with Jérôme Piquot for Folders.** In #455 explicitly confirm support for 7.1.0 with the published successor, or propose 7.2.0 with its own publication run and verified child digest. Obtain agreement before changing pins. Recheck the audited package closure and hosted proof for the chosen combination. [Folders 2.7.1](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.1) has no automatic approval to replace 2.7.0.

### Reply requested in #455

**Tenants Release → Gateway Release and Folders Operations.** Hold hosted dispatch. We will supply the successor version, Contracts and Server archive hashes, source SHA, CI and publication links, immutable Tenants Linux amd64 reference and redacted bootstrap receipt. Can Gateway maintainers support this exact release on the published 7.1.0 image? If 7.2.0 is required, please identify its image publication owner and provide the matching manifest and run. Record joint approval and fresh qualification before changing the Folders candidate.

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

Unknown: Which exact published Tenants and Gateway versions will the owners approve, and which publication run will deliver each Linux amd64 image?

Decision: 2026-12-18 — Keep this high-risk administrator authority check separate from the completed UI initiative. As an additional control, confirm verified removal denies the next global-only request while preserving independent tenant permissions. No authorization exceptions, dependency changes or McpCli implementation.
