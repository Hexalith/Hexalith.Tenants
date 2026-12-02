---
title: 'DW-718: Enable Memories package consumer validation'
type: 'chore'
created: '2026-12-02'
status: 'done'
route: 'dispatch'
baseline_commit: '103af173504fa299087309153f10bd2c3e0187ae'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/deferred-work.md'
  - '{project-root}/references/Hexalith.Builds/docs/module-adoption-execution.md'
  - '{project-root}/references/Hexalith.CiCd/docs/pre-adoption-publication.md'
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem:** Memories CI checks what it packs but does not restore and build a package-only consumer against those artifacts. Enabling the shared caller input today fails because Memories does not provide the three command entry points.

**Approach:** Implement and locally qualify the missing package-consumer path, with reusable feed verification in Builds and a CiCd-owned proposal to enable the exact shared step. DW-718's active slice is the Memories consumer gate. The two governed cutovers and Tenants package alignment were deferred by the approved split.

## Boundaries & Constraints

- Preserve existing package inventory, topology, signing, audits, required checks and release behavior. Use an isolated, authenticated candidate feed and prove the consumer restored the candidate bytes, with no source-project fallback.
- CiCd owns the caller and Builds pin. Do not edit the live module workflow from Memories, advance a gitlink, publish a release, register a module, or change remote state as part of local implementation. Hosted enablement requires separately authorized delivery of the released prerequisite and owner changes.
- Validate all ten release packages as archives. Use package-reference consumer proofs for the nine libraries. The CLI is a `DotnetTool` and is not a library reference.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected behavior | Failure handling |
| --- | --- | --- | --- |
| Candidate consumers | A complete set packed at the shared CI test version | Library consumers compile and load the candidate from the isolated feed without source references. | Fail on restore, build, load, audit, version, byte, or source mismatch. |
| Invalid feed | Missing, unexpected, duplicate, or wrong-version archives | Reject the input before consumer qualification. | No cache or published-package fallback. |

</frozen-after-approval>

## Code Map

- Memories `5c44869951c1b395e38ab094f3aefe0d247a4bdf` `.github/workflows/ci.yml` and the Builds gitlink both select `28c6d245bcb1584efbb6e8e1cbbcb12b7feeb250`. That `domain-ci.yml` runs `scripts/pack-release-packages.py`, `scripts/validate-nuget-packages.py`, and `scripts/validate-consumer-package-references.py` from the caller checkout. The first command fails with `Errno 2` today.
- Memories `tools/pack-release.ps1 -PackageOnly` and `tools/validate-release-packages.ps1` already use `tools/release-packages.json` for the expected inventory and dependencies. `NuGet.config` requires trusted signatures. Existing package tests under `tests/tooling/release_packages/` include a source-mode Redis probe, which does not establish package restore.
- Builds `Github/lib/product_validation.py` owns candidate signing, source mapping, cache isolation, and archive-byte readback. Its existing mode packs built outputs and requires a library consumer per entry. It does not accept a prepacked feed. Leave the existing mode's contract intact.
- CiCd `docs/proposals/frontcomposer-workflow-pins-20261120/README.md` shows the legacy-caller proposal pattern. `docs/pre-adoption-publication.md` supplies no Memories-specific substitute for publication qualification.

## Tasks & Acceptance

- [x] `references/Hexalith.Builds/Github/lib/product_validation.py`, `Github/product-validation/README.md`, and `Github/lib/tests/test_product_validation.py` — add a documented existing-feed mode that validates exact inventory and version, supports an explicit archive-only tool, and reuses the authentication, audit, and candidate byte checks on private copies. Preserve the v1 build-output mode and its tests.
- [x] `references/Hexalith.Memories/scripts/pack-release-packages.py`, `scripts/validate-nuget-packages.py`, and `scripts/validate-consumer-package-references.py` — implement the pinned caller's entry points. Delegate pack and topology to existing PowerShell tools and consumer validation to Builds. Put the product contract and library smoke sources under `tests/tooling/release_packages/consumers/`, deriving inventory from the existing package manifest.
- [x] `references/Hexalith.CiCd/docs/proposals/memories-consumer-validation/README.md` — capture the caller change, its paired immutable Builds prerequisite, and the delivery/verification order without modifying the module workflow. Include the accompanying Memories documentation updates for owner delivery.
- [x] `_bmad-output/implementation-artifacts/deferred-work.md` — record exact verification and scope without closing the numbered item on local evidence alone. Preserve the three deferred goals and original evidence.

**Acceptance Criteria**

- Given prepared Release inputs in an isolated checkout, when the three shared-step commands run in order, then archive validation passes for all ten packages and all nine library consumer proofs use authenticated candidate bytes.
- Given invalid feed controls or an unavailable candidate dependency, when validation runs, then it exits nonzero and does not restore a published substitute.
- Given exact-source hosted evidence, when Memories `shared-ci / build-and-test` reports a successful, non-skipped `Validate package consumer references`, then the active slice qualifies for closure. A local pass alone leaves the gate open.

## Implementation Notes

