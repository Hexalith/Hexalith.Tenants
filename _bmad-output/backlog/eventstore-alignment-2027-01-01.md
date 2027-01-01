---
title: "Align the Tenants EventStore host with the 8.2.0 producer"
related_ticket: 11
status: blocked
interactive: true
review: medium
baseline_revision: "3c158299dc4635c670df3b03f644054dce2eb9c0"
blocked_reason: "The shared checker passed. Central duplicate scan acceptance and an independent successor release comparison remain open."
---

# EventStore dependency review · 1 January 2027

[Backlog 11](story-release-tenants-with-eventstore-8-2-0.md#eventstore-host-check) remains on REQ-09 hold. This supplement covers the product dependency alone. Keep [discovery work](discovery-2027-01-01.md) separate. Preserve the existing release receipt.

## File List

- `references/Hexalith.EventStore`

| Path | Baseline | Target |
| --- | --- | --- |
| references/Hexalith.EventStore | 0c789325b6c81dfc5214a9a27da9c4c14a4e2558 | 73f7c664e8323be142acf45e5019de3c5e33e31b |

[Sync 079aeba1](https://github.com/Hexalith/Hexalith.Tenants/commit/079aeba14731b19d7045862eb9348609f4850e1f) advanced nine pointers. EventStore moved twelve commits past [v8.2.0](https://github.com/Hexalith/Hexalith.EventStore/commit/73f7c664e8323be142acf45e5019de3c5e33e31b) to a descendant of v8.2.1. Tenants still consumes the 8.2.0 packages. Both producer nuspecs and the Builds 6.27.1 declaration at `2d3665a65ca6647b57537dffa4351f0e4e8e659d` require the earlier commit. The host checkout supplies source during catalog preparation. Merely having that commit locally passes `bash scripts/prepare-bootstrap-compatibility.sh --check` but cannot establish the host identity.

The initial correction changed only the detached EventStore checkout. At 10:35:16 UTC a concurrent commit [7a1900e0](https://github.com/Hexalith/Hexalith.Tenants/commit/7a1900e06e1413fe8412330060209e69bb4cd543) recorded the product pointer, six discovery files and backlog edits together. The origin/main reflog records the push at 10:35:20. The review and patches remain separate. The recorded history combines them. The single-pointer diff is in `eventstore.patch`. No version override, nested update, catalog, guard or other pointer change.

## Verification & AC Proof

Used fresh disposable workspaces under `run-with-temp` with both bootstrap flags false. The first build contained the dependency correction only. The second used committed `7a1900e06e1413fe8412330060209e69bb4cd543` in a clean clone. The runtime evidence matched byte for byte. Times are UTC on January 1.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| Host identity | [Catalog preparation](../../scripts/prepare-source-catalog-profile.py), `verified_host_revision` | [Backlog 11 probe](story-release-tenants-with-eventstore-8-2-0.md#eventstore-host-check) before and after | Old checkout exited 1 with “The EventStore host checkout differs from the restored package producer.” Corrected host returned the full target SHA and exited 0. |
| Release | [Solution](../../Hexalith.Tenants.slnx) | `dotnet build Hexalith.Tenants.slnx -m:1 --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true` | Passed 10:16, SDK 11.0.101, six Aspire CS0618 warnings, zero errors. |
| Shipping runtime | [Runtime verifier](../../scripts/prepare-source-catalog-profile.py) | `python3 scripts/prepare-source-catalog-profile.py --shipping-runtime-evidence "$TMPDIR/runtime.json"` | Passed 10:17. Host, Aspire SDK and REST generator agree on the target. Generator SHA-256 `95f8c5f62cdb5c01a815f457d447a6ebad4f8bbfd710ddabbb7f75d7d64d86de`. See `runtime.json` for both package hashes and all four .NET 11 manifests. AppHost, domain, API and UI resolve EventStore 8.2.0 and McpCli abstractions 6.0.6. |
| Ordinary | [Product runner](../../scripts/run-product-integration.py) | `python3 scripts/run-product-integration.py --ordinary-only` | Passed 10:23, 856 succeeded, zero failed or skipped. The later exact-source process received SIGTERM after the checker had completed. Rebuilt `7a1900e0` from scratch, rechecked identical runtime evidence and repeated the full ordinary tier at 11:05. Again 856/856, zero skips. |
| Isolated profiles | [Job identity and backend custody](../../scripts/prepare-source-catalog-profile.py#L89) | `python3 scripts/run-product-integration.py --profile "$name"` with separate temporary roots for `rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner` | **Local preflight refused.** Each exited 1 at 10:24 before running tests with “The catalog profile requires a supported shared CI job identity.” Each needs a real job identity and current-job Dapr initialization receipt proving newly created Redis storage. No identity simulation or shared Redis substitution. |
| Shared gate | [Builds checker](../../references/Hexalith.Builds/check.py) | `run-with-temp python3 references/Hexalith.Builds/check.py` | **Passed** on clean `7a1900e0` from 10:36:28 to 10:57:24, exit 0. Ownership guard passed. Release built with six warnings and zero errors. All 9,421 unit tests passed with no skips. Existing README length and rendering reports remain under the delivered docs warning policy. Earlier uncommitted inputs exited 1. The dependency-only copy also correctly rejected checkout HEAD `73f7c664` against committed gitlink `0c789325`. |
| Parent CI | [Run 53122295644, attempt 1](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53122295644/job/164500097025) | Read-only job and step review | The base checked out `0c789325`, passed the hook, 1,970/2,000 lines and 266/266 required branches, then failed ordinary integration at 10:20:51. No underlying exception in the log. The local mismatch is independently reproducible. The hosted cause remains unconfirmed. |

### Exact-source verification

[Automatic push CI 53126426718](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718), attempt 1, ran on `7a1900e06e1413fe8412330060209e69bb4cd543`. The [build and test job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164512958846) checked out `73f7c664` at 10:36:34, passed all five unit projects and the product hook including five packages at `0.0.0-ci.53126426718`. AppHost passed 88/88 and Server 2,069/2,069. Coverage reached 1,970/2,000 lines and 266/266 branches. At 11:02:24 the ordinary tier passed 856/856 with zero skips. See the [discovery evidence](discovery-2027-01-01.md#january-1-central-result) for the separate failing central scan.

**All five isolated jobs passed, 26 tests and zero skips.** The local identity refusals above remain valid. The external push started automatic CI. Read-only inspection verified the producer checkout in each job, the SHA-256 digest of each uploaded archive and the outcome of every test in its single TRX file. See `profile-counts.json` for digests. Private fixture logs stay with CI.

| Profile | CI job | Verified artifact | Passed |
| --- | --- | --- | ---: |
| rest | [164522290100](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164522290100) | [18397108289](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/artifacts/18397108289) | 9 |
| persisted | [164522290150](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164522290150) | [18397593294](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/artifacts/18397593294) | 7 |
| anonymous-ui | [164522290131](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164522290131) | [18398380510](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/artifacts/18398380510) | 6 |
| authenticated-ui | [164522290099](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164522290099) | [18397678315](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/artifacts/18397678315) | 3 |
| catalog-owner | [164522290155](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/job/164522290155) | [18398185468](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53126426718/artifacts/18398185468) | 1 |

Both local bootstrap settings remained false. No product bootstrap setting changed. The automated synthetic CI jobs retain their existing [source fixture](../../tests/Hexalith.Tenants.IntegrationTests/Fixtures/AspireTopologyFixture.cs#L175) and [development catalog](../../src/Hexalith.Tenants.AppHost/TenantsDevelopmentRoutingCatalog.cs#L25) behavior, which enables bootstrap inside the isolated topology. No hosted verification was dispatched.

### Release checks

The ordinary TRX contains all 163 TenantsApi cases. The evidence bundle includes the seven relevant test outcomes in `admission.json`. These local results must be repeated on the immutable release candidate.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Runtime verifier](../../scripts/prepare-source-catalog-profile.py#L250) | Package-mode build, shipping check above and [script tests](../../scripts/tests/test_product_integration.py) | Producer and analyzer matched. Override, substitute and stale host controls passed. |
| REQ-02 | [Administrator admission](../../tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs#L1761) | `AdministratorAdmissionDistinguishesCallerRefusalsFromDispatchAsync` for both verbs | Missing permission and other scope twice between successful calls gave 403 with no dispatch. |
| REQ-03 | Same admission cases | Anonymous GET and POST | 401, no dispatch. |
| REQ-04 | Same admission cases | Malformed scope on both routes | 400, no dispatch. |
| REQ-05 | [Catalog failures](../../tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs#L1792) | `AdministratorCatalogFailuresStopBeforeDispatchAsync`, both verbs, with and without grant | Unavailable authority and contract drift returned 503, no dispatch. |
| REQ-06 | [Dispatch assertions](../../tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs#L1819) | Authorized synthetic GET and POST | 200 with marker and 202, one dispatch each. |
| REQ-07 | [Handoff](../../tests/scripts/test_bootstrap_handoff.py) and [inventory](../../tests/Hexalith.Tenants.IntegrationTests/TenantsApiGeneratedControllerTests.cs#L2090) | `python3 tests/scripts/test_bootstrap_handoff.py` and internal owner operation case | 26 tests passed, including exact second-page match and incomplete, case-only, stale, degraded and mixed-version refusals. Inventory passed. |
| REQ-08 | [Publication conditions](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) | Reviewed existing run identities | **NOT VERIFIED.** No new publication or independent comparison of successor packages and images. |
| REQ-09 | [Hold](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) | Compared source, gate and scan evidence | **HOLD.** No candidate satisfies all conditions. |

## Gitlink checks

`run-with-temp python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/eventstore-alignment-2027-01-01.md` passed both before and after the concurrent commit. Exactly one change was declared and matched. For each of the three original stories `python3 scripts/validate-story-gitlinks.py <story-file> --ref da78fa9a` passed. Without the historical reference, each exited 1. Before recording the correction the validator listed nine undeclared paths, including the unstaged EventStore movement back to the original value. At `7a1900e0` eight remain from the separate sync (AI.Tools, CiCd, Commons, FrontComposer, McpCli, Memories, Platform and PolymorphicSerializations). Only Backlog 11 also spans the declared Builds delivery. Review the sync independently and preserve all three original baselines.

## Review

Independent medium review of the gitlink, ancestry, package declarations, mismatch refusal, changed scope and runtime path found no product defect in the correction. No rejected findings. Review covers the local change only. The table above records subsequent CI evidence. Keep both bootstrap flags false. No hosted dispatch, publication, deployment or release approval.
