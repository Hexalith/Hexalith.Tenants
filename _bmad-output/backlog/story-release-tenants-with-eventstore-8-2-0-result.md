---
title: "Release Tenants with EventStore 8.2.0"
ticket: 11
status: built
interactive: true
review: medium
baseline_revision: "25ce2e279a43bf75eb91c96e2839f6a76c1689f1"
---

# Tenants release evidence for Backlog/10

**Publication and independent comparison PASS · Handoff HOLD · 31 December 2026 UTC.** Tenants 8.3.1 uses EventStore 8.2.0. The separate CiCd duplicate scan failed. This record supplies release evidence only. Keep both `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Preserve the order 11 → 10 → 5 → 6 → 7. Hosted verification requires owner selection, a matching CiCd verifier and fresh pull-only attestation. Reader fixtures and handoff, deployment and controlled bootstrap each retain separate approvals.

## Verification & AC Proof

Used isolated disposable workspaces. Rechecked the released revision `d1bb61803ca8d22bf77085546307c7121498c6f1` after the catalog-owner correction. SDK 11.0.101, net11.0, Release. No shared backend or live command. The API run used `dotnet test tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj -c Release --no-restore --filter-class 'Hexalith.Tenants.IntegrationTests.TenantsApi*' --fail-skips on` after restoring the isolated project. All 163 passed, zero skips. HTTP controls used the generated routes in the test host, signed synthetic identities, the SDK filter and a capturing gateway.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | scripts/prepare-source-catalog-profile.py:206,281 | Clean NuGet.org API restore with empty caches, diagnostic build, `--shipping-runtime-evidence` and 37 script tests | PASS. Clean compiler inputs, main CI analyzer evidence and the API image match. Rejected overrides, source substitutes and drift. |
| REQ-02 | TenantsApiGeneratedControllerTests.cs:1761 | GET and POST with one missing permission or another valid scope, twice between successes | 403, zero calls per refusal. No marker, scope or required permission in headers or body. |
| REQ-03 | TenantsApiGeneratedControllerTests.cs:1761 | Anonymous GET and POST | 401, zero calls. |
| REQ-04 | TenantsApiGeneratedControllerTests.cs:1761 | Malformed platform scope with signed grant on each route | 400, zero calls. |
| REQ-05 | TenantsApiGeneratedControllerTests.cs:1792 | Unavailable authority and changed permission, with and without the grant | 503, zero calls. An admitted GET to an unavailable gateway returned 503 with one call. |
| REQ-06 | TenantsApiGeneratedControllerTests.cs:1819 | Authorized read and synthetic set | 200 with fixture marker and 202 respectively, one dispatch each. |
| REQ-07 | docs/quickstart.md:253,303 and TenantsApiGeneratedControllerTests.cs:2090 | `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py` and endpoint inventory | 26 passed. Exact second-page subject confirmed. Missing, case-only, malformed, incomplete, duplicate, stale, degraded and mixed-version evidence refused. No public bootstrap mapping. |
| REQ-08 | [Release gate](story-release-tenants-with-eventstore-8-2-0.md#verification) | Catalog consumer, exact-source CI, publisher and independent artifact comparison | PASS. Five packages, 27 routes, 27 operations, 16 adapters. Two distinct Linux amd64 children. See the release inventory below. |
| REQ-09 | [Hosted prerequisites](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch) | Checked CiCd scan, artifact evidence and remaining approvals | HOLD enforced. No handoff, hosted execution or reuse of earlier receipts. |
| Invariants & Boundaries | [Story limits](story-release-tenants-with-eventstore-8-2-0.md#invariants--boundaries) | Isolated test settings and file review | Both flags false. No hosted verification, deployment, bootstrap, shared authorization change or CI/CD ownership change. |

## Producer comparison

[Builds 6.27.1](https://github.com/Hexalith/Hexalith.Builds/tree/2d3665a65ca6647b57537dffa4351f0e4e8e659d) selects [EventStore 8.2.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.0) at `73f7c664e8323be142acf45e5019de3c5e33e31b`. The catalog declaration, source manifest hash, immutable release and four nuspec revisions agree. Matched the downloaded archives and assembly bytes to the [publication manifest](https://github.com/Hexalith/Hexalith.EventStore/releases/download/v8.2.0/hexalith-package-publication.v1.json) for payload `18133586407`. The compiler used the packaged analyzer. The API dependency manifest and output contained the other three packages.

| EventStore package | Archive SHA-256 | Assembly SHA-256 |
| --- | --- | --- |
| RestApi.Generators | `776ae5a4fa69813bd798e7f45ca90002070bfb70f7971808a10859b25bedaec3` | `95f8c5f62cdb5c01a815f457d447a6ebad4f8bbfd710ddabbb7f75d7d64d86de` |
| Client | `fad00a9bad155ea99340ae4d4e303c58fbe365000575eb4d0da8b3d76c8ff0b2` | `b0fa6e0751ee37c5a1037381cfd5bed2a6e84474a9c037504cb086ad52a3e89d` |
| Contracts | `26ee2c1d846f5b35de96012c156f30b717a9344e63e9979a52cecd0abb766cc9` | `52eeec47c2e9ed00507660987951e27b595288efde9a96d4375d339ca4848610` |
| ServiceDefaults | `8863ba9e567dc241f35f9a8c3a0123c417d8452bde8d741a521b4aba8bb12fdf` | `8d77db918b6405491ca687c05d53407ef264cf9d5de067b3d894c2db684a34cc` |

## Release gate

[CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52938435821/job/163898318695) failed `ProductionGatewayHasOneScopedStandardPipelineAndPreservesOtherClients`. [Release](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52939811534/job/163902940676) stopped at the exact-source CI gate. Reproduced locally, exit 2. Readiness intentionally removes retries within its three-second limit. Tests now require one probe attempt, no bearer forwarding, and unchanged standard policies for the gateway and ordinary client.

[PR #99](https://github.com/Hexalith/Hexalith.Tenants/pull/99) at `0afc5d20` passed all 856 ordinary integration tests. The [CI evidence](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52956811356/artifacts/18327338647) matches the local generator and API dependency manifest. The [catalog-owner job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52956811356/job/163974955851) then returned 401 on the anonymous Admin UI request. The fixture now checks anonymous refusal and sends a separate read-only synthetic bearer directly over HTTPS. A disposable Kestrel probe returned 401 then 200 with one loopback GET. The [corrected PR run](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52964414111) and [main catalog-owner job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52965541829/job/164004597755) passed. GitHub recorded the merge at 12:34:40 UTC before PR CI finished. Main matches the approved revision. Publication waited for both runs.

The clean pre-push check (`python3 references/Hexalith.Builds/check.py`) passed 9,421 tests. Per-project Release runs passed 88 AppHost and 2,024 Server tests. The combined coverage gate measured 1,968/2,000 lines and 266/266 required branches. [Main CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52965541829/job/163988613538) passed 856 ordinary tests plus 26 across five profiles. The [main integration ZIP](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52965541829/artifacts/18332490669) SHA-256 is `3a6603ccf598d868d9a6db393eb8f1b871bbbc9d08fb8348ab58fc5ec2ca186d`. Its resolved generator hash and revision match the comparison above.

[CiCd nightly 52972294344](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972294344) selected the exact green main revision. The [release](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059) passed the performance hook, three CodeQL jobs, [payload creation](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059/job/164012510335) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059/job/164016326993). The approval covered only package and image publication. The [publisher outcome](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059/artifacts/18333832541) records `published`.

**REQ-09 hold.** The [duplicate scan](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284) on the same revision failed. All seven duplicate fragments in the two package validation scripts also appear in the [preceding scan](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52948714317). Discovery reported 209 issues compared with 208 previously. The additional diagnostic concerns the MSBuild analyzer inspection through the command wrapper in `scripts/prepare-source-catalog-profile.py:250`. No suppression or exemption was applied. `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 52972294344 --module Hexalith.Tenants` exited 1. Its receipt confirms publication but rejects the Tenants scan row for the Builds identity and seven duplicate findings. [CiCd’s module identity check](https://github.com/Hexalith/Hexalith.CiCd/blob/33d284fc629d55a2d4e1b0f397afad559a03a40d/tools/delivery_runtime.py#L56-L60) excludes Builds. The delivered gitlink and local checkout agree. The [controller report](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972294344/artifacts/18335394565) passed Tenants publication and reported release failures in six other modules. No follow-up delivery ran.

The deciding scan used attempt 1 at CiCd revision `33d284fc629d55a2d4e1b0f397afad559a03a40d`. [hexalith-nightly-scan-1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) has SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`. The duplicate findings concern `scripts/validate-consumer-package-references.py` and `scripts/validate-nuget-packages.py`. Neither changed in this release patch.