- Implemented and exercised both Builds modes. The existing-feed mode checked all ten Memories archives, ran nine authenticated package-only consumers, and left the original feed unchanged. The existing topology validator accepts same-version internal dependencies only at `0.0.0-ci-test` and retains actual release and external prerelease checks.
- Both matrix rows ran. The real three-command SDK rehearsal passed at the available Memories revision. Missing, unexpected, duplicate and wrong-version archives were refused in Builds fixtures. A real SDK control refused a published substitute for a missing isolated candidate version. Builds fixtures passed 46/46, Memories package fixtures passed 30/30, and actionlint passed on the disposable caller proposal. See [ledger qualification](deferred-work.md#dw-718-enable-memories-package-consumer-validation).
- Hosted closure remains conditional on a released Builds prerequisite, coordinated owner publication-binding requalification, and the exact delivered non-skipped gate. The approved local scope does not include that release or remote delivery.

- Review patches isolate the sentinel build outputs and opt-in validation, make path and runner errors fail closed, and bind smoke-test completion to the direct candidate assembly bytes. The final replay passed all ten archives and nine library consumers with unchanged source-feed digests. The complete targeted suites passed 53 Builds tests and 34 Memories tests, and caller rehearsal actionlint passed again. The exact newer Memories source remains unavailable locally.

## Spec Change Log

## Review Triage Log

- **BH-1, pack wrapper — high, patch.** The reproduced `missing/../existing` path passes the Python check but PowerShell deletes its normalized target. Require a new path in the CI packing mode itself.
- **BH-2, pack output — medium, patch.** The shared test step uses `--no-build` after the gate. The pack step's sentinel rebuild uses the same solution outputs, so isolate them.
- **BH-3, existing-feed MSBuild imports — medium, patch.** The installed SDK imported `CustomAfterMicrosoftCommonTargets` under the two existing isolation flags. Explicitly block custom props and target hooks for generated consumers.
- **BH-4, restore cache — medium, patch.** SDK evaluation confirmed `RestorePackagesPath` can override `NUGET_PACKAGES`; explicitly set the private path.
- **BH-5, audit — medium, patch.** SDK evaluation retained an ambient `NuGetAuditLevel=critical` despite audit enabled/all. Pin the usual `low` floor for this lane.
- **BH-6, proof completion — medium, patch.** A legal conditional top-level `return` skips the appended proof. Require its successful completion in process output.
- **BH-7, tool archive — medium, patch.** A nuspec type label alone passes without a tool settings file or an entry point. Check the packaged settings and payload without installing the CLI.
- **BH-8, fallback verification — medium, patch.** The durable fake SDK check does not exercise NuGet source selection. Maintain a real two-source SDK control in addition to the rehearsal.
- **BH-9, CiCd handoff — medium, patch.** Active release caller, profile and container pins agree with the direct gitlink, and the fixture reads `HEAD`. Name the coupled inputs and exact-source requirement.
- **BH-10, ledger scope — low, patch.** The numbered title and summary still imply four active goals. Narrow live fields and keep the original evidence historical.
- **EC-1, pack wrapper — high, patch.** Same confirmed normalization mismatch as BH-1, with deletion performed by PowerShell, not the Python guard.
- **EC-2, pack output — medium, patch.** Same sequence as BH-2. The sentinel rebuild would replace the output the original required no-build shard expects.
- **EC-3, input path — low, patch.** `abspath` collapses parent components before the promised symlink refusal. Reject parent traversal on the original input.
- **EC-4, proof completion — medium, patch.** Same early successful exit as BH-6. Require proof completion from the existing-feed consumer before declaring pass.
- **EC-5, direct library assets — medium, patch.** Checking an archive receipt and loading by name do not establish that the direct candidate supplied that assembly. Require selected compile/runtime assets and prove the loaded runtime bytes match the candidate.
- **EC-6, EventStoreExtensions probe — low, patch.** Name-only reflection rejects a compatible overload by ambiguity. Select the parameterless signature.
- **VG-1, wrapper exit verification — medium, patch.** Removing `return` preserved a green fixture suite but turned a real runner refusal into exit zero. Assert the wrapper propagates the child exit.
- **VG-2, sentinel scope verification — medium, patch.** Widening the exception to other prereleases survived the original validator tests. Add a non-sentinel prerelease refusal and prove the default path stays unchanged.
- **VG-3, mapping collision verification — medium, patch.** Removing exclusivity survived the fixture suite. Add a case-variant exact competing mapping refusal before any sign/restore work.
- **VG-4, publication path — high, patch.** The default publisher reaches its push command for a sentinel candidate in the disposable stub reproduction. Make the sentinel exception explicit and private to the consumer commands, not ordinary release validation.

## Verification

- Run Builds product-validation fixtures and Memories release-package fixtures with `run-with-temp`. Run the exact three commands against `./nupkgs` in a disposable standalone candidate, using `0.0.0-ci-test` and the pinned SDK. Qualify the CiCd proposal with `actionlint`; compare the candidate caller with its baseline to check scope. Record any unavailable integration input and its exact failing command.
