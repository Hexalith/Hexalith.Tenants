---
title: "Supply the matching Tenants REST reader"
ticket: 5
status: blocked
interactive: true
review: "medium"
fixture_verification: failed
baseline_revision: "5a4ab8dbf3eb71f5f2d06cb523b9324a3918a7b6"
artifact_clearance: approved
artifact_clearance_scope: "Backlog/5 fixture verification only, run 52170565948, attempt 1, artifact 18000476217"
independent_review: waived_by_owner
reader_handoff: withheld
blocked_at: "2026-12-27"
blocked_reason: "REQ-04 failed. The approved reader returned HTTP 503 for missing read permission and for the wrong platform scope. Handoff withheld."
---

## Owner decision for fixture verification

**[Reader handoff remains blocked](#fixture-verdict).** After approval, the reader returned 503 for two required access checks.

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

## Fixture verdict

**WITHHELD · REQ-04 failed · 2026-12-27 21:53:18–21:54:27 UTC · Fixture reviewer Codex.** The same authorized reader returned HTTP 503 without read permission and for the wrong platform scope. Neither response contained roster data. Both failures repeated between successful reads. The [verification criteria](story-supply-the-matching-tenants-rest-reader.md#verification) exclude service failures as evidence of denial.

The [owner decision](#owner-decision-for-fixture-verification) and [Backlog/9 receipt](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-approval-for-run-52170565948) identify the same artifact. A fresh download matched both hashes above. [Tenants v8.3.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0), [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/job/161293150669) matched revision `af1710e947f07d5ce9246f918215cc526302d271`. [Payload 17996026881](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/artifacts/17996026881) matched SHA-256 `aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` and the receipt maps the API to `containers/container-2.tar`.

- The raw OCI index SHA-256 was `ea8159b6f469b7ea3bb7b365ec41494b24e80fbfb2c59c7171df13c889d9b308`. The pull and running container matched `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` on `linux/amd64`.
- OCI source `https://github.com/Hexalith/Hexalith.Tenants`, version `8.3.0`, full revision, seven layers and entrypoint `dotnet /app/Hexalith.Tenants.Api.dll` matched. The API dependency manifest lists EventStore Client, Contracts and ServiceDefaults at `8.1.0`. All five EventStore dependencies in the hosted restore resolved to `8.1.0`.

The unmodified reader ran on an internal Docker network with both Tenants bootstrap flags false. The disposable fixture used a development route catalog, simulated Dapr transport and catalog storage, and byte-matched assemblies from the approved EventStore and Tenants children. It reloaded a synthetic grant list and separate projection from fixture files for each query. The released authority replayed synthetic events and checked the final observation. This tests reader behavior only. An initial setup omitted the gateway query destination and returned 500. The measured runs used a fresh catalog with that operation registered.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Hosted images](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#hosted-container-verification-req-01-req-04-req-05) | `gh api`, `docker buildx imagetools inspect --raw`, `docker pull --platform linux/amd64` by child digest, `docker inspect`, `python3 -Bu compare.py` | **PASS.** Receipt, release, index, runtime child, labels and SDK matched. |
| REQ-02 | [API forwarding](../../src/Hexalith.Tenants.Api/Program.cs#L100) and [handler](../../src/Hexalith.Tenants/Queries/Handlers/GetGlobalAdministratorsQueryHandler.cs#L70) | `python3 -Bu verify.py` sent `GET /api/global-administrators` with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | **PASS.** EventStore received `get-global-administrators` at `POST /api/v1/queries`. Its controller, submit handler and router reached the domain handler. Two 200 pages matched all 101 ordered entries, 100 then one, using the opaque continuation through terminal `hasMore=false`. |
| REQ-03 | [Handoff rule](story-supply-the-matching-tenants-rest-reader.md#requirements) | Applied the gate to the failing run | **PASS.** Withheld. Domain image, packages, tag alone, local builds and mismatched or unverified inputs cannot qualify. No missing publication or digest mismatch found. |
| REQ-04 | [SDK filter](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L304-L313) and [generated action](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.RestApi.Generators/RestApiControllerEmitter.cs#L1067-L1075) | Two refusal sequences and a separate gateway count comparison | **FAIL.** An unauthenticated GET returned 401. Missing read permission and `platform:tenants` each gave 503 before gateway dispatch. The filter returns false for either mismatch and the generated action maps false to 503. The hinted nonmember gave 403 after one authority replay. All four responses excluded roster data. |
| REQ-05 | [Membership helper](../../docs/quickstart.md#L289) | Ran the documented helper through a loopback relay against the reader. Compared current, stale and changed-version fixture responses. | **PASS.** All 17 controls agreed with expected membership. See below. |
| REQ-06 | [Runtime endpoint mapping](../../src/Hexalith.Tenants.Api/Program.cs#L133) | Compared the running catalog receiver inventory with the pulled DLL via `ilspycmd` | **PASS.** 30 endpoints included seven generated reads and 14 command actions. No public mapping to `BootstrapGlobalAdmin`. No command sent. |
| REQ-07 | [Receipt conditions](story-supply-the-matching-tenants-rest-reader.md#verification) | Recompared the running hash and two-page results | **WITHHELD.** Redacted failure record only. Operations acceptance and independent comparison remain unverified. |
| Invariants & Boundaries | [Fixture boundaries](story-supply-the-matching-tenants-rest-reader.md#invariants--boundaries) | Checked effective flags, image identities, unchanged synthetic source and command count. Removed the fixture. | **PASS for fixture isolation.** No hosted deployment, bootstrap, release, package or workflow changes by this verification. |

### Membership controls

The current roster confirmed the exact page-two subject with `ProjectionBacked`, one nonempty version, `Current` and stale false. Full current and stale traversals yielded identical entries. A stale first page stopped confirmation immediately. A changed final version or stale final page invalidated a page-one match. A missing subject and a case-only variant each failed after both pages.

The relay varied otherwise valid responses to test consumer behavior. A missing continuation, degraded flag, absent or blank version, duplicate version, missing or different provenance, missing lifecycle with no stale flag, and a stale flag contradicting current lifecycle each prevented confirmation. Explicit degradation false and absent lifecycle with stale false both passed.

### Verification limits

The disposable `verify.py` exited 1 on REQ-04. The separate count check in `compare.py` exited 0 after reproducing the failures. Redacted log `tenants-b5-52170565948-1-fixture.log` SHA-256 is `e7aa33d34b94a2c057b52341369b80d4a8f02d81cec7f39522b89d9396079780`. The supporting `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py` passed 24 tests.

`skopeo inspect --raw docker://registry.hexalith.com/tenants-api:8.3.0` returned `authentication required`. Docker, which had already pulled the child, retrieved both raw manifests with `docker buildx imagetools inspect --raw`. Their SHA-256 values matched the approved index and child. No credential changes were made.

`python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md` failed with six misstated targets after concurrent changes to Builds, CiCd, EventStore, FrontComposer, Memories and Platform. Running the same command on `_bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md` reported those six changes as undeclared. Both files passed with `--ref 21bf1c3f` at the starting commit. The verification left the concurrent changes untouched.

## Review

The medium two-pass AI review confirmed the hold against the pinned SDK, fixture log, membership helper and hosted receipts. One low finding concerned the historical pending status in the story. The linked owner decision now leads with the current verdict. No findings rejected. The reviewer did not repeat the live pulls or inspect the disposable fixture, registry grants or Operations acceptance.

## Remaining gates

EventStore owns the generated response mapping. Require explicit access refusals for both failing controls and repeat all reader checks before Operations handoff. Any replacement cohort needs a new owner decision and artifact verification.

[Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) and [bootstrap and independent hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) retain their own gates. [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) stays open. Folders 5.13/5.14 and McpCli 6.1 remain held for the hosted proof, a separately verified Folders release built on EventStore 8.1.0 and their own approvals.
