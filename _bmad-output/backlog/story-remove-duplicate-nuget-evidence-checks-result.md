---
title: "Remove duplicate NuGet evidence checks"
ticket: 13
status: done
interactive: true
review: medium
baseline_revision: "04835cd3aacc9d70b25b793b7e88a8581430b07b"
completed_at: "2027-01-02"
verified_revision: "71392ac433ccd6ea2ad4c11a6433eea36aca366d"
---

# NuGet evidence checks

**REQ-07 passed and Backlog/13 closed `done` on 2 January 2027.** Central scan verification on `71392ac433ccd6ea2ad4c11a6433eea36aca366d` confirmed both NuGet pairs (indexes `5` and `1`) absent at both endpoints with zero moved or new Tenants matches and `104/104` reviewed gaps accepted. Backlog/11 still requires fresh exact-source CI, deciding scan and nightly acceptance for the `EventStore 8.2.2`-based release source.

- **Deciding central scan:** [scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1), controller `6d3930ce8450a6e301f816dfc86343beada59efa`, Tenants `71392ac433ccd6ea2ad4c11a6433eea36aca366d` (descendant of `v8.4.0` source `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`), artifact `hexalith-nightly-scan-1` ([18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248)) SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e`, reviewed-gap record `tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7` (`55` selected files including `scripts/validate-nuget-packages.py`, `scripts/release-validation-context.py` and their tests, unchanged since `3c158299`, all SHA-256 values matched Git blobs; `0` run-level errors; `0` Tenants cross-module findings — indexes `5` and `1` absent at both endpoints; `104/104` reviewed gaps accepted, `0` unused; unchanged `jscpd 5.4.3` weak 10/50 policy).
- **Nightly acceptance (`v8.4.0` / EventStore `8.2.0`):** [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510), attempt 1 — `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53292272510 --module Hexalith.Tenants --receipt artifacts/nightly-53292272510/receipt.json` exited `0` (`verdict: "pass"`, `reasons: []`, local receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`). Both bootstrap flags remained `false`.

## January 1 REPLAN follow-up

