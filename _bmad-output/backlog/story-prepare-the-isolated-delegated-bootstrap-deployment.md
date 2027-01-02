---
id: 6
type: story
title: Prepare the isolated delegated bootstrap deployment
baseline_commit: c739087e214a8d58a4dbdfcf5df2241485eb7127
context:
  - _bmad-output/backlog/story-authorize-bound-bootstrap-without-dapr-replay.md
  - _bmad-output/backlog/story-authorize-bound-bootstrap-without-dapr-replay-plan.md
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - deploy/dapr/README.md
  - deploy/bootstrap/tenants/resiliency.yaml
  - deploy/bootstrap/eventstore/resiliency.yaml
  - deploy/source-authority-settings.example.json
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - docs/quickstart.md
after: [3, 5, 10]
refined: true
hitl: true
risk: high
---

# Prepare the isolated delegated bootstrap deployment

## Description

**Ready for isolated preflight (`Tenants v8.4.1` + `EventStore v8.2.2`; both bootstrap flags stay `false`).** All three prerequisites are closed `done`: [Backlog/3](story-authorize-bound-bootstrap-without-dapr-replay-plan.md#implementation-notes) supplied the tested deny-by-default Dapr receiver ACLs and caller-specific zero-retry Resiliency profiles; [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591) cleared immutable **`Hexalith.Tenants v8.4.1`** (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, EventStore SDK `8.2.2`) paired with **`Hexalith.EventStore v8.2.2`** (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) via owner clearance **`B10-H01`** ([run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)); and [Backlog/5](story-supply-the-matching-tenants-rest-reader-result.md#operations-acceptance--v841-b5-ops-01) passed disposable-fixture verification (`B5-H02`) and Operations acceptance (**`B5-OPS-01`**, `reader_handoff: approved`) for `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`.

Hosted Operations and Identity Operations execute this human-in-the-loop preflight to provision the isolated lane, enroll human and workload credentials, verify sidecar ACLs/channel auth/zero-retry policies on isolated controls, confirm pre-bootstrap `403` refusal through `tenants-api`, and record a redacted preflight receipt with both bootstrap flags disabled (`false`). [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md), [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455), Folders 5.13/5.14, and McpCli 6.1 remain held.

## Requirements

- **REQ-01 — Artifact digest binding:** WHEN provisioning the isolated lane, Hosted Operations shall match every running `linux/amd64` container (`tenants`, `tenants-api`, `eventstore`) by immutable digest to the cleared `B10-H01` hosted receipt and `B5-OPS-01` accepted reader.
- **REQ-02 — Fresh store with bootstrap disabled:** WHILE preparing the isolated lane, Hosted Operations shall keep both `Tenants:BootstrapGlobalAdminEnabled` and `Tenants:BootstrapBoundWorkloadEnabled` set to `false` on a single controlled `tenants` replica over a fresh empty global-administrator stream with zero startup submissions.
- **REQ-03 — Delegated bootstrap credential validation:** WHEN enrolling the delegated bootstrap subject, Identity Operations shall verify that the Production OIDC credential binds `sub` to `Tenants:BootstrapGlobalAdminUserId` with JSON boolean `global_admin=true`, `global-administrators:bootstrap`, and no reserved `system` tenant grant.
- **REQ-04 — Proof-fixture credential provisioning:** WHEN preparing qualification identities, Identity Operations shall enroll separate Production OIDC credentials for the UI-surface scoped reader (`global-administrators:read`, `eventstore:surface=ui`), the second administrator candidate, and the independent canonical-tenant permission fixture.
- **REQ-05 — Separated workload authority enrollment:** WHEN enrolling the `tenants` workload, Identity Operations shall separate the temporary `eventstore:command-submit` scope (`Authentication:BoundCommand:AllowedDomains:tenants=global-administrators`) from standing `eventstore:stream-read` (`Authentication:BoundStreamRead:AllowedDomains:tenants=tenants,global-administrators`) using paired RSA keys for audience `eventstore`.
- **REQ-06 — Sidecar ACL, channel, and zero-retry policy verification:** WHILE both bootstrap flags remain `false`, Hosted Operations shall verify effective physical app IDs (`tenants`, `eventstore`, `tenants-api`), issued mTLS trust domain and namespace, deny-by-default receiver ACLs, application-channel authentication, signed `/process` callbacks, Tenants self-probe `GET /alive`, caller zero-retry Resiliency bindings, receiver delivery counting, and private event `2008` log capture on isolated controls away from the proof store.
- **REQ-07 — Pre-bootstrap REST reader refusal check:** WHILE the proof store remains unbootstrapped, Hosted Operations shall confirm that scoped `GET /api/global-administrators` (`global-administrators:read`, `eventstore:surface=ui`, `X-Hexalith-Scope: platform:global-administrators`) reaches the deployed `tenants-api` reader over a healthy schema-v3 route catalog and returns an explicit `403` authorization refusal with zero roster data rather than `404` or `503`.
- **REQ-08 — Fail-closed execution handoff:** IF any preflight check fails, drifts from the cleared `Tenants v8.4.1` + `EventStore v8.2.2` cohort, or lacks redacted evidence, THEN Hosted Operations shall withhold the execution handoff to Backlog/7.
- **REQ-09 — Redacted preflight receipt:** WHEN all preflight checks pass, Hosted Operations shall record a redacted preflight receipt binding verified digests, Production OIDC and Dapr versions, control outcomes, and zero bootstrap submissions without enabling either bootstrap flag.

## Invariants & Boundaries

- Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false` throughout preflight; prevent automatic restarts with bootstrap enabled; reserve enabling both flags and the sole live bootstrap attempt for [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) under separate release-owner execution approval.
- Deploy only the unmodified `linux/amd64` containers cleared by `B10-H01` and `B5-OPS-01`: `registry.hexalith.com/tenants@sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171` (index `sha256:42764ad5...`), `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (index `sha256:8055b3ad...`, `ServiceDefaults.dll` `ed4fa88d...`), and `registry.hexalith.com/eventstore@sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` (index `sha256:2a04dc07...`).
- Enforce Production OIDC startup settings (`Authority` HTTPS, exact `Issuer`/`Audience`, explicit asymmetric `AllowedAlgorithms:0`, `RequireHttpsMetadata=true`, empty/unset `SigningKey` including `EventStore:Authentication:SigningKey` and `Jwt:SigningKey` on `tenants-api`, final HTTPS `EventStore:Authentication:TokenEndpoint` with no redirects), `EventStore:DataProtection:PersistToStateStore=true`, `EventStore:RateLimiting:QueueLimit=64`, and `EventStore:DomainServices:InvocationTimeoutSeconds=45`.
- Never reset shared state or run synthetic/negative transport controls against the dedicated proof store.
- Preserve [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) blocked and unrefined and preserve all downstream holds ([EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) receipt, Folders 5.13/5.14 plus separate EventStore `8.2.2`-aligned Folders qualification, and McpCli 6.1).
- Redact every committed record: exclude credentials, keys, secrets, tokens, personal or attempt identifiers, raw payloads, EventStore metadata, ETags, and cursors. Make zero code, package, CI/CD, or submodule changes.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-01 | Deployed `tenants`, `tenants-api`, and `eventstore` containers on isolated network | Every running `linux/amd64` digest, parent index, OCI source/version/revision, and `tenants-api` `ServiceDefaults.dll` (`ed4fa88d...`) matches `B10-H01` ([artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)) and `B5-OPS-01` | Runtime digest inspection compared against Backlog/10 and Backlog/5 receipts |
| REQ-02 | Fresh dedicated `statestore` (`eventstore`, `tenants`, `eventstore-admin`), single `tenants` replica, restart policy guarding bootstrap | `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, empty `system/global-administrators/global-administrators` history, Tenants startup logs event `2007` (disabled), zero event `2008` dispatches | Effective config inspection, fresh-store read, and startup log check |
| REQ-03 | Trusted Production OIDC `Authority`, `Issuer`, `Audience`, `AllowedAlgorithms:0`, `RequireHttpsMetadata=true`, secret-provider bootstrap credential, optional HTTPS `TokenEndpoint` | Startup OIDC validation succeeds with empty `SigningKey`; validated token `sub` equals `Tenants:BootstrapGlobalAdminUserId` and bootstrap target, carries JSON boolean `global_admin=true` and `global-administrators:bootstrap`, and omits `eventstore:tenant=system` | Startup validation log and local trusted token-claim check without logging tokens |
| REQ-04 | Separate IdP test enrollments for Backlog/7 | Distinct Production OIDC credentials exist for the scoped reader (`global-administrators:read`, `eventstore:surface=ui`), second administrator candidate, and independent canonical-tenant fixture (no `system` tenant grant) | Local trusted claim verification for each credential |
| REQ-05 | Workload `tenants`, audience `eventstore`, paired RSA PKCS#8/SPKI keys, `deploy/source-authority-settings.example.json` | Separate client-credentials acquisitions yield single-operation `eventstore:command-submit` (`AllowedDomains:tenants=global-administrators`) and `eventstore:stream-read` (`AllowedDomains:tenants=tenants,global-administrators`) with `DaprInternal:AllowedCallers=["tenants"]` and exact proof bindings; neither assertion carries both operations | Separate token inspection and effective Gateway host-config check |
| REQ-06 | Deployed sidecars with `accesscontrol.{tenants,eventstore,tenants-api}.yaml` and caller-specific `deploy/bootstrap/{tenants,eventstore}/resiliency.yaml` plus `deploy/dapr/resiliency.yaml` on `tenants-api`; isolated synthetic controls away from proof store | Physical app IDs match `tenants`/`eventstore`/`tenants-api` (`Tenants:EventStoreAppId=eventstore`, `system\|global-administrators\|v1` -> `tenants`/`process`); mTLS trust domain and namespace match issued SPIFFE identity; deny-by-default ACLs, channel auth, signed `/process` callbacks, Tenants self-probe `GET /alive`, zero-retry caller targets (`apps.eventstore` 55s, `apps.tenants` 50s, `apps.tenants-api` 60s), no replay on either hop, receiver counting, and private event `2008` log capture all pass | Sidecar metadata/config inspection and isolated synthetic control run |
| REQ-07 | Deployed `tenants-api@sha256:2dcc86bd...` with committed schema-v3 route catalog (`/ready` HTTP `200`) and unbootstrapped proof store; scoped reader token (`global-administrators:read`, `eventstore:surface=ui`, `X-Hexalith-Scope: platform:global-administrators`) | `GET /api/global-administrators` reaches `tenants-api` and returns HTTP `403` authorization refusal with zero roster data (distinct from missing route `404` or unavailable service/catalog `503`) | Live read-only HTTP check against deployed `tenants-api` |
| REQ-08–09 | Completed preflight run, digest/config comparisons, Dapr runtime versions, UTC timestamp, reviewer, zero bootstrap submission count | Any missing, failed, or drifted check keeps execution handoff withheld; passing run records a redacted preflight receipt with zero sensitive data and both bootstrap flags still `false` | Independent reviewer inspection of redacted preflight receipt and gitlink validation |

Verify: Confirm against the deployed unbootstrapped lane that `tenants-api@sha256:2dcc86bd...` reports `/ready` HTTP `200` and returns an explicit `403` authorization refusal (not `404` or `503`) with zero roster data for scoped `GET /api/global-administrators`, while `tenants` logs event `2007` and `0` event `2008` submissions. Record the redacted preflight run link, UTC time, reviewer, Dapr versions, and comparison outcomes in `-result.md`, leaving both bootstrap flags `false` and reserving the sole live attempt for [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md).

## References

- Prerequisites — [Backlog/3, bound bootstrap Dapr controls](story-authorize-bound-bootstrap-without-dapr-replay-plan.md#implementation-notes) · [Backlog/10, `B10-H01` artifact clearance](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591) · [Backlog/5, `B5-OPS-01` reader acceptance](story-supply-the-matching-tenants-rest-reader-result.md#operations-acceptance--v841-b5-ops-01)
- Qualification — [Backlog/1, verification matrix](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#verification) and [unverified deployment settings](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Deployment — [Production mode and isolated bound bootstrap](../../deploy/dapr/README.md#isolated-bound-bootstrap) · [Tenants zero-retry profile](../../deploy/bootstrap/tenants/resiliency.yaml) · [EventStore zero-retry profile](../../deploy/bootstrap/eventstore/resiliency.yaml) · [Source-authority settings](../../deploy/source-authority-settings.example.json)
- Identity & Verification — [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) · [Production auth readiness](../../docs/production-auth-readiness.md#global-administrator-bootstrap-credential) · [Quickstart scoped reader tokens](../../docs/quickstart.md#get-an-access-token)

## Notes

Decision: 2026-12-27 — Repointed prerequisites from `[3, 4, 5]` to `[3, 5, 9]` after the owner superseded Option B1 with **`Tenants 8.3.0` + `EventStore 8.1.0`** (qualifying Tenants and Gateway first, with Folders verified once an EventStore `8.1.0` Folders release lands).

High risk because startup can persist administrator authority. Independently confirm the negative fixtures cannot write to the proof store. Board status alone never replaces prerequisite receipts.

Decision: 2026-12-28 — Replace the historical Backlog/9 dependency with Backlog/10. Require fresh clearance and a passing reader handoff before deployment. Review status alone cannot lift this hold.

Decision: 2027-01-02 — Unblocked and refined Backlog/6 (`refined: true`, `status: draft`, ready to start) for the cleared **`Hexalith.Tenants v8.4.1`** (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`) + **`Hexalith.EventStore v8.2.2`** (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) cohort after all three prerequisites closed `done`: Backlog/3 (`done`), Backlog/10 (`B10-H01`, [run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)), and Backlog/5 (`B5-H02` fixture verification + `B5-OPS-01` Operations acceptance lifting `reader_handoff` to `approved` for `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`). Apply Backlog/3's tested Dapr templates and [deploy/source-authority-settings.example.json](../../deploy/source-authority-settings.example.json) to the cleared `v8.4.1` + `8.2.2` cohort (the historical "Option B1" label in [deploy/dapr/README.md](../../deploy/dapr/README.md#isolated-bound-bootstrap) does not override the `B10-H01` digest set). Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false` throughout preflight, preserve [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md)'s block and unrefined status, and preserve all downstream holds ([EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455), Folders 5.13/5.14, and McpCli 6.1).