## Release inventory

[Immutable v8.3.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.1) published at 2026-12-31 13:47:29 UTC. The tag, CI, publisher, release and every nuspec identify `d1bb61803ca8d22bf77085546307c7121498c6f1`. The [audited ZIP 18333441006](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52972653059/artifacts/18333441006) has SHA-256 `3b1b68573504205dbcfd1f21559cd02153c53779d0190273ca73948b5b01461e`. The [publication manifest](https://github.com/Hexalith/Hexalith.Tenants/releases/download/v8.3.1/hexalith-package-publication.v1.json) has SHA-256 `fb1e1b9a7ecb007123a93be58e7057025ece4629c2ee7ed8d03fe643893bc14e`. All 30 content files matched the audited packages. NuGet adds the signature entry.

Each row names a `Hexalith.Tenants.*` package at 8.3.1. Every direct `Hexalith.EventStore.*` dependency shown is 8.2.0.

| Package | NuGet.org SHA-256 | Audited nupkg SHA-256 | Direct SDK dependencies |
| --- | --- | --- | --- |
| Aspire | `b23333b3f5760c0d0a91cb181bfd5a3ad9d5a5c179852d4c9fc3544c35d3b6be` | `0d2d783e29088f3aa9afae2be824b351affc93e1cf3784cce480dbe4dc03049c` | Aspire, Client, Contracts, ServiceDefaults |
| Client | `6b555794ca73e73999b567fbb446bec612f6902557a5dc3ae06f93d5805ca14e` | `df8d8a67b6a4f5f9722f174a2d316e207ae33aa8ceaf91fbf410b19c60889c43` | Client, Contracts |
| Contracts | `a13be5cc03d16183bab5775764002e2c77de9ecb325efad9c444995a8c6f9434` | `5fb02bd7bade56aabea1782243cd66adf25107a6d8b8877071058cba5a523321` | Contracts |
| Server | `ca9fff96fa4ce669653011780b7ff143e1fe2c01c27ba716cd6eb8c28811660d` | `ad9f8489f5501c5b5726a370a9197ab97b9782c1c522bcb64ce9b2e763022744` | Client, Contracts, DomainService, Server, ServiceDefaults |
| Testing | `da69da629e9c7b1e5cf78680f26859423fbb8da61dff2e6c861d4eba08846f81` | `18c04a834411aea17b326139a0066c36b3ea29a2f9ff911159f63517260eb5e7` | Client, Contracts, DomainService, Server |

Verified both OCI graphs offline from the audited release payload. Both carry the same source, revision and version. Each Linux amd64 child has seven verified layers. The publisher checked remote digests. Fresh independent registry pulls remain reserved for Backlog/10.

| Image and archive | Index | Linux amd64 child | Config and entrypoint |
| --- | --- | --- | --- |
| `tenants` · `containers/container-10.tar` | `sha256:34ee86f3f812b7985cb343ac954ec993f3d7f215161395a524967d1fb39895d7` | `sha256:a82c286aa4d95ce03c0af6a2dae8d45649f35d3e0118cabf81bc994ea5a94a50` | `sha256:17d9164a9c82e150abb0b06c7a3df0009dcc3e6e6a3efab162da098c3de7be05` · `dotnet /app/Hexalith.Tenants.dll` |
| `tenants-api` · `containers/container-2.tar` | `sha256:cc4cd8759480610a33dccfe8c7936cb3c91433f2120ed5768286bc2ce7379b14` | `sha256:cac13c639af3c2c59978cb131ccf1f5b5c897dd860a598c1c54a0d9cd0b3d44c` | `sha256:4c170bdb633cf224c226a0dc4d518e36b599953e5fd1a81bc3abe2a06d89cf82` · `dotnet /app/Hexalith.Tenants.Api.dll` |

The API child’s `Hexalith.Tenants.Api.deps.json` has SHA-256 `e79183e85af27af9687b6431189ec0f43e877426afb9bb653be93167511fad79`. It selects Client, Contracts and ServiceDefaults 8.2.0 as packages. All three DLLs match the producer table byte for byte. RestApi.Generators is a compiler input only.

## Review

Medium independent two-pass code review covered HTTP admission, readiness, membership, package selection and their callers. Addressed refusal header checks, contradictory pagination, identifier validation, literal subject entry and an existing-file generator substitution test. No findings rejected. Independent Codex reviewer `provenance_review` recorded PASS for REQ-01 and REQ-08 at 2026-12-31 13:50:34 UTC. The reviewer independently checked the generator against the producer, release identities, signed packages, OCI graphs and API runtime. This automated review confers no human hosted approval.

## File List

The Builds gitlink changed only through CiCd delivery, as recorded in the [story](story-release-tenants-with-eventstore-8-2-0.md#file-list).

- `references/Hexalith.Builds`
- `docs/development-route-catalog.md`, `docs/quickstart.md`
- `scripts/prepare-source-catalog-profile.py`, `scripts/tests/test_product_integration.py`
- `tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs`, `TenantsApiGatewayResilienceTests.cs`, `TenantsApiReadinessTests.cs`
- `tests/scripts/test_bootstrap_handoff.py`
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/AspireTopologyFixture.cs`, `tests/Hexalith.Tenants.IntegrationTests/SourceCatalogOwnerProfileTests.cs`

---

## Successor release v8.4.0 evidence (2 January 2027 UTC)

**Automated REQ-01–08 verification and nightly acceptance PASS (historical EventStore 8.2.0 release; superseded by owner's latest-packages EventStore 8.2.2 target) · 2027-01-02 12:54:40 UTC.** The December 31 `v8.3.1` receipt above is preserved verbatim as historical evidence and is not reused; this `v8.4.0` (`6d6aeadf` / `EventStore 8.2.0`) evidence is likewise preserved verbatim and excluded from the `EventStore 8.2.2` handoff. Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Preserve the order `11 → 10 → 5 → 6 → 7`. This automated review confers no human release-owner handoff approval or hosted verification clearance.

### Verification & AC Proof (`6d6aeadf` / `v8.4.0`)

Verified candidate SHA `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93` on `main` (EventStore submodule aligned to `73f7c664e8323be142acf45e5019de3c5e33e31b` and Builds `v6.27.2` catalog selecting EventStore `8.2.0`), with both bootstrap flags explicitly `false`.

| ID | Implementation / Gate | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | `scripts/prepare-source-catalog-profile.py` | Clean package-mode Release build + `--shipping-runtime-evidence`, CI `53268992342` `package-provenance.json`, and NuGet.org EventStore `8.2.0` cross-check | PASS. `Hexalith.EventStore.RestApi.Generators` `8.2.0` (`73f7c664`, archive `776ae5a4...`, assembly `95f8c5f62cdb5c01a815f457d447a6ebad4f8bbfd710ddabbb7f75d7d64d86de`) and runtime `Client`, `Contracts`, `ServiceDefaults` `8.2.0` match across local build, CI, and published `tenants-api` child. |
| REQ-02–06 | `TenantsApiGeneratedControllerTests.cs` | `dotnet test tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj --configuration Release --no-build --no-restore --filter-class 'Hexalith.Tenants.IntegrationTests.TenantsApi*' --fail-skips on` | PASS. **163/163 passed, 0 failed, 0 skipped** (403/401/400/503 refusal controls with zero dispatch, single dispatch for authorized 200/202). |
| REQ-07 | `docs/quickstart.md` & `tests/scripts/test_bootstrap_handoff.py` | `python3 -B tests/scripts/test_bootstrap_handoff.py` + `TenantsApi*` endpoint inventory | PASS. **26/26 passed**. Exact second-page match verified; case-only, incomplete, stale, degraded, and mixed-version refusals confirmed; public route inventory excludes bootstrap. |
| Pre-push & validators | `references/Hexalith.Builds/check.py`, Backlog/12 & Backlog/13 | `python3 references/Hexalith.Builds/check.py`; fresh pack (`0.0.0-ci.27010201`) with `validate-nuget-packages.py`, `verify-catalog-package-consumer.py`, `validate-consumer-package-references.py`; `scripts/tests` (48/48) and 4 NuGet suites (117/117) | PASS. `check.py` exited 0 (9,421/9,421 unit tests, 0 skips). Fresh pack passed all three validators (`27` routes, `27` operations, `16` adapters, `TestingConsumer` `1/1`). |
| Exact-source CI | [CI 53268992342](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53268992342) on `6d6aeadf` | `ci / Build and tests` (`164964967715`) + all five isolated profiles (`rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner`) | PASS. 9,421 unit (`18455486334`, `6740fcc1...`), 2,157 Stage 4, 856 ordinary (`18454424255`, `d542508d...`), 26 isolated (`rest` 9 `18454614190`, `persisted` 7 `18455202721`, `anonymous-ui` 6 `18455422565`, `authenticated-ui` 3 `18454709621`, `catalog-owner` 1 `18455083467`), coverage `1,970/2,000` lines (`98.50%`) and `266/266` named branches (`100.00%`), 0 skips. |
| Deciding central scan | [Scan 53292825433](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433), attempt 1, controller `6d3930ce` | Artifact [18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248) (`hexalith-nightly-scan-1`) SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e` + `tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7` | PASS (with Story 23 `2027-01-02` human-approved reviewed gaps). Tenants `71392ac4` (descendant of `6d6aeadf`), 55 selected files, unchanged `jscpd 5.4.3` weak 10/50 policy, **0 run-level errors, 0 Tenants cross-module findings**, **104/104 reviewed gaps accepted, 0 unused**. Clears [Backlog/12](story-remove-duplicate-consumer-package-checks-result.md) and [Backlog/13](story-remove-duplicate-nuget-evidence-checks-result.md). |
| Nightly acceptance | [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510), attempt 1, controller `6d3930ce` | `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53292272510 --module Hexalith.Tenants --receipt artifacts/nightly-53292272510/receipt.json` | PASS (`exit 0`, `verdict: "pass"`, `reasons: []`). Verified `hexalith-nightly-nightly-1` (`18465574575`, `cb9c5090...`), complete-mode [Release 53294560750](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750) (all 3 CodeQL jobs, nightly hook, `publish` `165050688538`, `hexalith-release-outcome` `18465770936` `4379913e...`), producer [Release 53274330894](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53274330894) (artifact `18456852417`), and deciding scan `53292825433`. Local receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`. |
| REQ-08 | Independent `v8.4.0` artifact comparison | Downloaded all 5 NuGet.org `8.4.0` packages, `hexalith-package-publication.v1.json`, audited ZIP `18456852417`, and EventStore `8.2.0` NuGet.org packages | Automated PASS (historical `EventStore 8.2.0` release; not selected for the `8.2.2` handoff). All 5 packages (30/30 content files byte-for-byte + `.signature.p7s`), both distinct Linux amd64 children, and all 3 EventStore `8.2.0` runtime DLLs + `RestApi.Generators 8.2.0` match. See inventory below. |
| REQ-09 | Release owner handoff boundary | Owner directed latest versions for all Hexalith packages (`EventStore 8.2.2`) | **HOLD RETAINED FOR `8.2.2` SUCCESSOR.** `v8.4.0` (`EventStore 8.2.0`) is kept separate and historical; repeat deciding scan, publication, `nightly_acceptance.py`, independent REQ-08 comparison, and human release-owner handoff on the new `EventStore 8.2.2`-based successor before [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). |

### Successor release inventory (`v8.4.0`)

[Immutable v8.4.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.0) (release ID `507423302`) published at `2027-01-02T12:52:20Z` by `Nightly 53292272510` (`publish-ready` job `165063181321`) from complete-mode [Release 53294560750](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750) (`publish` job `165050688538`, `dispatchHead` `71392ac433ccd6ea2ad4c11a6433eea36aca366d`) authenticating original producer [Release 53274330894](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53274330894) on `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`. The peeled tag, immutable release, CI `53268992342`, producer run, publication manifest, and all five nuspecs identify `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`.

- **Audited ZIP:** [artifact 18456852417](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53274330894/artifacts/18456852417) (`132,074,674` bytes), SHA-256 `9bdfbb6fdfa2adfeffbedbe3678d48da9b2ff6a5a6ada9b95418b3bdda352216`.
- **Publication manifest:** [hexalith-package-publication.v1.json](https://github.com/Hexalith/Hexalith.Tenants/releases/download/v8.4.0/hexalith-package-publication.v1.json) (asset `989533702`), SHA-256 `afc95ef1d73a7a867fbe4007e4dffe77b1497908c420219a8debf790457daea9`.

Each row names a `Hexalith.Tenants.*` package at `8.4.0` (embedded commit `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`). Every direct `Hexalith.EventStore.*` dependency shown is `8.2.0`. All 30 non-signature content files match the audited ZIP and publication manifest byte-for-byte; NuGet.org adds `.signature.p7s`.

| Package | NuGet.org / Manifest SHA-256 | Audited nupkg SHA-256 | Direct EventStore `8.2.0` SDK dependencies |
| --- | --- | --- | --- |
| Aspire | `4a679dc3b27a24f3f33226f2d8167457644bc92537d7c7ae62945f470b36a783` | `de537cd94cb975aa0bd32f0776ba6841aa1a35811b799cf782ccf30aa94f2776` | Aspire, Client, Contracts, ServiceDefaults |
| Client | `7435b0f96d238fcba1ddeb7c4b7d26a9f1a203e791355785dc2ef56530584cf7` | `950d85352c96806be84753523d95b1d9dadc42568880792ac448996e8781330f` | Client, Contracts |
| Contracts | `294a660af0afeb30bd3e2e76b03de6e7132e0974e20e76fa4ccdf90842e0e8e2` | `0f371f3f9510e3f4f556d110be673066ae7c17c61a83c5a897faba5717c3a7c8` | Contracts |
| Server | `2dfd7fbd76129d59ac3f4edd84ed9df090267ac078c52bd381cae4970aa8c0c6` | `c667a24438031dc2d46a27a8328f6e29f2349711e27be53c132a90407ca9e172` | Client, Contracts, DomainService, Server, ServiceDefaults |
| Testing | `d989785c432c3d10f4f422decdd078d3360f20950b1a41ede9ad8c49dfd4646b` | `b960a763b94d8e3951b0eb4df18b85f7712c7d7f43d90d93e73aaf7e1af06c41` | Client, Contracts, DomainService, Server |

Verified both OCI graphs offline from audited ZIP `18456852417`. Both carry `org.opencontainers.image.source=https://github.com/Hexalith/Hexalith.Tenants`, `revision=6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`, and `version=8.4.0`. Each Linux `amd64` child has seven verified layers. Fresh pull-only registry verification remains reserved for Backlog/10.

| Image and archive | Index | Linux amd64 child | Config and entrypoint |
| --- | --- | --- | --- |
| `tenants` · `containers/container-10.tar` | `sha256:6d7f5daa22ba529703087fbf6ee3fe17e48ffac24fb68f7afd3768e05a2d77c5` | `sha256:688103329dcd84b62db4c5ef6b1c79242e41291996fc1700d38dd55cbe73a336` | `sha256:e078024b48839468798b30137b151d51ba998a5f51f973f9f9ce707fb27731cf` · `dotnet /app/Hexalith.Tenants.dll` |
| `tenants-api` · `containers/container-2.tar` | `sha256:11314e22ed0e6ac7461757a43fb2318e4341de35112cd292e8991459c55341dc` | `sha256:98bc195b83deca3dc76f463baa65c72dd50dd58a141f5527e526e375604e4ce1` | `sha256:8e23c7585b1ce46556cef2902282e3866ca7796a67050e62cb2e98c5f8f7685c` · `dotnet /app/Hexalith.Tenants.Api.dll` |

The `tenants-api` child's `app/Hexalith.Tenants.Api.deps.json` has SHA-256 `c58c18d096f4b6355a92654417dc0be2fef86ff7b3a8527c470a1b2084c5a4b4` (`.NETCoreApp,Version=v11.0/linux-x64`) and selects `Hexalith.EventStore.Client/8.2.0`, `Hexalith.EventStore.Contracts/8.2.0`, and `Hexalith.EventStore.ServiceDefaults/8.2.0` as `package`. All three shipped DLLs match the independently downloaded NuGet.org EventStore `8.2.0` (`73f7c664`) producer assemblies byte-for-byte (`b0fa6e07...`, `52eeec47...`, `8d77db91...`). `Hexalith.EventStore.RestApi.Generators` `8.2.0` (`95f8c5f62cdb5c01...`) is compiler-only and absent from the runtime image.

### Automated verification sign-off

- **Reviewer:** Antigravity (automated independent artifact & acceptance verifier)
- **UTC timestamp:** `2027-01-02 12:54:40 UTC`
- **Automated verdict:** **PASS (REQ-01–08 & nightly acceptance)** — does not substitute for the human release owner's explicit handoff verdict lifting REQ-09 for Backlog/10.

### Owner target decision: latest versions for all Hexalith packages (EventStore 8.2.2)

On 2 January 2027, the owner directed using the **latest published versions for all Hexalith packages**, settling the target on **`EventStore 8.2.2` (`8661a6bb`)** alongside `Commons 3.0.10`, `PolymorphicSerializations 2.0.7`, `FrontComposer 6.6.2`, `Memories 4.7.0`, and `McpCli 6.0.6` (all already resolved by `Builds v6.28.0` with `references/Hexalith.EventStore` aligned in `c1c59ce4`), paired with the forthcoming **`EventStore 8.2.2`-based immutable Tenants successor**.

- **Historical receipts kept separate:** Both December 31 `v8.3.1` (`d1bb6180` / `8.2.0`) and January 2 `v8.4.0` (`6d6aeadf` / `8.2.0`, Nightly `53292272510` receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4...`) remain preserved verbatim and unused for the `8.2.2` handoff.
- **Remaining REQ-08/REQ-09 gates:** Exact-source [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873) passed on `da58cfe0`, and [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) is in progress. Once the new `EventStore 8.2.2`-based Tenants successor publishes with a clean deciding scan and `nightly_acceptance.py` `pass`, append the independent REQ-08 verification and explicit human release-owner handoff verdict per [Backlog/11](story-release-tenants-with-eventstore-8-2-0.md#independent-req-08-comparison-prerequisites-and-release-owner-handoff-eventstore-822-successor) before lifting REQ-09 and updating `Hexalith.CiCd/tools/verify_tenants_gateway.py` for [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). Preserve `11 → 10 → 5 → 6 → 7` and keep both bootstrap flags `false`.

---

## Successor release v8.4.1 evidence — EventStore 8.2.2 (2 January 2027 UTC)

**Independent REQ-01–08 verification and nightly acceptance PASS · Pending release owner explicit handoff verdict to lift REQ-09 for Backlog/10 · 2027-01-02 15:08:21 UTC.** Both earlier receipts (`v8.3.1` and `v8.4.0`, EventStore `8.2.0`) above are preserved verbatim as historical records and are not reused. Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Preserve the order `11 → 10 → 5 → 6 → 7`. This automated review confers no human release-owner handoff approval or hosted verification clearance.

### Verification & AC Proof (`da58cfe0` / `v8.4.1` / EventStore `8.2.2`)

Verified immutable candidate SHA `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` (`c1c59ce4` EventStore `8.2.2` submodule alignment to `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` + `da58cfe0` backlog retarget under `Builds v6.28.0`), with both bootstrap flags `false`.

| ID | Implementation / Gate | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | `scripts/prepare-source-catalog-profile.py` | Clean package-mode Release build + `--shipping-runtime-evidence`, CI `53304022873` `package-provenance.json`, and NuGet.org EventStore `8.2.2` cross-check | PASS. `Hexalith.EventStore.RestApi.Generators` `8.2.2` (`8661a6bb`, archive `7e965c22...`, assembly `fb90bdd24df862cc076a5ec27d1bbcc1e67756a939ca9c7d5a4224469a70547f`) and runtime `Client`, `Contracts`, `ServiceDefaults` `8.2.2` match across local build, CI, and published `tenants-api` child. |
| REQ-02–06 | `TenantsApiGeneratedControllerTests.cs` | `dotnet test tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj --configuration Release --no-build --no-restore --filter-class 'Hexalith.Tenants.IntegrationTests.TenantsApi*' --fail-skips on` | PASS. **163/163 passed, 0 failed, 0 skipped** (403/401/400/503 refusal controls with zero dispatch, single dispatch for authorized 200/202). |
| REQ-07 | `docs/quickstart.md` & `tests/scripts/test_bootstrap_handoff.py` | `python3 -B tests/scripts/test_bootstrap_handoff.py` + `TenantsApi*` endpoint inventory | PASS. **26/26 passed**. Exact second-page match verified; malformed, case-only, stale, degraded, and mixed-version refusals confirmed; public route inventory excludes bootstrap. |
| Pre-push & validators | `references/Hexalith.Builds/check.py`, Backlog/12 & Backlog/13 | `python3 references/Hexalith.Builds/check.py`; fresh pack (`0.0.0-ci.27010215`) with `validate-nuget-packages.py`, `verify-catalog-package-consumer.py`, `validate-consumer-package-references.py` | PASS. `check.py` exited 0 (guard + commitlint + 9,421/9,421 unit tests, 0 skips). Fresh pack passed all three validators (`ContractsClientConsumer` 0 warnings, `TestingConsumer` `1/1`, EventStore `8.2.2`). |
| Exact-source CI | [CI 53304022873](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53304022873) (`event: push`, attempt 1) on `da58cfe0` | `ci / Build and tests` (`165076096439`) + all five isolated profiles (`rest` `165082009921`, `persisted` `165082009980`, `anonymous-ui` `165082010095`, `authenticated-ui` `165082009867`, `catalog-owner` `165082009920`) | PASS. Checked out EventStore `8661a6bb`; 9,421 unit (`18468871513`, `10ba40ae...`), 2,157 Stage 4 (88 AppHost, 2,069 Server), 856 ordinary (`18469176040`, `ef9b4caf...`), 26 isolated (`rest` 9 `18468683378`, `persisted` 7 `18469815506`, `anonymous-ui` 6 `18468737504`, `authenticated-ui` 3 `18469382727`, `catalog-owner` 1 `18468842999`), coverage `1,970/2,000` lines (`98.50%`) and `266/266` named branches (`100.00%`), 0 skips. |
| Deciding central scan | [Scan 53311925473](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311925473/attempts/1) (attempt 1, controller `d6533e57`) | Artifact [18470829448](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311925473/artifacts/18470829448) (`hexalith-nightly-scan-1`) SHA-256 `59fd19cc4c80adeadb4e22aac8dfe36b3e9da2253d1f1a06d17c3c0b10c060d7` + `tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7` | PASS. Exact Tenants row `da58cfe0`, 55 selected files (both validators, consumer tests, context, catalog verifier), unchanged `jscpd 5.4.3` weak 10/50 policy, **0 run-level errors, 0 Tenants cross-module findings, 0 test-boundary observations**, **104/104 reviewed gaps accepted, 0 unused**. |
| Nightly acceptance | [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) (attempt 1, controller `d6533e57`) | `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53311390918 --module Hexalith.Tenants --receipt artifacts/nightly-53311390918/receipt.json` | PASS (`exit 0`, `verdict: "pass"`, `reasons: []`). Verified `hexalith-nightly-nightly-1` (`18472118590`, `eebf3300...`), single-source [Release 53311668236](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236) (all 3 CodeQL jobs, nightly hook, `publish` `165104110935`, `hexalith-release-outcome` `18472995617` `1016a6da...`, audited ZIP `18472625640`), and deciding scan `53311925473`. Local receipt SHA-256 `c41f0ba59776fa77d5e7bf98a5c584b9998196eddf17c3dfd2299257bc89ed4e`. |
| REQ-08 | Independent `v8.4.1` artifact comparison | Downloaded all 5 NuGet.org `8.4.1` packages, `hexalith-package-publication.v1.json`, audited ZIP `18472625640`, and NuGet.org EventStore `8.2.2` packages | PASS. All 5 packages (30/30 content files byte-for-byte + `.signature.p7s`), distinct Linux amd64 children, and all 3 EventStore `8.2.2` runtime DLLs + `RestApi.Generators 8.2.2` match. See inventory below. |
| REQ-09 | Release owner handoff boundary | Verified all gates green; withheld human owner verdict | **PENDING RELEASE OWNER VERDICT.** All technical gates passed for `v8.4.1` + EventStore `8.2.2`; release owner must record explicit selection/handoff verdict before [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch). |

### Successor release inventory (`v8.4.1` / EventStore `8.2.2`)

[Immutable v8.4.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (release ID `507722652`) published at `2027-01-02T15:04:26Z` by single-source [Release 53311668236](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236) (`publish` job `165104110935`, `deployment 9025731329`) dispatched from [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918). The peeled tag, immutable release, exact-source push CI `53304022873`, release run, publication manifest, and all five nuspecs identify `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`.

- **Audited ZIP:** [artifact 18472625640](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236/artifacts/18472625640) (`132,074,700` bytes), SHA-256 `21d8c914e6bbd0c848f6aeb1ec26d79faf6e27345d3e8794e9da4151ff1f9343`.
- **Publication manifest:** [hexalith-package-publication.v1.json](https://github.com/Hexalith/Hexalith.Tenants/releases/download/v8.4.1/hexalith-package-publication.v1.json) (asset `990285732`), SHA-256 `b711d1fbf4a2d66cf613f16bec48d724c8161929a34a1e44d9c26a91655c5fd0`.

Each row names a `Hexalith.Tenants.*` package at `8.4.1` (embedded commit `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`). Every direct `Hexalith.EventStore.*` dependency shown is `8.2.2`. All 30 non-signature content files match audited ZIP `18472625640` and publication manifest byte-for-byte; NuGet.org adds `.signature.p7s`.

| Package | NuGet.org / Manifest SHA-256 | Audited nupkg SHA-256 | Direct EventStore `8.2.2` SDK dependencies |
| --- | --- | --- | --- |
| Aspire | `9c7b95e66af8ace9005d7b068f3762a48d0b3636887d4642e20e2e3de0378dbd` | `9c861b2b9a37146d10826b60e4e286db2ebda0900223f38ce0728263652e05f5` | Aspire, Client, Contracts, ServiceDefaults |
| Client | `8ba794e2b3670a28680e02be3d6bad7e36b5c36a2a44c5c79a96df85a3623723` | `35956053506d9e089f77b635470804dc91743f303f15e3565dcd0d0cc0263b5c` | Client, Contracts |
| Contracts | `41800f997946193f6f7a15c07231d096e94663bd6c2b558d4e1a05538934a9c9` | `b4070eb2d4f46e283bbbd717d327e452eef7169312ef3f2069ab0785db35f8d2` | Contracts |
| Server | `dbc63c420045cb1e66853212dc364591ebb216180d513567da795de3b0bc584e` | `56acec47e8b2dce92124cd951bf00c8db16dba75749778123b3b3ddfb25b4353` | Client, Contracts, DomainService, Server, ServiceDefaults |
| Testing | `a4262c6c0bf0679cf524a1bfe5aa5454a7f908e7448c06e42fb6e761e3b1e886` | `d8a4307d1d0e6a0e31b21e47384b1c23fd91a755be777c320898f75a0bfe39c7` | Client, Contracts, DomainService, Server |

Verified both OCI graphs offline from audited ZIP `18472625640`. Both carry `org.opencontainers.image.source=https://github.com/Hexalith/Hexalith.Tenants`, `revision=da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, and `version=8.4.1`. Each Linux `amd64` child has seven verified layers. Fresh pull-only registry verification remains reserved for Backlog/10.

| Image and archive | Index | Linux amd64 child | Config and entrypoint |
| --- | --- | --- | --- |
| `tenants` · `containers/container-10.tar` | `sha256:42764ad58feb57b84827316a547eb2b5d323406f6db648c720d9bb22b56716f0` | `sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171` | `sha256:134942cbb5da1c46c60d4573cabffd8407e6db3841de89911e0dd6b2a9166ef6` · `dotnet /app/Hexalith.Tenants.dll` |
| `tenants-api` · `containers/container-2.tar` | `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` | `sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` | `sha256:a6538a2b5083a2bd56a5dce86808978042e3b82bdf3c7af0c4f932436f5df5f4` · `dotnet /app/Hexalith.Tenants.Api.dll` |

The `tenants-api` child's `app/Hexalith.Tenants.Api.deps.json` has SHA-256 `51fc082a7484a93a6a4865f7a39c8949c945ebb2db5462099fec69980156b7dd` and selects `Hexalith.EventStore.Client/8.2.2`, `Hexalith.EventStore.Contracts/8.2.2`, and `Hexalith.EventStore.ServiceDefaults/8.2.2` as `package`. All three shipped DLLs match independently downloaded NuGet.org EventStore `8.2.2` (`8661a6bb`) producer assemblies byte-for-byte (`Client` `0d8067cf...` from archive `ee882e15...`, `Contracts` `c708185c...` from archive `aeb28aa6...`, `ServiceDefaults` `ed4fa88d...` from archive `8bcf6794...`). `Hexalith.EventStore.RestApi.Generators` `8.2.2` (archive `7e965c22...`, assembly `fb90bdd24df862cc076a5ec27d1bbcc1e67756a939ca9c7d5a4224469a70547f`) is compiler-only and absent from the runtime image.

### Automated verification sign-off (`v8.4.1`)

- **Reviewer:** Antigravity (automated independent artifact & acceptance verifier)
- **UTC timestamp:** `2027-01-02 15:08:21 UTC`
- **Automated verdict:** **PASS (REQ-01–08 & nightly acceptance for `v8.4.1` + EventStore `8.2.2`)** — does not substitute for the human release owner's explicit handoff verdict lifting REQ-09 for Backlog/10.

### Independent REQ-08 corroboration & release-owner handoff verdict (`v8.4.1` + EventStore `8.2.2`)

**REQ-09 HOLD LIFTED · HANDOFF TO BACKLOG/10 ONLY · 2027-01-02 15:15:20 UTC.** Both earlier `EventStore 8.2.0` receipts (`v8.3.1` at `d1bb6180` and `v8.4.0` at `6d6aeadf`) and the automated `v8.4.1` evidence above remain preserved verbatim.

#### Independent verification corroboration

Re-executed Steps 1 and 2 independently after completion of [Release 53311668236](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236) and [Nightly 53311390918](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53311390918) with **zero discrepancies**:

- **Nightly acceptance:** `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53311390918 --module Hexalith.Tenants --receipt artifacts/nightly-53311390918/receipt.json` exited `0` (`verdict: "pass"`, `reasons: []`), producing `artifacts/nightly-53311390918/receipt.json` (SHA-256 `c41f0ba59776fa77d5e7bf98a5c584b9998196eddf17c3dfd2299257bc89ed4e`) bound to Scan `53311925473` (artifact `18470829448`, SHA-256 `59fd19cc4c80adeadb4e22aac8dfe36b3e9da2253d1f1a06d17c3c0b10c060d7`, `0` Tenants duplicate pairs, `0` run-level errors, `104/104` reviewed gaps accepted and `0` unused at controller `d6533e57` / blob `42b59bb18591f46fad6bcff7014b170f61a57df7`, `jscpd 5.4.3` weak 10/50), Release `53311668236` (`publish` job `165104110935`), and all three Release CodeQL jobs (`python` `165100089487`, `javascript-typescript` `165100089494`, `csharp` `165100089496`).
- **Release declarations & provenance:** Verified peeled tag `v8.4.1`, immutable release `507722652` (`published_at` `2027-01-02T15:04:26Z`), exact five release-body trailers (`hexalith-release`, `hexalith-release-run`, `hexalith-release-artifact`, `hexalith-release-packages`, `hexalith-release-containers`), `hexalith-release` deployment `9025731329` approval by `jpiquot`, push CI `53304022873`, audited ZIP `18472625640` (`132,074,700` bytes, SHA-256 `21d8c914e6bbd0c848f6aeb1ec26d79faf6e27345d3e8794e9da4151ff1f9343`), and publication manifest asset `990285732` (SHA-256 `b711d1fbf4a2d66cf613f16bec48d724c8161929a34a1e44d9c26a91655c5fd0`).
- **Packages & clean restore:** Independently matched all five NuGet.org `8.4.1` packages (`30/30` non-signature content files + `.signature.p7s`), embedded commit `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, direct `Hexalith.EventStore.*` `8.2.2` pins, and `Builds v6.28.0` latest direct Hexalith dependencies (`Hexalith.Commons.UniqueIds/3.0.10`, `Hexalith.McpCli.Abstractions/6.0.6`). A clean isolated `net11.0` NuGet.org restore (`Hexalith.Tenants.Contracts/8.4.1` + `Hexalith.Tenants.Server/8.4.1`, empty caches, `https://api.nuget.org/v3/index.json` only) resolved all five `Hexalith.EventStore.{Client,Contracts,DomainService,Server,ServiceDefaults}/8.2.2` packages and matched the pinned NuGet.org `.nupkg` SHA-256 hashes.
- **Containers, runtime manifests & EventStore `8.2.2` partner:** Verified both distinct Linux `amd64` children offline from audited ZIP `18472625640` (seven verified layers each). In `tenants` (`containers/container-10.tar`), `app/Hexalith.Tenants.deps.json` resolves all seven `Hexalith.EventStore.*/8.2.2` packages (`Admin.Abstractions`, `Client`, `Contracts`, `DomainService`, `Gateway`, `Server`, `ServiceDefaults`). In `tenants-api` (`containers/container-2.tar`), `app/Hexalith.Tenants.Api.deps.json` (`.NETCoreApp,Version=v11.0/linux-x64`, SHA-256 `51fc082a7484a93a6a4865f7a39c8949c945ebb2db5462099fec69980156b7dd`) selects `Client`, `Contracts`, and `ServiceDefaults` `8.2.2` as `package` with byte-identical DLLs (`0d8067cf...`, `c708185c...`, `ed4fa88d...`); `RestApi.Generators` `8.2.2` (`fb90bdd24df862cc076a5ec27d1bbcc1e67756a939ca9c7d5a4224469a70547f`) is absent from runtime and confirmed in CI `53304022873` artifact `18469176040` (`_temp/tenants-product-profiles/package-provenance.json`, portable `Hexalith.Tenants.Api` manifest SHA-256 `6d2bdf4b7801574f813b8f92cd1cd5f3425e1b5a969d5a914535210b74057a70`). Re-verified partner immutable [EventStore v8.2.2](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`, release ID `506358480`, CI `53118521299`, Release `53121516237`, publish `164510584313`, audited ZIP `18395430881` API digest `sha256:3cb19c561900d60d4095858545027236d6601d0746175e4d6c44e047b96cb7b0`, exact release trailers, and all four NuGet.org packages/DLLs); Gateway `containers/container-28.tar` index `sha256:2a04dc07ef04b68505c736817c19751c64c3c84650359cfd1d7351361c32f38c` and Linux `amd64` child `sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` are carried from the January 2 offline verification in [tenants-release-review-2027-01-02.md](tenants-release-review-2027-01-02.md#eventstore-822).

#### Release-owner handoff verdict (REQ-09 lifted)

- **Release owner:** `jpiquot`
- **Independent verifier:** Amelia (`bmad-agent-dev`, corroborating prior automated verifier record)
- **UTC timestamp:** `2027-01-02 15:15:20 UTC`
- **Selected immutable release pair:** [Hexalith.Tenants v8.4.1](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`) paired with [Hexalith.EventStore v8.2.2](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`)
- **Verdict:** **REQ-09 HOLD LIFTED — HANDOFF TO BACKLOG/10 ONLY.**
- **Scope & preserved boundaries:**
  - Grants release handoff from Backlog/11 to [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch) only.
  - Confers **no hosted verification clearance** (Backlog/10 still requires updating `Hexalith.CiCd/tools/verify_tenants_gateway.py` to the exact `Tenants v8.4.1` + `EventStore 8.2.2` pins, fresh Registry Operations pull-only attestation, and independent hosted-attempt review), **no REST reader fixture approval** (Backlog/5), **no isolated deployment preflight approval** (Backlog/6), and **no delegated bootstrap execution approval** (Backlog/7).
  - Keeps `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`.
  - Preserves execution sequence `11 → 10 → 5 → 6 → 7`.
  - Keeps historical `v8.3.1` (`d1bb6180` / EventStore `8.2.0`) and `v8.4.0` (`6d6aeadf` / EventStore `8.2.0`) receipts verbatim and excluded from this handoff.

#### Exact Backlog/10 verifier pins (`Hexalith.CiCd/tools/verify_tenants_gateway.py`)

| Constant / Key | Tenants `v8.4.1` value | EventStore `v8.2.2` value |
| --- | --- | --- |
| `TENANTS` / `GATEWAY` | `da58cfe0d6744ffbba12db8b6ef4648bb66fde37` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `SDK` / EventStore restore pin | `11.0.101` (Tenants `8.4.1`) | `8.2.2` (`Client`, `Contracts`, `DomainService`, `Server`, `ServiceDefaults`) |
| `RELEASES[*].version` | `8.4.1` | `8.2.2` |
| `RELEASES[*].ci` | `53304022873` | `53118521299` |
| `RELEASES[*].release` | `53311668236` | `53121516237` |
| `RELEASES[*].publish` | `165104110935` | `164510584313` |
| `RELEASES[*].artifact` | `18472625640` | `18395430881` |
| `RELEASES[*].digest` | `sha256:21d8c914e6bbd0c848f6aeb1ec26d79faf6e27345d3e8794e9da4151ff1f9343` | `sha256:3cb19c561900d60d4095858545027236d6601d0746175e4d6c44e047b96cb7b0` |
| `PACKAGES["Hexalith.Tenants.Contracts"]` SHA-256 | `41800f997946193f6f7a15c07231d096e94663bd6c2b558d4e1a05538934a9c9` | Direct dep: `Hexalith.EventStore.Contracts` `8.2.2` |
| `PACKAGES["Hexalith.Tenants.Server"]` SHA-256 | `dbc63c420045cb1e66853212dc364591ebb216180d513567da795de3b0bc584e` | Direct deps: `Client`, `Contracts`, `DomainService`, `Server`, `ServiceDefaults` `8.2.2` |
| `IMAGES["tenants"]` (`containers/container-10.tar`) | Index `sha256:42764ad58feb57b84827316a547eb2b5d323406f6db648c720d9bb22b56716f0` · Child `sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171` · Host `Hexalith.Tenants.dll` | — |
| `IMAGES["tenants-api"]` (`containers/container-2.tar`) | Index `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` · Child `sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` · Host `Hexalith.Tenants.Api.dll` | — |
| `IMAGES["eventstore"]` (`containers/container-28.tar`) | — | Index `sha256:2a04dc07ef04b68505c736817c19751c64c3c84650359cfd1d7351361c32f38c` · Child `sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` · Host `Hexalith.EventStore.dll` |

#### Review (`v8.4.1` handoff record)

Medium independent two-pass review (`research` subagent on session model) verified verbatim preservation of lines 1–207, zero centrally owned CI/CD edits, bootstrap flags kept `false`, and byte-for-byte agreement on all hashes, IDs, digests, and links against `artifacts/nightly-53311390918/receipt.json`, `req08_v841_report.json`, audited ZIP `18472625640`, `tenants-release-review-2027-01-02.md`, and `verify_tenants_gateway.py`. Resolved both Low findings in one pass: clarified EventStore `8.2.2` Gateway OCI digest provenance (carried from the January 2 offline review) and moved `Hexalith.Tenants.dll` / `Hexalith.Tenants.Api.dll` host values into the `Tenants v8.4.1 value` column. No findings rejected.
