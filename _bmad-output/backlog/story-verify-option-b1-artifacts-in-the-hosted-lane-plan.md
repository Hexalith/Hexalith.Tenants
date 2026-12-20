---
title: Verify Option B1 artifacts in the hosted lane
type: chore
ticket: 4
created: '2026-12-20'
status: built
hosted_verification: passed
requester_signoff: approved
independent_review: waived_by_owner
artifact_clearance: approved
artifact_clearance_scope: "Option B1 artifacts only, run 50626933127, attempt 1"
baseline_revision: 9e46fd73d35721c34f1f49aae5d70cc403e49c23
route: oneshot
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08

**Problem:** The deployment operator needs a current [Backlog/4](story-verify-option-b1-artifacts-in-the-hosted-lane.md) verdict for the [approved set](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision).

**Approach:** Confirm the runner and pull-only access, reconcile Tenants CI and publication with the release tag, verify fresh package bytes and dependencies, and compare all five authenticated child pulls with their owner records. Withhold clearance on any missing or failed hosted check. Record a redacted receipt even if interrupted. Exclude cached evidence, credential changes, builds, Backlog/5 reader verification, deployment and bootstrap.

</frozen-after-approval>

## Implementation Notes

### Hosted verification receipt

**11 of 11 automated checks passed. The owner granted [artifact-only clearance](#owner-exception) for this attempt.** [Hosted attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/attempts/1) ran on a fresh GitHub-hosted `ubuntu-24.04` x64 VM from 12:45:43 to 12:46:57 UTC on 2026-12-20. [CiCd PR 35](https://github.com/Hexalith/Hexalith.CiCd/pull/35) supplied [workflow revision 64c4bc0573fca4495efe30f2bb7f2ff1cdff6621](https://github.com/Hexalith/Hexalith.CiCd/commit/64c4bc0573fca4495efe30f2bb7f2ff1cdff6621). Both approved pull secrets were available to CiCd.

- REQ-01, REQ-03, REQ-07 — Five fresh authenticated pulls passed, including Gateway. Each of the five child digests listed below matched the [owner record](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445) and [Gateway record](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474). All five manifests, configurations, seven layers per image, `linux/amd64` platforms and OCI source, version and full revision labels verified.
- REQ-02, REQ-05, REQ-06 — The tag, CI and publication matched the approved revision. The empty-cache restore and four package checks passed. Both Tenants hashes and all four nuspec commits matched. All five resolved Tenants EventStore dependencies were 7.2.0. Both Folders packages retained direct 7.1.0 dependencies. Folders hashes are observations only.
- REQ-04, REQ-08 — The [redacted artifact](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/artifacts/17366800400) contains the detailed comparisons from this attempt. Verified archive SHA-256 `60d1e86117220ad22c6006a7908b900de66e5524b5d1258effe583e5a5fcbee5` and extracted JSON SHA-256 `31e41f4abe133f91a5c940ab1de3b37591fe6f4829c09f421ed926f6da6f1493`. The [owner exception](#owner-exception) records the separate decision for this attempt. Backlog/5 remains blocked. No deployment or bootstrap occurred.

#### Requester sign-off

Redacted requester reference `B4-H01`

> I approve artifact-only clearance for Option B1, hosted run 50626933127, attempt 1.

2026-12-20 13:01:36 UTC — The requester approved the 11 passing automated checks for [attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/attempts/1) and its [redacted receipt](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/artifacts/17366800400). The same account dispatched the run. At that point, clearance remained withheld pending independent review. This approval covered no reader, deployment or bootstrap.

#### Owner exception

**Artifact-only clearance granted by owner exception** · 2026-12-20 13:04:56 UTC · Owner reference `B4-H01` · [Run 50626933127, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/attempts/1) · [Artifact 17366800400](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/50626933127/artifacts/17366800400)

The owner identified themselves as the sole contributor and explicitly waived independent human review for this attempt. The owner accepted the risk of approving their own run. No independent human review occurred. All 11 automated checks passed. The original hosted receipt retains its automated verdict of `withheld`.

Clearance covers only the four packages and five `linux/amd64` child images identified in that receipt. The exception does not carry over to another attempt or any changed artifact. Backlog/5 remains blocked. Startup, deployment, bootstrap and hosted proof remain unauthorized.

The earlier interrupted receipt below remains a separate historical record. Its unrun results describe only that attempt.

### Redacted verification receipt

**CLEARANCE WITHHELD · Backlog/4 · 2026-12-20 10:54–10:56 UTC**

**Fresh authenticated pulls 0/5. Hosted package checks 0/4.** Hosted run URL, runner attestation and Release Operations reviewer sign-off are missing. This is an interrupted verification for the deployment operator. Do not start the deployment.

**Access (REQ-01).** [Registry Operations approved](story-verify-option-b1-artifacts-in-the-hosted-lane.md#notes) pull-only access to all five repositories for the intended isolated runner. This session has no identified hosted job, runner context or binding to that secret provider. The CI and release workflows do not expose an Option B1 verification job. No registry request was made, so authentication was neither tested nor refused. No cached evidence was used.

#### Tenants release evidence (REQ-05)

**Pass.** The GitHub [v8.2.0 tag](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) resolved to [`8e5b12d4081e4c1ce9695d299fd028054745fcda`](https://github.com/Hexalith/Hexalith.Tenants/commit/8e5b12d4081e4c1ce9695d299fd028054745fcda). GitHub returned successful [push CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) and [Release](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804) runs for this exact revision. Both runs' artifact metadata confirmed that head SHA. The [publish job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148) succeeded. GitHub reported `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2` for [release payload 17319498101](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101), matching the release table.

#### Fresh package comparisons outside the hosted lane (REQ-02, REQ-06)

**All four passed independently. All four hosted results are missing.** At 10:55:51–10:55:56 UTC, a disposable `net11.0` consumer restored exact `[8.2.0]` references to Contracts and Server using only NuGet.org, empty package and HTTP caches, and no fallback folders. Folders archives were downloaded separately. Each embedded ID, version, repository URL and commit matched the corresponding release. Both Tenants archive hashes matched the approved values. The table specifies no reference hashes for Folders, so those two hashes record observations only.

| NuGet.org package | Observed archive SHA-256 | Observed nuspec commit | Direct Hexalith.EventStore dependencies |
| --- | --- | --- | --- |
| [Hexalith.Tenants.Contracts 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/8.2.0/hexalith.tenants.contracts.8.2.0.nupkg) | `11f7f79b4caca09a65f98b7a305fb399f53a07d934ca9f8f846f227354276a69` | `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Contracts 7.2.0 |
| [Hexalith.Tenants.Server 8.2.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/8.2.0/hexalith.tenants.server.8.2.0.nupkg) | `a4874c1064ac9efb19303eaf515583d223ddff817688c6c802f93374017d791a` | `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Client, Contracts, DomainService, Server and ServiceDefaults 7.2.0 |
| [Hexalith.Folders 2.7.1](https://api.nuget.org/v3-flatcontainer/hexalith.folders/2.7.1/hexalith.folders.2.7.1.nupkg) | `932fc85b416335acfc6797a63c9d3899abc0719e53ab4f6c58024d500cf84c61` | `75342a54011f8f8ba99233d3da3db410c17a18c5` | Client and Contracts 7.1.0 |
| [Hexalith.Folders.Contracts 2.7.1](https://api.nuget.org/v3-flatcontainer/hexalith.folders.contracts/2.7.1/hexalith.folders.contracts.2.7.1.nupkg) | `ec2557306e2f1d5a99dfa4d741cc5dcc933feb5f4fd6352cafdf9a22fe5b5f06` | `75342a54011f8f8ba99233d3da3db410c17a18c5` | Contracts 7.1.0 |

The restored `project.assets.json` resolved all five listed Server dependencies to exactly 7.2.0. Both Folders commits matched the [v2.7.1 tag](https://github.com/Hexalith/Hexalith.Folders/releases/tag/v2.7.1).

#### Hosted image checks (REQ-03, REQ-07)

The [Option B1 owner receipt](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445) and [Gateway record](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7819456474) agree with the release table on the five expected `linux/amd64` children below. Parent indexes are excluded. No runner-resolved child list exists for independent comparison. Every row lacks observed repository, digest, platform, source, version and revision.

| Target | Expected child only | Fresh pull | Manifest, platform and OCI labels |
| --- | --- | --- | --- |
| Tenants 8.2.0 | `registry.hexalith.com/tenants@sha256:7e1255eb85cdd245079928a03683fce7acf3f302f36be6e57a8533d85e356a4a` | Unrun | Unverified |
| **Gateway 7.1.0** | `registry.hexalith.com/eventstore@sha256:63c149575698a4821cd7bc2890106c0d2e9a98935c5535d749b4e625a43a1d1b` | **Unrun** | **Unverified** |
| Folders server 2.7.1 | `registry.hexalith.com/hexalith-folders-server@sha256:4e14e00d1ce08c589ef3bbbb06b48fbdccf03d0f37562657c6473385eaa41170` | Unrun | Unverified |
| Folders UI 2.7.1 | `registry.hexalith.com/hexalith-folders-ui@sha256:6a846c417c0e61f51b9daba3c708bd76199a30e1736fc448877f541886cf2848` | Unrun | Unverified |
| Folders workers 2.7.1 | `registry.hexalith.com/hexalith-folders-workers@sha256:1b8a19cefdaceb5b5d929df20aa7cec27cd8ddb0ea784e48cbcc05b032a54291` | Unrun | Unverified |

Expected OCI `source`, `version` and `revision` for each group follow.

- `https://github.com/Hexalith/Hexalith.Tenants` · `8.2.0` · `8e5b12d4081e4c1ce9695d299fd028054745fcda`
- `https://github.com/Hexalith/Hexalith.EventStore` · `7.1.0` · `dd6675c3b4fb612bd29273fde91205a95ca1d435`
- `https://github.com/Hexalith/Hexalith.Folders` · `2.7.1` · `75342a54011f8f8ba99233d3da3db410c17a18c5` for all three images

#### Handoff (REQ-04, REQ-08)

Registry Operations needs to make the approved runner and pull-only secret binding available. Release Operations must repeat the package checks there, retrieve all five children by digest in the same run and have a reviewer compare the resolved list and labels with the owner records. Supply the hosted run URL, UTC time and redacted reviewer reference. Any gap keeps clearance withheld.

No deployment, startup or bootstrap occurred. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) remains blocked pending approval and immutable provenance of the matching `tenants-api` 8.2.0 reader.

## Plan Change Log

## Review Triage Log

Quick review confirmed the withheld verdict. No receipt defects were deferred.

- Hosted results missing — confirmed blocker for Backlog/6. REQ-04 and REQ-08 require this interrupted receipt. No hosted comparison is marked passed.
- Backlog/3 status change — false attribution. The initial working tree already contained that edit. It was preserved separately at the requester's direction.

## Verification

Both presence checks exited 1 in this session. They test the available GitHub runner context and the pull credentials named in the repository CI configuration. Neither check prints values.

- `test -n "$GITHUB_RUN_ID" && test -n "$RUNNER_ENVIRONMENT"`
- `test -n "$HEXALITH_REGISTRY_PULL_USERNAME" && test -n "$HEXALITH_REGISTRY_PULL_PASSWORD"`

The initial disposable check assumed the package directory ended with a slash. A second clean run compared canonical paths and confirmed the sole package folder was `$TMPDIR/packages`. The restore and all four comparisons passed.

- Compared the receipt with the [story matrix](story-verify-option-b1-artifacts-in-the-hosted-lane.md#verification). The five distinct expected children matched both the release table and owner records. All remain unverified on the runner.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md` passed. The same check passed for the story.
