# Tenants release review, 2 January 2027

**Backlog/12 REQ-08 and Backlog/13 REQ-07 pass on `71392ac433ccd6ea2ad4c11a6433eea36aca366d`. Backlog/11 REQ-09 remains in force.** Neither bootstrap flag is enabled. This review grants no hosted, reader or deployment approval.

## Deciding scan

[Dispatch 18463757942](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510/artifacts/18463757942) selected the revision above. The controller's `ScanSource.problems` selected [scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) for that head and the nightly start at 11:40:45 UTC. [hexalith-nightly-scan-1, artifact 18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248) matched SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e`.

The raw row remains `fail` under [CiCd policy](https://github.com/Hexalith/Hexalith.CiCd/blob/6d3930ce8450a6e301f816dfc86343beada59efa/docs/duplicate-scan.md#reviewed-coverage-gaps). The scan portion of the module acceptance tool returned **zero problems**. This is separate from the nightly verdict. At controller `6d3930ce8450a6e301f816dfc86343beada59efa`, [story 23](https://github.com/Hexalith/Hexalith.CiCd/blob/6d3930ce8450a6e301f816dfc86343beada59efa/_bmad-output/initiative-cicd/tickets/epic-cicd/tickets/story-migrate-tenants-plan.md) records 102 keys covering 104 occurrences. Compared the path, normalized diagnostic, statement digest and ordered caller digests using `coverage_gaps` and `match_gaps` against [record](https://github.com/Hexalith/Hexalith.CiCd/blob/6d3930ce8450a6e301f816dfc86343beada59efa/tools/scan-coverage-gaps.json) blob `42b59bb18591f46fad6bcff7014b170f61a57df7`. All 104 matched, none unused or unresolved.

- The numeric comparison at `.github/actions/after-integration-tests/action.yml:39` matches once. The repeated keys cover `validate-tenants-focus-browser.sh` lines 92 and 341 and `test_dapr_read_policy_evidence.py` lines 37 and 102. No scanner or shell changes are needed for this report.
- One Tenants row, 55 selected files, all SHA-256 values matched Git blobs. No run errors, test boundary observations or Builds probe failure. The Builds and Platform pins match `50bc1e26` and `3bfe6180`. The controller verified package signatures and ran jscpd 5.4.3 in weak mode, 10 lines and 50 tokens. The only pair involved EventStore and Works.
- [Backlog/12](story-remove-duplicate-consumer-package-checks.md#notes) indexes 6, 7, 0, 2 and 4 are absent at both endpoints. Selection includes the consumer validator and its test. The four diagnostics at line 215 cover the environment and three assembly helper references. All four matched reviewed entries.
- [Backlog/13](story-remove-duplicate-nuget-evidence-checks.md#notes) indexes 5 and 1 are absent at both endpoints. Selection includes the NuGet validator, release validation context and its tests. The validators, context and consumer test are unchanged since `3c158299`.

## Release blocker and owner actions

[CI 53290702157](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53290702157/job/165034237103) logged ordinary exit 1 and Dapr qualification exit 0. [Artifact 18462828725](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53290702157/artifacts/18462828725) contains only the two Dapr reports. The mutation correctly recorded four backend calls. The same ordinary failure [predates sharding](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53283646104/job/165011853845).

[Delivery dd1b129a](https://github.com/Hexalith/Hexalith.Tenants/commit/dd1b129a7d546b6a89b688edc5ddaed097efa31e) advanced Builds from 6.27.2 to 6.28.0. The [default catalog](https://github.com/Hexalith/Hexalith.Builds/blob/v6.28.0/Props/Directory.Packages.props) and restored SDK and generator select EventStore **8.2.2** at `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`. On `71392ac4` the host was **8.2.0** at `73f7c664e8323be142acf45e5019de3c5e33e31b`. After a Release build on that source, run this check to reproduce the failure before any shard starts.

```sh
run-with-temp bash -c 'python3 scripts/prepare-source-catalog-profile.py --shipping-runtime-evidence "$TMPDIR/runtime.json"'
```

Exit 1 reports “The EventStore host checkout differs from the restored package producer.” The compatibility script's `--check` only proves that the catalog commit exists.

1. **Tenants** retargeted Backlog/11 and /10 to 8.2.2 with owner authorization. The only dependency change aligns the direct EventStore gitlink to `8661a6bb`. Keep the mismatch refusal and default package selection. Require the same producer on the host, generator and SDK, and four runtime manifests.
2. **Release owner** must keep [v8.4.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.0) separate. Draft 507423302 binds it to `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`, [CI 53268992342](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53268992342) and [original payload 18456852417](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53274330894/artifacts/18456852417). [Complete mode](https://github.com/Hexalith/Hexalith.Builds/blob/v6.28.0/docs/cicd-3-5-release-complete-mode-results.md) reuses the original bytes. The downloaded ZIP matched SHA-256 `9bdfbb6fdfa2adfeffbedbe3678d48da9b2ff6a5a6ada9b95418b3bdda352216`. All five nuspecs identify `6d6aeadf` and pin direct EventStore dependencies to 8.2.0. Do not retarget, replace or reuse this version for different bytes. The corrected source needs its own releasable version.
3. **Tenants Release** must confirm green CI, the first qualifying scan and a newly built payload for one exact source. The `hexalith-release` environment permits `main` and requires `jpiquot`. The approvals APIs for [53274330894](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53274330894/job/164986807344) and [53290839564](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53290839564/job/165039035723) show explicit rejections to supersede earlier nightlies. Review the actual payload source before approving publication. Preserve protection rules.
4. Repeat [all release gates](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) on that successor. A new source needs its own deciding scan. After independent comparison and explicit owner selection, [Backlog/10](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#before-hosted-dispatch) starts with a CiCd change to `tools/verify_tenants_gateway.py`. Update package hashes, release and job identities, audited ZIP IDs and hashes, all three OCI archive paths and index and child digests, and every dependency and restore version. Record the verifier revision and obtain fresh pull-only attestation before dispatch.

## Nightly status

[Scheduled nightly 53276479702](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53276479702) failed. The read-only command below exited 1. Its earlier [deciding scan](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53291018225) lacked the refreshed record for action line 39. The rejected publisher also left no usable outcome. The later scan cannot replace that verdict.

```sh
python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53276479702 --module Hexalith.Tenants --receipt "$receipt"
```

[Manual nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510) dispatched Tenants despite an unrelated Conversations source change. [Release 53294560750](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750) passed the nightly hook and three CodeQL jobs. It skipped version calculation and payload creation, then authenticated the original draft. The environment review approved publication of the original 8.2.0-based draft. The [publisher](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750/job/165050688538) succeeded at 12:23:23 UTC. The [ready record](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750/artifacts/18464369421) identifies dispatch `71392ac4` and payload `6d6aeadf`. The [outcome](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53294560750/artifacts/18465770936) was `ready`. At 12:30 UTC, the release was still a one-asset draft. The same acceptance command with `--run 53292272510` exited 2 while the nightly was in progress and produced no final receipt. At 12:52:20 UTC, Nightly 53292272510 completed and published immutable [v8.4.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.0) (`6d6aeadf` / EventStore `8.2.0`), and `nightly_acceptance.py --run 53292272510 --module Hexalith.Tenants` exited 0 (receipt SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`). That release stays separate and cannot qualify the 8.2.2 change.

## Local verification

The temporary commit `65059d10a6e82174ee5ac3158e4cad3650de5208` contains only the EventStore gitlink change over `71392ac4`. No release uses this temporary identity. On the candidate, the runtime evidence command above exited 0 with matching host, SDK and generator and four runtime manifests. The compiler input and three API runtime DLL hashes match the table below. The API manifest SHA-256 was `6d2bdf4b7801574f813b8f92cd1cd5f3425e1b5a969d5a914535210b74057a70`. Repeat this comparison on the published API child.

- Replayed controller discovery on the temporary commit. All 55 file hashes, the Builds and Platform pins, 104 diagnostics and source records matched the central report exactly. A new central scan remains mandatory.
- On `71392ac4`, `python3 -B -m unittest discover -s scripts/tests -p 'test_*.py' -v` passed 48 tests, including 11 consumer tests. The [four direct NuGet suites](story-remove-duplicate-nuget-evidence-checks-result.md#verification--ac-proof) passed 21, 32, 36 and 28 tests. `python3 -B tests/scripts/test_bootstrap_handoff.py` passed all 26 including the paged membership controls.
- The 8.2.0 control on `6d6aeadf` passed provenance and 856 ordinary tests. On `71392ac4`, the ordinary runner refused the mismatch, although all 856 tests passed when run directly through the shard script. The unmodified base also had one bUnit timeout in `NotificationOnlyRemoveStatusRefreshRendersDisabledThenEnabledWithoutRedispatch` in the shared check.

On the temporary commit, `python3 references/Hexalith.Builds/check.py` passed the package-mode Release build and all 9,421 unit tests, including the previous timeout. The shared integration stage passed 88 AppHost and 2,069 Server tests. The after-integration hook passed with 1,970/2,000 lines and 266/266 named branches covered.

- `python3 scripts/run-product-integration.py --ordinary-only` passed 856 tests across five shards with no skips. Both administrator admission cases and all four catalog failure cases passed (REQ-02–06).
- `python3 scripts/run-dapr-retry-qualification.py` passed all 15 normal checks. The 503 control recorded one call, then four under mutation. The other 12 mutation checks passed.
- `bash scripts/run-product-unit-checks.sh` passed 178 Python tests, 148 Node tests, Chromium checks, catalog discovery, both validators and package-only consumers on one fresh pack. Counts overlap the direct suites above. All five fresh test packages identify the temporary commit and pin every direct EventStore dependency to 8.2.2. The five cold profiles require a fresh CI-owned backend and initialization receipt. No local result replaces exact-source CI or REQ-08.

## EventStore 8.2.2

[Immutable release](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2), tag and all 14 nuspecs identify `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`. Published 2027-01-01 10:36:28 UTC. [CI 53118521299](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53118521299) and [Release 53121516237, publish 164510584313](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237/job/164510584313) passed. Use these pins in CiCd only after the Tenants handoff.

| Evidence | Verified SHA-256 |
| --- | --- |
| [Audited ZIP 18395430881](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237/artifacts/18395430881) | `3cb19c561900d60d4095858545027236d6601d0746175e4d6c44e047b96cb7b0` |
| [Publication manifest](https://github.com/Hexalith/Hexalith.EventStore/releases/download/v8.2.2/hexalith-package-publication.v1.json) | `9e71c8ad5c3a782bd8fa9eee9ecaf22d5745a187bff8e84e134cc60dcac279ef` |
| Gateway index in `containers/container-28.tar` | `2a04dc07ef04b68505c736817c19751c64c3c84650359cfd1d7351361c32f38c` |
| Gateway Linux amd64 child | `2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` |
| RestApi.Generators DLL | `fb90bdd24df862cc076a5ec27d1bbcc1e67756a939ca9c7d5a4224469a70547f` |
| Client DLL | `0d8067cf9b0e1540897593c5c9daf4ed295042e49dac43a67fa6213784e81d5f` |
| Contracts DLL | `c708185cb5265f2b32430f1bbb4e653323d09b2ee8ce6b1158da28efbb5228e7` |
| ServiceDefaults DLL | `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972` |

Verified each NuGet.org archive hash against the publication manifest and all content hashes against both copies, excluding the added NuGet signature. Verified the OCI descriptors, config, seven layers, labels and `dotnet /app/Hexalith.EventStore.dll` entrypoint offline. Fresh hosted pulls and a new [issue #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) receipt remain outstanding.
