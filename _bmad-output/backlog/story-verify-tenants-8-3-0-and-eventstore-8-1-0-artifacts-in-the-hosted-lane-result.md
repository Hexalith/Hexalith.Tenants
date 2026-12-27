---
title: "Verify Tenants 8.3.0 and EventStore 8.1.0 artifacts in the hosted lane"
ticket: 9
status: done
interactive: true
review: "medium"
hosted_verification: passed
requester_signoff: approved
independent_review: pending
artifact_clearance: approved
artifact_clearance_scope: "Tenants 8.3.0 + EventStore 8.1.0 artifacts only, run 52170565948, attempt 1, artifact 18000476217"
owner_reference: B9-H02
baseline_revision: "96a5af952ecfc96dad3da52c708c0228bb282189"
---

## Owner approval for run 52170565948

**APPROVED · B9-H02 · Recorded 2026-12-27 21:37 UTC** · [Attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/attempts/1) · [Receipt 18000476217](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/artifacts/18000476217)

The owner approved the two Tenants 8.3.0 packages and three `linux/amd64` children in this receipt only. AI reviewer `B9-AI-52170565948-1` recorded **APPROVED** at `2026-12-27T21:30:54Z`. All eight checks matched the release, package and image tables below, including the distinct domain and API hosts. The [access confirmation](story-supply-the-matching-tenants-rest-reader-result.md#owner-decision-for-fixture-verification) records pull-only access to all three repositories with no write or admin grants.

The [hosted job](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/job/161324507132) recorded its result at `2026-12-27T20:59:57Z`. The ZIP SHA-256 is `d344f48173f8b58d1c3b770573229221645f22a4550a3bc26f59c3e563d20b85`. The `tenants-gateway.json` SHA-256 is `b320d73abf11b895d3cb1352c84ceb8c0a1a534abafd545d97782e8a2bb965bf`.

The [CiCd record](https://github.com/Hexalith/Hexalith.CiCd/blob/9c061566a2a9912abfdaf37f5677615a68140e68/_bmad-output/initiative-cicd/verify-tenants-gateway-result.md) retains its automated verdict of withheld pending independent human review. This owner approval does not extend the earlier waiver or authorize reader handoff, deployment, bootstrap, Folders or McpCli work.

## Hosted verification receipt

The following historical decision and verification record cover run `52169746311` only. Its artifact values also match the [newer attempt](#owner-approval-for-run-52170565948).

**8 of 8 automated hosted checks passed · Backlog/9 · 2026-12-27 20:51:45–20:52:46 UTC · Artifact-only clearance granted by [owner exception](#owner-sign-off-and-sole-contributor-exception).**

[Hosted run `52169746311`, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/attempts/1) executed [`verify-tenants-gateway.yml`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/.github/workflows/verify-tenants-gateway.yml) on a fresh GitHub-hosted `ubuntu-24.04` x64 runner at workflow revision `2e01877aec76f386a281b0f2f5ab60d6ec62e7a8` after Registry Operations confirmed `pull_access_confirmed=true` at dispatch. The uploaded [redacted receipt artifact `18000490618`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/artifacts/18000490618) (`tenants-gateway-52169746311-1`) verified with archive SHA-256 `c8286b98b90a5a5f5668145c6feaa92f4369c53b80545ba0da4f51f3dce85cf9` and extracted `tenants-gateway.json` SHA-256 `039fef51ccc6c0e0f742f302d3085b925241a6fee380ac44cdf2653213fa29db`.

### Owner sign-off and sole-contributor exception

**Artifact-only clearance granted by owner exception** · `2026-12-27 21:01 UTC` · Owner reference `B9-H01` · [Run `52169746311`, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/attempts/1) · [Artifact `18000490618`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/artifacts/18000490618)

The owner identified themselves as the sole contributor (same account that dispatched run `52169746311`), approved the 8 passing automated checks, explicitly waived independent human review for this exact attempt, and accepted the risk of approving their own run. No independent human review occurred. The original uploaded receipt (`tenants-gateway.json`) retains its automated verdict `"clearance": "withheld"` and `"reviewer": "pending independent review"`.

Clearance covers only the two Tenants `8.3.0` NuGet packages and three `linux/amd64` container children verified in artifact `18000490618`. This exception does not carry over to another attempt or any changed artifact. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) fixture verification, [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md) deployment, [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) bootstrap and hosted proof, Folders 5.13/5.14, and McpCli 6.1 each retain their own separate gates.

### Release and CI provenance (REQ-02)

| Release | Immutable commit SHA | Passing exact-SHA CI | Passing Release / publish | Audited payload | Container archive mapping |
| --- | --- | --- | --- | --- | --- |
| [Tenants `v8.3.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) | `af1710e947f07d5ce9246f918215cc526302d271` | [`52153999707`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707) | [`52159776151`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151) / publish [`161293150669`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/job/161293150669) | [`17996026881`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/artifacts/17996026881) `sha256:aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` | `tenants` (`containers/container-10.tar`), `tenants-api` (`containers/container-2.tar`) |
| [EventStore `v8.1.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.1.0) | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | [`52120616177`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52120616177) | [`52123890191`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191) / publish [`161181959744`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191/job/161181959744) | [`17981629945`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191/artifacts/17981629945) `sha256:206cf261c5133ef49d4a5c0647fb14489073e407a227ed252f2d811e281cf56b` | `eventstore` (`containers/container-28.tar`) |

### Hosted package verification (REQ-03)

On the hosted runner using .NET SDK `11.0.101` (`cache: false`), empty package/HTTP caches, cleared fallback folders, and `https://api.nuget.org/v3/index.json` only, `net11.0` restore resolved all five `Hexalith.EventStore.*` dependencies (`Client`, `Contracts`, `DomainService`, `Server`, `ServiceDefaults`) to `8.1.0`.

| NuGet.org package | Verified archive SHA-256 | Verified nuspec commit | Direct EventStore dependencies |
| --- | --- | --- | --- |
| [Hexalith.Tenants.Contracts 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/8.3.0/hexalith.tenants.contracts.8.3.0.nupkg) | `8a62d33af4da1462619fcbbebe77d66335c697cae28e0d791ca3710f3e4eed2e` | `af1710e947f07d5ce9246f918215cc526302d271` | `Hexalith.EventStore.Contracts` `8.1.0` |
| [Hexalith.Tenants.Server 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/8.3.0/hexalith.tenants.server.8.3.0.nupkg) | `dde3ec8f821dc4e0edd4eb2e3f6f3d6c3e2f421c2294749cb0bf168fb8bb1592` | `af1710e947f07d5ce9246f918215cc526302d271` | `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `8.1.0` |

### Hosted container verification (REQ-01, REQ-04, REQ-05)

All three immutable tags resolved cleanly via authenticated pull-only access on `registry.hexalith.com`. Each parent OCI index matched the corresponding audited release payload archive, each `linux/amd64` child manifest and all 7 layers verified by full digest, OCI `source`/`version`/`revision` labels matched exactly, and `tenants-api:8.3.0` resolved to a child digest distinct from `tenants:8.3.0` with entrypoint `["dotnet", "/app/Hexalith.Tenants.Api.dll"]`.

| Tag | Parent OCI index digest | Verified `linux/amd64` child reference | Layers & Entrypoint | Verified OCI `source` · `version` · `revision` |
| --- | --- | --- | --- | --- |
| `registry.hexalith.com/tenants:8.3.0` | `sha256:c1c5e7f857231fcf3c0ac6c4cb0797c6cd892ffc9e61949d9db64cd5372ad5b1` | `registry.hexalith.com/tenants@sha256:294752c8b160f7e29bdb7a3fd87a91f8611e3791faf9cedd817d201693679e47` | 7 layers · `["dotnet", "/app/Hexalith.Tenants.dll"]` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.3.0` · `af1710e947f07d5ce9246f918215cc526302d271` |
| `registry.hexalith.com/tenants-api:8.3.0` | `sha256:ea8159b6f469b7ea3bb7b365ec41494b24e80fbfb2c59c7171df13c889d9b308` | `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` | 7 layers · `["dotnet", "/app/Hexalith.Tenants.Api.dll"]` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.3.0` · `af1710e947f07d5ce9246f918215cc526302d271` |
| `registry.hexalith.com/eventstore:8.1.0` | `sha256:e00d0e1739f0fea38aefc220e6e8c8a49dd302c5a49a19d60278fe4c45bfd3a7` | `registry.hexalith.com/eventstore@sha256:d69fba1a87b93610f80a1276d9203f5b999512a9a17983913d95f67e5ac9807f` | 7 layers · `["dotnet", "/app/Hexalith.EventStore.dll"]` | `https://github.com/Hexalith/Hexalith.EventStore` · `8.1.0` · `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` |

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [`verify-tenants-gateway.yml`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/.github/workflows/verify-tenants-gateway.yml) | Registry Operations confirmed `pull_access_confirmed=true`; `gh workflow run verify-tenants-gateway.yml --repo Hexalith/Hexalith.CiCd --ref main -f pull_access_confirmed=true` (run [`52169746311`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/attempts/1)) | **PASS.** Pull-only hosted secrets authenticated reads across `tenants`, `tenants-api`, and `eventstore`; `"pull_only_confirmation": "attested at dispatch"`. |
| REQ-02 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/tools/verify_tenants_gateway.py) | Hosted `python3 -I tools/verify_tenants_gateway.py release` in run `52169746311` (and independent local `gh api` check) | **PASS.** Both immutable releases (`v8.3.0`, `v8.1.0`), exact-SHA CI runs, publish jobs, audited payload digests, and container archive mappings verified. |
| REQ-03 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/tools/verify_tenants_gateway.py) | Hosted `python3 -I tools/verify_tenants_gateway.py packages` on `ubuntu-24.04` SDK `11.0.101` (and independent local empty-cache `dotnet restore`) | **PASS.** `Contracts` (`8a62d33a...`) and `Server` (`dde3ec8f...`) archive hashes, commits (`af1710e9...`), and all five resolved `EventStore 8.1.0` dependencies matched. |
| REQ-04 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/tools/verify_tenants_gateway.py) | Hosted `python3 -I tools/verify_tenants_gateway.py images` in run `52169746311` | **PASS.** Resolved each immutable tag to its parent OCI index and pulled all three `linux/amd64` child manifests and 7 layers each by full digest. |
| REQ-05 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8/tools/verify_tenants_gateway.py) | Hosted `python3 -I tools/verify_tenants_gateway.py images` + artifact `18000490618` JSON inspection | **PASS.** All three child manifests matched `linux/amd64`, OCI `source`/`version`/`revision` labels, audited payload index/child digests, and distinct host entrypoints (`Hexalith.Tenants.dll`, `Hexalith.Tenants.Api.dll`, `Hexalith.EventStore.dll`). |
| REQ-06 | [Owner sign-off and sole-contributor exception](#owner-sign-off-and-sole-contributor-exception) | Inspected `tenants-gateway.json` (`automated_result: passed`, `clearance: withheld`) and recorded owner sign-off (`B9-H01`, `2026-12-27 21:01 UTC`) | **PASS (owner exception).** All 8/8 automated checks passed; sole-contributor owner waived independent human review and approved artifact-only clearance for run `52169746311` attempt 1. |
| REQ-07 | [Hosted verification receipt](#hosted-verification-receipt) | Downloaded [artifact `18000490618`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/artifacts/18000490618) into `$TMPDIR`, verified archive SHA-256 `c8286b98...` and JSON SHA-256 `039fef51...`, recorded redacted owner reference `B9-H01` | **PASS.** Redacted receipt binds run URL, UTC time, redacted owner reference `B9-H01` (`independent_review: waived_by_owner`), CI/release links, package hashes, parent index digests, `linux/amd64` child digests, labels, and artifact-only clearance verdict without credentials, tokens, personal identifiers, or raw logs. |
| Invariants & Boundaries | [Backlog/9 invariants](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md#invariants--boundaries) | `git status --short`; `python3 scripts/validate-story-gitlinks.py` on Backlog/9 story and result | **PASS.** Built Backlog/4 plan untouched; zero credential switches, zero local builds or substitutions, zero submodule pointer changes; Folders 5.13/5.14 and McpCli 6.1 remain held. |

## Historical interrupted receipt (2026-12-27 20:24–20:26 UTC)

Earlier local verification before `verify-tenants-gateway.yml` landed on `Hexalith.CiCd` `main` (`2e01877a`) passed `REQ-02` (public GitHub API) and local empty-cache `REQ-03` (SDK `11.0.101`, `Contracts` `8a62d33a...`, `Server` `dde3ec8f...`) while withholding clearance because no hosted runner or workflow existed locally. Superseded by [hosted run `52169746311`, attempt 1](#hosted-verification-receipt) above.

## Review

Independent `medium` two-pass review (default host subagent on session model) byte-verified every SHA, run URL, package hash, parent OCI index digest, `linux/amd64` child digest, layer count, entrypoint, and OCI label against the downloaded `tenants-gateway.json` (`sha256:039fef51ccc6c0e0f742f302d3085b925241a6fee380ac44cdf2653213fa29db`), confirmed clean redaction and zero submodule drift, and raised one low finding (fixed in one pass; zero rejected findings):

- **Low (fixed):** Aligned frontmatter (`independent_review: pending`, `artifact_clearance: withheld`) and the top banner (`Artifact clearance withheld pending Release Operations review.`) with the automated receipt's explicit `"clearance": "withheld"` verdict and Backlog/4's pre-clearance convention.

Coverage note: external `Hexalith/Hexalith.CiCd@2e01877a` workflow/script source, live GitHub Actions logs, artifact `18000490618` zip archive bytes, and out-of-band Registry Operations role confirmation lie outside the read-only local review sandbox; Release Operations human review / owner clearance remains pending prior to Backlog/5 execution and Backlog/6 deployment.
