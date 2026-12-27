---
title: "Verify Tenants 8.3.0 and EventStore 8.1.0 artifacts in the hosted lane"
ticket: 9
status: blocked
interactive: true
review: "medium"
baseline_revision: "96a5af952ecfc96dad3da52c708c0228bb282189"
blocked_at: "2026-12-27"
blocked_reason: "Clearance withheld: local REQ-02 and REQ-03 checks passed, but hosted runner context, pull-only registry secrets, and a Hexalith.CiCd hosted verification workflow for Tenants 8.3.0 + EventStore 8.1.0 are absent (REQ-01, REQ-04, REQ-05 unrun)."
---

## Redacted verification receipt

**CLEARANCE WITHHELD · Backlog/9 · 2026-12-27 20:24–20:26 UTC**

**Hosted authenticated image pulls: 0/3. Hosted package checks: 0/2.** Hosted run URL, runner attestation, pull-only registry secret binding, and Release Operations reviewer sign-off are absent. Do not hand off `tenants-api:8.3.0` to [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) or start [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

### Access and runner context (REQ-01)

**NOT VERIFIED.** This local session lacks hosted GitHub Actions runner variables and pull-only registry secrets (`GITHUB_RUN_ID`, `RUNNER_ENVIRONMENT`, `HEXALITH_REGISTRY_PULL_USERNAME`, and `HEXALITH_REGISTRY_PULL_PASSWORD` are unset). The checked `Hexalith.CiCd` revision (`e35be0d4`) contains only legacy Option B1 / `8.2.0` pull-only registry workflows (`verify-option-b1.yml` / `tools/verify_option_b1.py` and `check-tenants-api-tag.yml` / `tools/check_tenants_api_tag.py`), with no `Tenants 8.3.0` + `EventStore 8.1.0` verification workflow, and `gh pr list --repo Hexalith/Hexalith.CiCd --limit 10` returned zero open pull requests. No registry request was attempted, and no local credentials or cached images were substituted.

### Release and CI provenance (REQ-02)

**Pass (public GitHub API verification, 2026-12-27 20:25 UTC).** Both release tags are immutable, non-draft, non-prerelease releases matching their exact source commits, passing CI runs, passing Release/publish runs, audited payload digests, and declared container lists.

| Release | Immutable commit SHA | Passing exact-SHA CI | Passing Release / publish | Audited payload | Declared containers |
| --- | --- | --- | --- | --- | --- |
| [Tenants `v8.3.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) | `af1710e947f07d5ce9246f918215cc526302d271` | [`52153999707`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707) (`ci / Build and tests` + `rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`) | [`52159776151`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151) / publish [`161293150669`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/job/161293150669) | `17996026881` `sha256:aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` | `tenants`, `tenants-api` |
| [EventStore `v8.1.0`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.1.0) | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | [`52120616177`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52120616177) | [`52123890191`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191) / publish [`161181959744`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52123890191/job/161181959744) | `17981629945` `sha256:206cf261c5133ef49d4a5c0647fb14489073e407a227ed252f2d811e281cf56b` | `eventstore` |

### Fresh package comparisons outside the hosted lane (REQ-03)

**Both packages passed independently locally; hosted-runner package verification remains NOT VERIFIED.** At `2026-12-27T20:24:57Z`, a disposable `net11.0` consumer using SDK `11.0.101` restored exact `[8.3.0]` references for Contracts and Server from `https://api.nuget.org/v3/index.json` with empty package and HTTP caches and cleared fallback folders (`dotnet restore ... --no-http-cache --force --disable-parallel -p:Configuration=Release`, exit `0`). `project.assets.json` confirmed only the disposable package cache and NuGet.org source, with all five `Hexalith.EventStore.*` packages resolved to `8.1.0`.

| NuGet.org package | Observed archive SHA-256 | Observed nuspec commit | Direct EventStore dependencies |
| --- | --- | --- | --- |
| [Hexalith.Tenants.Contracts 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/8.3.0/hexalith.tenants.contracts.8.3.0.nupkg) | `8a62d33af4da1462619fcbbebe77d66335c697cae28e0d791ca3710f3e4eed2e` | `af1710e947f07d5ce9246f918215cc526302d271` | `Hexalith.EventStore.Contracts` `8.1.0` |
| [Hexalith.Tenants.Server 8.3.0](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/8.3.0/hexalith.tenants.server.8.3.0.nupkg) | `dde3ec8f821dc4e0edd4eb2e3f6f3d6c3e2f421c2294749cb0bf168fb8bb1592` | `af1710e947f07d5ce9246f918215cc526302d271` | `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `8.1.0` |

### Hosted image checks (REQ-04, REQ-05)

**All three images unrun (`NOT VERIFIED`).** No parent OCI index digest, `linux/amd64` child digest, or OCI label comparison exists from a hosted pull-only run.

| Target tag | Expected OCI source, version, full revision | Parent index digest | `linux/amd64` child digest | Manifest, platform, OCI labels |
| --- | --- | --- | --- | --- |
| `registry.hexalith.com/tenants:8.3.0` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.3.0` · `af1710e947f07d5ce9246f918215cc526302d271` | Unrun | Unrun | NOT VERIFIED |
| `registry.hexalith.com/tenants-api:8.3.0` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.3.0` · `af1710e947f07d5ce9246f918215cc526302d271` | Unrun | Unrun | NOT VERIFIED |
| `registry.hexalith.com/eventstore:8.1.0` | `https://github.com/Hexalith/Hexalith.EventStore` · `8.1.0` · `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | Unrun | Unrun | NOT VERIFIED |

### Handoff to unblock Backlog/9 (REQ-06, REQ-07)

1. **Registry Operations:** Confirm pull-only access for the hosted runner covers `tenants`, `tenants-api`, and `eventstore` on `registry.hexalith.com` with no write or admin grant.
2. **Hexalith.CiCd:** Add and dispatch a read-only hosted verification workflow on `ubuntu-24.04` x64 (modeled on `verify-option-b1.yml`, updated for tag-to-index resolution) using `secrets.HEXALITH_REGISTRY_PULL_USERNAME` and `secrets.HEXALITH_REGISTRY_PULL_PASSWORD` to execute REQ-02, REQ-03 (SDK `11.0.101`), REQ-04, and REQ-05 for `Tenants 8.3.0` (`tenants`, `tenants-api`) and `EventStore 8.1.0` (`eventstore`). The workflow must (a) resolve each immutable tag to its parent OCI index and pull the `linux/amd64` child manifest by full digest, recording parent index and child digests separately, (b) compare resolved digests against any container digests in audited release payloads `17996026881` and `17981629945` when present, and (c) confirm that `tenants-api:8.3.0`'s `linux/amd64` child digest is distinct from `tenants:8.3.0` and maps to the `tenants-api` host (for example via OCI config `Entrypoint` / `Cmd` referencing `Hexalith.Tenants.Api.dll` and/or audited payload `17996026881` mapping, since both hosts share identical OCI source/version/revision labels).
3. **Release Operations:** Review the hosted run URL, UTC time, redacted reviewer reference, hosted CI/release links (REQ-02 repeat), package hashes, parent index digests, `linux/amd64` child digests, OCI label comparisons, and explicit clearance verdict before granting clearance to [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) and [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md).

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | N/A (hosted runner & Registry Operations prerequisite) | Environment presence check for `GITHUB_RUN_ID`, `RUNNER_ENVIRONMENT`, `HEXALITH_REGISTRY_PULL_USERNAME`, `HEXALITH_REGISTRY_PULL_PASSWORD`; `ls references/Hexalith.CiCd/.github/workflows/`; `gh pr list --repo Hexalith/Hexalith.CiCd --limit 10` | **NOT VERIFIED.** All four variables are unset locally; `Hexalith.CiCd` (`e35be0d4`) has only legacy Option B1 / `8.2.0` registry workflows and zero open PRs (`no open pull requests in Hexalith/Hexalith.CiCd`). |
| REQ-02 | [Backlog/1 release decision](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) | `gh api` verification of immutable tags `v8.3.0` and `v8.1.0`, exact-SHA CI runs `52153999707` / `52120616177`, Release runs `52159776151` / `52123890191`, publish jobs `161293150669` / `161181959744`, payload digests, and container lists | **PASS (local public API).** Both releases are immutable and match every recorded SHA, run, payload digest, and container list. Hosted runner repeat remains required. |
| REQ-03 | [Backlog/9 verification](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md#verification) | Disposable `net11.0` SDK `11.0.101` `dotnet restore Check.csproj --configfile NuGet.Config --no-http-cache --force --disable-parallel -p:Configuration=Release` in empty `$TMPDIR` with SHA-256 and nuspec check | **PASS locally; hosted check NOT VERIFIED.** Both `.nupkg` SHA-256 hashes, commits (`af1710e9...`), and all five `Hexalith.EventStore.* 8.1.0` resolved dependencies matched. |
| REQ-04 | N/A (hosted pull-only registry check) | No registry pull executed locally | **NOT VERIFIED.** Blocked by missing hosted runner workflow and pull-only credentials. |
| REQ-05 | N/A (hosted OCI manifest/label comparison) | No registry pull executed locally | **NOT VERIFIED.** Blocked by REQ-04. |
| REQ-06 | [Redacted verification receipt](#redacted-verification-receipt) | Checked receipt verdict against unrun REQ-01, REQ-04, REQ-05 | **PASS.** Clearance explicitly withheld; Backlog/5, Backlog/6, and Backlog/7 remain blocked. |
| REQ-07 | [Redacted verification receipt](#redacted-verification-receipt) | Inspected receipt for required redaction and unrun markers | **PARTIAL / WITHHELD.** Redacted interrupted receipt recorded without credentials, tokens, personal identifiers, or raw logs; hosted run URL, reviewer, and image digests remain `NOT VERIFIED`. |
| Invariants & Boundaries | [Backlog/9 invariants](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md#invariants--boundaries) | `git status --short`; `python3 scripts/validate-story-gitlinks.py` on Backlog/9 story and result | **PASS.** Built Backlog/4 plan untouched; zero credential switches, zero local builds or image substitutions, zero submodule pointer changes; Folders 5.13/5.14 and McpCli 6.1 remain held. |

## Review

Independent `medium` two-pass review (default host subagent on session model) verified the withheld-clearance receipt, blocked status, redaction boundaries, and exact SHA/run/package alignment across Backlog/1, Backlog/5, Backlog/6, and Backlog/9. All three confirmed findings were fixed in one pass (zero rejected findings):

- **Medium (fixed):** Expanded Handoff Step 2 to require tag-to-index resolution, separate parent/child digest recording, audited payload digest comparison (`17996026881` / `17981629945`), and explicit `tenants-api` host-mapping proof (since `tenants` and `tenants-api` share identical OCI source/version/revision labels).
- **Low (fixed):** Added hosted CI/release links, redacted reviewer reference, and explicit clearance verdict to Handoff Step 3 (REQ-07).
- **Low (fixed):** Clarified REQ-01 to name both legacy `Hexalith.CiCd` (`e35be0d4`) pull-only registry workflows (`verify-option-b1.yml` and `check-tenants-api-tag.yml`) and recorded the `gh pr list --repo Hexalith/Hexalith.CiCd --limit 10` check in the proof table.

Coverage note: external live GitHub/NuGet endpoints and hosted-runner registry pulls cannot be independently re-executed inside the read-only reviewer sandbox; local `REQ-02`/`REQ-03` evidence matches Backlog/1 and Backlog/9, and hosted-runner checks remain `NOT VERIFIED`.
