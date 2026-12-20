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

Tenants Release supplies the immutable OCI reader and verified build evidence to [Backlog/5](story-supply-the-matching-tenants-rest-reader.md). Recover a proven match first. The [execution plan](#execution-plan) keeps both image approvals pending.

## Execution plan

**Next — Hexalith.Builds Release** can proceed through the normal release process for [main revision d87dd483](https://github.com/Hexalith/Hexalith.Builds/commit/d87dd4836618626c1c201135181aba882ea052dc). It includes the additional Tenants backfill tests and passed [hosted CI on attempt 1](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50665640480). If the selected source changes, require passing CI on that exact revision. Image build and publication remain unauthorized.

### Evidence checked 2026-12-20 at 19:10 UTC

| Gate | Finding |
| --- | --- |
| Builds support | [PR #304](https://github.com/Hexalith/Hexalith.Builds/pull/304) merged at [32b098bb](https://github.com/Hexalith/Hexalith.Builds/commit/32b098bb55a5041337137ccbf37d6a605216a700). The [exception](https://github.com/Hexalith/Hexalith.Builds/blob/867cf31a278e9dd0357b81bdb4930ff3ff106417/Github/lib/tenants-api-backfill.json) binds the API host, release, original archive, inventory and four dependencies. |
| Main CI | [PR #306, the operator guide](https://github.com/Hexalith/Hexalith.Builds/pull/306), merged at [867cf31a](https://github.com/Hexalith/Hexalith.Builds/commit/867cf31a278e9dd0357b81bdb4930ff3ff106417). The [sample module guard](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50663116042/job/156330125588) rejected the default merge subject with `subject-empty` and `type-empty`. The [corrective commit](https://github.com/Hexalith/Hexalith.Builds/commit/eb67ea70bbd960e6efe1918c8f8783edaeabaedd) passed [main CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50664201442), including the [same guard](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50664201442/job/156333529597) after pinned commitlint 21.3.0 accepted its complete message with zero errors and warnings. |
| Qualified release | None containing the exception. The latest immutable [v6.22.4](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.22.4) at `27a6f6b1` predates the merge and [refuses the existing domain image](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.4/Github/lib/container_backfill.py#L88-L89). |
| CiCd delivery | [Delivery succeeded](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50655130566) at `e0c404d8` with [v6.22.4 pinned](https://github.com/Hexalith/Hexalith.CiCd/blob/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/builds-version) and [Tenants backfill disabled](https://github.com/Hexalith/Hexalith.CiCd/blob/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/setup/Hexalith.Tenants.yml). The [rendered workflows](https://github.com/Hexalith/Hexalith.CiCd/tree/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/rendered/Hexalith.Tenants/.github/workflows) match [Tenants main](https://github.com/Hexalith/Hexalith.Tenants/tree/eb748affd2a481faedfbecbdecaea7c349daa2b4/.github/workflows). Only CI and Release are present. |

### Handoff

1. **Builds Release** qualifies a new immutable release through the normal release process. Record the tag, source SHA, CI and release runs. Confirm the tag contains the exception and enforces it in both preparation and publication.
2. **Hexalith.CiCd** verifies the [release and tag](https://github.com/Hexalith/Hexalith.CiCd/blob/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/docs/nightly.md#builds-bumps-and-rollback), advances `builds-version`, enables `containerBackfill: true` in Tenants setup, regenerates, validates and delivers. Check the actual Tenants caller pins both phases to that same Builds SHA. Require main-only `hexalith-release` review, destination-scoped credentials and registry protection against concurrent overwrites.
3. **Registry Operations and Tenants Release** can reconcile the [earlier lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#implementation-notes) and any separately held provenance now. Attest pull-only access and repeat the authenticated read before requesting a build. Recover a proven match without writing and proceed directly to step 6. Stop on denied access, conflict or incomplete evidence.
4. **Tenants Release** requests explicit **build approval** only after confirmed absence and delivery. Follow the [two-dispatch procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/docs/tenants-api-backfill.md#two-manual-dispatches). Build only the REQ-05 host without publication credentials. Verify the manifest and record the successful run, artifact ID, archive SHA-256, index and child digests.
5. **Publishing owner** obtains separate **publication approval** for that exact archive and `registry.hexalith.com/tenants-api:8.2.0`. Use the same Tenants main SHA and approved run, ID and digest. Stop if main advances or the destination is occupied. Never overwrite. Compare the original inventory and domain digests before and after.
6. **Tenants Release** verifies REQ-08 and records the redacted receipt. Keep Backlog/5 blocked until provenance is verified and its reviewer independently reproduces the child hash. Deployment and hosted proof remain downstream.

## Requirements

- **REQ-01** WHEN sourcing the reader, Registry Operations shall record an authenticated read-only lookup of `registry.hexalith.com/tenants-api:8.2.0`.
- **REQ-02** IF a matching reader already exists, THEN Tenants Release shall recover its original provenance without rebuilding it.
- **REQ-03** IF access fails, evidence conflicts or provenance remains incomplete, THEN Tenants Release shall withhold clearance.
- **REQ-04** IF absence is confirmed, THEN Hosted Operations shall use the recorded OCI-only decision.
- **REQ-05** WHEN producing a missing reader, the publishing owner shall obtain explicit build approval before building only the API host from the approved release revision and dependency pins.
- **REQ-06** BEFORE any new publication, the publishing owner shall obtain explicit authorization for the exact artifact and destination.
- **REQ-07** IF the destination conflicts with the approved artifact, THEN the publisher shall refuse the write.
- **REQ-08** WHEN approving a reader, Tenants Release shall supply a redacted record binding the retrieved bytes to the approved build.

## Invariants & Boundaries

Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision), the immutable release and tag, the domain image and all five NuGet packages. No version substitution, release rerun, credential switching, local publication, deployment or bootstrap. Backlog/5 owns fixture verification.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–03 | Approved pull-only identity and exact manifest lookup | Record UTC time, reviewer and redacted result. Check any separately recorded digest or bundle with the publishing owner. A matching reader goes directly to approval. A refusal, timeout, conflicting artifact or located reader without build evidence stops the handoff and any write. |
| REQ-04–05 | Confirmed absence and no matching owner record | Require the selected OCI target. Without build approval, stop before dispatch. Build approval alone never permits publication. |
| REQ-05 | Tenants 8.2.0 at `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Compare the release tag and build source. Check the API host identity and actual restore evidence for EventStore Client, Contracts, RestApi.Generators and ServiceDefaults at 7.2.0, including the private generator. Reject drift. |
| REQ-06–07 | Missing reader, recorded format decision and proposed destination | Keep build credentials separate from publication. Require approval for the specific write and a protected publisher scoped to that destination. Withhold on missing approval. Verify a conflicting destination stays unchanged. |
| REQ-06–07 | OCI required | Builds must first support an approved addition of the missing repository while protecting every existing entry. CiCd must pin the released support and deliver the Tenants caller. Verify the main-only `hexalith-release` publisher and scoped registry access before separately authorized dispatch. |
| REQ-08 | Existing or newly authorized reader | Record approval and run links, immutable reference, retrieved SHA-256, version, revision, resolved dependencies, reviewer and UTC time. For OCI, pull the `linux/amd64` child by digest and compare source, version and full revision labels. Record the index separately. Exclude credentials and raw logs. |

Verify: Have the Backlog/5 reviewer retrieve the exact bytes from the receipt and reproduce the hash. Confirm that an existing match required no new publication and a denied lookup never triggered one.

## References

- Release — [Immutable v8.2.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0), [audited payload](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) and [CiCd inventory](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L75-L95)
- Registry — [Historical repository access](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L137-L144) and [reader exclusion from hosted verification](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/docs/verify-option-b1.md#L28)
- Publication — [Original release selection](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.1/Github/lib/release_build.py#L140-L178), [CiCd enrollment checks](https://github.com/Hexalith/Hexalith.CiCd/blob/e0c404d885e6788ecc59f3fbac5b3c935abf7c38/tools/render.py#L757-L778) and [merged publisher checks](https://github.com/Hexalith/Hexalith.Builds/blob/3fce9e6f485dd58c6e91db00773b990796ea6ab5/Github/lib/container_backfill.py#L309-L395)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

Decision: 2026-12-20 — The [OCI-only decision and later authenticated lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent) supersede the initial format question and inconclusive 401. The tag was absent at lookup time. The execution plan supersedes the local preparation status. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), all existing releases and McpCli pins. Future API enrollment and [Backlog/4 clearance](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot qualify this reader. Neither image approval has been granted.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.
