---
id: 10
type: story
title: Requalify Tenants and EventStore artifacts in the hosted lane
baseline_commit: ecd9ccd5bece180e858c4b98e35230fd00cfd8ae
context:
  - _bmad-output/backlog/story-release-tenants-with-eventstore-8-2-0.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md
  - docs/production-auth-readiness.md
after: [11]
refined: false
hitl: true
risk: high
---

# Requalify Tenants and EventStore artifacts in the hosted lane

## Description

**Blocked on the [Backlog/11 handoff](story-release-tenants-with-eventstore-8-2-0.md#lifting-the-req-09-hold).** Tenants 8.3.1 has [publication evidence and a failed scan](story-release-tenants-with-eventstore-8-2-0-result.md#release-gate). Registry and Release Operations must independently verify the exact Tenants release the owner selects after the hold lifts, paired with EventStore 8.2.2.

## Publication prerequisite

**2 January 2027.** The owner retargeted the successor and hosted verification to [EventStore 8.2.2](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2). Use the [new producer evidence](tenants-release-review-2027-01-02.md#eventstore-822) for the verifier. Neither the December comparison nor the v8.4.0 draft qualifies this pair.

### Historical 8.2.0 comparison

**Verified 31 December 2026 for planning only. Superseded on 2 January 2027.** [EventStore 8.2.0](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.0) was the candidate. [Tenants 8.3.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) still uses SDK 8.1.0 and [failed two reader controls](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict). Replacing the Gateway alone leaves that reader unchanged.

| Evidence | Comparison |
| --- | --- |
| Source | Immutable tag and release point to `73f7c664e8323be142acf45e5019de3c5e33e31b`. Both the [authorization fix](https://github.com/Hexalith/Hexalith.EventStore/compare/d922549b93bdb2e518068e68858523228886f1dd...73f7c664e8323be142acf45e5019de3c5e33e31b) and [generated command coverage](https://github.com/Hexalith/Hexalith.EventStore/compare/a01cfffea9ff43770e1f4caf9fb63b2d77b8309c...73f7c664e8323be142acf45e5019de3c5e33e31b) are ancestors. |
| Publication | [CI](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52325017837) and [Release with publish job](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52492910452/job/162409228236) passed on that revision. Published 2026-12-29 10:14:34 UTC. [Audited ZIP](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52492910452/artifacts/18133586407) SHA-256 `8be6880cae1775e1fd155c90ee53149da55adcfb3a286d0ccaafea34c8c4903c`. |
| Packages | All 14 NuGet.org archive hashes match the [publication manifest](https://github.com/Hexalith/Hexalith.EventStore/releases/download/v8.2.0/hexalith-package-publication.v1.json). Package IDs, versions, nuspec revisions and file hashes match the audited payload, apart from the added NuGet signature. Download SHA-256 for ServiceDefaults is `8863ba9e567dc241f35f9a8c3a0123c417d8452bde8d741a521b4aba8bb12fdf` and for RestApi.Generators is `776ae5a4fa69813bd798e7f45ca90002070bfb70f7971808a10859b25bedaec3`. |
| Gateway | Registry `registry.hexalith.com/eventstore:8.2.0` index `sha256:1d5350392aac22bc7829490af630dd34b8c9f18d1647df39bf6ee29918a773d2` and Linux amd64 child `sha256:5d7da0526887d2456ed6f507a8a60c505a7475d0714f1add423ce76d5496bbb3` match `containers/container-28.tar`. OCI source, version, revision and EventStore entrypoint agree. Verified config and seven layer hashes in the archive. Fresh hosted pulls remain required. |

## Before hosted dispatch

1. Resolve the Backlog/11 handoff hold and review the release evidence, including generator selection and the API runtime dependencies. Record the release owner's explicit selection of both immutable releases and exact digests.
2. Require Hexalith.CiCd to supply a verifier pinned to that pair and record its revision. The [current verifier](https://github.com/Hexalith/Hexalith.CiCd/blob/6d3930ce8450a6e301f816dfc86343beada59efa/tools/verify_tenants_gateway.py) still pins Tenants 8.3.0 and EventStore 8.1.0.
3. Record fresh Registry Operations confirmation for this attempt under REQ-01. Withhold dispatch if any prerequisite is missing or changes.

## Requirements

- **REQ-01** BEFORE dispatch, Registry Operations shall attest pull-only access to all three repositories for this hosted attempt.
- **REQ-02** WHEN checking the two releases, Release Operations shall verify the provenance of each audited payload against its immutable source.
- **REQ-03** WHEN restoring the published Tenants packages, the runner shall resolve all five EventStore dependencies to the selected EventStore 8.2.2 SDK.
- **REQ-04** WHEN pulling each image, the runner shall verify the Linux amd64 child against its audited archive.
- **REQ-05** IF a check or approval is missing, fails or changes, THEN Release Operations shall withhold clearance.
- **REQ-06** WHEN verification ends, Release Operations shall record a redacted verdict for that attempt alone.

## Verification

| Case | Input | Required comparison |
| --- | --- | --- |
| REQ-01 | Isolated hosted runner and fresh Registry Operations confirmation | Hosted secret provider permits reads of `tenants`, `tenants-api` and `eventstore` only, without write or admin grants. |
| REQ-02 | Two tags and exact revisions | Match passing CI and publish jobs, artifact IDs, SHA-256 values, package and container lists and archive mappings. Reject missing or duplicate declarations. |
| REQ-03 | Fresh net11.0 consumer, empty package and HTTP caches, NuGet.org only | Compare Tenants Contracts and Server archive SHA-256 values and nuspec commits. Check direct pins and resolved Client, Contracts, DomainService, Server and ServiceDefaults. |
| REQ-04 | Three authenticated pulls by child digest | Match parent indexes, child manifests, config, all layers, platform, source, full revision, version and host entrypoints. The two Tenants hosts must have distinct children from one release. |
| REQ-05–06 | Eight automated results, independent human review and owner verdict | Bind the run, attempt, workflow revision, UTC time, reviewer, ZIP and JSON hashes, release links and comparisons to a new receipt. Require every check and fresh approvals. An automated pass alone grants no clearance. |

Verify: Independently reproduce the package hashes and map each reviewed child to its parent index and release archive. Reject a receipt from a different attempt even if its versions match.

## Invariants & Boundaries

Keep `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false` explicitly set. No deployment, local substitutes, credential changes or raw logs. Preserve previous receipts and decisions verbatim.

After clearance, [Backlog/5, reader verification](story-supply-the-matching-tenants-rest-reader.md) requires separate recorded fixture approval, a complete rerun and Operations acceptance on the same API child. [Backlog/6, preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md) keeps both flags off. Only the release owner may separately authorize one controlled startup for [Backlog/7, hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md). Require that recorded approval against the accepted, unchanged preflight before enabling either flag. Keep the [downstream holds](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds).

## References

- Historical scope — [Backlog/9, artifact approval](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-approval-for-run-52170565948)
- Reader failure — [Backlog/5, fixture verdict](story-supply-the-matching-tenants-rest-reader-result.md#fixture-verdict)

## Notes

Decision: 2026-12-31 — Treat 8.3.1 as historical evidence while the scan hold remains. A repaired successor needs its own release evidence, selection and verifier. Preserve all existing dispatch and approval checks.

Decision: 2026-12-28 — Keep Backlog/9 done for its original releases. This follow-up owns fresh hosted checks only. B9-H01, B9-H02 and B5-H01 grant no authority here. No prior access confirmation, review or waiver carries forward.

Decision: 2026-12-31 — The verified 8.2.0 publication satisfies the condition for opening Backlog/11. The [failed 8.1.1 release attempt](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/52319441143/attempts/1) targeted a [pre-fix revision](https://github.com/Hexalith/Hexalith.EventStore/compare/a2cc7830bd9d850006f9a18f0fae25cb36e6e5b4...d922549b93bdb2e518068e68858523228886f1dd) and remains excluded. No pair selection, clearance or execution approval is recorded here.

Unknown: Which immutable Tenants release will the owner select with EventStore 8.2.2, and which CiCd verifier revision will pin that exact pair?

High risk because image labels alone cannot prove SDK selection. Independently inspect the API child offline and compare its dependency manifest with the SDK recorded in the Tenants release.

## File List

The [Backlog/11 file list](story-release-tenants-with-eventstore-8-2-0.md#file-list) accounts for maintenance after `25ce2e27`. Only Backlog/11 changes the EventStore gitlink in this review. Backlog/10 changes the target pair and leaves the verifier to CiCd.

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

| Gitlink | At `ecd9ccd5` | Release candidate checkout |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `709344a401a184f6c8b7c22073cf72ec957b4886` | `eca0d6a1e07af970a088993c08e509e3ab15fff0` |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `50bc1e26ce3771775bb7be1ad49bb38692de382a` |
| `references/Hexalith.CiCd` | `46bd00d6f63725e1a44f13649f7eb2baa4cff30e` | `f64f13f4e76b166fb82c92cc1c6f68651be5259e` |
| `references/Hexalith.Commons` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` | `ea12d7d4710112ba518745ed1f45cd1a457b9c6e` |
| `references/Hexalith.EventStore` | `bc45a64fec0dfa7cf2330331adc5b58e789517df` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `references/Hexalith.FrontComposer` | `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` | `d609d3da622fbf381807e7a2b1ae20fe873512d5` |
| `references/Hexalith.McpCli` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` | `f228a9d7e271a094ad12ecdbb8ba9dcbcebb2fee` |
| `references/Hexalith.Memories` | `308dc8ab0a88e68e186660bd35fc0051d97fab59` | `fb01f93cc2bf01ab5e0f816dc024b74a94d3bf36` |
| `references/Hexalith.Platform` | `699e58078831535134ff8c99ce4693928df799fd` | `3bfe61806006ffb907b5b9c7d316111f5bdb865a` |
| `references/Hexalith.PolymorphicSerializations` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` | `38f5045e3645000190614cbb6fa73792e08559cd` |
