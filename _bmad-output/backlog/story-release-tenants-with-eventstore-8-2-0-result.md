---
title: "Release Tenants with EventStore 8.2.0"
ticket: 11
status: blocked
interactive: true
review: medium
baseline_revision: "25ce2e279a43bf75eb91c96e2839f6a76c1689f1"
blocked_at: "2026-12-31"
blocked_reason: "Await passing exact-source CI, normal CiCd publication and independent artifact comparison. Withhold Backlog/10 handoff and keep both bootstrap flags false."
---

# Tenants release evidence for Backlog/10

**HOLD · 2026-12-31 11:21 UTC · Codex.** Local qualification only. No replacement Tenants artifact has been accepted. Keep both `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`. Preserve the order 11 → 10 → 5 → 6 → 7. Hosted verification requires owner selection, a matching CiCd verifier and fresh pull-only attestation. Reader fixtures and handoff, deployment and controlled bootstrap each retain separate approvals.

## Verification & AC Proof

Used isolated disposable workspaces based on `fcf4c3abef74c3245f40dbe54078d0d2c37b09d5` with the product changes under review. SDK 11.0.101, net11.0, Release. No shared backend or live command. The API run used `dotnet test tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj -c Release --no-restore --filter-class 'Hexalith.Tenants.IntegrationTests.TenantsApi*' --fail-skips on` after restoring the isolated project. All 163 passed, zero skips. HTTP controls used the generated routes in the test host, signed synthetic identities, the SDK filter and a capturing gateway.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | scripts/prepare-source-catalog-profile.py:206,281 | Clean NuGet.org API restore with empty caches, diagnostic build, `--shipping-runtime-evidence` and 37 script tests | PASS locally. Default catalog, analyzer and runtime matched. Rejected overrides, source substitutes and drift. |
| REQ-02 | TenantsApiGeneratedControllerTests.cs:1761 | GET and POST with one missing permission or another valid scope, twice between successes | 403, zero calls per refusal. No marker, scope or required permission in headers or body. |
| REQ-03 | TenantsApiGeneratedControllerTests.cs:1761 | Anonymous GET and POST | 401, zero calls. |
| REQ-04 | TenantsApiGeneratedControllerTests.cs:1761 | Malformed platform scope with signed grant on each route | 400, zero calls. |
| REQ-05 | TenantsApiGeneratedControllerTests.cs:1792 | Unavailable authority and changed permission, with and without the grant | 503, zero calls. An admitted GET to an unavailable gateway returned 503 with one call. |
| REQ-06 | TenantsApiGeneratedControllerTests.cs:1819 | Authorized read and synthetic set | 200 with fixture marker and 202 respectively, one dispatch each. |
| REQ-07 | docs/quickstart.md:253,303 and TenantsApiGeneratedControllerTests.cs:2090 | `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py` and endpoint inventory | 26 passed. Exact second-page subject confirmed. Missing, case-only, malformed, incomplete, duplicate, stale, degraded and mixed-version evidence refused. No public bootstrap mapping. |
| REQ-08 | [Release gate](story-release-tenants-with-eventstore-8-2-0.md#verification) | Local pack, archive validation and catalog consumer | Five local packages, 27 routes, 27 operations, 16 adapters. **NOT VERIFIED** for publication. |
| REQ-09 | [Hosted prerequisites](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch) | Checked remaining evidence and approvals | Handoff withheld. No earlier receipt substitutes for this attempt. |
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

[PR #99](https://github.com/Hexalith/Hexalith.Tenants/pull/99) at `0afc5d20` passed all 856 ordinary integration tests. The [CI evidence](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52956811356/artifacts/18327338647) matches the local generator and API dependency manifest. The [catalog-owner job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52956811356/job/163974955851) then returned 401 on the anonymous Admin UI request. The fixture now checks anonymous refusal and sends a separate read-only synthetic bearer directly over HTTPS. A disposable Kestrel probe returned 401 then 200 with one loopback GET. Full catalog-owner confirmation requires fresh CI.

Pending independent comparison of the immutable Tenants tag, source, CI and publish jobs, payload ID and SHA-256, five archives, Contracts and Server revisions and direct SDK pins, both OCI indexes and distinct Linux amd64 children, API dependencies and ServiceDefaults bytes. Record the reviewer's name, UTC time and verdict before releasing evidence to Backlog/10.

## Review

Medium independent two-pass code review covered HTTP admission, readiness, membership, package selection and their callers. Addressed refusal header checks, contradictory pagination, identifier validation, literal subject entry and an existing-file generator substitution test. No findings rejected. Publication review remains outstanding.

## File List

The Builds gitlink changed only through CiCd delivery, as recorded in the [story](story-release-tenants-with-eventstore-8-2-0.md#file-list).

- `references/Hexalith.Builds`
- `docs/development-route-catalog.md`, `docs/quickstart.md`
- `scripts/prepare-source-catalog-profile.py`, `scripts/tests/test_product_integration.py`
- `tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs`, `TenantsApiGatewayResilienceTests.cs`, `TenantsApiReadinessTests.cs`
- `tests/scripts/test_bootstrap_handoff.py`
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/AspireTopologyFixture.cs`, `tests/Hexalith.Tenants.IntegrationTests/SourceCatalogOwnerProfileTests.cs`