## File List

The December 27 replan repoints this story to Backlog/9 (`Tenants 8.3.0` + `EventStore 8.1.0`) and normalizes its rebased baseline (`c739087e`, replacing pre-rebase `d59aff5a`) without modifying repository dependencies.

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) covers `c739087e` through `af1710e9`. All pointer changes in range belong to separate repository maintenance, CiCd deliveries, and release syncs through `v8.3.0`. These recorded targets authorize no dependency changes.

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
| `references/Hexalith.AI.Tools` | `22a9db454b9b6e3a31a4ead2194ac1ce960de731` | `709344a401a184f6c8b7c22073cf72ec957b4886` |
| `references/Hexalith.Builds` | `651ce6b45ea853d3d03bb09c785396b861e60b2d` | `4abb324547789db4f304f0a56fda67b3f90f1866` |
| `references/Hexalith.CiCd` | `3d6b34372186124ef1e0e25d86c622ec2e2c80c8` | `e35be0d4a455a0e338b759aa7295623d631954ce` |
| `references/Hexalith.Commons` | `d4ff44cbd889c142732f8161f2f98ea618b2d1f3` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` |
| `references/Hexalith.EventStore` | `713f7c77071133f39b4246d3fc15b7ec63d9880f` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` |
| `references/Hexalith.FrontComposer` | `74105034a02ee125c3ad18a2947767c95717823b` | `c5452b1d325d2df32677649a430eb75595533c2b` |
| `references/Hexalith.McpCli` | `b2962ecae7691a0275bda1a092b980ae600384bd` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` |
| `references/Hexalith.Memories` | `f9cdd3fdd33796254aae4853b7e9429a16bb5829` | `a276183a4dcd3d92202ba6265d991620ff904448` |
| `references/Hexalith.Platform` | `da8857b8c19e0cd40f6c3b9e40ac9b80fd186703` | `576d6c5b7fe237a3176a74459b602c9fd758045d` |
| `references/Hexalith.PolymorphicSerializations` | `42d990413c128f735d73cbffa4382d7a8a617d03` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` |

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

