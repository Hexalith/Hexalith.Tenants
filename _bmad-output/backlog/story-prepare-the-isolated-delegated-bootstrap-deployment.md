---
id: 6
type: story
title: Prepare the isolated delegated bootstrap deployment
baseline_commit: c739087e214a8d58a4dbdfcf5df2241485eb7127
context:
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - deploy/dapr/README.md
  - deploy/source-authority-settings.example.json
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
after: [3, 5, 10]
refined: false
hitl: true
risk: high
---

# Prepare the isolated delegated bootstrap deployment

## Description

**Blocked.** Hosted Operations and identity administrators need the [tested Dapr policy](story-authorize-bound-bootstrap-without-dapr-replay.md), [fresh artifact clearance](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md) and [accepted REST reader](story-supply-the-matching-tenants-rest-reader.md) for the same deployment. Preflight keeps both bootstrap flags off.

## Requirements

- **REQ-01** WHEN provisioning the isolated lane, Operations shall verify every selected artifact against its approved immutable reference.
- **REQ-02** WHILE preparing the fresh store, Operations shall keep automatic bootstrap disabled.
- **REQ-03** WHEN enrolling the delegated subject, Identity Operations shall validate the human credential against the configured bootstrap target.
- **REQ-04** WHEN enrolling workloads, Identity Operations shall separate command submission from native stream-read authority.
- **REQ-05** WHILE bootstrap remains disabled, Operations shall verify effective channel authentication and delivery policies on the deployed sidecars.
- **REQ-06** IF any preflight check lacks evidence, THEN Operations shall withhold the execution handoff.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–02 | Three prerequisite receipts, isolated network, fresh dedicated store and disposable negative fixtures | Match runtime artifacts by digest to Backlog/10, including the identical `tenants-api` child accepted by Operations in Backlog/5. Confirm empty bootstrap history, no startup dispatch, one controlled submitter and no automatic restart with bootstrap enabled. Never reset shared state. |
| REQ-03 | Trusted issuer, audience, endpoint and lifetime, secret-provider credentials | Validated `sub` equals `Tenants:BootstrapGlobalAdminUserId` and command target. Check JSON boolean `global_admin=true` and `global-administrators:bootstrap`. Provision the scoped reader, second administrator candidate and independent tenant permission fixture. |
| REQ-04 | Workload `tenants`, audience `eventstore`, paired RSA keys | Verify separate `eventstore:command-submit` and `eventstore:stream-read` assertions, exact proof bindings, command domain only `global-administrators` and read domains only `tenants,global-administrators`. |
| REQ-05–06 | Effective configuration, read-only readiness and synthetic transport controls away from the fresh store | Check actual app IDs, mTLS identity, namespace, receiver ACLs, application-channel authentication, signed callbacks, self-probe, REST reachability and no replay on either hop. Confirm receiver counting and private event 2008 capture are available. |

Verify: Confirm that the scoped GET reaches the reader but cannot return administrator data before bootstrap. Distinguish an authorization refusal from a missing route or unavailable service. Record a redacted preflight run link, UTC time, reviewer, Dapr versions and comparison outcomes. Check zero bootstrap submissions before releasing the lane. Reserve both enabled flags and the sole live attempt for the proof operator.

## References

- Inputs — [backlog/1, verification matrix](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#verification) and [unverified deployment settings](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Deployment — [Production mode](../../deploy/dapr/README.md#production-mode) and [authority settings](../../deploy/source-authority-settings.example.json)
- Identity — [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) and [bootstrap credential](../../docs/production-auth-readiness.md#global-administrator-bootstrap-credential)

## Notes

Decision: 2026-12-27 — Repointed prerequisites from `[3, 4, 5]` to `[3, 5, 9]` after the owner superseded Option B1 with **`Tenants 8.3.0` + `EventStore 8.1.0`** (qualifying Tenants and Gateway first, with Folders verified once an EventStore `8.1.0` Folders release lands).

High risk because startup can persist administrator authority. Independently confirm the negative fixtures cannot write to the proof store. Board status alone never replaces prerequisite receipts.

Decision: 2026-12-28 — Replace the historical Backlog/9 dependency with Backlog/10. Require fresh clearance and a passing reader handoff before deployment. Review status alone cannot lift this hold.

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
