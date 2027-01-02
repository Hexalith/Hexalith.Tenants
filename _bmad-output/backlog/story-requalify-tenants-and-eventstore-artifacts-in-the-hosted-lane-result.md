---
title: "Requalify Tenants and EventStore artifacts in the hosted lane"
ticket: 10
status: done
interactive: true
review: "medium"
hosted_verification: passed
pull_access_attestation: confirmed
requester_signoff: approved
independent_review: waived_by_owner
ai_review_reference: B10-AI-53328115591-1
artifact_clearance: approved
artifact_clearance_scope: "Tenants 8.4.1 + EventStore 8.2.2 artifacts only, run 53328115591, attempt 1, artifact 18478136051"
owner_reference: B10-H01
baseline_revision: "ecd9ccd5bece180e858c4b98e35230fd00cfd8ae"
---

## Owner clearance for run 53328115591

**APPROVED · `B10-H01` (sole-contributor exception) · Recorded `2027-01-02T17:04:39Z` · [Attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) · [Receipt 18478136051](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)**

The release owner granted artifact-only Backlog/10 clearance (`B10-H01`) for the two immutable [Hexalith.Tenants `v8.4.1`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`) NuGet packages (`Contracts`, `Server`) and three `linux/amd64` container children (`tenants`, `tenants-api`, and [Hexalith.EventStore `v8.2.2`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) `eventstore` at `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) verified in run `53328115591`, attempt `1`, artifact `18478136051` only. As sole contributor, the owner accepted the 8 of 8 passing automated hosted checks and independent automated review `B10-AI-53328115591-1` (`2027-01-02T17:02:08Z`, **PASS**, zero discrepancies), explicitly waived separate human review for this exact attempt (`independent_review: waived_by_owner`), and accepted the risk of approving their own dispatched run. The original uploaded `tenants-gateway.json` retains its automated verdict `"clearance": "withheld"` and `"reviewer": "pending independent review"`.

