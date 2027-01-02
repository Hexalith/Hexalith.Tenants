---
id: 13
type: story
title: Remove duplicate NuGet evidence checks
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

# Remove duplicate NuGet evidence checks

## Description

Remove the strict JSON and package metadata matches with Conversations and FrontComposer while retaining rejection of ambiguous evidence, incomplete archives and dependency drift across clean checkouts. Return separate regression and scan evidence to [Backlog/11, release review](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold).

## Requirements

- **REQ-01** IF a manifest, restore document or release context contains duplicate JSON keys at any depth, THEN the evidence reader shall reject it even when values agree.
- **REQ-02** IF required manifest or restore evidence is missing, unreadable, malformed or structurally invalid, THEN the validator shall fail before counting archives.
- **REQ-03** WHEN checking non-symbol packages, the validator shall require exactly one archive per selected manifest ID at a single common version.
- **REQ-04** IF an archive lacks exactly one readable nuspec with nonblank ID, version, declared embedded README and license metadata, THEN the validator shall reject it.
- **REQ-05** WHEN comparing each target framework, the validator shall require the exact permitted direct and centrally transitive dependency IDs and normalized ranges from restore.
- **REQ-06** IF a packed dependency violates the owning package's boundary, THEN the validator shall reject it even when restore lists it.
- **REQ-07** WHEN CiCd scans the repaired revision, the report shall show zero cross-module matches involving the NuGet validator or its replacement code.
- **REQ-08** WHEN reading the selected manifest, the validator shall require a nonempty one-to-one mapping from package IDs to existing projects beneath its project root.
- **REQ-09** IF restore assets escape that root or identify another project, package or project style, THEN the validator shall reject the evidence.
- **REQ-10** IF framework groups or dependency records are inconsistent, malformed or ambiguous, THEN the validator shall reject the comparison.
- **REQ-11** WHEN a dependency is a sibling in the selected inventory, the validator shall compare its range against the produced version's minimum instead of the restored catalog pin.
- **REQ-12** WHEN every effective restore group is empty, the validator shall accept omission of the nuspec dependencies element.
- **REQ-13** WHEN all checks pass, the CLI shall report the count, common version and sorted dependency summaries under canonical manifest IDs before exiting 0.
- **REQ-14** IF package validation fails, THEN the CLI shall exit 1 with a specific stderr diagnostic and no success summary.
- **REQ-15** WHEN a clean publisher checkout restores valid captured evidence, the publisher shall validate the packages against the same dependency evidence as preparation.
- **REQ-16** IF context restoration fails, THEN the publisher shall stop before either package validator runs.
- **REQ-17** IF the handoff fails while restoring assets, THEN the restorer shall leave the pre-existing restore evidence unchanged with no partial new assets.

## Invariants & Boundaries

Keep the package directory argument, default manifest, `--manifest` override, importable validator and existing release callers. Preserve package-only Release builds, dependency audits, warnings, tests and coverage. Keep the offline destination and catalog checks independent of publication.

