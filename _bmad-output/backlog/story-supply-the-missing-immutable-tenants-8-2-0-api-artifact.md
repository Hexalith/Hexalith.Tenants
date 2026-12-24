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

**Build approval request withheld.** The [hosted pull-only check](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51290846988/attempts/1) confirmed that `registry.hexalith.com/tenants-api:8.2.0` was absent at 08:52:46 UTC on 2026-12-23. [Hosted CI passed](#current-tenants-ci).

**Next action for Registry Operations.** Supply a redacted policy revision showing that the backfill publisher can write only to `tenants-api` and that the registry refuses replacement even if another writer creates the tag during publication. The release environment also serves ordinary releases. Coordinate any separate credential binding with CiCd to preserve those releases.

**In parallel, Tenants Release** must check for any separately held digest, archive or build record and record the result. Recover a proven match without writing. Stop on conflict, refusal or incomplete evidence.

### Evidence reviewed on 2026-12-23

| Gate | Finding |
| --- | --- |
| Reader | Codex reviewed the [lookup job](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51290846988/job/158441412526) at [CiCd revision `17e799e7`](https://github.com/Hexalith/Hexalith.CiCd/blob/17e799e768d51c58dde637f3d99e0fb4bae194be/tools/check_tenants_api_tag.py). The authenticated tag list omitted 8.2.0 and the exact manifest returned HTTP 404 `MANIFEST_UNKNOWN`. At 08:53 UTC GitHub showed zero backfill runs and no `hexalith-container-backfill` artifact. |
| Registry | At 08:50 UTC Codex verified the hosted identity had read-only access to `tenants-api` and no admin grant. In Zot policy revision `61004838`, the [documented publisher](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L83-L99) still had read, create and **update** on both `tenants` and `tenants-api` and their subpaths. Workflow serialization and the [pre-copy check](https://github.com/Hexalith/Hexalith.Builds/blob/77f4b55bf596b7bd2a06cc70bcebb0a0d95b05ba/Github/lib/oci_publish.py#L151-L155) leave a race with other writers. [Tag immutability](https://zotregistry.dev/v2.1.4/articles/immutable-tags/) remains unproven. |
| Environment | At 08:49 UTC the [release environment](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release) required one reviewer, prevented self-review and disabled administrator bypass. Its [only branch policy](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release/deployment-branch-policies) allowed `main`. A different operator must dispatch publication. |
| Tooling | [Builds v6.23.1](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.1) is immutable at `77f4b55bf596b7bd2a06cc70bcebb0a0d95b05ba` with passing [CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50681860429) and [Release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50764888347). Its [exception](https://github.com/Hexalith/Hexalith.Builds/blob/77f4b55bf596b7bd2a06cc70bcebb0a0d95b05ba/Github/lib/tenants-api-backfill.json) and backfill implementation are unchanged from [v6.23.0](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20). On 22 December the release verifier passed against the live release, tag and ancestry. Four reader tests passed with fixtures. |
| Delivery | [CiCd delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50777498343) installed the [Tenants caller](https://github.com/Hexalith/Hexalith.Tenants/blob/067867c29128e1a5526938601a0e4a0d3c9a24fd/.github/workflows/container-backfill.yml) at `067867c2`. Both phases pin the v6.23.1 SHA. The caller and configuration matched the [rendered files](https://github.com/Hexalith/Hexalith.CiCd/tree/c17669f0edc44ad86be986d9caf31b857ad45b5a/rendered/Hexalith.Tenants/.github) byte for byte. |

### Current Tenants CI

[Hosted CI passed](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51019878778) on `main` at `8564b69ea154af8a439364dc8231d27570369b6d`. This resolves the [integration failure](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50780933910/job/156706851273) by aligning the EventStore host with the current 7.5.1 package. The workflow and configuration still match [CiCd main at review](https://github.com/Hexalith/Hexalith.CiCd/tree/17e799e768d51c58dde637f3d99e0fb4bae194be/rendered/Hexalith.Tenants/.github).

In a disposable checkout of `8564b69e`, all four runtime manifests passed with the matching 7.5.1 host and McpCli 6.0.0. The ordinary suite (`python3 scripts/run-product-integration.py --ordinary-only`) passed all 808 tests with zero skips.

### Frozen release evidence

The immutable [Tenants v8.2.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (ID `489324127`), tag, [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148) agree on `8e5b12d4081e4c1ce9695d299fd028054745fcda`. The [archive](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) still matches the reviewed digest `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`. On 20 December Codex verified the bytes, all five NuGet packages and the [original domain index and child](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L67-L85). The sole image was `tenants`. The [8.2.3 API](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.3) cannot substitute for this reader.

### Handoff

1. **Before requesting a build**, verify both owner records above and recheck the live main SHA, workflow pins, CI and protections. Repeat the [hosted lookup](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/docs/tenants-api-backfill.md#check-the-tag-before-requesting-a-build) immediately before the request. Record UTC time, reviewer and result. If the reader exists, recover its provenance and go directly to step 4.
2. **Build only** — After confirmed absence and passing prerequisites, request explicit approval for one [manual build](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/docs/tenants-api-backfill.md#two-manual-dispatches) on the reviewed Tenants main SHA. Record the approver, time, scope and decision link before dispatch. Use `phase=build`, leave all three artifact fields empty and supply no publication credentials. Build only the [8.2.0 API host](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) for `linux-x64`. Compare the project, revision, resolved pins and OCI digests in `backfill-manifest.json` with the approval and archive. Record the successful run, `hexalith-container-backfill` artifact ID, archive SHA-256, index and child digests.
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

### Lookup evidence

Only a successful authenticated list omitting 8.2.0 together with HTTP 404 `MANIFEST_UNKNOWN` on the exact manifest establishes absence. A present tag needs a consistent digest and original build evidence. Earlier local authentication errors and administrator reads are historical diagnostics.

## References

- Release — [Option B1 and domain image digests](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) and [hosted reader exclusion](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/docs/verify-option-b1.md#independent-review)
- Controls — [CiCd recovery procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/docs/tenants-api-backfill.md), [GitHub environment protection rules](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments#deployment-protection-rules) and [Builds restore checks](https://github.com/Hexalith/Hexalith.Builds/blob/77f4b55bf596b7bd2a06cc70bcebb0a0d95b05ba/Github/lib/container_backfill.py#L85-L109)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

Decision: 2026-12-20 — The [OCI-only decision and later authenticated lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent) supersede the initial format question and inconclusive 401. The tag was absent at lookup time. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), all existing releases and McpCli pins. Later API enrollment and [Backlog/4 clearance](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot qualify this reader. Neither image approval has been granted.

Decision: 2026-12-20 — The [delivery and access receipt](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) supersedes the earlier candidate and enrollment steps. Withhold the build request until the registry and release owners supply the missing evidence. Keep [Folders 5.13 and McpCli 6.1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds) on hold and leave the [McpCli 6.0.0 pin](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/Directory.Build.props#L5) unchanged until upstream qualification passes.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.

Decision: 2026-12-22 — Accept the hosted absence evidence for REQ-01. The main branch’s EventStore alignment concerns current CI only. Preserve the 8.2.0 release’s EventStore 7.2.0 dependencies and all approval boundaries.

Decision: 2026-12-23 — Treat the requester’s “approve” as acceptance of the replan only. No specific build request was open. The reply supplies no release-owner provenance or registry policy evidence. Keep build, publication, deployment and bootstrap subject to separate approvals.

## File List

The story and its [plan](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#verification) record this correction. The plan lists the CiCd-managed workflow changes.

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) includes every changed pointer from `fb0ceac8` through `8564b69e`. CiCd delivered Builds. The EventStore host alignment and the reference syncs are separate work. These entries record existing history only. They authorize no dependency changes.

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
| `references/Hexalith.AI.Tools` | `22a9db454b9b6e3a31a4ead2194ac1ce960de731` | `26606bfe2115c188533dec7eb19616b672894fec` |
| `references/Hexalith.Builds` | `651ce6b45ea853d3d03bb09c785396b861e60b2d` | `77f4b55bf596b7bd2a06cc70bcebb0a0d95b05ba` |
| `references/Hexalith.CiCd` | `3d6b34372186124ef1e0e25d86c622ec2e2c80c8` | `34a3f69150cd14614d5443696dd2298037961c32` |
| `references/Hexalith.Commons` | `d4ff44cbd889c142732f8161f2f98ea618b2d1f3` | `516b07c782814610710d5d6c99bfa407c7bbabed` |
| `references/Hexalith.EventStore` | `713f7c77071133f39b4246d3fc15b7ec63d9880f` | `964bf9c0576b0918533f045e5fd0177106a284df` |
| `references/Hexalith.FrontComposer` | `74105034a02ee125c3ad18a2947767c95717823b` | `c2ff0fe2d225ff0aeef5579629bc70eb91dbc5e1` |
| `references/Hexalith.McpCli` | `b2962ecae7691a0275bda1a092b980ae600384bd` | `f0bf270054075a47e6e24b3204751839061c67ce` |
| `references/Hexalith.Memories` | `f9cdd3fdd33796254aae4853b7e9429a16bb5829` | `5f3c8c565b0681ee38b8d6d5feb81143301c00d3` |
| `references/Hexalith.Platform` | `da8857b8c19e0cd40f6c3b9e40ac9b80fd186703` | `d7e06a172732a86dd041eed880641795c1aebcde` |
| `references/Hexalith.PolymorphicSerializations` | `42d990413c128f735d73cbffa4382d7a8a617d03` | `962b7f295567c7cec67ba5d796d52e3f30eb554f` |
