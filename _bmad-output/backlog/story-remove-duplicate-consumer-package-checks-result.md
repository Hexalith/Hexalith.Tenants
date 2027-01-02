---
title: "Remove duplicate consumer package checks"
ticket: 12
interactive: true
review: medium
status: done
baseline_revision: "04835cd3aacc9d70b25b793b7e88a8581430b07b"
completed_at: "2027-01-02"
verified_revision: "71392ac433ccd6ea2ad4c11a6433eea36aca366d"
---

# Consumer package checks

**REQ-08 passed and Backlog/12 closed `done` on 2 January 2027.** Central scan verification on `71392ac433ccd6ea2ad4c11a6433eea36aca366d` confirmed all five consumer pairs (indexes `6`, `7`, `0`, `2`, `4`) absent at both endpoints with zero moved or new Tenants matches and `104/104` reviewed gaps accepted. Backlog/11 still requires fresh exact-source CI, deciding scan and nightly acceptance for the `EventStore 8.2.2`-based release source.

- **Deciding central scan:** [scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1), controller `6d3930ce8450a6e301f816dfc86343beada59efa`, Tenants `71392ac433ccd6ea2ad4c11a6433eea36aca366d` (descendant of `v8.4.0` source `6d6aeadfce6cf9e5e745ab80932ef22ce77bdf93`), artifact `hexalith-nightly-scan-1` ([18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248)) SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e`, reviewed-gap record `tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7` (`55` selected files including `scripts/validate-consumer-package-references.py` and `scripts/tests/test_consumer_package_references.py`, unchanged since `3c158299`, all SHA-256 values matched Git blobs; `0` run-level errors; `0` Tenants cross-module findings — indexes `6`, `7`, `0`, `2`, `4` absent at both endpoints; `104/104` reviewed gaps accepted including all four line-215/process diagnostics, `0` unused; unchanged `jscpd 5.4.3` weak 10/50 policy).
- **Nightly acceptance (`v8.4.0` / EventStore `8.2.0`):** [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510), attempt 1 — `python3 references/Hexalith.CiCd/tools/nightly_acceptance.py --run 53292272510 --module Hexalith.Tenants --receipt artifacts/nightly-53292272510/receipt.json` exited `0` (`verdict: "pass"`, `reasons: []`, local receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`). Both bootstrap flags remained `false`.

## January 1 REPLAN follow-up

