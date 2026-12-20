---
id: 4
type: story
title: Verify Option B1 artifacts in the hosted lane
baseline_commit: d59aff5a0b659a9f099f158961a4424114bd2752
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
after: []
refined: false
hitl: true
risk: high
---

# Verify Option B1 artifacts in the hosted lane

## Description

Registry administrators grant the isolated runner pull access. Release Operations supplies fresh Option B1 package and image comparisons to the [deployment operator](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

## Requirements

- **REQ-01** WHEN preparing the runner, Registry Operations shall provision read-only registry access through the hosted secret provider.
- **REQ-02** WHEN restoring packages in empty caches, Release Operations shall compare the published dependency closure against the approved release evidence.
- **REQ-03** WHEN authenticating to `registry.hexalith.com`, the runner shall pull all five approved `linux/amd64` children by immutable digest.
- **REQ-04** IF any artifact lacks matching provenance or fresh retrieval evidence, THEN Release Operations shall withhold deployment clearance.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–02 | Isolated runner, exact release records, empty package and HTTP caches | Verify successful CI and publication for the same Tenants revision. Compare Contracts and Server 8.2.0 archive SHA-256 values and nuspec commits. Confirm Tenants resolves EventStore SDK 7.2.0 and Folders 2.7.1 retains its 7.1.0 pins. |
| REQ-03 | Full child references in the release table for Tenants 8.2.0, Gateway 7.1.0 and Folders 2.7.1 server, UI and workers | Record five fresh authenticated pulls. Compare each platform, child digest and OCI source, version and full revision against the table. Distinguish parent indexes from children. |
| REQ-04 | Authentication refusal, cached copy only, missing Gateway, tag-only evidence or any mismatch | Stop before startup. Return the failing comparison to the registry or release owner. No credential switching or image substitution. |

Verify: Give Operations a redacted run link, UTC time, reviewer and per-artifact results tied to the approved hashes. Verify the [separate REST reader](story-supply-the-matching-tenants-rest-reader.md) independently.

## References

- Baseline — [backlog/1, Option B1 release table](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision)
- Failure — [Local REQ-03 results](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)

## Notes

Unknown: Registry Operations must confirm authenticated pull access for the intended hosted runner. All five local fresh pulls failed authentication.

High risk because a cached or different image invalidates the run. Independently compare the runner's resolved child list with the owner receipt before handoff.
