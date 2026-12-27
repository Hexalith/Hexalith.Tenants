---
title: Supply the missing immutable Tenants 8.2.0 API artifact
type: chore
ticket: 8
created: '2026-12-20'
status: blocked
blocked_reason: "Publisher disabled. Build request withheld. The signed Administrator reply of 2026-12-27 passed Platform 4.34 checks 1, 2 and 4. Check 3 failed with password and TOTP. Requester approved the MFA change scope on 2026-12-27. Execution held pending a private, time-bound Platform decision and safeguards. Require tested recovery, passkey enrollment, enforced flow and fresh evidence. Identity and Registry exclusivity, legacy rights, first-write protection and publisher scope remain unverified. Require protected delivery, independent review, passing CI and fresh pull-only tag evidence."
baseline_revision: a26c4cbf3539457a7c9f346e59686bc0215e3798
route: oneshot
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md
  - _bmad-output/backlog/story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md
blocked_at: "2026-12-27"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**REQ-01 through REQ-08** in [Backlog/8](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md#requirements) govern sourcing and approval of the REST reader.

The requester selected **OCI only** for Hosted Operations on 2026-12-20 (REQ-04). The sole proposed destination is `registry.hexalith.com/tenants-api:8.2.0`. Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) with Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0 and Folders 2.7.1. Recover an existing match first. Do not produce a parallel bundle, rerun the release, switch credentials or publish locally.

</frozen-after-approval>

## Implementation Notes

**Clearance withheld.** The format decision grants no authority to build, publish, deploy or bootstrap. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) remains blocked, followed by [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md) and [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md).

### Read-only receipt (REQ-01–03)

Codex reviewed the following observations on 2026-12-20 using the configured Docker credential helper. Times are UTC.

| Time | Read | Result |
| --- | --- | --- |
| 15:39:36 | Docker Buildx inspected the exact API tag | Tag not found |
| 15:40:03 | Skopeo listed tags for the same repository | Read succeeded, 8.2.0 absent |
| 15:40:21 | Skopeo requested the raw 8.2.0 manifest | Credentials resolved, final result `manifest unknown` |

