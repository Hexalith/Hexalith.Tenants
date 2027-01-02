---
id: 12
type: story
title: Remove duplicate consumer package checks
baseline_commit: 04835cd3aacc9d70b25b793b7e88a8581430b07b
context:
  - _bmad-output/backlog/story-release-tenants-with-eventstore-8-2-0.md
  - _bmad-output/backlog/story-release-tenants-with-eventstore-8-2-0-result.md
  - tools/release-packages.json
  - references/Hexalith.CiCd/docs/duplicate-scan.md
after: []
refined: true
hitl: false
risk: high
---

# Remove duplicate consumer package checks

## Description

Remove the five consumer validator matches with FrontComposer while preserving a clean Contracts and Client build and an infrastructure-free Testing run. Return separate regression and scan evidence to [Backlog/11, release review](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold).

## Requirements

- **REQ-01** WHEN inspecting local packages, the validator shall select the common nuspec version of Hexalith.Tenants Contracts, Client, Server and Testing.
- **REQ-02** IF any required package is missing, the four versions differ or a non-symbol archive lacks one readable nuspec with ID and version, THEN the validator shall refuse the input before launching a child.
- **REQ-03** WHEN launching any child, the validator shall override the ambient NuGet cache with the fresh workspace's shared `.nuget/packages` directory.
- **REQ-04** IF either generated project contains a project reference or lacks a required Tenants package reference, THEN the validator shall stop before the first restore.
- **REQ-05** WHEN configuring restore, the validator shall extend inherited sources with the absolute local feed followed by every repeated `--nuget-source` in order.
- **REQ-06** WHEN both builds and the smoke test pass, the CLI shall report the selected version and both consumer outcomes on stdout before exiting 0.
- **REQ-07** IF a child fails, THEN the validator shall terminate immediately with that child's nonzero exit code.
- **REQ-08** WHEN CiCd scans the repaired revision, the report shall show zero cross-module matches involving the consumer validator or its replacement code.
- **REQ-09** WHEN preparing a run, the validator shall recreate the selected consumer workspace without stale projects or cached packages.
- **REQ-10** WHEN starting a child, the validator shall use that consumer's project directory as its working directory.
- **REQ-11** WHEN preparing the child environment, the validator shall default each unset MSBuild isolation switch listed below to `1`.
- **REQ-12** WHEN generating the two net11.0 projects, the validator shall pin their direct package references to the versions in the verification table.
- **REQ-13** WHEN both projects pass preflight, the validator shall execute the five checked steps below in order.
- **REQ-14** WHEN running the Testing consumer, the smoke test shall verify the tenant created through the packaged in-memory service against its projected event history.
- **REQ-15** IF a validation or launch exception occurs outside a child exit, THEN the CLI shall exit 1.
- **REQ-16** IF validation fails, THEN the CLI shall emit the failure diagnostic on stderr without printing a success summary.

## Invariants & Boundaries

Keep the package directory argument, optional `--work-directory`, repeatable sources and default release caller behavior. Server is required for local resolution. Aspire belongs to the five-package metadata check only. Keep the existing package-only Release builds, audit, warning, test and coverage gates.