- **Bound receipt & artifact digests:** Artifact `18478136051` ZIP SHA-256 `b7137f15ab5bb836364678bffaf7862cb5832fdcf42d89959c85740e107599aa`, extracted `tenants-gateway.json` SHA-256 `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583`; `Hexalith.Tenants v8.4.1` (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`: `Contracts` `41800f997946193f6f7a15c07231d096e94663bd6c2b558d4e1a05538934a9c9`, `Server` `dbc63c420045cb1e66853212dc364591ebb216180d513567da795de3b0bc584e`, `tenants@sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171`, `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`) + `Hexalith.EventStore v8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`: `eventstore@sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca`).
- **Bootstrap flags:** `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false` remain explicitly disabled.
- **Preserved history:** [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-approval-for-run-52170565948) and historical `EventStore 8.2.0` receipts (`v8.3.1` and `v8.4.0` in [Backlog/11](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate)) remain untouched verbatim and excluded from this attempt.
- **Strict scope & downstream holds:** This clearance covers only run `53328115591`, attempt `1`, artifact `18478136051` and does not carry over to another attempt or any changed artifact. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) (separate fixture verification approval, complete rerun, and Operations acceptance on `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`), [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md), [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md), Folders, and McpCli each retain their own separate gates.

## Hosted verification receipt

**8 of 8 automated hosted checks passed · Backlog/10 · `2027-01-02T16:56:16Z–16:57:12Z` · Artifact-only clearance granted by [owner exception `B10-H01`](#owner-clearance-for-run-53328115591).**

[Hosted run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) ([job `165152110065`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/job/165152110065)) executed [`verify-tenants-gateway.yml`](https://github.com/Hexalith/Hexalith.CiCd/blob/071301b0755ffb27c31d811c01c24a6b50dfee6c/.github/workflows/verify-tenants-gateway.yml) (`Verify Tenants 8.4.1 and EventStore 8.2.2 artifacts`) on an isolated GitHub-hosted `ubuntu-24.04` x64 runner (`cache-mode: none`, .NET SDK `11.0.101`, `cache: false`) at workflow revision `071301b0755ffb27c31d811c01c24a6b50dfee6c` (`>= d26a1bd382b6a8f13597a893dcee763d06e6ef14`; verified zero diff between `d26a1bd3` and `071301b0` on `.github/workflows/verify-tenants-gateway.yml`, `tools/verify_tenants_gateway.py`, and `tools/verify_option_b1.py`). Fresh Registry Operations pull-only confirmation (`tenants`, `tenants-api`, and `eventstore` only; no write or admin grants) was attested before dispatch at `2027-01-02T16:56:14Z` (`pull_access_confirmed=true`).

| Receipt field | Verified value |
| --- | --- |
| Workflow run & attempt | [`53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) · [Job `165152110065`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/job/165152110065) (13/13 steps `success`, 52s) |
| `Hexalith.CiCd` workflow SHA | `071301b0755ffb27c31d811c01c24a6b50dfee6c` (`main`, `>= d26a1bd382b6a8f13597a893dcee763d06e6ef14`) |
| Runner & SDK | `github-hosted ubuntu-24.04 x64` · .NET SDK `11.0.101` (`cache: false`) |
| `REQ-01` pull-only attestation | Confirmed at `2027-01-02T16:56:14Z` (`pull_access_confirmed=true`; receipt `"pull_only_confirmation": "attested at dispatch"`) |
| Receipt UTC timestamps | Created `2027-01-02T16:56:16Z` · Started `2027-01-02T16:56:20Z` · Receipt `2027-01-02T16:57:09.924925+00:00` · Completed `2027-01-02T16:57:12Z` |
| Artifact [`18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) (`tenants-gateway-53328115591-1.zip`, 1,641 bytes) | SHA-256 `b7137f15ab5bb836364678bffaf7862cb5832fdcf42d89959c85740e107599aa` (matches GitHub API `digest`; single entry `tenants-gateway.json`) |
| Extracted `tenants-gateway.json` (5,778 bytes) | SHA-256 `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583` |
| Automated verdict in JSON | `"automated_result": "passed"` (8/8 checks) · `"clearance": "withheld"` · `"reviewer": "pending independent review"` |
| Independent reviewer (`B10-AI-53328115591-1`) | Antigravity · `2027-01-02T17:02:08Z` · **PASS (`REQ-01`–`REQ-06` reproduced independently; zero discrepancies)** |
| Release-owner clearance verdict | **APPROVED (`B10-H01`, sole-contributor exception, `2027-01-02T17:04:39Z`)** — artifact-only clearance for run `53328115591`, attempt `1`, artifact `18478136051` (`independent_review: waived_by_owner`) |

## Independent reviewer comparison (REQ-01 through REQ-06)

### Release and CI provenance (REQ-02)

Both immutable GitHub releases, exact-SHA CI runs, publish jobs, audited release payload ZIPs (downloaded and hashed independently), publication manifests, container archive mappings, and `hexalith-release-packages` lists matched the hosted receipt with zero missing, duplicate, or conflicting release declarations.

| Release | Immutable commit SHA | Passing exact-SHA CI | Passing Release / publish | Audited payload ZIP | Verified `hexalith-release-packages` & containers |
| --- | --- | --- | --- | --- | --- |
| [Tenants `v8.4.1`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (ID `507722652`, `2027-01-02T15:04:26Z`) | `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` | [`53304022873`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873) | [`53311668236`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236) / publish [`165104110935`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236/job/165104110935) | [`18472625640`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236/artifacts/18472625640) (132,074,700 bytes) `sha256:21d8c914e6bbd0c848f6aeb1ec26d79faf6e27345d3e8794e9da4151ff1f9343` | 5 packages (`Aspire`, `Client`, `Contracts`, `Server`, `Testing`; pub manifest `990285732` `sha256:b711d1fb...`); `tenants` (`containers/container-10.tar`), `tenants-api` (`containers/container-2.tar`) |
| [EventStore `v8.2.2`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) (ID `506358480`, `2027-01-01T10:36:28Z`) | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | [`53118521299`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53118521299) | [`53121516237`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237) / publish [`164510584313`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237/job/164510584313) | [`18395430881`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237/artifacts/18395430881) (143,651,168 bytes) `sha256:3cb19c561900d60d4095858545027236d6601d0746175e4d6c44e047b96cb7b0` | 14 packages (`Admin.{Abstractions,Cli,Server}`, `Aspire`, `Client`, `Contracts`, `DomainService`, `Gateway`, `RestApi.Generators`, `Server`, `ServiceDefaults`, `SignalR`, `Testing`, `Testing.Integration`; pub manifest `983174344` `sha256:9e71c8ad...`); `eventstore` (`containers/container-28.tar`) |

### Hosted & independent package verification (REQ-03)

Both the hosted runner (`ubuntu-24.04`, SDK `11.0.101`, `cache: false`) and an independent isolated `net11.0` consumer restore (SDK `11.0.101`, empty `NUGET_PACKAGES`/`NUGET_HTTP_CACHE_PATH`/`NUGET_PLUGINS_CACHE_PATH`/`NUGET_SCRATCH`, cleared fallback folders, `https://api.nuget.org/v3/index.json` only) resolved all five `Hexalith.EventStore.*` dependencies (`Client`, `Contracts`, `DomainService`, `Server`, `ServiceDefaults`) to `8.2.2` and reproduced both NuGet.org archive SHA-256 hashes and nuspec commits identically.

| NuGet.org package | Verified archive SHA-256 (hosted & independent) | Verified nuspec commit | Direct EventStore dependencies |
| --- | --- | --- | --- |
| [Hexalith.Tenants.Contracts 8.4.1](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.contracts/8.4.1/hexalith.tenants.contracts.8.4.1.nupkg) | `41800f997946193f6f7a15c07231d096e94663bd6c2b558d4e1a05538934a9c9` | `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` | `Hexalith.EventStore.Contracts` `8.2.2` |
| [Hexalith.Tenants.Server 8.4.1](https://api.nuget.org/v3-flatcontainer/hexalith.tenants.server/8.4.1/hexalith.tenants.server.8.4.1.nupkg) | `dbc63c420045cb1e66853212dc364591ebb216180d513567da795de3b0bc584e` | `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` | `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}` `8.2.2` |

### Hosted & audited-archive container verification (REQ-04)

All three immutable tags resolved cleanly via authenticated pull-only access on `registry.hexalith.com` during hosted run `53328115591`. Independent inspection of the downloaded audited release ZIPs (`18472625640` and `18395430881`) mapped every verified `linux/amd64` child digest to its exact parent OCI index, config blob, all 7 layers (21/21 layers verified by SHA-256 and byte length), platform (`linux/amd64`), OCI `source`/`version`/`revision` labels, and entrypoint, confirming `tenants` and `tenants-api` have distinct `linux/amd64` children from the same `Tenants v8.4.1` release.

| Tag & audited archive | Parent OCI index digest | Verified `linux/amd64` child reference | Config, layers & entrypoint | Verified OCI `source` · `version` · `revision` |
| --- | --- | --- | --- | --- |
| `registry.hexalith.com/tenants:8.4.1` (`18472625640`: `containers/container-10.tar`) | `sha256:42764ad58feb57b84827316a547eb2b5d323406f6db648c720d9bb22b56716f0` | `registry.hexalith.com/tenants@sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171` | Config `sha256:134942cb...` · 7 layers · `["dotnet", "/app/Hexalith.Tenants.dll"]` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.4.1` · `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` |
| `registry.hexalith.com/tenants-api:8.4.1` (`18472625640`: `containers/container-2.tar`) | `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` | `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` | Config `sha256:a6538a2b...` · 7 layers · `["dotnet", "/app/Hexalith.Tenants.Api.dll"]` | `https://github.com/Hexalith/Hexalith.Tenants` · `8.4.1` · `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` |
| `registry.hexalith.com/eventstore:8.2.2` (`18395430881`: `containers/container-28.tar`) | `sha256:2a04dc07ef04b68505c736817c19751c64c3c84650359cfd1d7351361c32f38c` | `registry.hexalith.com/eventstore@sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` | Config `sha256:3ff60537...` · 7 layers · `["dotnet", "/app/Hexalith.EventStore.dll"]` | `https://github.com/Hexalith/Hexalith.EventStore` · `8.2.2` · `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |

### `tenants-api:8.4.1` EventStore `8.2.2` runtime assembly verification

Independent layer extraction of `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (`containers/container-2.tar`, 49 `/app/*.dll` assemblies, `/app/Hexalith.Tenants.Api.dll` SHA-256 `b72b5a7442fbfcf56555fdb8bbe89df3eaa42f955616ee75c7472b7a2d0b5b2d`) confirmed `/app/Hexalith.Tenants.Api.deps.json` (SHA-256 `51fc082a7484a93a6a4865f7a39c8949c945ebb2db5462099fec69980156b7dd`, target `.NETCoreApp,Version=v11.0/linux-x64`) selects `Hexalith.EventStore.Client/8.2.2`, `Hexalith.EventStore.Contracts/8.2.2`, and `Hexalith.EventStore.ServiceDefaults/8.2.2` (`Hexalith.EventStore.RestApi.Generators` `8.2.2`, assembly `fb90bdd24df862cc076a5ec27d1bbcc1e67756a939ca9c7d5a4224469a70547f`, is compiler-only and absent from the runtime image). Every shipped EventStore runtime DLL matched both audited EventStore `v8.2.2` ZIP `18395430881` and the fresh NuGet.org `8.2.2` restore byte-for-byte:

| Runtime assembly in `tenants-api:8.4.1` | SHA-256 (extracted layer, audited ZIP `18395430881`, & NuGet.org `8.2.2`) | Result |
| --- | --- | --- |
| `/app/Hexalith.EventStore.ServiceDefaults.dll` | `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972` | **EXACT MATCH (`8.2.2`)** |
| `/app/Hexalith.EventStore.Client.dll` | `0d8067cf9b0e1540897593c5c9daf4ed295042e49dac43a67fa6213784e81d5f` | **EXACT MATCH (`8.2.2`)** |
| `/app/Hexalith.EventStore.Contracts.dll` | `c708185cb5265f2b32430f1bbb4e653323d09b2ee8ce6b1158da28efbb5228e7` | **EXACT MATCH (`8.2.2`)** |

*(Corroborating check: `tenants@sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171` similarly resolves and ships all seven EventStore `8.2.2` runtime assemblies — `Admin.Abstractions`, `Client`, `Contracts`, `DomainService`, `Gateway`, `Server`, `ServiceDefaults` — byte-identical to audited ZIP `18395430881`.)*

## Verification & AC Proof

| ID | Implementation / Verifier | Executed Check | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [`verify-tenants-gateway.yml`](https://github.com/Hexalith/Hexalith.CiCd/blob/071301b0755ffb27c31d811c01c24a6b50dfee6c/.github/workflows/verify-tenants-gateway.yml) | Fresh Registry Operations pull-only attestation confirmed (`2027-01-02T16:56:14Z`); dispatched `gh workflow run verify-tenants-gateway.yml --repo Hexalith/Hexalith.CiCd --ref main -f pull_access_confirmed=true` (run [`53328115591`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1)) | **PASS.** Job `165152110065` ran on isolated `ubuntu-24.04` x64 (`13/13` steps succeeded); receipt recorded `"pull_only_confirmation": "attested at dispatch"`. |
| REQ-02 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/071301b0755ffb27c31d811c01c24a6b50dfee6c/tools/verify_tenants_gateway.py) | Hosted `release` check + independent `gh api` verification, audited ZIP downloads (`18472625640`, `18395430881`), `release-manifest.json` inspection, and `hexalith-release-packages` verification | **PASS.** Both immutable releases (`v8.4.1`, `v8.2.2`), exact-SHA CI/publish runs, audited ZIP digests, container lists, and `hexalith-release-packages` lists (5 + 14) matched with zero missing or duplicate declarations. |
| REQ-03 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/071301b0755ffb27c31d811c01c24a6b50dfee6c/tools/verify_tenants_gateway.py) | Hosted `packages` check on `ubuntu-24.04` SDK `11.0.101` (`cache: false`) + independent empty-cache `net11.0` `dotnet restore --no-cache` against NuGet.org only + flatcontainer SHA-256 & `.nuspec` checks | **PASS.** `Contracts` (`41800f99...`) and `Server` (`dbc63c42...`) archive SHA-256 hashes, commits (`da58cfe0...`), direct pins, and all five resolved EventStore `8.2.2` dependencies matched identically. |
| REQ-04 | [`tools/verify_tenants_gateway.py`](https://github.com/Hexalith/Hexalith.CiCd/blob/071301b0755ffb27c31d811c01c24a6b50dfee6c/tools/verify_tenants_gateway.py) | Hosted authenticated pulls (`images` step) + independent OCI index/child/config/21-layer verification inside audited ZIPs + `tenants-api:8.4.1` layer extraction | **PASS.** All 3 tags matched parent indexes, distinct `linux/amd64` children, configs, 7 layers each (21/21), OCI labels, and entrypoints; `tenants-api:8.4.1` carries byte-identical EventStore `8.2.2` `ServiceDefaults`, `Client`, and `Contracts` DLLs. |
| REQ-05 | [Owner clearance for run 53328115591](#owner-clearance-for-run-53328115591) | Inspected `tenants-gateway.json` (`"automated_result": "passed"`, `"clearance": "withheld"`), confirmed 8/8 checks and independent review `B10-AI-53328115591-1`, and recorded owner clearance `B10-H01` (`2027-01-02T17:04:39Z`) | **PASS (owner exception).** All 8/8 automated checks and independent review passed; sole-contributor owner waived separate human review and approved artifact-only clearance for run `53328115591`, attempt `1`, artifact `18478136051`. |
| REQ-06 | [Hosted verification receipt](#hosted-verification-receipt) | Downloaded raw artifact [`18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051), verified ZIP SHA-256 `b7137f15...` and JSON SHA-256 `c36ce7cb...`, recorded redacted receipt with `B10-H01` | **PASS.** Redacted receipt binds run/attempt, workflow SHA, UTC timestamps, ZIP/JSON hashes, independent reviewer comparison (`B10-AI-53328115591-1`), and redacted owner clearance `B10-H01` (`independent_review: waived_by_owner`) with zero credentials, personal identifiers, or raw logs. |
| Invariants & Boundaries | [Backlog/10 invariants](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#invariants--boundaries) | Verified `git status`, `git diff`, preserved Backlog/9 and Backlog/11 receipts untouched, and `python3 scripts/validate-story-gitlinks.py` on Backlog/10 story and result | **PASS.** Both bootstrap flags stay `false`; zero deployment, local substitution, credential changes, raw logs, submodule drift, or centrally owned CI/CD edits. |

## File List

Backlog/10 changes no submodule pointers and leaves the verifier implementation to `Hexalith.CiCd`. Separate maintenance and CiCd deliveries from `ecd9ccd5` through `d367f6dd` moved all ten pointers listed below (matching the [story File List](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#file-list)), keeping `references/Hexalith.EventStore` aligned to `EventStore 8.2.2` (`8661a6bb`).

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

| Gitlink | At `ecd9ccd5` | Current `main` (`d367f6dd`) |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `709344a401a184f6c8b7c22073cf72ec957b4886` | `388bb17388637d8740d273c1f708bfc170d9fd86` |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `53d21932f6253cf6ce6c85e779bed23add91091d` |
| `references/Hexalith.CiCd` | `46bd00d6f63725e1a44f13649f7eb2baa4cff30e` | `e67bfdf34e90f20f702e5f0641d43180dfaa5c2d` |
| `references/Hexalith.Commons` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` | `4a7d005b0ec9a21b1f4b7a737fde46d7c57deedf` |
| `references/Hexalith.EventStore` | `bc45a64fec0dfa7cf2330331adc5b58e789517df` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `references/Hexalith.FrontComposer` | `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` | `0d8a7a6fd2240fbd8be8944a993156a15d1ec95a` |
| `references/Hexalith.McpCli` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` | `ff7d5653111fdcbc5ace093bdc016d67b59cecf2` |
| `references/Hexalith.Memories` | `308dc8ab0a88e68e186660bd35fc0051d97fab59` | `dba929ee665f6c26bbd843af99e0d90ae059ecbf` |
| `references/Hexalith.Platform` | `699e58078831535134ff8c99ce4693928df799fd` | `36eddf4c7f756239fc506956f00f7541c3a3b3a7` |
| `references/Hexalith.PolymorphicSerializations` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` | `94b8487d7de4472d11fc7d0f8b6627422e11d2bc` |

## Historical file list

Prior repository maintenance from `ecd9ccd5` to `25ce2e27` accounts for the following gitlinks. This replan changes no dependencies.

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

CiCd delivered Builds 6.27.1 separately in `fcf4c3ab`. The December checkout used its EventStore 8.2.0 catalog.

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