The [dependency review](eventstore-alignment-2027-01-01.md) and [discovery reconciliation](discovery-2027-01-01.md) cover changes reviewed over `3c158299` and recorded by a concurrent push at [7a1900e0](https://github.com/Hexalith/Hexalith.Tenants/commit/7a1900e06e1413fe8412330060209e69bb4cd543). The [central scan](discovery-2027-01-01.md#january-1-central-result) confirmed zero Tenants pairs but failed the row on 318 diagnostics. It matched the committed replay exactly. All 117 direct tests passed again. Both NuGet pairs stayed absent in each local replay. Selection grew from 33 to 55 Tenants files and diagnostics from 207 to 318. REQ-07 remains blocked until the deciding central scan proves complete coverage. Preserve the earlier run identities below.

**1 January 2027 · Blocked on REQ-07.** [Backlog 11](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) still requires central verification of both repairs and a fresh release candidate. CiCd closed [issue #54](https://github.com/Hexalith/Hexalith.CiCd/issues/54). Both bootstrap flags stayed false. No publication or deployment.

## Verification & AC Proof

Resumed the earlier repair from `216ccf8ff8b63a9f0addfb905e55e33e0f4edf52`. Tested [main at 9ae88df0](https://github.com/Hexalith/Hexalith.Tenants/commit/9ae88df0fc102cd07008819907adf659b76a7838) with seven uncommitted script and test edits. SHA-256 of `git diff --binary 9ae88df0 -- scripts tests` was `67a4888e6d8b389213033050dc23a5bbf21d8a1532ba2abaeeb283ad36a40d34`. The builds used the base commit for repository metadata. [CI 53118057107](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53118057107) covers that commit only.

All 117 tests below passed. V denotes [the NuGet validator](../../scripts/validate-nuget-packages.py) and H denotes [the handoff](../../scripts/release-validation-context.py). The following suites use disposable fixtures.

| Suite | Executed command | Passed |
| --- | --- | ---: |
| N | `run-with-temp python3 -B tests/scripts/test_nuget_dependency_ranges.py` | 21 |
| H | `run-with-temp python3 -B tests/scripts/test_release_validation_context.py` | 32 |
| D | `run-with-temp python3 -B tests/scripts/test_release_artifact_verification.py` | 36 |
| C | `run-with-temp python3 -B tests/scripts/test_catalog_package_consumer.py` | 28 |

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | V:133, H:113,129, [packer](../../scripts/pack-release-packages.py):25 | H duplicate keys, D explicit version | Identical and conflicting keys at root and nested in arrays failed with the property name, including digest-matched assets. Explicit-version verification refused a repeated manifest key. |
| REQ-02 | V:155,171,575 | H empty inventory, N structure | Missing, invalid UTF-8, truncated and malformed documents failed before counting. |
| REQ-03 | V:448,575, H:64, [destination](../../scripts/verify-release-artifacts.sh):50,75 | N archive, H inventory, D both version modes | One and five packages passed. Symbols ignored. Missing, extra (including mixed-case extensions), duplicate, undeclared and mixed versions failed. |
| REQ-04 | V:414,453 | N metadata and duplicate payload, H damaged DLL and compressed README, D | Plain and namespaced packages passed. CRC failures, duplicate ZIP names, malformed XML, ambiguous fields, missing license and missing or wrong-case README failed. |
| REQ-05 | V:186,532 | N framework swaps, C SDK and McpCli | Matched direct and central IDs and ranges. Rejected ID and version swaps. Incompatible catalog ranges stopped before restore. |
| REQ-06 | V:478,522 | N forbidden edges and technical exceptions | Rejected restored host, sample, test and unapproved ServiceDefaults edges. Checked framework and range on all three exceptions. |
| REQ-07 | V:133,414 | [Scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) (`18464012248`) & [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510) | Passed on `71392ac4`. NuGet validator, release context and tests selected (55 files); indexes 5 and 1 absent at both endpoints; `0` Tenants pairs; `104/104` reviewed gaps accepted (`0` unused); `nightly_acceptance.py` verdict `pass`. |
| REQ-08 | V:314 | N manifest, H production inventory | Root override and tools manifest passed. Rejected aliases, missing projects and escapes. |
| REQ-09 | V:171,186 | N attribution, H paths | Absolute and relative paths passed. Wrong project, style, ID and escaped assets failed. |
| REQ-10 | V:241,383,429 | N ambiguous and misplaced records | Rejected conflicting framework sets, malformed arrays and objects, repeated IDs and ungrouped records. |
| REQ-11 | V:500 | N sibling | Produced minimum passed. Exact and old pins failed. |
| REQ-12 | V:512 | N dependency-free and excluded edges | Omission passed for empty effective groups. |
| REQ-13 | V:608 | N and H CLI output | Sorted canonical IDs and distinct dependency names matched. |
| REQ-14 | V:616 | N and H failure checks | Exit 1, specific stderr cause and no success summary. |
| REQ-15 | H:81,109 | H two checkouts and drift | Only project paths changed. Restore preceded metadata and consumer. Captured dependency drift stopped the consumer and preserved restored evidence. |
| REQ-16 | H:113, scripts/require-prepared-release-packages.sh:23 | H publisher log | Changing package bytes or a copied asset stopped both validators. Separate manifest digest and asset project mutations failed on clean checkouts. |
| REQ-17 | H:131,147 | H existing evidence, late failure and readback | Preserved existing bytes. Rolled back newly created files. |
| Invariants & Boundaries | V:564, scripts/run-product-unit-checks.sh:14,40 | D, C, Contracts, fresh pack | Kept callers, manifest override, product hooks, audit, warning and coverage settings. See the separate gitlink checks below. |

## Fresh package check

Used a disposable `run-with-temp` checkout with SDK 11.0.101, the committed direct dependencies and a hash-checked copy of the seven edited files. The serialized build finished with zero errors and six existing Aspire CS0618 warnings.

```sh
dotnet build Hexalith.Tenants.Standalone.slnx -m:1 --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:Version=0.0.0-ci.27010114
python3 scripts/pack-release-packages.py "$TMPDIR/packages" 0.0.0-ci.27010114
python3 scripts/validate-nuget-packages.py "$TMPDIR/packages"
python3 scripts/validate-nuget-packages.py "$TMPDIR/missing"
dotnet test tests/Hexalith.Tenants.Contracts.Tests/Hexalith.Tenants.Contracts.Tests.csproj --configuration Release --no-build --no-restore --fail-skips on
bash scripts/run-product-unit-checks.sh
```

All five packages passed at `0.0.0-ci.27010114`. Removed only the declared README in a copy of Contracts. Exit 1, empty stdout and stderr naming `Hexalith.Tenants.Contracts.0.0.0-ci.27010114.nupkg` and `README.md`.

Contracts passed 878/878 with zero skips. The product hook exited 0 after 178 Python tests, 148 Node tests and Chromium checks. These totals overlap the four direct suites. The hook used `GITHUB_RUN_ID=27010114`, `GITHUB_SHA` set to the full base commit and `RUNNER_TEMP=$TMPDIR`. All seven edited inputs matched their pre-build hashes after the run.

Both validators and the catalog consumer passed against the hook’s second fresh five-package feed. Catalog discovery verified EventStore 8.2.0, 27 routes, 27 operations and 16 adapters. Contracts + Client and Testing built without warnings. The infrastructure-free Testing test passed 1/1. xUnit reported the existing `-parallel` switch deprecation.

The isolated startup check used `aspire start --isolated --non-interactive` and `aspire describe --format Json`. Five resources were running, three starting and eighteen waiting. Stopped the temporary AppHost. This proves startup only.

## Scan evidence

Verified [run 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1, controller `33d284fc629d55a2d4e1b0f397afad559a03a40d`, Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`. The [hexalith-nightly-scan-1 ZIP, ID 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) matched SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`.

| Report index | Tenants V before | Other endpoint | Local after |
| --- | --- | --- | --- |
| 5 | 125–135 | Conversations `scripts/release_contract.py` 55–65 | Zero matches. Checked duplicate diagnostics and digest-bound restore bytes. |
| 1 | 360–387 | FrontComposer `scripts/validate-nuget-packages.py` 81–110 | Zero matches. Checked XML structure, README and boundaries. |

Replayed the controller’s `Discovery.discover()`, `Detector.detect()` and `findings()` in `run-with-temp` with local Git blobs, locked npm install and signature verification. Kept jscpd 5.4.3 weak mode at 10 lines / 50 tokens. Verified the 410 original file digests and reproduced all eight original endpoint pairs, seven involving Tenants. Held the other 378 sources fixed. On the combined local repair, discovery selected 33 Tenants files, 411 total. **Zero Tenants matches at either endpoint.** Only an EventStore/Works pair remained.

Both repaired checks remain in the selected validator, SHA-256 `b9d0921dfda01530d73cc9765565ec50a5beaa96a30a517636889a4748675db8` (original `a350e74f411dc7875127ef8462150373fa48c90f8d9c96666f9090e672d1ec1b`). A separate comparison added the handoff, packer, destination script and four suites to both runs (417 and 418 files). Neither repair introduced a match. An existing `scripts/pack-release-packages.py` match with Commons lines 66–81 persisted at Tenants lines 113–128 before and 109–124 after. This unchanged pack command and exit handler lie outside the central selection.

## Central blockers

- `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 52972294344 --module Hexalith.Tenants --receipt "$LOG/nightly-52972294344.json"` returned 1 for the [December 31 nightly](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972294344). The receipt confirms publication and rejects the Builds identity and seven Tenants pairs. No central scan covers the uncommitted repair.
- CiCd merged [PR #55](https://github.com/Hexalith/Hexalith.CiCd/pull/55) at `76a80b9adeaa8e2e7b25baf9e27c38ccb1d38c92`. The [owner disposition and pin tests](https://github.com/Hexalith/Hexalith.CiCd/blob/76a80b9adeaa8e2e7b25baf9e27c38ccb1d38c92/_bmad-output/initiative-cicd/issue-54-builds-pin-result.md) cover the valid declaration, wrong origins and revisions, ambiguous declarations, traversal and registration refusals. Local replay with that controller resolved Builds 6.27.1 at `2d3665a65ca6647b57537dffa4351f0e4e8e659d`. Only the identity error disappeared. Selected paths, file digests and duplicate findings stayed identical on each input.
- The old controller reported 209 diagnostics on the release and 208 on the repair. The merged controller reported 208 and **207** respectively. The 207 consist of 54 under scripts, 146 browser checks and seven integration checks. They include the analyzer wrapper call at line 250 and three consumer process diagnostics. Neither controller has accepted Tenants gaps. Require reconciliation and the first qualifying central scan for the exact dispatch SHA, including [Backlog 12](story-remove-duplicate-consumer-package-checks-result.md). Keep REQ-09 in force pending exact-source CI, successful nightly acceptance and independent successor publication evidence.

## Review

Independent medium two-pass review covered metadata, restore, handoff, catalog, destination, product and Contracts callers. Preserved the earlier misplaced dependency and compressed README fixes. Reproduced acceptance of damaged Aspire payload bytes, an extra mixed-case archive and duplicate manifest keys with an explicit destination version. These now fail. Added independent index mutations for manifest digest and asset project identity. No rejected findings. The older Server-only wording in `CONTRIBUTING.md` omits the existing Aspire exception specified by REQ-06.

## Git evidence

- `python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-remove-duplicate-nuget-evidence-checks.md --ref da78fa9a` passed at the product commit. The same command without `--ref` exited 1 at `9ae88df0` for nine undeclared gitlinks from the separate dependency commit `079aeba1`. The earlier ten-pointer report on `38dc3c0e` included Builds. The current range leaves Builds unchanged. This work changed no gitlinks.
- `run-with-temp python3 references/Hexalith.Builds/check.py` exited 1 at the clean-checkout precondition for the uncommitted result and seven code/test files. The full shared gate and central acceptance of these edits remain **NOT VERIFIED**.
