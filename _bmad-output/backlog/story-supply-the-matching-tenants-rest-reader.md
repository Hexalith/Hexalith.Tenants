---
id: 5
type: story
title: Supply the matching Tenants REST reader
baseline_commit: c739087e214a8d58a4dbdfcf5df2241485eb7127
context:
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md
  - _bmad-output/backlog/story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - docs/event-contract-reference.md
  - docs/production-auth-claim-contract.md
  - docs/quickstart.md
  - deploy/dapr/README.md
after: [10]
refined: true
hitl: true
risk: high
---

# Supply the matching Tenants REST reader

## Description

**Closed `done` — Operations acceptance APPROVED (`B5-OPS-01`, sole-contributor exception, `2027-01-02T18:02:27Z`) and `reader_handoff` lifted to `approved` strictly for [Backlog/6 isolated deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md) on `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`.** [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591) cleared immutable **`Hexalith.Tenants v8.4.1`** (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`) paired with **`Hexalith.EventStore v8.2.2`** (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) via owner clearance `B10-H01` ([run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)), the Release Owner separately approved fixture verification (`B5-H02`) in [the Backlog/5 decision record](story-supply-the-matching-tenants-rest-reader-result.md#owner-decision-for-v841-fixture-verification-run-53328115591), two independent disposable-fixture runs (`f8a736b9...` and corroborating `b58a41b8...`) plus medium two-pass review passed `REQ-01`–`REQ-07` with both bootstrap flags disabled and zero commands sent, and Operations acceptance [`B5-OPS-01`](story-supply-the-matching-tenants-rest-reader-result.md#operations-acceptance--v841-b5-ops-01) confirmed both comparison gates. The earlier [8.3.0 fixture](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict) returned HTTP 503 for two required REQ-04 denials and remains preserved verbatim as historical evidence. Both bootstrap flags remain `false`, and [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md), EventStore #455, Folders 5.13/5.14, and McpCli 6.1 retain their separate holds.

## Requirements

- **REQ-01** WHEN the owner approves fixture verification, Tenants Release shall match the retrieved reader to the new hosted receipt.
- **REQ-02** WHEN an authorized administrator requests the scoped list, the reader shall return the fixture's paginated administrator roster.
- **REQ-03** IF approval, provenance or any required check fails or remains unverified, THEN Tenants Release shall withhold the reader handoff.
- **REQ-04** IF the caller lacks authentication, read permission, correct scope or persisted administrator authority, THEN the reader shall deny access to the roster.
- **REQ-05** WHEN verifying membership, Tenants shall require the exact subject in a complete traversal of current, non-degraded pages sharing one projection version.
- **REQ-06** WHEN inspecting the reader's public routes, Tenants shall verify that none exposes `BootstrapGlobalAdmin`.
- **REQ-07** WHEN all checks pass, Tenants Release shall give Operations a redacted verification record tied to the approved artifact hash.

## Invariants & Boundaries

Use the generated REST route on a separate fixture with both bootstrap flags false. Send no commands. Use the exact reviewed `tenants-api` child without rebuilding or patching it. Keep the old result and approvals intact. Record the new attempt separately.

[Deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) owns reachability and refusal before bootstrap in the fresh lane. Only the [hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) establishes live membership.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01 | Backlog/10 receipt and new fixture approval for the same attempt | Verify receipt hashes, release and payload mapping, parent index, pulled and running `linux/amd64` child digest, source, full revision, version and API entrypoint. Compare the running reader’s ServiceDefaults assembly hash with the corrected SDK package. Verify runtime dependencies against the same selection. |
| REQ-02 | Persisted administrator with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | Call `GET /api/global-administrators` through the reader. Confirm `get-global-administrators` routing through EventStore. Follow each opaque cursor until `hasMore=false`. Compare all `items[].userId` values with the fixture roster. |
| REQ-04 | Repeat between successful reads, changing one input at a time | No bearer gives 401. A persisted administrator without `global-administrators:read` or with `platform:tenants` instead of the required scope gets 403 in each case. All three stop before gateway dispatch. A hinted nonmember with otherwise valid grants gets 403 on authoritative verification. No refusal discloses roster data. |
| REQ-04 | Malformed scope, then unavailable catalog authority or declaration drift | Expect 400 for malformed scope and 503 for catalog failures with zero dispatches. A missing route or 5xx never proves an authorization refusal. |
| REQ-05 | Two pages with the exact subject on the second | Check `X-Hexalith-Query-Provenance=ProjectionBacked` and one nonempty `X-Hexalith-Projection-Version` across pages. Require `X-Hexalith-Projection-Lifecycle=Current` or, only when absent, `X-Hexalith-Is-Stale=false`. Any supplied stale or degraded flag must be false. |
| REQ-05 | Complete roster with no exact match, including a case variant alone | Membership remains unconfirmed. Compare the literal subject across all pages. |
| REQ-05 | Exact match on page one, then a missing continuation, stale or degraded page, version change, missing required header or duplicate projection header | Each incomplete or inconsistent traversal must leave membership unconfirmed despite the earlier match. |
| REQ-06 | Public route inventory from the tested reader | Inspect the inventory without sending a command. Confirm no public route maps to bootstrap. |
| REQ-03 | Historical approval, missing evidence, tag alone, local build, changed input, failed or skipped check | Withhold handoff. Escalate publication or digest discrepancies to the release owner and Hexalith.CiCd. A new combination requires a new owner decision and fresh hosted and fixture checks. |
| REQ-07 | Passing artifact comparison and fixture checks | Record approval and run links, immutable reference, hash, version comparisons, UTC time, reviewer and outcomes. Exclude credentials, personal identifiers, payloads, raw metadata, ETags and cursors. |

Verify: Have Operations match the receipt hash to the tested reader and compare the two-page success with a run whose final page changes version. Only the first confirms fixture membership.

## References

- Artifacts — [Backlog/10, hosted replacement checks](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#verification) and [Backlog/10, owner clearance `B10-H01`](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591)
- Expected behavior — [EventStore generated platform admission checks](https://github.com/Hexalith/Hexalith.EventStore/blob/a01cfffea9ff43770e1f4caf9fb63b2d77b8309c/_bmad-output/initiative-eventstore/generated-rest-platform-authorization-result.md#verification--ac-proof)
- Gap — [Local REST reader finding](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Release — [backlog/1, published artifacts](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision)
- Contract — [Administrator query](../../docs/event-contract-reference.md#query-and-dto-contracts) and [canonical scopes](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract)
- Verification — [Projection headers and pagination](../../docs/quickstart.md#get-an-access-token) and [membership check](../../docs/quickstart.md#verify-configured-administrator-membership)
- Transport — [REST reader and opaque cursors](../../deploy/dapr/README.md#bff-read-transport-and-identifiers)

## Notes

Decision: 2026-12-20 — Keep reader approval pending. The Option B1 receipt covers the domain image but supplies no separate REST reader approval.

Decision: 2026-12-20 — [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md#verification) owns the authenticated lookup and approval record. Recover an existing match first. Only confirmed absence permits requesting separate publication approval. Keep this story blocked until the record is available. The [Backlog/4 hosted receipt](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#hosted-verification-receipt) excludes this reader.

Decision: 2026-12-27 — Owner superseded Option B1 with **`Tenants 8.3.0` + `EventStore 8.1.0`** and dropped [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) because `Tenants v8.3.0` already publishes `tenants-api:8.3.0`. Repointed this story to wait on [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md) and updated its reader provenance target to `Tenants 8.3.0` (`af1710e947f07d5ce9246f918215cc526302d271`, EventStore SDK `8.1.0`).

Decision: 2026-12-27 — [Owner exception B5-H01](story-supply-the-matching-tenants-rest-reader-result.md#owner-decision-for-fixture-verification) clears the artifact hold for the separate reader fixture only. Use CiCd run `52170565948`, attempt 1, artifact `18000476217` alongside the completed Backlog/9 receipt. All reader checks and handoff remain pending.

High risk because an incorrect reader can falsely confirm administrator membership. As an additional check, compare a stale fixture with a current one containing the same roster.

Decision: 2026-12-28 — The failed fixture supersedes the pending checks above. Backlog/9 and B5-H01 cover only the historical attempts. No approval or review waiver transfers. Require fresh Operations comparison of the tested digest and both traversals before lifting the hold.

Decision: 2027-01-02 — [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591) closed `done` (`B10-H01`, [run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051), ZIP `b7137f15ab5bb836364678bffaf7862cb5832fdcf42d89959c85740e107599aa`, JSON `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583`), and the Release Owner separately confirmed fixture-use approval (**`B5-H02`**, `2027-01-02T17:14:43Z`) strictly for `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (`Hexalith.Tenants v8.4.1`, `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, EventStore SDK `8.2.2`, `ServiceDefaults` SHA-256 `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972`) paired with `Hexalith.EventStore v8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) in [the Backlog/5 decision record](story-supply-the-matching-tenants-rest-reader-result.md#owner-decision-for-v841-fixture-verification-run-53328115591). Backlog/5 is unblocked into ready-to-start for a complete disposable-fixture rerun (`REQ-01`–`REQ-07`) with `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, and zero commands sent. Preserve the failed `8.3.0` receipt (`B5-H01`, run `52170565948`) verbatim; keep reader handoff withheld until every check and Operations acceptance pass on `tenants-api@sha256:2dcc86bd...`, and keep Backlog/6 and Backlog/7 holds intact.

Decision: 2027-01-02 — Recorded Operations acceptance **`B5-OPS-01`** (sole-contributor exception, `2027-01-02T18:02:27Z`, `operations_independent_review: waived_by_owner`) in [the Backlog/5 result](story-supply-the-matching-tenants-rest-reader-result.md#operations-acceptance--v841-b5-ops-01) after both independent disposable-fixture runs (`f8a736b9...` and corroborating `b58a41b8...`) and the independent medium two-pass review passed `REQ-01`–`REQ-07` on unmodified `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (`Hexalith.Tenants v8.4.1` + `Hexalith.EventStore v8.2.2`). Confirmed both Operations comparison gates (tested digest match to receipt artifact `18478136051` and two-page current vs. changed-version traversal comparison), lifted `reader_handoff` to `approved` strictly for [Backlog/6 isolated deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md) on that exact digest, and closed Backlog/5 `done`. Historical `8.3.0 / B5-H01` evidence remains preserved verbatim; both bootstrap flags stay `false`; Backlog/7, EventStore #455, Folders 5.13/5.14, and McpCli 6.1 holds remain intact.

## File List

The December 27 replan updates this story's prerequisite and `tenants-api:8.3.0` provenance target without modifying repository dependencies.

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

This update changes no dependencies. Separate repository maintenance, CiCd deliveries, and the `425f6d1a` non-pinned submodule sync extend the inventory from `ecd9ccd5` to current `main` (`425f6d1a`), keeping `references/Hexalith.Builds` at `v6.28.1` (`53d21932`) and `references/Hexalith.EventStore` at `v8.2.2` (`8661a6bb`).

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
