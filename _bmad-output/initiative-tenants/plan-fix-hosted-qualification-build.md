---
title: Fix the hosted qualification restore
type: bugfix
ticket: ''
created: '2026-12-06'
status: built
baseline_revision: b8f6f40e20bf4cf3bb09fab23f5673a504d0675e
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** GitHub Actions run 47634708119 failed the first Release restore in all four live profiles. Passing the default EventStore version as a global MSBuild property stopped the Builds catalog from marking that version as its selected default. The current commit adds evidence only and still has the same restore inputs.

**Approach:** Let Builds select EventStore in the common hosted Release build step. Keep version/hash/source provenance, package mode, dependency auditing, and every hosted assertion. Prove the failing UI.Tests restore succeeds on the same packages and that an unrelated SDK override is still rejected.

**Delivery decision:** Leave a tested patch for Hexalith.CiCd. Do not edit the live Tenants workflow, commit, push or publish.

</frozen-after-approval>

## Implementation Notes

- The four jobs failed at `Directory.Build.targets:35` during the initial UI.Tests restore with explicit EventStore 6.0.0. The Builds catalog selects EventStore 6.0.0 and McpCli 5.0.3. Explicitly passing EventStore suppresses `HexalithCatalogEventStoreVersion` even though the version is the same. The ordinary CI build without the argument passed on the same run.
- [CiCd-owner patch](hosted-qualification-cicd.patch): remove the explicit EventStore version from the common `.github/workflows/ci.yml` restore/build arguments and explain why it must come from Builds. There is no change to MSBuild gates, supported cohorts, test thresholds, host revision selection or publishing.
- The separate HTTP command-status proof, published-catalog assertion expecting 5.8.0, shared test failures, and source-reference lane are not part of this fix.
- The dedicated audit-grid benchmark is not the generic scheduled performance job. After all four profiles pass on one fixed candidate SHA, run `scripts/run-tenant-audit-performance.sh` on the approved dedicated Linux runner and rerun the system NFR audit.

## Plan Change Log

## Review Triage Log

- Quick inspection returned no findings. The workflow patch keeps package restore, the SDK selection gate, host producer verification and test commands intact.

## Verification

- Reproduced the exact `dotnet restore` failure under Release/package mode with `-p:HexalithEventStoreVersion=6.0.0`.
- Ran the same UI.Tests restore without the EventStore override. Restored all four projects and confirmed both UI and UI.Tests assets contain EventStore.Contracts 6.0.0 and McpCli.Abstractions 5.0.3 as NuGet packages.
- Ran the restore with an unrelated explicit EventStore 6.1.0 override and confirmed the existing SDK gate still rejected it.
- `git apply --check` passed against this checkout and `actionlint -no-color .github/workflows/ci.yml` passed after applying the proposal to a disposable copy. The actual workflow remains unedited.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/initiative-tenants/plan-fix-hosted-qualification-build.md` passed.
- Hosted `rest`, `persisted`, `anonymous-ui` and `authenticated-ui` remain required on one exact fixed commit.
