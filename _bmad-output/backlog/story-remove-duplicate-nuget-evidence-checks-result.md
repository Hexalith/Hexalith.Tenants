---
title: "Remove duplicate NuGet evidence checks"
ticket: 13
status: blocked
blocked_at: "2026-12-31"
blocked_reason: "REQ-07 requires the central scan of the repaired revision. Concurrent commit 38dc3c0e introduced ten undeclared gitlink changes."
interactive: true
review: medium
baseline_revision: "04835cd3aacc9d70b25b793b7e88a8581430b07b"
---

# NuGet evidence checks

**Local regressions pass. Release handoff remains blocked.** [Backlog 11](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) still requires both repairs, the [Builds identity disposition](https://github.com/Hexalith/Hexalith.CiCd/issues/54), central scan coverage and a fresh candidate. Both bootstrap flags stayed false. No publication or deployment.

## Verification & AC Proof

Tested the six files at `216ccf8ff8b63a9f0addfb905e55e33e0f4edf52` in the working tree based on `38dc3c0e`. V denotes [the NuGet validator](../../scripts/validate-nuget-packages.py) and H denotes [the handoff](../../scripts/release-validation-context.py). The following suites use disposable fixtures.

| Suite | Executed command | Passed |
| --- | --- | ---: |
| N | `run-with-temp python3 -B tests/scripts/test_nuget_dependency_ranges.py` | 20 |
| H | `run-with-temp python3 -B tests/scripts/test_release_validation_context.py` | 29 |
| D | `run-with-temp python3 -B tests/scripts/test_release_artifact_verification.py` | 34 |
| C | `run-with-temp python3 -B tests/scripts/test_catalog_package_consumer.py` | 28 |

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | V:133, H:113,129 | H duplicate keys | Identical and conflicting keys at root and nested in arrays failed with the property name, including digest-matched assets. |
| REQ-02 | V:155,171,566 | H empty inventory, N structure | Missing, invalid UTF-8, truncated and malformed documents failed before counting. |
| REQ-03 | V:566 | N archive, H inventory, D implicit version | One and five packages passed. Symbols ignored. Missing, extra, duplicate, undeclared and mixed versions failed. |
| REQ-04 | V:414,448 | N metadata, H compressed README, D | Plain and namespaced packages passed. Corrupt archives, malformed XML, ambiguous fields, missing license and missing or wrong-case README failed. |
| REQ-05 | V:186,522 | N framework swaps, C SDK and McpCli | Matched direct and central IDs and ranges. Rejected ID and version swaps. Incompatible catalog ranges stopped before restore. |
| REQ-06 | V:468,512 | N forbidden edges and technical exceptions | Rejected restored host, sample, test and unapproved ServiceDefaults edges. Checked framework and range on all three exceptions. |
| REQ-07 | V:133,414 | Local replay below | NOT VERIFIED centrally. Both local pairs cleared. |
| REQ-08 | V:314 | N manifest, H production inventory | Root override and tools manifest passed. Rejected aliases, missing projects and escapes. |
| REQ-09 | V:171,186 | N attribution, H paths | Absolute and relative paths passed. Wrong project, style, ID and escaped assets failed. |
| REQ-10 | V:241,383,429 | N ambiguous and misplaced records | Rejected conflicting framework sets, malformed arrays and objects, repeated IDs and ungrouped records. |
| REQ-11 | V:486 | N sibling | Produced minimum passed. Exact and old pins failed. |
| REQ-12 | V:502 | N dependency-free and excluded edges | Omission passed for empty effective groups. |
| REQ-13 | V:598 | N and H CLI output | Sorted canonical IDs and distinct dependency names matched. |
| REQ-14 | V:606 | N and H failure checks | Exit 1, specific stderr cause and no success summary. |
| REQ-15 | H:81,109 | H two checkouts and drift | Only project paths changed. Restore preceded metadata and consumer. Captured dependency drift stopped the consumer and preserved restored evidence. |
| REQ-16 | H:113, scripts/require-prepared-release-packages.sh:23 | H publisher log | Changing package bytes or a copied asset stopped both validators. |
| REQ-17 | H:131,147 | H existing evidence, late failure and readback | Preserved existing bytes. Rolled back newly created files. |
| Invariants & Boundaries | V:554, scripts/run-product-unit-checks.sh:14,40 | D, C, Contracts, fresh pack | Kept callers, manifest override, product hooks, audit, warning and coverage settings. Branch gitlinks failed separately below. |

## Fresh package check

Used `run-with-temp`, SDK 11.0.101, the checkout pins, `UseNuGetDeps=true` and `UseHexalithProjectReferences=false`. Built Contracts, Client, Server, Testing and Aspire serially with `dotnet build "src/Hexalith.Tenants.$name/Hexalith.Tenants.$name.csproj" --configuration Release -m:1 -p:Version=0.0.0-ci.13`. Aspire emitted its existing CS0618 warning. Ran `python3 scripts/pack-release-packages.py "$TMPDIR/packages" 0.0.0-ci.13` then `python3 scripts/validate-nuget-packages.py "$TMPDIR/packages"`. Exit 0 for five. Removed only the declared README in a copy of Contracts. Exit 1 identified `README.md` and the archive, with empty stdout.

Final Contracts check passed 21 tests, zero skips. The earlier run at `38dc3c0e` also ran `ReleaseArtifactVerificationTests.NormalPublicationPassesOfflineArtifactControls` and passed all 22. Suite D ran directly after the review fixes. Full CI and publication are NOT VERIFIED.

```sh
dotnet test tests/Hexalith.Tenants.Contracts.Tests/Hexalith.Tenants.Contracts.Tests.csproj --configuration Release --filter-method 'Hexalith.Tenants.Contracts.Tests.CiQualityGateScriptTests.PackageValidator*' --filter-method 'Hexalith.Tenants.Contracts.Tests.PackageGovernanceTests.NuGet_package_validator_derives_boundaries_from_manifest_and_restore_evidence' --fail-skips on
```

The first isolated AppHost run lacked the EventStore project. Repeated `aspire run --isolated --detach --non-interactive` with the direct source dependencies. `aspire describe --format Json` showed resources starting and waiting. Stopped the isolated AppHost. This was a startup check only.

## Scan evidence

Verified [run 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1, controller `33d284fc629d55a2d4e1b0f397afad559a03a40d`, Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`. The [hexalith-nightly-scan-1 ZIP, ID 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) matched SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`.

| Report index | Tenants V before | Other endpoint | Local after |
| --- | --- | --- | --- |
| 5 | 125–135 | Conversations `scripts/release_contract.py` 55–65 | Zero matches. Checked duplicate diagnostics and digest-bound restore bytes. |
| 1 | 360–387 | FrontComposer `scripts/validate-nuget-packages.py` 81–110 | Zero matches. Checked XML structure, README and boundaries. |

Replayed all 218 Python sources by report digest in separate module roots. Ran `npm ci --ignore-scripts --no-fund`, `npm audit signatures` and `jscpd "$PWD"/corpus/* --config "$PWD/.jscpd.json" --output "$PWD/$phase"` before and after overlaying the six files. Used signed jscpd 5.4.3, unchanged weak 10-line/50-token policy. It warned about the unknown workers field in both runs. Checked both endpoints. Seven original Tenants matches became five, all in the unchanged historical consumer validator. No new NuGet matches. This replay holds Backlog 12 constant.

Local discovery with the recorded controller's `Discovery.discover()` selected the validator at both revisions. The baseline selected 32 files with 209 diagnostics. The repaired branch selected 33 files with 208 diagnostics, including the unresolved Builds probe. Validator SHA-256 changed from `a350e74f411dc7875127ef8462150373fa48c90f8d9c96666f9090e672d1ec1b` to `bd2dec6f2f9a1e1cce81eb1c585288b1e5855408dbcf1fcbda9f045fe8a01e58`. The two replacement checks remain in this file. Local discovery did not select the handoff script, so the replay explicitly included it and all four suites. No central run covers the local repair. Remote main was still `04835cd3` at the last check.

## Review

Independent medium two-pass review covered metadata, restore, handoff, catalog, destination, product and Contracts callers. Reproduced misplaced dependency acceptance and a compressed README traceback. Fixed both. Required specific diagnostics, varied IDs across frameworks and isolated the extra-package mutation. No rejected findings.

## Git evidence

A concurrent `/pushall` commit `38dc3c0e` included the initial edits, Backlog 12 and ten submodule changes. Another process merged it locally at `55858e8f`. Kept that history intact. `python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-remove-duplicate-nuget-evidence-checks.md` exited 1 on those ten pointers, including Builds. Applying only the six-file patch to `04835cd3` in a disposable checkout passed the same check. No pin changes belong to this repair. The isolated patch SHA-256 is `da661d0450421e665f341fd70a7e0c6a0b954ea93296fd553d8ac1e59a0997c5`. Builds commitlint 21.3.0 accepted both local messages with zero problems or warnings.