The [dependency review](eventstore-alignment-2027-01-01.md) and [discovery reconciliation](discovery-2027-01-01.md) cover changes reviewed over `3c158299` and recorded by a concurrent push at [7a1900e0](https://github.com/Hexalith/Hexalith.Tenants/commit/7a1900e06e1413fe8412330060209e69bb4cd543). The [central scan](discovery-2027-01-01.md#january-1-central-result) confirmed zero Tenants pairs but failed the row on 318 diagnostics. It matched the committed replay exactly. The 48 script tests passed, including all 11 consumer tests. All five consumer pairs stayed absent through each local replay. REQ-08 remains blocked. The scanner still cannot prove the two private restore/build environments and the TestingConsumer working directory. Retain all three occurrences in the deciding scan comparison.

**Blocked for central verification.** Keep [Backlog 11](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) on hold. Neither bootstrap flag changed. No release, hosted check or deployment ran.

A concurrent workspace sync recorded the validator in `38dc3c0e3f74af31a2211fb42438d9b1e8c3a098` and merged the same tree into local main at `55858e8f4eda611a4e675ad4e7cb57e412dea194`. Tested that local main revision with the review fix to the catalog lookup in the test. SHA-256 of [validator](../../scripts/validate-consumer-package-references.py) was `acc5f2ddf4fac16b2e1f10a9e2958d6dc4bd5cd463d49129e0a81de4c7a450e6`. SHA-256 of [tests](../../scripts/tests/test_consumer_package_references.py) was `645ec7b821b2370fd59c6d936c98fa11afa3762b9367a6e4fc7b99fe7ca750f8`.

## Verification & AC Proof

Line numbers refer to the validator. Test names omit the `test_` prefix. All 48 tests passed under `run-with-temp python3 -B -m unittest discover -s scripts/tests -p 'test_*.py' -v`, including 11 new tests in `ConsumerPackageTests`. The process tests recorded dotnet arguments, working directory, cache and isolation switches. The Release checks used the actual SDK.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | Validator:43–81 | selects_trimmed_identities_with_or_without_aspire | Read plain and namespaced nuspecs, ignored both symbol formats and selected the common version with Aspire absent or different. |
| REQ-02 | Validator:43–81 | requires_each_package_and_one_version, conflicting_repeat_cannot_be_overwritten, checks_even_unrelated_non_symbol_archives | Missing IDs, version drift, corrupt ZIP/XML, zero or two specs and missing or blank fields exited 1 before any child. |
| REQ-03 | Validator:225–236 | clean_workspace_sources_and_checked_commands and Release cache comparison | All five children shared the private cache. All four hashes matched and the conflicting ambient cache stayed unchanged. |
| REQ-04 | Validator:84–94,219–223 | both_projects_are_checked_before_restore | Refused ProjectReference in either project and each of three commented-out references. Each error named the project. Zero children. |
| REQ-05 | Validator:103–108 | clean_workspace_sources_and_checked_commands and dotnet nuget list source --format Short | Both consumers retained the parent feed, resolved the relative local feed and listed both extra feeds in order. Both assets files contained all four. |
| REQ-06 | Validator:267–270 | Release CLI with and without --work-directory | Exit 0. Printed 0.0.0-ci.123112, Contracts + Client consumer build and Testing consumer infrastructure-free unit test. |
| REQ-07 | Validator:260–262 | stops_with_each_child_exit_code | Returned 21–25 at steps 1–5 respectively with no subsequent call. |
| REQ-08 | Validator and tests | [Scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) (`18464012248`) & [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510) | Passed on `71392ac4`. Validator and test selected (55 files); indexes 6, 7, 0, 2 and 4 absent at both endpoints; `0` Tenants pairs; `104/104` reviewed gaps accepted (`0` unused); `nightly_acceptance.py` verdict `pass`. |
| REQ-09 | Validator:97–102,254–258 | clean_workspace_sources_and_checked_commands, workspace_cannot_replace_the_feed, workspace_cannot_follow_a_symlink_and_delete_the_target | Removed stale project and cache files. Protected the source feed and symlink target. |
| REQ-10 | Validator:215–216,229–235 | clean_workspace_sources_and_checked_commands | All commands ran in the owning project directory. |
| REQ-11 | Validator:225–227 | clean_workspace_sources_and_checked_commands | Both switches defaulted to 1. Explicit 0 and false survived. |
| REQ-12 | Validator:30–40,111–181 | generated_packages_and_framework | Both net11.0 projects carried the expected versions, framework, Test SDK, xUnit and private runner. |
| REQ-13 | Validator:213–236 | clean_workspace_sources_and_checked_commands | Exactly two restore/build pairs with Release flags and the NU1603 exception, then the Testing DLL with -parallel none -noLogo. |
| REQ-14 | Validator:196–204 | InMemoryTenantServiceCreatesTenantWithoutInfrastructure | One passing test verified acme, a single matching TenantCreated and projected Acme Corp. Changing just the expectation to Wrong name failed that assertion, exit 1. |
| REQ-15 | Validator:263–265 | reports_missing_executable and archive cases | Launch and validation exceptions returned 1. |
| REQ-16 | Validator:260–270 | All refusal cases | Stderr identified the cause or child exit code. No success summary. |
| Invariants & Boundaries | scripts/run-product-unit-checks.sh:18,33–44 | Product hook and release caller inspection | Retained the inventory, catalog consumer, both validators, test discovery, audit, warning and coverage gates. No policy changes by this repair. |

Also launched the CLI as a separate process with a recording dotnet executable. The passing run made five calls. Each injected failure returned the matching status 21–25 and made exactly one through five calls respectively. Removing the executable returned 1 and identified dotnet on stderr.

## Release evidence

Ran in a disposable `run-with-temp` checkout with SDK 11.0.101 and `RepositoryCommit` set to the tested revision.

```sh
dotnet build Hexalith.Tenants.Standalone.slnx -m:1 --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:Version=0.0.0-ci.123112
dotnet test tests/Hexalith.Tenants.Contracts.Tests/Hexalith.Tenants.Contracts.Tests.csproj --configuration Release --no-build --no-restore --filter-method 'Hexalith.Tenants.Contracts.Tests.PackageGovernanceTests.Consumer_package_reference_script_verifies_public_package_surfaces' --fail-skips on
python3 scripts/pack-release-packages.py "$TMPDIR/packages" 0.0.0-ci.123112
python3 scripts/validate-nuget-packages.py "$TMPDIR/packages"
NUGET_PACKAGES="$TMPDIR/ambient" python3 scripts/validate-consumer-package-references.py "$TMPDIR/packages" --work-directory "$TMPDIR/consumer"
python3 scripts/validate-consumer-package-references.py ../packages --nuget-source "$TMPDIR/first" --nuget-source "$TMPDIR/second"
```

The solution built with six existing CS0618 Aspire warnings. Package governance passed 1/1 and metadata validation passed 5/5. Both consumer builds had zero warnings. xUnit warns that the required `-parallel` switch is deprecated. A feed copy missing Server exited 1 before workspace creation. Rebuilding the disposable Testing project with a deliberately wrong name failed the real projection assertion.

Seeded the ambient Client slot with Server bytes and conflicting metadata. Compared the ambient file list and hashes before and after the run. The private cache matched the local feed byte for byte.

| Package | SHA-256 in both locations |
| --- | --- |
| Contracts | `d77d555936c729299693e3292c2997febb8725f199c8a527cf5ae0524b27c768` |
| Client | `ca93dc2bf123ab0c73cf45f3cb0e33aee118c27968be129e45902ace95de9091` |
| Server | `bfd1b3d15bc3b622e6bd49f2e413d8c5d354d165d591723769fdc09376f88304` |
| Testing | `51b4b39e13b217981011366ab5f21681f07a49647d6f340bafa4cdf55d23af71` |

The full `bash scripts/run-product-unit-checks.sh` hook exited 0 in the same disposable checkout. All 174 Python tests, 148 Node tests and Chromium checks passed. The hook produced a separate fresh five-package feed and ran metadata validation, catalog discovery and both consumers against that feed. The catalog verified source `55858e8f`, EventStore 8.2.0, 27 routes, 27 operations and 16 adapters. The hashes above describe the earlier standalone pack only.

## Duplicate evidence

Verified [scan 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1, CiCd `33d284fc629d55a2d4e1b0f397afad559a03a40d`, Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`, FrontComposer `37761cacdb390f7c2abd9dc070d826541db340d9`. Downloaded [hexalith-nightly-scan-1, artifact 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) and matched SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`.

Local replay used the controller's Discovery, Detector and findings functions, locked npm install and signature audit, jscpd 5.4.3 weak mode at 10 lines / 50 tokens. Verified all 378 other selected files against the report hashes. All eight original endpoint pairs reproduced over 410 files. Replacing the Tenants input with the tested tree selected 33 Tenants files including the validator and its test, 411 total. One unrelated pair remained. Neither endpoint of any pair named Tenants. The combined tree includes separate Backlog 13 work.

| Report index | Tenants lines | FrontComposer lines | Local result for both endpoints |
| --- | --- | --- | --- |
| 6 | 53–76 | 53–76 | No match after streaming nuspec reads and aggregating versions. |
| 7 | 78–88 | 78–88 | No match after separating version selection from the shared child environment. |
| 0 | 97–110 | 88–101 | No match after XML preflight and checked execution. |
| 2 | 107–118 | 118–129 | No match after rebuilding the workspace and ordered source list. |
| 4 | 286–298 | 285–297 | No match after moving exception handling into the CLI. |

Discovery still reported 208 diagnostics across Tenants, previously 209. The original validator's four computed-directory reports were at line 89 for callers 228, 230 and 249 and line 97 for caller 243. Restore and both builds now share a loop with two unresolved environment reports at lines 229 and 231. The assembly launch still has a computed-directory report at line 215 for caller 236. No suppression or exemption. The central result for the repaired SHA and [CiCd issue 54](https://github.com/Hexalith/Hexalith.CiCd/issues/54) remain open for release review.

## Review

Medium independent two-pass review covered the validator, tests, release callers and package governance. Reproduced a FileNotFoundError in the test with a sibling Builds catalog. Corrected its lookup and reran all 11 tests successfully in each sibling layout. No rejected findings.

`python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-remove-duplicate-consumer-package-checks.md` passed on the isolated story baseline. It failed on the combined tree with ten undeclared gitlink changes from the concurrent sync, including Builds. This repair owns none of those movements. The original ticket and central files remain untouched by this work.