The tag was absent at lookup time. The [immutable release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) lists five packages and only the `tenants` domain image. Neither the [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) nor [release](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) artifact listings identified a separate reader. The [hosted receipt](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#hosted-verification-receipt) excludes it. Registry Operations still needs to attest the pull-only identity and Tenants Release must reconcile any separately held digest or build record. Stop on denied access, conflict or incomplete provenance.

### OCI handoff

1. **Hexalith.Builds** owns [backfill eligibility](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.3/Github/lib/container_backfill.py#L72-L90). The existing `tenants` entry triggers refusal. Support an explicitly approved missing repository while retaining the default refusal. Prove that existing entries, mismatched projects and conflicting destinations cannot be overwritten.
2. **Hexalith.CiCd** must pin released support and deliver the [Tenants caller](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/setup/Hexalith.Tenants.yml). Verify the main-only `hexalith-release` publisher and destination-scoped access. Keep publication credentials out of the build.
3. **Tenants Release** must recheck the destination and request explicit build approval if still missing. Build only the [API host](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) at `8e5b12d4081e4c1ce9695d299fd028054745fcda`. Require restore evidence for EventStore Client, Contracts, RestApi.Generators (private) and ServiceDefaults, all 7.2.0 (REQ-05).
4. **Publishing owner** must obtain separate approval for the exact artifact digest and destination before dispatch (REQ-06–07). If the tag appears, recover a proven match without writing or stop on conflict. Compare the [original inventory and domain digests](https://github.com/Hexalith/Hexalith.CiCd/blob/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L67-L85) before and after any addition. Preserve the release, tag and all five packages.

### Local preparation on 2026-12-20

The local Builds candidate limits the exception to the release and API target in `Github/lib/tenants-api-backfill.json`. It checks the original artifact, the five packages and domain inventory, checks API restore results, and refuses to copy over any existing tag. The local CiCd candidate separates the build and publication into two manual dispatches at the same main revision. See `docs/tenants-api-backfill.md` in Hexalith.CiCd for enrollment and operator checks.

All 27 focused Builds tests and three CiCd renderer tests passed. A disposable Tenants registration with candidate Builds files passed interface checks and actionlint. Existing rendered registrations passed the parity check. These tests used local fixtures. The pinned CiCd version v6.22.4 still lacks the change, so Tenants enrollment remains off. No release, API build, publication, deployment or bootstrap occurred.

### Delivery and access review on 2026-12-20

This receipt supersedes the earlier preparation and release status. [Builds v6.23.0](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.0) is immutable at `2856ebb36645506e580277fee2cbc6fef3a8c3a4`. Its [main CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50669332216) and [release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/50671532590) passed. [CiCd #36](https://github.com/Hexalith/Hexalith.CiCd/pull/36) pinned that revision. [Delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50676572673) installed the [manual workflow](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/.github/workflows/container-backfill.yml) with the same pin for both phases. The delivered blob matched the reviewed file.

Codex checked the following at UTC times on 2026-12-20.

| Time | Finding |
| --- | --- |
| 21:03:28 | Passing Docker's configuration directly to Skopeo failed with `authentication required`. The lookup stopped. |
| 21:29:24 | A temporary registry-specific mapping to the same Docker helper restored authenticated reads. Skopeo listed tags without 8.2.0 and returned `manifest unknown` for the exact tag. The live registry access policy at resource version `61004838` identifies that account as an administrator. This observation cannot attest pull-only access. No mapping or credential was retained. |
| 21:29:58 | GitHub readback confirmed that only `main` can use `hexalith-release`, with one required reviewer, self-review blocked and administrator bypass disabled. Another operator must dispatch publication. The environment also gates regular Tenants releases. The backfill workflow had zero runs. |

### Hosted pull-only receipt on 2026-12-20

At 21:58:55 UTC, [CiCd run 50685462658, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50685462658/attempts/1) confirmed **absence** of `registry.hexalith.com/tenants-api:8.2.0`. The authenticated tag list omitted 8.2.0 and the exact manifest returned HTTP 404 `MANIFEST_UNKNOWN`. This supersedes the earlier local lookup for REQ-01. The [manual check](https://github.com/Hexalith/Hexalith.CiCd/blob/d2191b38f7f1ba695c3636c6353fbae1d2944354/tools/check_tenants_api_tag.py) verified the approved pull identity before connecting. Codex reviewed the result and checked the registry policy at revision `61004838` before and after the run. The identity had only read grants, including on `tenants-api`, and no administrator role.

The [publisher environment](https://github.com/Hexalith/Hexalith.Tenants/settings/environments/27510578803/edit) still required the sole designated reviewer, with self-review and administrator bypass disabled and only `main` allowed. No backfill run was dispatched. The [8.2.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) still lists only the domain image. The CI and release artifact listings contained no separate API reader.

Keep clearance withheld pending reconciliation of owner-held provenance and confirmation of destination-only publisher scope and protection against concurrent overwrites. The documented publisher has update permission on both `tenants` and `tenants-api`. Neither the environment rule nor a tag check establishes registry immutability. Build and publication still require separate approvals.

### Read-only recheck on 2026-12-22

Codex reviewed [hosted lookup 51017606890](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51017606890) at 09:04:25 UTC. The approved pull-only tag list omitted 8.2.0 and the manifest returned HTTP 404 `MANIFEST_UNKNOWN`. The original release inventory still lists only `tenants`. No Tenants backfill run or archived backfill artifact was found.

The [Tenants caller](https://github.com/Hexalith/Hexalith.Tenants/blob/067867c29128e1a5526938601a0e4a0d3c9a24fd/.github/workflows/container-backfill.yml) now pins immutable [Builds v6.23.1](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.1) for both phases. The frozen API source and platform are unchanged. [CI on that main revision](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50780933910/job/156706851273) failed in the ordinary integration hook. Recheck the selected main revision before dispatch.

The main-only environment still requires a separate reviewer and blocks administrator bypass. Registry policy revision `61004838` still grants the publisher update access to both repositories. No image operation was dispatched.

### Approval review on 2026-12-23

[Hosted CI passed on `8564b69e`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51019878778). The [pull-only lookup](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51290846988/attempts/1) confirmed absence at 08:52:46 UTC. The [story](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md#execution-plan) records the remaining registry and release-owner checks. Approval covers replanning only. No build request was open.

## File List

The [initial delivery](https://github.com/Hexalith/Hexalith.Tenants/commit/707c36036932ed7799e8cb9e030e5ce4a0a315bc) and [v6.23.1 update](https://github.com/Hexalith/Hexalith.Tenants/commit/067867c29128e1a5526938601a0e4a0d3c9a24fd) changed these managed Tenants paths and the Builds pointer below.

- `.github/hexalith-ci.json`
- `.github/workflows/ci.yml`
- `.github/workflows/container-backfill.yml`
- `.github/workflows/release.yml`

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) includes every changed pointer from `a26c4cbf` through `212e0613`. CiCd delivered Builds. The EventStore host alignment and the reference syncs are separate work. These entries record existing history only. They authorize no dependency changes.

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
| `references/Hexalith.AI.Tools` | `22a9db454b9b6e3a31a4ead2194ac1ce960de731` | `8b65088a6a606b48eacf2b42e440f4f173d02f1c` |
| `references/Hexalith.Builds` | `27a6f6b1123fdc961388b149a0145ffa406a9f97` | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` |
| `references/Hexalith.CiCd` | `3d6b34372186124ef1e0e25d86c622ec2e2c80c8` | `42c40d695232f76a1421882595e3510c04d0209b` |
| `references/Hexalith.Commons` | `d4ff44cbd889c142732f8161f2f98ea618b2d1f3` | `72cf348dba064fa1cb46540e89053530aa4e82e9` |
| `references/Hexalith.EventStore` | `713f7c77071133f39b4246d3fc15b7ec63d9880f` | `2ecaf16cdea445be8310d0a1666528f8ddfd50a5` |
| `references/Hexalith.FrontComposer` | `74105034a02ee125c3ad18a2947767c95717823b` | `2f3e33125ac13f794d391e5eaf3915aef389294e` |
| `references/Hexalith.McpCli` | `b2962ecae7691a0275bda1a092b980ae600384bd` | `417a214c77e9cdee44260d1cbd2ca2bca0c61123` |
| `references/Hexalith.Memories` | `f9cdd3fdd33796254aae4853b7e9429a16bb5829` | `410ac28a8a70ce110a7a097b8df3a3fa9fa9d3f9` |
| `references/Hexalith.Platform` | `da8857b8c19e0cd40f6c3b9e40ac9b80fd186703` | `986d16de32d20ddb5dcbc1fcad599fdcd11749cd` |
| `references/Hexalith.PolymorphicSerializations` | `42d990413c128f735d73cbffa4382d7a8a617d03` | `52ab88703ca56fdc383a29bd72c55d037d38abf0` |

## Completion Notes List

CiCd advanced Builds to v6.23.0 for the backfill and then to v6.23.1. The source syncs in `3918d91c` and `31c2d498` and separate EventStore alignments account for the other nine entries. No other dependency change belongs to this task. The [current story](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact.md#execution-plan) supersedes earlier delivery and lookup status.

## Verification

The Tenants rebase replaced the original baseline `d6e99b72d774d3caffa02af5e41c2b2c340e5dcb` with its patch-equivalent commit recorded above. It directly precedes the [sourcing record](https://github.com/Hexalith/Hexalith.Tenants/commit/338f14bf7face323cb391187f852bbdea8e44ee3). For the original audit, use the plan snapshot from `bf006e4e` with `--ref 338f14bf7face323cb391187f852bbdea8e44ee3`. The working plan now records the full range through `212e0613`.

For REQ-08, record the index separately and retrieve the `linux/amd64` child by digest. Verify its source, version and full revision labels against the approved build. Include the immutable child reference, retrieved SHA-256, restore evidence, run and approval links, reviewer and UTC time in the redacted receipt. Exclude credentials and raw logs. The Backlog/5 reviewer must independently retrieve the same bytes and reproduce the hash before fixture verification.
