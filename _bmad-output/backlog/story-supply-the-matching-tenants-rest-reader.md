---
id: 5
type: story
title: Supply the matching Tenants REST reader
baseline_commit: c739087e214a8d58a4dbdfcf5df2241485eb7127
context:
  - _bmad-output/backlog/story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - docs/event-contract-reference.md
  - docs/production-auth-claim-contract.md
  - docs/quickstart.md
  - deploy/dapr/README.md
after: [9]
refined: true
hitl: true
risk: high
---

# Supply the matching Tenants REST reader

## Description

Tenants Release checks the approved `tenants-api` 8.3.0 artifact and hosted verification receipt from [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md). Tenants verifies that exact reader on a separate fixture before handing it to [hosted Operations](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

## Requirements

- **REQ-01** WHEN Release Operations supplies the verified `tenants-api:8.3.0` receipt from Backlog/9, Tenants Release shall match the retrieved artifact to the approved release record.
- **REQ-02** WHEN an authorized administrator requests the scoped list, the reader shall return the fixture's paginated administrator roster.
- **REQ-03** IF approval, provenance or any required check fails or remains unverified, THEN Tenants Release shall withhold the reader handoff.
- **REQ-04** IF the caller lacks authentication, read permission, correct scope or persisted administrator authority, THEN the reader shall deny access to the roster.
- **REQ-05** WHEN verifying membership, Tenants shall require the exact subject in a complete traversal of current, non-degraded pages sharing one projection version.
- **REQ-06** WHEN inspecting the reader's public routes, Tenants shall verify that none exposes `BootstrapGlobalAdmin`.
- **REQ-07** WHEN all checks pass, Tenants Release shall give Operations a redacted verification record tied to the approved artifact hash.

## Invariants & Boundaries

Use the generated REST route on a separate fixture. Keep bootstrap disabled. Leave existing releases, the five NuGet packages and centrally owned workflows unchanged. Match the verified `tenants-api:8.3.0` child digest from [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md) without substituting another release or local build.

[Deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) owns reachability and refusal before bootstrap in the fresh lane. Only the [hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) establishes live membership.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01 | Backlog/9 hosted receipt, release run, immutable reference and SHA-256 | Compare the retrieved `tenants-api:8.3.0` artifact with the release record for Tenants 8.3.0 revision `af1710e947f07d5ce9246f918215cc526302d271` and resolved EventStore SDK 8.1.0. Verify the pulled `linux/amd64` child digest and OCI source, version and full revision. |
| REQ-02 | Persisted administrator with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | Call `GET /api/global-administrators` through the reader. Confirm `get-global-administrators` routing through EventStore. Follow each opaque cursor until `hasMore=false`. Compare all `items[].userId` values with the fixture roster. |
| REQ-04 | Repeat without a bearer, without read permission, with the wrong scope, then as a nonmember with an administrator hint | Each request is refused without roster data. A missing route or service failure cannot count as denial. |
| REQ-05 | Two pages with the exact subject on the second | Check `X-Hexalith-Query-Provenance=ProjectionBacked` and one nonempty `X-Hexalith-Projection-Version` across pages. Require `X-Hexalith-Projection-Lifecycle=Current` or, only when absent, `X-Hexalith-Is-Stale=false`. Any supplied stale or degraded flag must be false. |
| REQ-05 | Complete roster with no exact match, including a case variant alone | Membership remains unconfirmed. Compare the literal subject across all pages. |
| REQ-05 | Exact match on page one, then a missing continuation, stale or degraded page, version change, missing required header or duplicate projection header | Each incomplete or inconsistent traversal must leave membership unconfirmed despite the earlier match. |
| REQ-06 | Public route inventory from the tested reader | Inspect the inventory without sending a command. Confirm no public route maps to bootstrap. |
| REQ-03 | Domain image or packages alone, unapproved local build, tag alone, mismatched provenance, failed or unrun check | Withhold clearance. Escalate missing publication or digest mismatch to the release owner and Hexalith.CiCd. Changing the approved `Tenants 8.3.0` + `EventStore 8.1.0` cohort requires an explicit owner decision and repeat verification. |
| REQ-07 | Passing artifact comparison and fixture checks | Record approval and run links, immutable reference, hash, version comparisons, UTC time, reviewer and outcomes. Exclude credentials, personal identifiers, payloads, raw metadata, ETags and cursors. |

Verify: Have Operations match the receipt hash to the tested reader and compare the two-page success with a run whose final page changes version. Only the first confirms fixture membership.

## References

- Artifacts — [Backlog/9, hosted Tenants 8.3.0 and EventStore 8.1.0 verification](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md#verification)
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
