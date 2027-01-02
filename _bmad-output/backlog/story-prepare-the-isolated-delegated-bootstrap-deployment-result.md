---
title: "Prepare the isolated delegated bootstrap deployment"
ticket: 6
status: draft
baseline_revision: "ecd9ccd5bece180e858c4b98e35230fd00cfd8ae"
---

## Preflight readiness status

**Unblocked and refined (`2027-01-02T18:02:27Z`) — Ready to start isolated preflight for `Hexalith.Tenants v8.4.1` + `Hexalith.EventStore v8.2.2`; both bootstrap flags stay `false`.**

All three prerequisites are closed `done`: [Backlog/3](story-authorize-bound-bootstrap-without-dapr-replay-plan.md#implementation-notes) (tested Dapr receiver ACLs and caller zero-retry Resiliency profiles), [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591) (`B10-H01`, [run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)), and [Backlog/5](story-supply-the-matching-tenants-rest-reader-result.md#operations-acceptance--v841-b5-ops-01) (`B5-H02` fixture verification + `B5-OPS-01` Operations acceptance lifting `reader_handoff` to `approved` for `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`). No isolated deployment preflight has started yet; `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) remains blocked and unrefined, and [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455), Folders 5.13/5.14, and McpCli 6.1 holds remain intact.

## File List

Backlog/6 changes no submodule pointers. Separate repository maintenance, CiCd deliveries, and the `425f6d1a` non-pinned submodule sync moved all ten pointers from `ecd9ccd5` to current `main` (`425f6d1a`), keeping `references/Hexalith.Builds` at `v6.28.1` (`53d21932`) and `references/Hexalith.EventStore` at `v8.2.2` (`8661a6bb`).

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