Apply the [release safeguards](story-release-tenants-with-eventstore-8-2-0.md#remediation-ownership). Keep Tenants behavior here. Reuse delivered Builds capabilities and await CiCd delivery for any new shared capability. Preserve discovery. No cosmetic evasion, exclusions, waivers, suppressions, threshold changes or central file or pin edits.

## Verification

Add executable regressions to the product hook's existing Python discovery. Start each negative case from a passing fixture and change one input. Record the child arguments, directory, relevant environment variables, exit status and CLI output. Use a recording `dotnet` substitute for process tests only.

| Case / ID | Input or condition | Expected observation and check |
| --- | --- | --- |
| REQ-01–02 | Four aligned archives with plain and namespaced XML, misleading filenames, invalid `.symbols.nupkg` and `.snupkg` files | Read trimmed metadata. Ignore symbols. Obtain the same version with Aspire absent or present at another valid version. |
| REQ-02, 15–16 | Omit each required ID in turn, mix versions, corrupt ZIP or XML, supply zero or two nuspecs, omit ID or version | Exit 1, empty child log, diagnostic for the failing condition. Include a malformed extra non-symbol archive. |
| REQ-04, 12 | Inspect both generated projects before restore. Inject a project reference into each in turn. Remove each required Tenants reference separately. | Contracts + Client references both packages at the selected version with the ASP.NET Core framework. Testing references Testing at that version plus centrally resolved `Microsoft.NET.Test.Sdk`, `xunit.v3` and private `xunit.runner.visualstudio`. Each mutation identifies the project and starts zero children, including a defect in the second project. |
| REQ-03, 05, 09–11 | Reuse a work directory containing stale files. Set an ambient cache, a parent feed, a relative local feed and two additional sources. Repeat with explicit MSBuild values. | Inspect effective sources and all five calls. No stale files, no clearing inherited feeds, one absolute workspace cache. Each call runs in the owning project directory. `DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER` and `MSBUILDDISABLENODEREUSE` each default to `1` and retain supplied values. |
| REQ-13 | Capture a successful invocation | Exactly Contracts + Client restore, its build, Testing restore, its build, then `dotnet <TestingConsumer.dll> -parallel none -noLogo` from the Release net11.0 output. Both builds use `--no-restore --configuration Release -warnaserror -p:WarningsNotAsErrors=NU1603`. |
| REQ-06, 14 | Fresh Release pack, real SDK, no DAPR, Docker or live backend needed by the consumer | Compile registration, command, event and query usage. Observe a passing xUnit test for successful creation of `acme`, exactly one `TenantCreated` and projected name `Acme Corp`. Require the version header, Contracts + Client build line, Testing unit test line and exit 0. Change the expected name in a disposable fixture to prove the test actually fails. |
| REQ-07, 15–16 | Force distinct codes 21–25 at steps 1–5 in separate runs. Then simulate a missing executable. | Each log ends at the failing step. Stderr contains `Consumer package-reference validation failed` with that code or the launch error. Return the injected code or 1 for launch failure. No success summary. |
| REQ-08 | Compare the [five December 31 findings](#notes) with the central report for the repaired SHA | Verify selection of the validator, its test and all extracted behavior. Check both endpoints for moved or new matches. Reconcile the four original process diagnostics against the three below and any newly reached code. Missing coverage cannot prove removal. |

Verify: Run `run-with-temp python3 -B -m unittest discover -s scripts/tests -p 'test_*.py' -v` and identify the new cases. Inside a disposable `run-with-temp` checkout with fresh package-mode Release output, run `python3 scripts/validate-consumer-package-references.py "$TMPDIR/packages" --work-directory "$TMPDIR/consumer"`. Repeat on a copy missing Server. Expect success then refusal before restore. Confirm the full product hook still exercises the catalog consumer and both validators.

Record the tested SHA, commands, results and before/after evidence for each finding in this story's result. Link the scan run, attempt, controller and Tenants SHAs, artifact ID, name and SHA-256. A local pass alone leaves the scan criterion open.

## References

- Scan — [Backlog/11, remediation ownership](story-release-tenants-with-eventstore-8-2-0.md#remediation-ownership) and [December 31 receipt, release gate](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate)
- Inventory — [Release packages](../../tools/release-packages.json), packages
- Policy — [CiCd duplicate scan](../../references/Hexalith.CiCd/docs/duplicate-scan.md#detector-and-reports), detector and reports

## Notes

Decision: 2027-01-02 — Reconciled REQ-08 and closed Backlog/12 `done` on `71392ac433ccd6ea2ad4c11a6433eea36aca366d`. [Deciding scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) (controller `6d3930ce8450a6e301f816dfc86343beada59efa`, [artifact 18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248) `hexalith-nightly-scan-1` SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e`) selected the consumer validator and its test among 55 Tenants files (unchanged since `3c158299`), confirmed original pairs 6, 7, 0, 2 and 4 absent at both endpoints (`0` Tenants duplicate pairs, `0` run-level errors, unchanged `jscpd 5.4.3` weak 10/50 policy) and accepted all `104/104` reviewed gaps (`tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7`, `0` unused), including the reconciled line-215/process diagnostics. [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510) passed `nightly_acceptance.py` (`exit 0`, `verdict: "pass"`, local receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`). Recorded in [the result receipt](story-remove-duplicate-consumer-package-checks-result.md); Backlog/11 still requires fresh exact-source CI, deciding scan and nightly acceptance on the `EventStore 8.2.2`-based release source. Keep both bootstrap flags false.

Decision: 2027-01-01 — Keep REQ-08 blocked. The [consumer regressions and five local comparisons](story-remove-duplicate-consumer-package-checks-result.md#duplicate-evidence) stand. Both recorded file hashes match `3c158299`. The [combined replay](story-remove-duplicate-nuget-evidence-checks-result.md#scan-evidence) found no Tenants pair. The [release review](story-release-tenants-with-eventstore-8-2-0.md#discovery-owners) owns the common scan and dependency evidence.

Tenants package maintainers should trace the four former working-directory errors (89 via 228, 230, 249 and 97 via 243) to the current restore and build environments (229, 231) and Testing assembly working directory (215 via 236). Prove the fixed commands, per-project directories, private cache and isolation switches to CiCd. If discovery cannot resolve a bounded call, return the caller and refusal cases for a scanner fix. Repeat the process failures and real consumer check above after any source change. Return selection evidence and both endpoints for indexes 6, 7, 0, 2 and 4 on the deciding central scan.

Decision: 2026-12-31 — Implement in parallel with [Backlog/13, NuGet evidence](story-remove-duplicate-nuget-evidence-checks.md). Use a separate consumer test file and private workspace. Neither repair needs the other's output. Keep shared callers compatible. Backlog/11 requires both on one fresh pack and the separate CiCd issue #54 Builds identity disposition. REQ-09 in Backlog/11 still blocks Backlog/10 and downstream execution. Keep both bootstrap flags false.

Scan 52972359284, attempt 1, Tenants `d1bb6180`. Both endpoints use `scripts/validate-consumer-package-references.py`. Indexes are zero-based in the original `report.json`. Count the overlapping ranges separately.

| Index | Hexalith.Tenants | Hexalith.FrontComposer | Regression coverage |
| --- | --- | --- | --- |
| 6 | 53–76 | 53–76 | Archive identity and version selection (REQ-01–02) |
| 7 | 78–88 | 78–88 | Version refusal and isolation (REQ-02–03, 11) |
| 0 | 97–110 | 88–101 | Checked execution and package-only projects (REQ-04, 07, 10, 12–14) |
| 2 | 107–118 | 118–129 | NuGet sources (REQ-05, 09) |
| 4 | 286–298 | 285–297 | Success and failure reporting (REQ-06–07, 15–16) |

High risk because a warm cache can hide an unusable pack. Independently seed a conflicting ambient package. Compare the resolved Tenants archive hashes in the private cache with the fresh local feed and check that the ambient cache remains unchanged.

## File List

The [January 2 review](tenants-release-review-2027-01-02.md) accounts for all gitlinks since the recorded baseline. CiCd delivered Builds in `dd1b129a` and separate maintenance in `079aeba1` and `90c70465` accounts for eight other changes. Only Backlog/11 moves EventStore from `73f7c664` to the approved 8.2.2 producer at `8661a6bb` after `71392ac4`.

- `references/Hexalith.AI.Tools`
- `references/Hexalith.Builds`
- `references/Hexalith.CiCd`
- `references/Hexalith.Commons`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`
- `references/Hexalith.McpCli`
- `references/Hexalith.Memories`
- `references/Hexalith.Platform`
- `references/Hexalith.PolymorphicSerializations`
