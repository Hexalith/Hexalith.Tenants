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

**Blocked. Build approval request withheld.** The [hosted pull-only check](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51584154792/job/159433276906) found `registry.hexalith.com/tenants-api:8.2.0` absent at 12:23:05 UTC on 2026-12-24. Two prerequisites remain open.

1. **Registry Operations with CiCd** — Provide a redacted policy revision and binding record showing that the backfill publisher can write only to `tenants-api` and that the registry rejects replacement even if another writer creates the tag during publication. Preserve ordinary releases that share the environment.
2. **Tenants Release, in parallel** — Record a dated owner check for a separately held digest, archive or build record. Recover a proven match without writing. Stop on conflict, refusal or incomplete evidence. If none exists, record that finding explicitly.

### Evidence reviewed on 2026-12-24

Codex reviewed the following evidence at 12:22–12:24 UTC. This updates the [blocked plan’s December 23 review](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#approval-review-on-2026-12-23) without changing its [OCI-only scope](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent).

| Gate | Finding |
| --- | --- |
| Reader | [CiCd attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51584154792/attempts/1) used the [approved pull identity](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/tools/check_tenants_api_tag.py). Its authenticated list omitted 8.2.0 and the exact manifest returned HTTP 404 `MANIFEST_UNKNOWN`. Zot policy revision `61004838` remained unchanged across the check. The reader had read access only and no administrator grant. |
| Registry | **Blocked.** The live policy still grants the [documented publisher](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L83-L99) read, create and **update** on both `tenants` and `tenants-api` and their subpaths. [Builds refuses an occupied tag](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/container_backfill.py#L369-L374), but another writer can act between [preflight and copy](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/oci_publish.py#L151-L155). Workflow serialization cannot establish [registry immutability](https://zotregistry.dev/v2.1.4/articles/immutable-tags/). |
| Environment | The [release environment](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release) requires one reviewer, prevents self-review and disables administrator bypass. Its [only branch policy](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release/deployment-branch-policies) allows `main`. Publication needs a dispatcher distinct from the sole reviewer. |
| Other copies | **Owner confirmation pending.** No separate API reader appeared among the original CI or release artifacts. GitHub returned zero [backfill runs](https://github.com/Hexalith/Hexalith.Tenants/actions/workflows/container-backfill.yml) and zero [backfill archives](https://api.github.com/repos/Hexalith/Hexalith.Tenants/actions/artifacts?name=hexalith-container-backfill). These inventories cannot rule out separately held evidence. |

### Current Tenants CI

[CiCd delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51555934676) installed the [manual caller](https://github.com/Hexalith/Hexalith.Tenants/blob/f5c1567052cf990b712c142bdabf527d0322ac18/.github/workflows/container-backfill.yml) on Tenants `main` at `f5c1567052cf990b712c142bdabf527d0322ac18`. [CI passed on that revision](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51559348790). The caller and configuration match the [CiCd rendering](https://github.com/Hexalith/Hexalith.CiCd/tree/144ef51db595c486f67c23ff43e9909d613f44cd/rendered/Hexalith.Tenants/.github) byte for byte.

Both phases and the committed Builds gitlink pin immutable [v6.23.2](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.2) at `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73` ([CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/51530932839), [Release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/51534036661)). Compared with the [original v6.23.0 delivery](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) at `2856ebb36645506e580277fee2cbc6fef3a8c3a4` (Builds), only the two caller pins changed. The Builds workflows, actions and [exact API exception](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/tenants-api-backfill.json) are unchanged. All 12 backfill and OCI publication fixture tests passed against v6.23.2. The local Builds checkout remains at v6.23.1. The story gitlink check passes against the committed revision and flags that pre-existing mismatch in the working tree.

### Frozen release evidence

The v6.23.2 verifier passed against the live immutable [Tenants v8.2.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (ID `489324127`), tag and main ancestry. [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148) passed at `8e5b12d4081e4c1ce9695d299fd028054745fcda`. The freshly downloaded [archive](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) matched `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`.

All five archived packages and their NuGet.org counterparts matched the [publication receipt](https://github.com/Hexalith/Hexalith.Tenants/releases/download/v8.2.0/hexalith-package-publication.v1.json). The only image was `tenants`. Its recomputed index, Linux amd64 child digest and source, version and revision labels matched the [Option B1 record](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision). The [8.2.3 API](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.3) cannot substitute for this reader.

### Handoff

1. **Before requesting a build**, verify both owner records above and recheck the live main SHA, workflow pins, CI and protections. Repeat the [hosted lookup](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md#check-the-tag-before-requesting-a-build) immediately before the request. Record UTC time, reviewer and result. If the reader exists, recover its provenance and go directly to step 4. Stop on any inconclusive result or drift.
2. **Build only** — After confirmed absence and passing prerequisites, request explicit approval for one [manual build](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md#two-manual-dispatches) on the reviewed Tenants main SHA. Record the approver, time, scope and decision link before dispatch. Use `phase=build`, leave all three artifact fields empty and supply no publication credentials. Build only the [8.2.0 API host](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) for `linux-x64`. Compare the project, revision, resolved pins and OCI digests in `backfill-manifest.json` with the approval and archive. Record the successful run, `hexalith-container-backfill` artifact ID, archive SHA-256, index and child digests.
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
- Controls — [CiCd recovery procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md), [GitHub environment protection rules](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments#deployment-protection-rules) and [Builds restore checks](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/container_backfill.py#L85-L109)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

Decision: 2026-12-20 — The [OCI-only decision and later authenticated lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent) supersede the initial format question and inconclusive 401. The tag was absent at lookup time. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), all existing releases and McpCli pins. Later API enrollment and [Backlog/4 clearance](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot qualify this reader. Neither image approval has been granted.

Decision: 2026-12-20 — The [delivery and access receipt](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) supersedes the earlier candidate and enrollment steps. Withhold the build request until the registry and release owners supply the missing evidence. Keep [Folders 5.13 and McpCli 6.1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds) on hold and leave the [McpCli 6.0.0 pin](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/Directory.Build.props#L5) unchanged until upstream qualification passes.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.

Decision: 2026-12-22 — Accept the hosted absence evidence for REQ-01. The main branch’s EventStore alignment concerns current CI only. Preserve the 8.2.0 release’s EventStore 7.2.0 dependencies and all approval boundaries.

Decision: 2026-12-23 — Treat the requester’s “approve” as acceptance of the replan only. No specific build request was open. The reply supplies no release-owner provenance or registry policy evidence. Keep build, publication, deployment and bootstrap subject to separate approvals.

Decision: 2026-12-24 — The delivered workflow satisfies the v6.23.0 tooling prerequisite. Keep Backlog/8 blocked on registry protections and owner-held provenance. Repeat the lookup immediately before any build request. Keep the [McpCli 6.0.0 pin](../../Directory.Build.props#L5) and other McpCli dependency pins unchanged pending [upstream qualification](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds).

## File List

This replan updates only this story. The [in-progress plan](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#verification) retains its historical evidence through `8564b69e`. The later [reference sync](https://github.com/Hexalith/Hexalith.Tenants/commit/e8788c660aa256dc930c1fad31670ead60f9bc47) and [CiCd delivery](https://github.com/Hexalith/Hexalith.Tenants/commit/f5c1567052cf990b712c142bdabf527d0322ac18) predate this review.

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) includes every changed pointer from `fb0ceac8` through committed `f5c15670`. CiCd delivered Builds. The EventStore host alignment and the reference syncs are separate work. These entries record existing history only. They authorize no dependency changes.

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
| `references/Hexalith.AI.Tools` | `22a9db454b9b6e3a31a4ead2194ac1ce960de731` | `c40c75dd9980c4acdd805bd13b33f4d907b04f4d` |
| `references/Hexalith.Builds` | `651ce6b45ea853d3d03bb09c785396b861e60b2d` | `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73` |
| `references/Hexalith.CiCd` | `3d6b34372186124ef1e0e25d86c622ec2e2c80c8` | `17e799e768d51c58dde637f3d99e0fb4bae194be` |
| `references/Hexalith.Commons` | `d4ff44cbd889c142732f8161f2f98ea618b2d1f3` | `785fbe07847a1a083bc29e1a9854db3459125086` |
| `references/Hexalith.EventStore` | `713f7c77071133f39b4246d3fc15b7ec63d9880f` | `964bf9c0576b0918533f045e5fd0177106a284df` |
| `references/Hexalith.FrontComposer` | `74105034a02ee125c3ad18a2947767c95717823b` | `c87d5308a65bea5503d0e49e5e4ddaa935e71742` |
| `references/Hexalith.McpCli` | `b2962ecae7691a0275bda1a092b980ae600384bd` | `2107b58c5797d1c8b3c1ec8d5ad6929f4b5be0dd` |
| `references/Hexalith.Memories` | `f9cdd3fdd33796254aae4853b7e9429a16bb5829` | `56244111062db874b5583a0ae46f74daca1fc13d` |
| `references/Hexalith.Platform` | `da8857b8c19e0cd40f6c3b9e40ac9b80fd186703` | `1e30c60f7fc89b98ce358fc900bbdd17faa037f4` |
| `references/Hexalith.PolymorphicSerializations` | `42d990413c128f735d73cbffa4382d7a8a617d03` | `df59ebdaa268da7cf026486c64b923892ec03f7a` |
