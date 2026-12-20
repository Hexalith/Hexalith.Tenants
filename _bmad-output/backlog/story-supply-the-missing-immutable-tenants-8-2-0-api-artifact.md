---
id: 8
type: story
title: Supply the missing immutable Tenants 8.2.0 API artifact
baseline_commit: fb0ceac85eeb8e5409f522e71731383759afa5f2
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md
  - _bmad-output/backlog/story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md
after: []
refined: true
hitl: true
risk: high
---

# Supply the missing immutable Tenants 8.2.0 API artifact

## Description

Registry Operations checks for an existing reader first. Tenants Release gives [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) an approved immutable reader and its build evidence, requesting separate publication authority only if the reader is missing.

## Requirements

- **REQ-01** WHEN sourcing the reader, Registry Operations shall record an authenticated read-only lookup of `registry.hexalith.com/tenants-api:8.2.0`.
- **REQ-02** IF a matching reader already exists, THEN Tenants Release shall recover its original provenance without rebuilding it.
- **REQ-03** IF access fails, evidence conflicts or provenance remains incomplete, THEN Tenants Release shall withhold clearance.
- **REQ-04** IF absence is confirmed, THEN Hosted Operations shall record whether it accepts an immutable reader bundle or requires an OCI image.
- **REQ-05** WHEN producing a missing reader, the publishing owner shall build only the API host from the approved release revision and dependency pins.
- **REQ-06** BEFORE any new publication, the publishing owner shall obtain explicit authorization for the exact artifact and destination.
- **REQ-07** IF the destination conflicts with the approved artifact, THEN the publisher shall refuse the write.
- **REQ-08** WHEN approving a reader, Tenants Release shall supply a redacted record binding the retrieved bytes to the approved build.

## Invariants & Boundaries

Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision), the immutable release and tag, the domain image and all five NuGet packages. No version substitution, release rerun, credential switching, local publication, deployment or bootstrap. Backlog/5 owns fixture verification.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–03 | Approved pull-only identity and exact manifest lookup | Record UTC time, reviewer and redacted result. Check any separately recorded digest or bundle with the publishing owner. A matching reader goes directly to approval. A refusal, timeout, conflicting artifact or located reader without build evidence stops the handoff and any write. |
| REQ-04 | Authenticated manifest absence with confirmed read access and no matching owner record | Obtain Operations’ format decision. Prefer an immutable bundle if accepted. Require an approved build and retrievable immutable storage in either case. |
| REQ-05 | Tenants 8.2.0 at `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Compare the release tag and build source. Check the API host identity and actual restore evidence for EventStore Client, Contracts, RestApi.Generators and ServiceDefaults at 7.2.0, including the private generator. Reject drift. |
| REQ-06–07 | Missing reader, recorded format decision and proposed destination | Keep build credentials separate from publication. Require approval for the specific write and a protected publisher scoped to that destination. Withhold on missing approval. Verify a conflicting destination stays unchanged. |
| REQ-06–07 | OCI required | Builds must first support an approved addition of the missing repository while protecting every existing entry. CiCd must pin the released support and deliver the Tenants caller. Verify the main-only `hexalith-release` publisher and scoped registry access before separately authorized dispatch. |
| REQ-08 | Existing or newly authorized reader | Record approval and run links, immutable reference, retrieved SHA-256, version, revision, resolved dependencies, reviewer and UTC time. For OCI, pull the `linux/amd64` child by digest and compare source, version and full revision labels. Record the index separately. Exclude credentials and raw logs. |

Verify: Have the Backlog/5 reviewer retrieve the exact bytes from the receipt and reproduce the hash. Confirm that an existing match required no new publication and a denied lookup never triggered one.

## References

- Release — [Immutable v8.2.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0), [audited payload](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) and [CiCd inventory](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L75-L95)
- Registry — [Historical repository access](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L137-L144) and [reader exclusion from hosted verification](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/docs/verify-option-b1.md#L28)
- Publication — [Release selection](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.1/Github/lib/release_build.py#L140-L178), [Tenants enrollment](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/setup/Hexalith.Tenants.yml) and [backfill eligibility](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.3/Github/lib/container_backfill.py#L72-L90)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

The current Tenants workflows omit backfill. Enabling the caller alone would fail because Builds refuses any release already declaring a container. Keep any shared policy change with Builds and CiCd. Future Tenants enrollment cannot qualify this revision.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.
