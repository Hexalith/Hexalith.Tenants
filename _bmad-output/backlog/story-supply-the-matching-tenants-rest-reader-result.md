---
title: "Supply the matching Tenants REST reader"
ticket: 5
status: blocked
interactive: true
review: medium
baseline_revision: "5a4ab8dbf3eb71f5f2d06cb523b9324a3918a7b6"
artifact_clearance: approved
artifact_clearance_scope: "Backlog/5 fixture verification only, run 52170565948, attempt 1, artifact 18000476217"
independent_review: waived_by_owner
reader_handoff: withheld
blocked_at: "2026-12-27"
blocked_reason: "REQ-04 failed on the approved 8.3.0 reader. Missing read permission and wrong canonical scope each return HTTP 503. Withhold handoff pending owner resolution and repeat verification."
---

## Owner decision for fixture verification

**2026-12-27 21:25 UTC · B5-H01 · Approved for Backlog/5 fixture verification only.** The sole contributor who dispatched [CiCd run 52170565948, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/attempts/1) approved the eight passing checks in [artifact 18000476217](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/artifacts/18000476217), waived independent Release Operations review for this attempt alone and accepted the risk of self-approval. No independent human review occurred. This exception excludes every other attempt and any changed artifact.

The owner separately confirmed that Registry Operations verified pull-only access to `tenants`, `tenants-api` and `eventstore` for this attempt, with no write or admin grants. The [CiCd receipt](https://github.com/Hexalith/Hexalith.CiCd/blob/9c061566a2a9912abfdaf37f5677615a68140e68/_bmad-output/initiative-cicd/verify-tenants-gateway-result.md) records the dispatch attestation. The uploaded JSON still reports `clearance: withheld` and `reviewer: pending independent review`.

## Comparison with Backlog/9

The [earlier owner exception B9-H01](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-sign-off-and-sole-contributor-exception) remains limited to [run 52169746311, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/attempts/1) and [artifact 18000490618](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/artifacts/18000490618).

Both ZIP hashes matched GitHub. The earlier ZIP and JSON hashes matched Backlog/9. The new receipt at 2026-12-27 20:59:57 UTC has the following SHA-256 values.

| File | SHA-256 |
| --- | --- |
| Artifact 18000476217 ZIP | `d344f48173f8b58d1c3b770573229221645f22a4550a3bc26f59c3e563d20b85` |
| `tenants-gateway.json` | `b320d73abf11b895d3cb1352c84ceb8c0a1a534abafd545d97782e8a2bb965bf` |

Only the run URL, UTC timestamps and workflow revision changed in the JSON. The [corrected verifier](https://github.com/Hexalith/Hexalith.CiCd/compare/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8...fe7385f62d6ff57f85a897351d2d49b9c56fd7bf) also rejects missing, duplicate or conflicting release declarations. Both immutable releases matched their source commits, CI and publication runs, payload IDs and hashes, and exact container lists.

All eight results match the [Backlog/9 evidence](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#hosted-verification-receipt). They cover both releases, Tenants 8.3.0 Contracts and Server package hashes and commits, the restore resolving all five EventStore dependencies to 8.1.0, and all three `linux/amd64` images, including parent and child digests, labels, entrypoints and 21 layers.

## Reader verification decision

**2026-12-27 21:51 UTC · BLOCKED · REQ-04.** This decision supersedes the pending checks in the story’s December 27 fixture note. The reader returned HTTP 503 for a persisted administrator without read permission and for the same administrator with the wrong canonical platform scope. Neither request reached the loopback gateway or returned roster data. A service failure cannot establish denial.

The [Tenants v8.3.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0), [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707), [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151) and [payload 17996026881](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/artifacts/17996026881) match the approved receipt above. The release revision is `af1710e947f07d5ce9246f918215cc526302d271`. The reader resolves EventStore Client, Contracts and ServiceDefaults 8.1.0.

| Verified input | SHA-256 |
| --- | --- |
| Release ZIP | `aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` |
| Reader index | `ea8159b6f469b7ea3bb7b365ec41494b24e80fbfb2c59c7171df13c889d9b308` |
| Reader linux/amd64 | `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` |
| Loaded Hexalith.Tenants.Api.dll | `efaba247790a955d5aca1200a2d8af31e40cfe2d147c9c73240ced666df20f48` |
| Redacted probe outcomes | `882acf6acab8cf599e93475bc85ee2beccf3e2ed31be63fa0b04954ef1232901` |
| Replay bundle | `245efd6555ccf439ab2e0afc1d1499b2584a2b018a872501038efede3d103213` |

### Fixture and diagnosis

The disposable .NET 11 Kestrel probe used the release child application files. All 49 reader DLLs matched the fixture output byte for byte. Only the probe was compiled. The Development fixture registered the SDK GeneratedRouteCatalogFilter with the isolated authority (Probe.cs lines 82–96), following TenantsApiGeneratedControllerTests.cs. It supplied an isolated catalog, signed test identities, an independent native event stream and a read-only projection. A loopback HTTP endpoint replaced Dapr transport. It used the real EventStore 8.1.0 query controller, handler-aware router and Tenants handler. The probe did not start a domain host, enable bootstrap, send a command or access shared state. This check covers the application binaries on the local runtime. It does not establish hosted reachability or live membership.

The pinned [EventStore filter](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L304-L320) returns false on a platform namespace or permission mismatch. The [generated action](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.RestApi.Generators/RestApiControllerEmitter.cs#L1067-L1075) maps false to 503. The surface-policy refusal marker is set only after those checks.

## Verification & AC Proof

Probe line references identify the separate tenants-reader-830-replay.zip bundle. Running `run-with-temp bash replay.sh /path/to/tenants.zip` reproduced the same two failures and outcome hash. The probe exited 1. The repository command `python3 -B tests/scripts/test_bootstrap_handoff.py` passed 24 tests.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | Probe.cs:23 and release records above | SHA-256, OCI descriptor and label checks, dependency and loaded-file comparisons | PASS. Release, parent, child, seven layers, source, full revision, version and host match. |
| REQ-02 | Probe.cs:40,111 | Scoped GET /api/global-administrators with global-administrators:read and X-Hexalith-Scope platform:global-administrators | PASS. Two get-global-administrators dispatches returned 100 then 1 exact entries with opaque continuation and terminal hasMore=false. |
| REQ-03 | This result, line 4 | `tickets.py mark` and decision review | BLOCKED. No artifact substitution or handoff. |
| REQ-04 | Probe.cs:135 | Four single-factor HTTP controls | FAIL. No bearer 401. Missing permission 503. Wrong scope platform:tenants 503. Hinted nonmember 403 after a native read. No roster in any response. |
| REQ-05 | docs/quickstart.md:253, tests/scripts/test_bootstrap_handoff.py:288,310,329,334 and Probe.cs:147 | Bash membership helper against Kestrel and loopback fault tests | PASS. Exact last-page match confirmed on current, projection-backed pages sharing one version. Case variant, absence, stale roster, changed final version with either match position, missing continuation, degraded, missing and duplicate headers all failed closed. |
| REQ-06 | Probe.cs:101 | Enumerate EndpointDataSource and inspect route patterns, actions and contract types | PASS. 24 endpoints, 21 controller actions, no bootstrap mapping. |
| REQ-07 | This result, line 11 | Review release decision | WITHHELD. This is a failure record. Operations comparison and acceptance remain NOT VERIFIED. |
| Invariants & Boundaries | Probe.cs:27 and git diff | Inspect isolated fixture and changed paths | Bootstrap disabled. No release, package, workflow or gitlink changes. |

## Review

The medium two-pass technical reviewer confirmed both 503 responses, the pinned source paths, 49 application DLL comparisons and the evidence hashes. The reviewer found no pagination regression. This review grants no release authority. The reviewer requested clearer fixture registration and a current status note. This result records both because the ticket text stays immutable. No findings were rejected.

The new seven second-page cases all failed against a disposable copy that returned success on the first match. The unmodified helper passed. The story and result passed `python3 -B scripts/validate-story-gitlinks.py` and the change passed `git diff --check`. Hosted deployment and full module CI remain NOT VERIFIED for this fixture change.

## Remaining gates

The release owner and EventStore maintainer must resolve the two refusal responses. Changing this cohort requires an explicit owner decision and repeat provenance and fixture verification. Keep the reader handoff withheld until every check passes and Operations compares the tested digest and the current and changed-version runs.

[Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) and [bootstrap and independent hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) retain their own gates. [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) stays open. Folders 5.13/5.14 and McpCli 6.1 remain held for the hosted proof, a separately verified Folders release built on EventStore 8.1.0 and their own approvals.
