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