Apply the [release safeguards](story-release-tenants-with-eventstore-8-2-0.md#remediation-ownership). Keep Tenants policy here. Reuse delivered Builds capabilities and await CiCd delivery for any new shared capability. Preserve discovery. No cosmetic evasion, exclusions, waivers, suppressions, threshold changes or central file or pin edits.

## Verification

Extend the executable suites below. Use a passing fixture for each row and mutate one input per negative case. For metadata validator refusals assert exit 1, `Package validation failed:` on stderr with the relevant cause and no success summary. For rejected evidence during capture or restore check `Release validation context failed:` and nonzero status. Inspect the destination and publisher call log.

| Case / ID | Input or condition | Expected observation and check |
| --- | --- | --- |
| REQ-01–02, 14 | Feed raw JSON with duplicate root or nested keys, identical or conflicting values, invalid UTF-8, truncation, array root or missing file. Repeat for manifest and assets with an empty package directory. | CLI and capture identify the failing document before package count. Duplicate diagnostics name the property. Repeat duplicates in the context index and copied assets at restore, updating the asset digest to isolate parsing. |
| REQ-08–09 | Production manifest under `tools/` and a one-package root-level `--manifest`. Use matching absolute or root-relative project paths and `PackageReference` restore. | Both pass. Reject empty inventory, non-object entries, non-string or blank fields, case-duplicate IDs, duplicate resolved projects, option-like paths, missing or non-`.csproj` files, path or symlink escapes, wrong project, package name or style. |
| REQ-03, 13–14 | Contracts, Client, Server, Testing and Aspire at one version. Repeat on the single fixture. Include symbols and vary package ID case. | Ignore `.symbols.nupkg` and `.snupkg`. Verify counts 5 and 1, version, sorted canonical IDs and sorted distinct restored dependency names. Reject missing, extra, undeclared, case-duplicate and mixed-version packages individually. Keep counts constant for identity failures. |
| REQ-04 | Plain and namespaced nuspecs, exact README member path and either `license` or `licenseFile` metadata | Accept each valid form. Reject corrupt ZIP or XML, zero or two nuspecs, missing or blank identity fields, undeclared README, absent or case-mismatched member, or neither license form. |
| REQ-05, 10 | Two frameworks with distinct direct and central dependencies. Compare direct, central, project and original restore frameworks, then normalized nuspec groups. | Require nonempty matching framework sets. Reject wrong array/object types, missing or extra groups, duplicate normalized groups, ambiguous casing across restore groups, duplicate direct, central or overlapping IDs, repeated dependency containers, ungrouped or malformed entries and duplicate packed IDs. |
| REQ-05, 10–12 | Long and short .NET, CoreApp and Standard names, case-varied IDs, numeric aliases, prerelease case, intervals and sibling edges | Accept equivalent forms such as `1.0`, `>= 1.0.0` and `[1.0.0,)` for a minimum. Match `[1.0]` only to an equivalent exact pin. Reject exact/minimum swaps, changed bounds or inclusivity, missing, unsupported or reversed ranges, swapped frameworks, missing or unexpected IDs and stale sibling pins. Omit dependencies only for an empty effective set. |
| REQ-06 | Include forbidden restored host, AppHost, sample, test and ServiceDefaults dependencies. Test mixed case and near matches. | Exclude forbidden edges from expected metadata and reject them if packed. Allow only Server → `Hexalith.EventStore.ServiceDefaults` or `Hexalith.Commons.ServiceDefaults` and Aspire → `Hexalith.EventStore.ServiceDefaults` as exact case-insensitive exceptions. Reject each on the wrong layer, framework or range. |
| REQ-15–17 | Capture then restore in a second clean checkout with all required imports. Change source, candidate version, manifest, schema, asset identity or bytes. Try symlinks, existing assets and a late write failure. | Success preserves all evidence except portable project paths. Observe restore → real metadata validator → consumer. Failed restoration leaves no new assets or overwrites. Separately introduce dependency drift before capture. Restoration succeeds and the assets remain, but metadata validation stops the consumer. |
| REQ-01, 04–05, 15 | Run offline destination verification without a version argument and exercise the catalog consumer | Derive one prepared version from the five reviewed archives. Reject inconsistent inventory or versions. Preserve SDK and McpCli range acceptance and refusal before restore for incompatible ranges. |
| REQ-07 | Compare the [two December 31 findings](#notes) with the central report for the repaired SHA | Verify selection of the validator and all extracted behavior. Check both endpoints for moved or new matches. Missing coverage cannot prove removal. |

Verify: Inside a disposable `run-with-temp` checkout with fresh package-mode Release output and matching restore assets, run `python3 scripts/validate-nuget-packages.py "$TMPDIR/packages"`. Repeat on a copy with one declared README removed. Expect exit 0 then 1 with the missing member identified. Run all four suites and retain their existing product hook and Contracts test coverage.

```sh
run-with-temp python3 -B tests/scripts/test_nuget_dependency_ranges.py
run-with-temp python3 -B tests/scripts/test_release_validation_context.py
run-with-temp python3 -B tests/scripts/test_release_artifact_verification.py
run-with-temp python3 -B tests/scripts/test_catalog_package_consumer.py
```

Record the tested SHA, commands, results and before/after evidence for each finding in this story's result. Link the scan run, attempt, controller and Tenants SHAs, artifact ID, name and SHA-256. A local pass alone leaves the scan criterion open.

## References

- Scan — [Backlog/11, remediation ownership](story-release-tenants-with-eventstore-8-2-0.md#remediation-ownership) and [December 31 receipt, release gate](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate)
- Inventory — [Release packages](../../tools/release-packages.json), packages
- Policy — [CiCd duplicate scan](../../references/Hexalith.CiCd/docs/duplicate-scan.md#detector-and-reports), detector and reports

## Notes

Decision: 2027-01-02 — Reconciled REQ-07 and closed Backlog/13 `done` on `71392ac433ccd6ea2ad4c11a6433eea36aca366d`. [Deciding scan 53292825433, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/attempts/1) (controller `6d3930ce8450a6e301f816dfc86343beada59efa`, [artifact 18464012248](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292825433/artifacts/18464012248) `hexalith-nightly-scan-1` SHA-256 `de9a8e66725308c2837034a8f6406e748f6c0810f132ba90c2b6575dd6bd1c8e`) selected the NuGet validator, release validation context and tests among 55 Tenants files (unchanged since `3c158299`), confirmed original pairs 5 and 1 absent at both endpoints (`0` Tenants duplicate pairs, `0` run-level errors, unchanged `jscpd 5.4.3` weak 10/50 policy) and accepted all `104/104` reviewed gaps (`tools/scan-coverage-gaps.json` blob `42b59bb18591f46fad6bcff7014b170f61a57df7`, `0` unused). [Nightly 53292272510](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53292272510) passed `nightly_acceptance.py` (`exit 0`, `verdict: "pass"`, local receipt `artifacts/nightly-53292272510/receipt.json` SHA-256 `f73475e4f7b4d48ba00b6b0917e51398454672b90fe0e35e1fe8e8fb74db4a22`). Recorded in [the result receipt](story-remove-duplicate-nuget-evidence-checks-result.md); Backlog/11 still requires fresh exact-source CI, deciding scan and nightly acceptance on the `EventStore 8.2.2`-based release source. Keep both bootstrap flags false.

Decision: 2027-01-01 — Keep REQ-07 blocked. [The seven tested changes](story-remove-duplicate-nuget-evidence-checks-result.md#verification--ac-proof) are committed at `3c158299`. Preserve the corrupt payload, duplicate member, mixed-case archive, duplicate manifest and handoff refusal checks. The [local comparison](story-remove-duplicate-nuget-evidence-checks-result.md#scan-evidence) clears indexes 5 and 1 locally. Discovery selected the validator and attributed zero of the 207 diagnostics to it.

Tenants package maintainers should verify the strict JSON and nuspec checks remain reachable on the [deciding scan](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold), including any moved behavior. Compare both endpoints and return the four suite results, restoration refusals and fresh-pack checks. The extended replay alone found a pre-existing packer match with Commons (Tenants 113–128 → 109–124, Commons 66–81). Track it separately. If expanded discovery selects it, route shared logic to Builds through CiCd and require a clean comparison before handoff.

Decision: 2026-12-31 — Implement in parallel with [Backlog/12, consumer validation](story-remove-duplicate-consumer-package-checks.md). Use private fixtures and the NuGet and handoff suites. Neither repair needs the other's output. Keep shared callers compatible. Backlog/11 requires both on one fresh pack and the separate CiCd issue #54 Builds identity disposition. REQ-09 in Backlog/11 still blocks Backlog/10 and downstream execution. Keep both bootstrap flags false.

Scan 52972359284, attempt 1, Tenants `d1bb6180`. Tenants ranges refer to `scripts/validate-nuget-packages.py`. Indexes are zero-based in the original `report.json`.

| Index | Hexalith.Tenants | Other endpoint | Regression coverage |
| --- | --- | --- | --- |
| 5 | 125–135 | Hexalith.Conversations `scripts/release_contract.py` 55–65 | Strict JSON and restore evidence (REQ-01–02, 08–10, 14–17) |
| 1 | 360–387 | Hexalith.FrontComposer `scripts/validate-nuget-packages.py` 81–110 | Nuspec metadata and dependency boundaries (REQ-03–06, 10–15) |

High risk because ambiguous evidence can permit publication of the wrong packages. Independently change package bytes after capture and confirm the publisher refuses the handoff before either validator runs.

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
