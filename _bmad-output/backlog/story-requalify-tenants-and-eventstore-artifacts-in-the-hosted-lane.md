---
id: 10
type: story
title: Requalify Tenants and EventStore artifacts in the hosted lane
baseline_commit: ecd9ccd5bece180e858c4b98e35230fd00cfd8ae
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md
  - docs/production-auth-readiness.md
after: []
refined: false
hitl: true
risk: high
---

# Requalify Tenants and EventStore artifacts in the hosted lane

## Description

**Blocked before selection.** Registry Operations and Release Operations must independently verify a new pair of releases before [Backlog/5, reader verification](story-supply-the-matching-tenants-rest-reader.md) or [Backlog/6, deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md) may use them. The release owner must approve the exact pair and later decide artifact clearance for the specific hosted attempt.

## Publication prerequisite

[EventStore CI](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52313443406) passed at `a01cfffea9ff43770e1f4caf9fb63b2d77b8309c`, the merge of [PR #477, generated command coverage](https://github.com/Hexalith/Hexalith.EventStore/pull/477). It [contains the authorization fix](https://github.com/Hexalith/Hexalith.EventStore/compare/d922549b93bdb2e518068e68858523228886f1dd...a01cfffea9ff43770e1f4caf9fb63b2d77b8309c).

**[Release 52319441143, attempt 1](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/attempts/1) failed at 2026-12-28 15:15:39 UTC.** The dispatch head was the PR merge, but the [release job](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/job/161824756319) selected completion of the older 8.1.1 draft. The [digest-verified outcome](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/artifacts/18060314096) records `failed` at `a2cc7830bd9d850006f9a18f0fae25cb36e6e5b4`. Both [Python](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/job/161810628356) and [C#](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/job/161810628425) CodeQL gates reported alert #400. GitHub skipped publication. Completing that draft would still leave the fix unpublished.

**Excluded at 15:16 UTC on 2026-12-28.** All 11 inspected NuGet archives at 8.1.1, including [ServiceDefaults](https://api.nuget.org/v3-flatcontainer/hexalith.eventstore.servicedefaults/8.1.1/hexalith.eventstore.servicedefaults.8.1.1.nupkg) and [RestApi.Generators](https://api.nuget.org/v3-flatcontainer/hexalith.eventstore.restapi.generators/8.1.1/hexalith.eventstore.restapi.generators.8.1.1.nupkg), and the registry's `eventstore:8.1.1` Linux amd64 child identify `a2cc7830bd9d850006f9a18f0fae25cb36e6e5b4`. That revision [predates the fix](https://github.com/Hexalith/Hexalith.EventStore/compare/a2cc7830bd9d850006f9a18f0fae25cb36e6e5b4...d922549b93bdb2e518068e68858523228886f1dd). The decompiled route filter matches 8.1.0. The child's digest is `sha256:ceb51779d4cd4978578ce933ffa637a420db8ffbfddec9e615b11a890f882165`. Registry checks covered the index, child manifest and labels only. The latest immutable GitHub release was still [8.1.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.1.0).

1. Require an immutable EventStore release with successful exact-source CI and publication. Prove the released revision includes both commits. Match downloaded SDK archive hashes, embedded revisions and the registry's `eventstore` index, Linux amd64 child and OCI labels to the release payload.
2. Only then prepare the candidate and create the Tenants SDK upgrade story. Add its ID to this story's prerequisites. Require the corrected catalog through the normal Builds delivery, package-mode Release regressions for generated reads and commands, the membership helper, full CI and a normal Tenants release with matching `tenants` and `tenants-api` images. Verify generator selection in restore assets and runtime SDK versions in the API image.
3. Record the owner's exact release selection. Require Hexalith.CiCd to supply a verifier pinned to those releases. The [December verifier](https://github.com/Hexalith/Hexalith.CiCd/blob/028108d4b5b24325815420162b3bc9be4aa81ee4/tools/verify_tenants_gateway.py) pins Tenants 8.3.0 and EventStore 8.1.0. Rerunning it cannot qualify replacements.

## Requirements

- **REQ-01** BEFORE dispatch, Registry Operations shall attest pull-only access to all three repositories for this hosted attempt.
- **REQ-02** WHEN checking the two releases, Release Operations shall verify the provenance of each audited payload against its immutable source.
- **REQ-03** WHEN restoring the published Tenants packages, the runner shall resolve all five EventStore dependencies to the selected corrected SDK.
- **REQ-04** WHEN pulling each image, the runner shall verify the Linux amd64 child against its audited archive.
- **REQ-05** IF a check or approval is missing, fails or changes, THEN Release Operations shall withhold clearance.
- **REQ-06** WHEN verification ends, Release Operations shall record a redacted verdict for that attempt alone.

## Verification

| Case | Input | Required comparison |
| --- | --- | --- |
| REQ-01 | Isolated hosted runner and fresh Registry Operations confirmation | Hosted secret provider permits reads of `tenants`, `tenants-api` and `eventstore` only, without write or admin grants. |
| REQ-02 | Two tags and exact revisions | Match passing CI and publish jobs, artifact IDs, SHA-256 values, package and container lists and archive mappings. Reject missing or duplicate declarations. |
| REQ-03 | Fresh net11.0 consumer, empty package and HTTP caches, NuGet.org only | Compare Tenants Contracts and Server archive SHA-256 values and nuspec commits. Check direct pins and resolved Client, Contracts, DomainService, Server and ServiceDefaults. |
| REQ-04 | Three authenticated pulls by child digest | Match parent indexes, child manifests, config, all layers, platform, source, full revision, version and host entrypoints. The two Tenants hosts must have distinct children from one release. |
| REQ-05–06 | Eight automated results, independent human review and owner verdict | Bind the run, attempt, workflow revision, UTC time, reviewer, ZIP and JSON hashes, release links and comparisons to a new receipt. Require every check and fresh approvals. An automated pass alone grants no clearance. |

Verify: Independently reproduce the package hashes and map each reviewed child to its parent index and release archive. Reject a receipt from a different attempt even if its versions match.

## Invariants & Boundaries

Keep bootstrap disabled. No deployment, local substitutes, credential changes or raw logs. Artifact clearance alone cannot authorize a fixture, handoff or hosted proof. Preserve previous receipts and decisions verbatim.

## References

- Historical scope — [Backlog/9, artifact approval](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-approval-for-run-52170565948)
- Reader failure — [Backlog/5, fixture verdict](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict)

## Notes

Decision: 2026-12-28 — Keep Backlog/9 done for its original releases. This follow-up owns fresh hosted checks only. B9-H01, B9-H02 and B5-H01 grant no authority here. No prior access confirmation, review or waiver carries forward.

Unknown: Which immutable corrected EventStore and matching Tenants releases, owner selection and CiCd verifier revision will be available for this attempt?

High risk because image labels alone cannot prove SDK selection. Independently inspect the API child offline and compare its dependency manifest with the SDK recorded in the Tenants release.
