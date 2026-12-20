---
id: 4
type: story
title: Verify Option B1 artifacts in the hosted lane
baseline_commit: d59aff5a0b659a9f099f158961a4424114bd2752
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
after: []
refined: true
hitl: true
risk: high
---

# Verify Option B1 artifacts in the hosted lane

## Description

Registry Operations has confirmed pull access for the isolated hosted runner. Release Operations gives the [deployment operator](story-prepare-the-isolated-delegated-bootstrap-deployment.md) a reviewed receipt showing whether the freshly retrieved packages and images match Option B1.

## Requirements

- **REQ-01** WHEN preparing the isolated runner, Registry Operations shall confirm read-only access to all five image repositories through the hosted secret provider.
- **REQ-02** WHEN restoring published packages with empty caches, Release Operations shall compare the EventStore dependencies with the approved versions for each consumer.
- **REQ-03** WHEN retrieving images, the hosted runner shall pull each approved `linux/amd64` child by full digest using authenticated access to `registry.hexalith.com`.
- **REQ-04** IF any check fails or lacks hosted evidence, THEN Release Operations shall withhold artifact clearance.
- **REQ-05** WHEN reviewing Tenants 8.2.0, Release Operations shall verify successful CI and publication against the approved source revision.
- **REQ-06** WHEN downloading each package, Release Operations shall verify its provenance against the Option B1 release table.
- **REQ-07** WHEN each pull completes, Release Operations shall compare the retrieved child manifest and OCI labels with the owner receipt.
- **REQ-08** WHEN verification ends, Release Operations shall give the deployment operator a redacted receipt with the verdict for this run.

## Invariants & Boundaries

Use the [approved release table](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) even if `main` advances. No credential switching, broader access, local builds or artifact substitutions. Keep credentials, tokens, personal identifiers and raw logs out of the receipt.

The [REST reader](story-supply-the-matching-tenants-rest-reader.md) has its own approval. This check ends before startup. Deployment, bootstrap and the [hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md) remain separate.

## Verification

| Case | Input | Expected outcome | Check |
| --- | --- | --- | --- |
| REQ-01 | Intended runner and hosted secret provider | Pull-only access covers all five repositories. | Review Registry Operations’ confirmation for this runner. |
| REQ-05 | Tenants 8.2.0 CI and release links | Both runs succeeded on the full revision in the table. | Compare each run’s source SHA with the release tag. |
| REQ-02, REQ-06 | Fresh `net11.0` consumer, empty package and HTTP caches, NuGet.org | Tenants Contracts and Server 8.2.0 match both archive SHA-256 values and nuspec commits. | Check package IDs and versions. Compare downloaded bytes by hash. Verify the five EventStore packages listed for Server resolve to 7.2.0. |
| REQ-02, REQ-06 | Separate downloads of `Hexalith.Folders` and `Hexalith.Folders.Contracts` 2.7.1 | Both match the Folders release revision and retain direct EventStore 7.1.0 dependencies. | Inspect both nuspecs for package identity, repository commit and dependency versions. |
| REQ-03, REQ-07 | Tenants 8.2.0, Gateway 7.1.0 and Folders 2.7.1 server, UI and workers | Five fresh authenticated pulls in this hosted run. | Match each repository, full child digest, platform, OCI source, version and full revision. Distinguish parent indexes from child manifests. |
| REQ-04, REQ-08 | Authentication refusal, cached evidence alone, missing Gateway, tag or index alone, skipped check or mismatched field | Withhold clearance before startup. | Return the failed or unrun comparison to Registry or Release Operations. No previous receipt can supply missing results. |
| REQ-08 | Complete or interrupted run | The operator receives clearance for these artifacts only if every comparison passes. | Check the hosted run URL, UTC time, reviewer, CI and release links, package results, full hashes, child digests and label comparisons. Mark missing results explicitly. |

Verify: Follow the receipt links and reconcile each result with the release table. A reviewer must be able to identify a missing Gateway pull even if every available image matches.

## References

- Scope — [Hosted qualification handoffs](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#hosted-qualification-work) and [artifact checks](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#verification)
- Provenance — [Option B1 owner receipt, published artifacts](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445) and [Gateway child and OCI labels](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474)
- Prior evidence — [Local restore and failed pulls](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)

## Notes

Decision: 2026-12-20 — The requester confirmed that Registry Operations approved read-only pulls from all five repositories for the intended isolated hosted runner. This clears the access prerequisite. All five fresh pulls still require evidence from that runner.

High risk because a cached or different image invalidates the run. Independently compare the runner's resolved child list with the owner receipt before handoff.
