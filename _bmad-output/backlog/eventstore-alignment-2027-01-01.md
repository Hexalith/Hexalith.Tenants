---
title: "Align the Tenants EventStore host with the 8.2.0 producer"
related_ticket: 11
status: blocked
interactive: true
review: medium
baseline_revision: "3c158299dc4635c670df3b03f644054dce2eb9c0"
blocked_reason: "The local gitlink is unstaged. The complete shared gate, five cold profiles and exact-source CI remain unverified."
---

# EventStore dependency review · 1 January 2027

[Backlog 11](story-release-tenants-with-eventstore-8-2-0.md#eventstore-host-check) remains on REQ-09 hold. This supplement covers the product dependency alone. Keep [discovery work](discovery-2027-01-01.md) separate. Preserve the existing release receipt.

## File List

- `references/Hexalith.EventStore`

| Path | Baseline | Target |
| --- | --- | --- |
| references/Hexalith.EventStore | 0c789325b6c81dfc5214a9a27da9c4c14a4e2558 | 73f7c664e8323be142acf45e5019de3c5e33e31b |

[Sync 079aeba1](https://github.com/Hexalith/Hexalith.Tenants/commit/079aeba14731b19d7045862eb9348609f4850e1f) advanced nine pointers. EventStore moved twelve commits past [v8.2.0](https://github.com/Hexalith/Hexalith.EventStore/commit/73f7c664e8323be142acf45e5019de3c5e33e31b) to a descendant of v8.2.1. Tenants still consumes the 8.2.0 packages. Both producer nuspecs and the Builds 6.27.1 declaration at `2d3665a65ca6647b57537dffa4351f0e4e8e659d` require the earlier commit. The host checkout supplies source during catalog preparation. Merely having that commit locally passes `bash scripts/prepare-bootstrap-compatibility.sh --check` but cannot establish the host identity.

The clean EventStore worktree now has detached HEAD at the producer. The Tenants index and HEAD still name the newer checkout. The single-pointer diff is in `eventstore.patch`. No version override, nested update, catalog, guard or other pointer change.

## Verification & AC Proof

Used fresh disposable workspaces under `run-with-temp` with both bootstrap flags false. The build contained the dependency correction only. Times are UTC on January 1.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| Host identity | [Catalog preparation](../../scripts/prepare-source-catalog-profile.py), `verified_host_revision` | [Backlog 11 probe](story-release-tenants-with-eventstore-8-2-0.md#eventstore-host-check) before and after | Old checkout exited 1 with “The EventStore host checkout differs from the restored package producer.” Corrected host returned the full target SHA and exited 0. |
| Release | [Solution](../../Hexalith.Tenants.slnx) | `dotnet build Hexalith.Tenants.slnx -m:1 --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true` | Passed 10:16, SDK 11.0.101, six Aspire CS0618 warnings, zero errors. |
| Shipping runtime | [Runtime verifier](../../scripts/prepare-source-catalog-profile.py) | `python3 scripts/prepare-source-catalog-profile.py --shipping-runtime-evidence "$TMPDIR/runtime.json"` | Passed 10:17. Host, Aspire SDK and REST generator agree on the target. Generator SHA-256 `95f8c5f62cdb5c01a815f457d447a6ebad4f8bbfd710ddabbb7f75d7d64d86de`. See `runtime.json` for both package hashes and all four .NET 11 manifests. AppHost, domain, API and UI resolve EventStore 8.2.0 and McpCli abstractions 6.0.6. |
| Ordinary | [Product runner](../../scripts/run-product-integration.py) | `python3 scripts/run-product-integration.py --ordinary-only` | Passed 10:23, 856 succeeded, zero failed or skipped. |
| Isolated profiles | [Job identity and backend custody](../../scripts/prepare-source-catalog-profile.py#L89) | `python3 scripts/run-product-integration.py --profile "$name"` with separate temporary roots for `rest`, `persisted`, `anonymous-ui`, `authenticated-ui`, `catalog-owner` | **NOT VERIFIED.** Each exited 1 at 10:24 before running tests with “The catalog profile requires a supported shared CI job identity.” Each needs a real job identity and current-job Dapr initialization receipt proving newly created Redis storage. No identity simulation or shared Redis substitution. |
| Shared gate | [Builds checker](../../references/Hexalith.Builds/check.py) | `run-with-temp python3 references/Hexalith.Builds/check.py` | **Blocked.** Exit 1 on uncommitted inputs. The dependency-only copy separately rejected checkout HEAD `73f7c664` against committed gitlink `0c789325`. Require a clean run on the eventual recorded revision. |
| Exact-source CI | [Run 53122295644, attempt 1](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53122295644/job/164500097025) | Read-only job and step review | **NOT VERIFIED** for the correction. The base checked out `0c789325`, passed the hook, 1,970/2,000 lines and 266/266 required branches, then failed ordinary integration at 10:20:51. No underlying exception in the log. The local mismatch is independently reproducible. The hosted cause remains unconfirmed. |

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

## Review

Independent medium review of the gitlink, ancestry, package declarations, mismatch refusal, changed scope and runtime path found no product defect in the correction. No rejected findings. Review covers the local change only. A matching SHA does not qualify the cold topology. Keep both bootstrap flags false, including during any separately authorized preparation. Review the synthetic cold fixtures' bootstrap behavior before execution. No hosted dispatch, publication, deployment or release approval.
