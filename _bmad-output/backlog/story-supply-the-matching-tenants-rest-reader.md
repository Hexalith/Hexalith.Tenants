---
id: 5
type: story
title: Supply the matching Tenants REST reader
baseline_commit: c739087e214a8d58a4dbdfcf5df2241485eb7127
context:
  - _bmad-output/backlog/story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - docs/event-contract-reference.md
  - docs/production-auth-claim-contract.md
  - docs/quickstart.md
  - deploy/dapr/README.md
after: [8]
refined: true
hitl: true
risk: high
---

# Supply the matching Tenants REST reader

## Description

Tenants Release checks the approved `tenants-api` 8.2.0 artifact and build record from [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md). Tenants verifies that exact reader on a separate fixture before handing it to [hosted Operations](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

## Requirements

- **REQ-01** WHEN the publishing owner supplies a reader, Tenants Release shall match the retrieved artifact to the approved build record.
- **REQ-02** WHEN an authorized administrator requests the scoped list, the reader shall return the fixture's paginated administrator roster.
- **REQ-03** IF approval, provenance or any required check fails or remains unverified, THEN Tenants Release shall withhold the reader handoff.
- **REQ-04** IF the caller lacks authentication, read permission, correct scope or persisted administrator authority, THEN the reader shall deny access to the roster.
- **REQ-05** WHEN verifying membership, Tenants shall require the exact subject in a complete traversal of current, non-degraded pages sharing one projection version.
- **REQ-06** WHEN inspecting the reader's public routes, Tenants shall verify that none exposes `BootstrapGlobalAdmin`.
- **REQ-07** WHEN all checks pass, Tenants Release shall give Operations a redacted verification record tied to the approved artifact hash.

## Invariants & Boundaries

Use the generated REST route on a separate fixture. Keep bootstrap disabled. Leave existing releases, the five NuGet packages and centrally owned workflows unchanged. Future API container enrollment belongs to Tenants and cannot retroactively qualify 8.2.0.

[Deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) owns reachability and refusal before bootstrap in the fresh lane. Only the [hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) establishes live membership.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01 | Owner approval, build run, immutable reference and SHA-256 | Compare the retrieved artifact with the record for Tenants 8.2.0 revision `8e5b12d4081e4c1ce9695d299fd028054745fcda` and resolved EventStore SDK 7.2.0. For an image, verify the pulled `linux/amd64` child digest and OCI source, version and full revision. |
| REQ-02 | Persisted administrator with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | Call `GET /api/global-administrators` through the reader. Confirm `get-global-administrators` routing through EventStore. Follow each opaque cursor until `hasMore=false`. Compare all `items[].userId` values with the fixture roster. |
| REQ-04 | Repeat without a bearer, without read permission, with the wrong scope, then as a nonmember with an administrator hint | Each request is refused without roster data. A missing route or service failure cannot count as denial. |
| REQ-05 | Two pages with the exact subject on the second | Check `X-Hexalith-Query-Provenance=ProjectionBacked` and one nonempty `X-Hexalith-Projection-Version` across pages. Require `X-Hexalith-Projection-Lifecycle=Current` or, only when absent, `X-Hexalith-Is-Stale=false`. Any supplied stale or degraded flag must be false. |
| REQ-05 | Complete roster with no exact match, including a case variant alone | Membership remains unconfirmed. Compare the literal subject across all pages. |
| REQ-05 | Exact match on page one, then a missing continuation, stale or degraded page, version change, missing required header or duplicate projection header | Each incomplete or inconsistent traversal must leave membership unconfirmed despite the earlier match. |
| REQ-06 | Public route inventory from the tested reader | Inspect the inventory without sending a command. Confirm no public route maps to bootstrap. |
| REQ-03 | Domain image or packages alone, unapproved local build, tag alone, mismatched provenance, failed or unrun check | Withhold clearance. Escalate missing publication to the release owner and Hexalith.CiCd. Changing the approved versions requires an explicit owner decision to supersede Option B1 and repeat qualification. |
| REQ-07 | Passing artifact comparison and fixture checks | Record approval and run links, immutable reference, hash, version comparisons, UTC time, reviewer and outcomes. Exclude credentials, personal identifiers, payloads, raw metadata, ETags and cursors. |

Verify: Have Operations match the receipt hash to the tested reader and compare the two-page success with a run whose final page changes version. Only the first confirms fixture membership.

## References

- Gap — [Local REST reader finding](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Release — [backlog/1, published artifacts](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision)
- Contract — [Administrator query](../../docs/event-contract-reference.md#query-and-dto-contracts) and [canonical scopes](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract)
- Verification — [Projection headers and pagination](../../docs/quickstart.md#get-an-access-token) and [membership check](../../docs/quickstart.md#verify-configured-administrator-membership)
- Transport — [REST reader and opaque cursors](../../deploy/dapr/README.md#bff-read-transport-and-identifiers)

## Notes

Decision: 2026-12-20 — Keep reader approval pending. The Option B1 receipt covers the domain image but supplies no separate REST reader approval.

Decision: 2026-12-20 — [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md#verification) owns the authenticated lookup and approval record. Recover an existing match first. Only confirmed absence permits requesting separate publication approval. Keep this story blocked until the record is available. The [Backlog/4 hosted receipt](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#hosted-verification-receipt) excludes this reader.

High risk because an incorrect reader can falsely confirm administrator membership. As an additional check, compare a stale fixture with a current one containing the same roster.
