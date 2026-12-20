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

Tenants Release recovers an existing immutable OCI reader and supplies verified build evidence to [Backlog/5, REST reader verification](story-supply-the-matching-tenants-rest-reader.md). If the reader is missing, build and publication require separate human approvals.

## Execution plan

**Blocked before the build approval request.** Registry Operations must check `registry.hexalith.com/tenants-api:8.2.0` with an approved pull-only identity and document how the registry prevents concurrent replacement. In parallel, Tenants Release must reconcile any separately held digest, archive or build record. The [operator procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/docs/tenants-api-backfill.md#before-enrollment) requires both checks.

### Evidence checked 2026-12-20 UTC

| Gate | Finding |
| --- | --- |
| Release tooling | Immutable [Builds v6.23.0](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.0) and tag resolve to `2856ebb36645506e580277fee2cbc6fef3a8c3a4`. [CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50669332216) and [Release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50671532590) passed at that SHA. The [released exception](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/tenants-api-backfill.json) matches the original artifact, inventory, target and dependencies. [Preparation](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/container_backfill.py#L130-L155) and [publication](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/container_backfill.py#L309-L372) both enforce it. The pinned release verifier passed against the live GitHub release, tag and main ancestry. All four [reader tests](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/tests/test_container_backfill.py#L269) passed locally with fixtures. |
| Delivery | [CiCd #36](https://github.com/Hexalith/Hexalith.CiCd/pull/36) pinned [v6.23.0](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/builds-version) and [enabled Tenants](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/setup/Hexalith.Tenants.yml). [Delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50676572673) succeeded. The [caller delivered to Tenants main at `707c3603`](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/.github/workflows/container-backfill.yml) and configuration match [CiCd’s rendered files](https://github.com/Hexalith/Hexalith.CiCd/tree/34a3f69150cd14614d5443696dd2298037961c32/rendered/Hexalith.Tenants/.github) byte for byte. Both phases pin the same Builds SHA. The [manual workflow](https://github.com/Hexalith/Hexalith.Tenants/actions/workflows/container-backfill.yml) was active with zero runs at 21:35. |
| Tenants release | The immutable [v8.2.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (ID `489324127`), tag, [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) and [successful publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148) agree on `8e5b12d4081e4c1ce9695d299fd028054745fcda`. Codex rehashed [archive 17319498101](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) as `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`. All five package bodies and NuGet.org archive hashes matched the publication receipt. The sole image was `tenants`. Its archived index and amd64 child matched the [original digests](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L67-L85). [8.2.3](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.3) includes the API at a different version. |
| Reader lookup | The [21:29:24 receipt](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) found no `8.2.0` tag and returned `manifest unknown` under an administrator identity. Codex’s default Skopeo reads at 21:29:45 and 21:30:00 both [failed authentication](#lookup-commands). Current absence under an approved pull-only identity remains unverified. No separate reader appeared in the release or CI artifacts. Owner confirmation remains open. |
| Environment | At 21:32:48 the [GitHub environment](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release) required one reviewer, prevented self-review and disabled administrator bypass. Its [sole branch policy](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release/deployment-branch-policies) allowed `main`. The publication dispatcher must differ from the reviewer. |
| Registry | At 21:33:26 Codex read Zot policy revision `61004838`. The [documented publisher](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L83-L99) had read, create and **update** on both `tenants` and `tenants-api` and their subpaths. Destination-only authority and [tag immutability](https://zotregistry.dev/v2.1.4/articles/immutable-tags/) remain unproven. Workflow serialization and the [pre-copy check](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/oci_publish.py#L151-L155) cannot exclude another writer. No write test was performed. |

[Tenants CI for the delivery commit](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50679495116/job/156381592723) failed during ordinary integration. Track this separately from the green 8.2.0 release checks. Recheck the live main SHA, workflow pins, CI result and protections before any request.

### Handoff

1. **Registry Operations** records the UTC time, redacted reviewer and confirmed pull-only scope for a successful tag listing and exact manifest lookup. Provide evidence that the publisher is scoped to the destination and an existing version cannot be replaced even by a concurrent write. **Tenants Release** checks owner records. Recover a proven match without building or writing. Stop on refusal, conflicting evidence or missing provenance.
2. **Build only** — Once all prerequisites pass and absence is confirmed, request explicit approval for one [manual build](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/docs/tenants-api-backfill.md#two-manual-dispatches) on the reviewed Tenants main SHA. Record the approver, time, scope and decision link before dispatch. Use `phase=build`, leave all three artifact fields empty and supply no publication credentials. Build only the [8.2.0 API host](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) for `linux-x64`. Compare the project, revision, resolved pins and OCI digests in `backfill-manifest.json` with the approval and archive. Record the successful run, `hexalith-container-backfill` artifact ID, archive SHA-256, index and child digests.
3. **Publication** — Obtain separate approval binding that exact archive to `registry.hexalith.com/tenants-api:8.2.0`. Use `phase=publish` at the same main SHA with `artifact-run`, `artifact-id` and the full `sha256:`-prefixed `artifact-digest`. Require environment review. Stop on main drift, expired evidence or any occupied tag. Compare the release inventory and domain digests before and after.
4. **Reader handoff** — Verify REQ-08 for recovered or newly published bytes. Keep [fixture verification](story-supply-the-matching-tenants-rest-reader.md) blocked until the approved receipt and independent hash check. [Deployment with bootstrap disabled](story-prepare-the-isolated-delegated-bootstrap-deployment.md) and [hosted bootstrap](story-prove-hosted-delegated-authority-and-record-the-receipt.md) each require separate approval.

## Requirements

- **REQ-01** WHEN sourcing the reader, Registry Operations shall record an authenticated read-only lookup of `registry.hexalith.com/tenants-api:8.2.0`.
- **REQ-02** IF a matching reader already exists, THEN Tenants Release shall recover its original provenance without rebuilding it.
- **REQ-03** IF access fails, evidence conflicts or provenance remains incomplete, THEN Tenants Release shall withhold clearance.
- **REQ-04** IF absence is confirmed, THEN Hosted Operations shall use the recorded OCI-only decision.
- **REQ-05** BEFORE building the missing reader, the publishing owner shall obtain explicit build approval limited to the API host, release revision and dependency pins.
- **REQ-06** BEFORE any new publication, the publishing owner shall obtain explicit authorization for the exact artifact and destination.
- **REQ-07** IF the destination tag exists, THEN the publisher shall refuse the write.
- **REQ-08** WHEN approving a reader, Tenants Release shall supply a redacted record binding the retrieved bytes to the approved build.

## Invariants & Boundaries

Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision), the immutable release and tag, the domain image and all five NuGet packages. No version substitution, release rerun, credential switching, local publication, deployment or bootstrap. Backlog/5 owns fixture verification.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–03 | Approved pull-only identity and exact manifest lookup | Record UTC time, reviewer and redacted result. Check any separately recorded digest or bundle with the publishing owner. Recover a proven match for REQ-08 without a new build or write. A refusal, timeout, conflicting artifact or located reader without build evidence stops the handoff and any write. |
| REQ-04–05 | Confirmed absence and no matching owner record | Require the OCI target, verified protections and explicit build approval. Stop before dispatch if any is missing. Build approval alone never permits publication. |
| REQ-05 | Tenants 8.2.0 at `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Match dated build approval to the API host and release SHA before dispatch. Require the pinned restore check to pass on every target. Compare the manifest’s `resolvedDependencies` with EventStore Client, Contracts, RestApi.Generators (private) and ServiceDefaults, all 7.2.0. |
| REQ-06–07 | Missing reader, recorded format decision and proposed destination | Keep build credentials separate from publication. Require approval for the specific write and a protected publisher scoped to that destination. Withhold on missing approval. Verify even an identical existing tag stays unchanged. |
| REQ-05–07 | Missing review, unverified registry protections, mismatched SHA or substituted archive | Withhold approval. Require both phases to pin the reviewed Builds revision. Match the completed build on the same main SHA to the unexpired archive ID and digest. |
| REQ-08 | Existing or newly authorized reader | Record approval and run links, immutable reference, retrieved SHA-256, version, revision, resolved dependencies, reviewer and UTC time. For OCI, pull the `linux/amd64` child by digest and compare source, version and full revision labels. Record the index separately. Exclude credentials and raw logs. |

Verify: Have the Backlog/5 reviewer retrieve the exact bytes from the receipt and reproduce the hash. Confirm that an existing match required no new publication and a denied lookup never triggered one.

### Lookup commands

Both reads exited 1 with `authentication required` in the default session. Neither establishes absence. No credentials were changed.

```sh
skopeo list-tags docker://registry.hexalith.com/tenants-api
skopeo inspect --raw docker://registry.hexalith.com/tenants-api:8.2.0
```

## References

- Release — [Option B1 and domain image digests](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) and [hosted reader exclusion](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/docs/verify-option-b1.md#independent-review)
- Controls — [CiCd recovery procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/34a3f69150cd14614d5443696dd2298037961c32/docs/tenants-api-backfill.md), [GitHub environment protection rules](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments#deployment-protection-rules) and [Builds restore checks](https://github.com/Hexalith/Hexalith.Builds/blob/2856ebb36645506e580277fee2cbc6fef3a8c3a4/Github/lib/container_backfill.py#L85-L109)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

Decision: 2026-12-20 — The [OCI-only decision and later authenticated lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent) supersede the initial format question and inconclusive 401. The tag was absent at lookup time. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), all existing releases and McpCli pins. Later API enrollment and [Backlog/4 clearance](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot qualify this reader. Neither image approval has been granted.

Decision: 2026-12-20 — The [delivery and access receipt](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) supersedes the earlier candidate and enrollment steps. Withhold the build request until the registry and release owners supply the missing evidence. Keep [Folders 5.13 and McpCli 6.1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds) on hold and leave the [McpCli 6.0.0 pin](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/Directory.Build.props#L5) unchanged until upstream qualification passes.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.

### Local validation on 2026-12-20

At `31c2d498` both checks below exited 1 on ten undeclared gitlink changes since the recorded baselines. Git history attributes all ten to separate commits. This replan changes no gitlinks. The [historical plan check](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#verification) at `338f14bf` passed.

```sh
python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md
python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md
```
