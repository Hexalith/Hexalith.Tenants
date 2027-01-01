# Discovery reconciliation · 1 January 2027

**Central clearance remains blocked.** [Backlog 12](story-remove-duplicate-consumer-package-checks-result.md) needs REQ-08. [Backlog 13](story-remove-duplicate-nuget-evidence-checks-result.md) needs REQ-07. Keep the [Backlog 11 hold](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold) and the [EventStore correction](eventstore-alignment-2027-01-01.md) separate. No central file, detector rule, exception, coverage target, test, audit or release policy changed.

## Reproduction

- [Failed scan 52972359284](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284), attempt 1, controller `33d284fc629d55a2d4e1b0f397afad559a03a40d`, Tenants `d1bb61803ca8d22bf77085546307c7121498c6f1`. Verified [hexalith-nightly-scan-1, artifact 18333650524](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52972359284/artifacts/18333650524) SHA-256 `4ed661c7471c962409fbb556d0bc4516d2ebd7d1b96804f74cc4adda6c6b7e5e`. Rechecked 410 file hashes and reproduced all eight pairs. Seven involved Tenants.
- Local comparison uses [CiCd after PR 55](https://github.com/Hexalith/Hexalith.CiCd/commit/76a80b9adeaa8e2e7b25baf9e27c38ccb1d38c92) and Tenants `3c158299dc4635c670df3b03f644054dce2eb9c0` plus cumulative unstaged inputs. Read committed blobs and supplied changed bytes in memory. Left 378 other selected files fixed. The controller resolved Builds `2d3665a65ca6647b57537dffa4351f0e4e8e659d` and Platform `afa3e99b2dd04702b88c1671a1c8a7d910f94eb0`. The delivered CiCd pointer stayed at `33d284fc`.
- Ran controller discovery, error attribution and detector on each selection. Locked jscpd 5.4.3, signatures verified, weak mode, 10 lines, 50 tokens, policy SHA-256 `abd8c8ad7ad31d1b315f6fe73742e410b245016f0b63c6ceabecc8615c41ffd8`. Every stage retained all previously selected paths, reported zero boundary observations and found only the EventStore/Works pair. All five consumer and both NuGet pairs stayed absent locally. No accepted Tenants gaps.
- The separate wider check added the release packer, release verifier, handoff and four NuGet test suites wherever absent. Both 418-file and 437-file runs also found [Tenants packer lines 109–124](../../scripts/pack-release-packages.py#L109) against Commons lines 66–81. This predates the changes. Keep it visible to CiCd when expanding selection. Ask Builds for shared functionality through CiCd if required. Do not remove either target.

## Original 207 occurrences

The starting point is the repaired base with the corrected controller. The December row had 209, including the Builds probe and four previous consumer working-directory errors. Match by path, normalized diagnostic, statement SHA-256 and ordered caller SHA-256 values. Compare multisets so repeated statements retain their counts. Original numbers are one-based in discovery order.

| Cumulative step | Tenants / total files | Errors / distinct | Original fingerprints retained / absent | Added vs original | Removed / added in step |
| --- | ---: | ---: | ---: | ---: | ---: |
| Base | 33 / 411 | 207 / 201 | 207 / 0 | 0 | 0 / 0 |
| EventStore only | 33 / 411 | 207 / 201 | 207 / 0 | 0 | 0 / 0 |
| Nine Python calls | 47 / 425 | 322 / 314 | 206 / 1 | 116 | 1 / 116 |
| Browser helpers | 50 / 428 | 327 / 319 | 202 / 5 | 125 | 4 / 9 |
| Locked Chromium | 51 / 429 | 323 / 315 | 197 / 10 | 126 | 5 / 1 |
| Audit workspace | 55 / 433 | 318 / 310 | 197 / 10 | 121 | 5 / 0 |

**Seven cleared.** #38 was the suite loop. #56–59 were two reflective loads and two missing Browser locks. #78 was the Node lookup. #192 was the status helper.

**Three still open with changed statements.** #39 moved from unit line 27 to 24, #80 from browser line 225 to 234 and #186 from browser line 883 to 890. These still report a substitution, timeout and wrapper operand respectively. Together with 197 exact matches, 200 of the original 207 remain open.

**118 additional occurrences.** Newly reached Python suites contribute 29 and their dependencies contribute 82. The latter comprise 73 in the audit runner, two in its provenance helper, six in the prepared-package guard and one in the release context. Browser path handling adds four, and helper process arguments add three. Total 318 across 31 paths. Every new path, including those without errors, is listed in `summary.json`.

## Tenants changes and expected targets

1. [Unit hook](../../scripts/run-product-unit-checks.sh#L6) invokes all nine suites literally in the original order, one Python process per suite, with fail-fast behavior. Discovery now reaches all nine plus `module/tasks/create-synthetic-tenant.py`, the audit runner and provenance helper, prepared-package guard and release context. Keep the separate Contracts-owned executable tests.
2. [Browser runner](../../tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh#L7) anchors relative input paths before changing directory. Both `dump-validation-dom.mjs` and `validate-status-filter-label-browser.mjs` are selected, along with `tenantsStatusFilter.js`. The timeout wrapper receives an explicit command. Preserve the Chromium version check, headless override, rendered fixtures, mutation checks and cleanup.
3. [Waits](../../tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-waits.test.mjs) and [evidence](../../tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-evidence.test.mjs) import [Chromium](../../tests/performance/tenant-audit/chromium.mjs) from the locked audit workspace. The unit hook checks its executable. [Audit runner](../../scripts/run-tenant-audit-performance.sh#L67) resolves preparation, npm and the installed CLI from that workspace. A missing CLI fails before seeding. Discovery added the preparer, mode tests, config and measurement spec. No alternate install or second lock.

## Request for Hexalith.CiCd

The evidence bundle contains `occurrences.csv`, six selection reports and six occurrence deltas. For each stage, use `files` and `overlay` for hashes and `errorSources` for spans and ordered callers. `audit-delta.json` maps each original number to its retained site or absent fingerprint and lists every addition. Recomputed all 55 final source hashes and every diagnostic and caller span against source bytes. The local copies are under `artifacts/replan-20270101/`. The examples in `fixtures.json`, `more.json` and `binding.json` contain synthetic source, selected paths and actual diagnostics from the same controller. Parse the examples as source data only.

| Owner area and final count | Reproduce and require |
| --- | --- |
| Unit hook · 1 | Literal suite fixture selects both targets with no errors. The loop and external operand each select only the entry and report one. Line 24 selects the locked helper but reports command substitution. Distinguish a fixed child from external command execution. |
| Package checks · 5 | [Consumer lines 215, 229, 231 and caller 236](../../scripts/validate-consumer-package-references.py#L213) restore and build both private projects and run `TestingConsumer.dll` in its project directory. Preserve the private NuGet cache and both isolation defaults including explicit caller values. The cache and cwd fixtures each report one error for both the bounded and unsafe variants. [Catalog lines 20 and 236](../../scripts/verify-catalog-package-consumer.py#L20) load `normalize_range` from the already selected validator and run the verified `bin/Release/{net10.0,net11.0}/Consumer.dll` beneath the temporary root. In `binding.json` adding `parser.add_argument("directory",type=Path)` to the fixed example produces a line 4 error while both files stay selected. The external operand loses the helper and must still fail. |
| Catalog and integration · 30 | [Wrapper line 31](../../scripts/prepare-source-catalog-profile.py#L31) has 12 invocation and four option errors including analyzer caller 250. Trace git, Docker, Redis, MSBuild and the runner's import of this file. Fixed literal MSBuild passes the reduced example, unrestricted argv reports two. Keep generator proof, private job environment, backend ownership and cleanup checks. Private `GITHUB_ENV` and arbitrary forwarded commands require separate proof. |
| Daily performance · 17 | Keep [private Redis and progress ownership](../../scripts/run-product-nightly.sh) including wrong-directory refusals. Distinguish fixed Docker and dotnet arguments from command substitutions that execute external input. |
| Browser shell · 133 | Lines 7, 10 and 13 are path comparisons. The comparison and execution fixtures both report a computed command. Line 16 is a repository-root change. Require a proven working directory before following relative operands. Preserve refusal of external roots. The duration fixture accepts literal 30s and flags both digit-checked and uncontrolled durations. |
| Browser JS · 14 | Trace dump line 20 and status lines 20 and 48 to Chromium and the UI fixture exporter. The evidence test imports a data URL from the selected `tenantsFocus.js`. Keep reviewing the authenticated workspace's environment-selected Playwright override, host identity process and environment mutation tests. The fixed Node URL fixture selects its helper with one diagnostic. The external variant loses it. |
| Dapr · 7 | Four computed invocations and three environment reports. Resolve daprd, Docker, sentry and openssl plus their private TLS paths. Keep checking the real HTTPS/mTLS controls and reject unproven executable overrides. |
| New Python suites and dependencies · 111 | Distinguish syntax-only `bash -n` from executing stdin. Both fixtures report one. Trace release and catalog imports, isolated MSBuild calls, audit preparation, repository checks and the Dapr test's compile/exec inputs. Keep arbitrary code, module names, PATH changes and unresolved process or Git options blocking. |

Return positive and unsafe regression tests, the controller revision and before/after selected paths, hashes, errors, observations and findings. Keep every unresolved case open until proven, including genuine dynamic inputs. Require a fresh central report with complete coverage and zero Tenants diagnostics and findings. A reduced count with lost targets fails.
