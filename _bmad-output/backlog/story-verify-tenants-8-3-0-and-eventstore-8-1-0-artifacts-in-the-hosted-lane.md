---
id: 9
type: story
title: Verify Tenants 8.3.0 and EventStore 8.1.0 artifacts in the hosted lane
baseline_commit: af1710e947f07d5ce9246f918215cc526302d271
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
after: []
refined: true
hitl: true
risk: high
---

# Verify Tenants 8.3.0 and EventStore 8.1.0 artifacts in the hosted lane

## Description

Registry Operations and Release Operations verify the immutable **Tenants 8.3.0** and **EventStore 8.1.0** release artifacts on an isolated hosted runner with empty caches and pull-only credentials. Unlike superseded Option B1, `Tenants v8.3.0` publishes both `tenants` and `tenants-api` through the ordinary release workflow, and `EventStore v8.1.0` publishes `eventstore` with `ReadDiagnosticsPrivacyScope` included.

This story delivers a reviewed redacted receipt with verified NuGet hashes and `linux/amd64` container child digests to [Backlog/5, REST reader verification](story-supply-the-matching-tenants-rest-reader.md) and [Backlog/6, isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md). Folders artifact verification is deferred until a Folders release built on EventStore `8.1.0` is published.

## Requirements

- **REQ-01** WHEN preparing the isolated runner, Registry Operations shall confirm pull-only access to `tenants`, `tenants-api`, and `eventstore` on `registry.hexalith.com` through the hosted secret provider.
- **REQ-02** WHEN reviewing Tenants 8.3.0 and EventStore 8.1.0, Release Operations shall match each immutable release tag, passing exact-SHA CI run, and passing publication run to its recorded source commit.
- **REQ-03** WHEN restoring published Tenants 8.3.0 packages with empty caches, Release Operations shall verify the Contracts and Server archive SHA-256 values, embedded commits, and EventStore 8.1.0 dependencies against the release record.
- **REQ-04** WHEN retrieving container images, the hosted runner shall resolve each immutable release tag (`tenants:8.3.0`, `tenants-api:8.3.0`, and `eventstore:8.1.0`) to its OCI index and pull the `linux/amd64` child manifest by full digest using authenticated access.
- **REQ-05** WHEN each image pull completes, Release Operations shall match the retrieved child manifest, platform, and OCI source, version, and full revision labels to the corresponding release record.
- **REQ-06** IF any access check, package comparison, digest pull, or label check fails or remains unrun, THEN Release Operations shall withhold artifact clearance.
- **REQ-07** WHEN verification completes, Release Operations shall supply a redacted receipt binding the hosted run URL, UTC time, reviewer, package hashes, parent index digests, `linux/amd64` child digests, and verdict.

## Invariants & Boundaries

Use the [Tenants 8.3.0 + EventStore 8.1.0 release decision](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) even if `main` advances. No credential switching, broader registry access, cached-only evidence, local builds, or artifact substitution. Keep credentials, tokens, personal identifiers, and raw logs out of the receipt.

Leave [Backlog/4](story-verify-option-b1-artifacts-in-the-hosted-lane.md) and its built Option B1 plan unchanged as historical records. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) owns REST reader fixture verification, and [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md) and [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) own deployment and live delegated authority proof. Folders 5.13/5.14 and McpCli 6.1 remain held until a matching EventStore `8.1.0` Folders release is verified separately.

## Verification

| Case | Input | Expected outcome | Check |
| --- | --- | --- | --- |
| REQ-01 | Intended hosted runner and secret provider | Pull-only access covers `tenants`, `tenants-api`, and `eventstore` with no write or admin role. | Review Registry Operations' access confirmation for the runner. |
| REQ-02 | Tenants `v8.3.0` (`af1710e947f07d5ce9246f918215cc526302d271`, CI `52153999707`, Release `52159776151`) and EventStore `v8.1.0` (`9a7bdde3d0a35aca1f08101754628cdf54eaeacf`, CI `52120616177`, Release `52123890191`) | Both tags are immutable and both exact-SHA CI and publication runs succeeded. | Compare each release tag, commit SHA, audited payload digest, and container list against GitHub release metadata. |
| REQ-03 | Fresh `net11.0` consumer, empty package and HTTP caches, NuGet.org | `Hexalith.Tenants.Contracts` `8.3.0` (`8a62d33af4da1462619fcbbebe77d66335c697cae28e0d791ca3710f3e4eed2e`) and `Hexalith.Tenants.Server` `8.3.0` (`dde3ec8f821dc4e0edd4eb2e3f6f3d6c3e2f421c2294749cb0bf168fb8bb1592`) match archive hashes, commit `af1710e947f07d5ce9246f918215cc526302d271`, and resolved EventStore `8.1.0` dependencies. | Compare downloaded `.nupkg` SHA-256 values, inspect both nuspecs, and confirm the five Server EventStore dependencies resolve to `8.1.0`. |
| REQ-04, REQ-05 | `registry.hexalith.com/tenants:8.3.0`, `registry.hexalith.com/tenants-api:8.3.0`, and `registry.hexalith.com/eventstore:8.1.0` | Three fresh authenticated pulls resolve each immutable tag's OCI index to its `linux/amd64` child manifest with matching OCI `source`, `version`, and full `revision` labels. | Resolve each tag's parent OCI index, pull its `linux/amd64` child by full digest, record parent index and child digests separately (matching any container digests in the audited release payload when present), and verify `tenants`/`tenants-api` labels (`8.3.0`, `af1710e947f07d5ce9246f918215cc526302d271`) and `eventstore` labels (`8.1.0`, `9a7bdde3d0a35aca1f08101754628cdf54eaeacf`). |
| REQ-06, REQ-07 | Authentication refusal, cached evidence alone, tag or index alone, skipped check, or mismatched digest/label | Clearance stays withheld before fixture verification or deployment. | Return failed or unrun comparisons to Registry or Release Operations; no prior Option B1 receipt supplies missing results. |
| REQ-07 | Complete passing hosted run | Operator receives redacted clearance for these exact packages and three `linux/amd64` children. | Verify hosted run URL, UTC time, reviewer, CI/release links, package hashes, parent index digests, child digests, and label comparisons. |

Verify: Follow the hosted run link in the receipt, confirm the three `linux/amd64` child digests resolve from their parent indexes with matching OCI labels, and reproduce both Tenants `8.3.0` `.nupkg` SHA-256 hashes from NuGet.org on an empty cache.

## References

- Release — [Backlog/1, release decision](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision)
- Consumer — [Backlog/5, REST reader verification](story-supply-the-matching-tenants-rest-reader.md#verification) and [Backlog/6, isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification)
- Provenance — [Tenants release `v8.3.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) and [EventStore release `v8.1.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.1.0)
- Auth — [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) and [production auth readiness](../../docs/production-auth-readiness.md#global-administrator-bootstrap-credential)

## Notes

Decision: 2026-12-27 — Owner superseded Option B1 (`Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`) with **`Tenants 8.3.0` + `EventStore 8.1.0`** to qualify Tenants and Gateway first, deferring Folders artifact verification until a Folders release built on EventStore `8.1.0` lands. Because `Tenants v8.3.0` already publishes `tenants-api:8.3.0` via the ordinary release workflow, [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md) is dropped as obsolete and this story starts unblocked.

High risk because a cached, mismatched, or unverified image invalidates the entire hosted qualification run. Beyond the criteria above, independently confirm that the `tenants-api:8.3.0` `linux/amd64` child digest is distinct from `tenants:8.3.0` and maps to the `tenants-api` host before handoff to Backlog/5.