### Subsequent repository maintenance through `425f6d1a`

This refinement changes no dependencies. Separate repository maintenance, CiCd deliveries, and the `425f6d1a` non-pinned submodule sync extend the inventory from `ecd9ccd5` to current `main` (`425f6d1a`), keeping `references/Hexalith.Builds` at `v6.28.1` (`53d21932`) and `references/Hexalith.EventStore` at `v8.2.2` (`8661a6bb`).

| Gitlink | At `ecd9ccd5` | At `425f6d1a` |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `709344a401a184f6c8b7c22073cf72ec957b4886` | `f133fbbb8c3b1467ec6addb23c977284c4e47fea` |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `53d21932f6253cf6ce6c85e779bed23add91091d` |
| `references/Hexalith.CiCd` | `46bd00d6f63725e1a44f13649f7eb2baa4cff30e` | `dfc3c571962978d931941543751da7069167bb5e` |
| `references/Hexalith.Commons` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` | `5b85e3d7f7058a20a8ecb1ab5cdd79ae066faa4b` |
| `references/Hexalith.EventStore` | `bc45a64fec0dfa7cf2330331adc5b58e789517df` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `references/Hexalith.FrontComposer` | `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` | `dec50e3b3a7e38a3855bfa5e65584552f5c7aa90` |
| `references/Hexalith.McpCli` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` | `f031186f5d0d8ebbb24d4b50b81fcb99c3f2701b` |
| `references/Hexalith.Memories` | `308dc8ab0a88e68e186660bd35fc0051d97fab59` | `b5a8548e486399bd58efdb18177dcf0a8f97443c` |
| `references/Hexalith.Platform` | `699e58078831535134ff8c99ce4693928df799fd` | `4f54bc9b4f61267154c8bcd17875194ef3d3cdd9` |
| `references/Hexalith.PolymorphicSerializations` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` | `2d74cc1a934e916cc8a86fa8e60602d37d7bae06` |
