---
id: 5
type: story
title: Supply the matching Tenants REST reader
baseline_commit: d59aff5a0b659a9f099f158961a4424114bd2752
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - docs/production-auth-claim-contract.md
  - docs/quickstart.md
  - deploy/dapr/README.md
after: []
refined: false
hitl: true
risk: high
---

# Supply the matching Tenants REST reader

## Description

Tenants Release and the publishing owner must supply an approved, immutable `tenants-api` reader from the Tenants 8.2.0 release source. Tenants verifies the REST contract before handing the reader to [hosted Operations](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

## Requirements

- **REQ-01** WHEN proposing a reader, Tenants Release shall demonstrate its provenance against the exact approved Tenants source and SDK closure.
- **REQ-02** WHEN evaluating the reader, Tenants shall verify the authenticated global-administrator GET contract against an isolated fixture.
- **REQ-03** IF the reader lacks approval, provenance or the required read behavior, THEN release owners shall withhold deployment clearance.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01 | Release inventory and owner-supplied artifact | Record owner approval, build run, immutable reference and hash, Tenants 8.2.0 revision `8e5b12d4081e4c1ce9695d299fd028054745fcda` and EventStore SDK 7.2.0. For an image verify the pulled Linux amd64 child digest and OCI labels. |
| REQ-02 | `GET /api/global-administrators` with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | Check query routing, pagination, projection version, freshness and degradation indicators. Deny missing authorization. Confirm the reader exposes no public bootstrap. |
| REQ-03 | Domain host alone, local build alone, different revision, or no approved reader | Escalate missing publication to the release owner and Hexalith.CiCd. Keep qualification blocked pending an approved matching artifact or explicit supersession and renewed verification. |

Verify: Demonstrate successful membership reads on a separate fixture with an authorized administrator and a current projection. Give Operations the approved artifact record and redacted results. In the fresh lane, verify route reachability and refusal before bootstrap. Reserve positive membership evidence for the hosted proof.

## References

- Gap — [Local REST reader finding](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Release — [backlog/1, published artifacts](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision)
- Contract — [Current scopes](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) and [membership check](../../docs/quickstart.md#verify-configured-administrator-membership)

## Notes

Unknown: Release owners must identify the approved 8.2.0 reader and provide its immutable provenance. The published domain image and five NuGet packages do not establish REST availability.

Future API container enrollment belongs to Tenants. It cannot retroactively qualify 8.2.0. Leave existing releases, the NuGet surface and centrally owned workflows untouched.

High risk because a different reader can misreport membership. Also check a stale fixture remains distinguishable from a current result.
