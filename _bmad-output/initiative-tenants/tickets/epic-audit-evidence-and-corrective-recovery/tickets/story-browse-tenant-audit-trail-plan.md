---
ticket: 1
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-5-1-browse-tenant-audit-trail-2.md
baseline_revision: 2729deefdde44dd89ded1e410abb9ef767b0fb9d
title: 'Close Story 5.1 Audit Performance Gate'
created: '2026-09-23'
route: 'dispatch'
baseline_commit: '2729deefdde44dd89ded1e410abb9ef767b0fb9d'
review_loop_iteration: 0
context:
  - '_bmad-output/initiative-tenants/archive-v6/epic-5-context.md'
  - '_bmad-output/initiative-tenants/archive-v6/spec-5-1-browse-tenant-audit-trail.md'
  - '_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 5.1's audit UI and functional verification are complete, but no full-stack measurement proves compliance with its approved performance contract.

**Approach:** Measure the current grid with the approved browser tier and apply the approved paging or virtualization fallback only if a valid batch misses.

**Decision:** Jérôme Piquot, Owner, approved contract revision 1 on 2026-09-23. Approval is not evidence of a measured pass.

## Boundaries & Constraints

**Always:** Follow approved revision 1 exactly. Record commands, environment, dataset hash, raw samples, percentiles, and results. Preserve server order, cursor scope, critical fields, EN/FR, and accessibility.

**Never:** Use historical results as acceptance, claim a pass without evidence, add a generic timeline, or alter `sprint-status.yaml` as a substitute for evidence.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|---------------|----------------------------|----------------|
| Baseline | Approved seed and authenticated UI | Three complete batches per action and viewport | Wrong rows or self-skip fail the run |
| Miss | A valid batch exceeds a budget | Apply 25-row fallback, then bounded rendering if needed; rerun | Keep Story 5.1 open until measured pass |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md` -- approved revision 1 and sole performance authority; prior Story 5.1 spec holds functional evidence and status.
- `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor` and `src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditDataGrid.razor` -- 50-row grid and any fallback; preserve server order and critical fields.
- `src/Hexalith.Tenants.UI/Properties/launchSettings.json` and `src/Hexalith.Tenants.AppHost/KeycloakRealms/hexalith-realm.json` -- fixed OIDC callback; existing integration fixture disables Keycloak and cannot prove this contract.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/IReadModelStore.cs` -- seed through the platform seam, not a domain-owned state-store call.

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md` -- record approval of revision 1 without claiming a pass.
- [x] `tests/performance/tenant-audit/seed.cs` -- generate the approved deterministic 500-entry projection through the EventStore read-model seam in an isolated test topology and verify the persisted end-state before timing.
- [x] `tests/performance/tenant-audit/audit-performance.spec.ts` and `tests/performance/tenant-audit/package.json` -- pin authenticated Chromium measurement of approved actions/viewports; preserve raw samples and nearest-rank percentiles; fail on self-skip or wrong rows.
- [x] `scripts/run-tenant-audit-performance.sh` -- start Release Aspire at the registered callback, run seed and browser tiers, capture environment metadata, and stop resources.
- [x] `_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-evidence.md` -- record the complete audit-performance-v4 dedicated run with exact commands, environment, dataset hash, raw results, percentiles, and functional gates; retain the v3 run as historical evidence.
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor` and `tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs` -- evaluate conditional fallback from the corrected v4 50-row result. All valid batches passed, so the approved 25-row fallback was not triggered.
- [x] `_bmad-output/initiative-tenants/archive-v6/spec-5-1-browse-tenant-audit-trail.md` -- link passing v4 evidence and update its terminal status after the contract was satisfied.

**Acceptance Criteria:**
- Given approved revision 1, when the authenticated 500-entry grid is measured, then every batch meets its initial-render and interaction budgets or activates fallback.
- Given fallback, when remeasured, then budgets and functional gates pass together.
- Given absent or failing evidence, when status is evaluated, then Story 5.1 remains `awaiting-operator` without a measured pass claim.

## Implementation Notes

The fresh 4 vCPU/8 GiB Linux VM needed Docker buildx, an explicit Release build of the Memories server excluded from the solution, and Linux development-certificate trust for the UI's HTTPS call to Tenants API. The runner now checks these prerequisites. The v3 run stopped result timing before paging became usable and cannot decide fallback. The revised v4 script completed on a clean committed source snapshot in the dedicated VM; all batches and functional gates passed with 50 rows, so no fallback code change was needed. A first v4 setup attempt failed during build on unrelated concurrent UI test work and was retained separately; it contributed no timing samples.

## Spec Change Log

## Review Triage Log

| ID | Finding | Verdict | Route | Evidence and resolution |
| --- | --- | --- | --- | --- |
| VG1 | Result timing ends before paging completes | high | patch | `LoadAsync` publishes rows before supplementary reads finish, while `_pageLoadInFlight` still disables the pager. The v4 wait includes painted Ready rows and the expected usable pager. |
| VG2 | Dirty-filter Refresh lacks a behavioral assertion | medium | patch | `RefreshAsync` has a new dirty branch; removing it would reuse the prior cursor and validator. A page-two Refresh test now checks the staged category, null cursor, and null ETag. |
| VG3 | Pending-filter pager disabled state lacks an assertion | medium | patch | The handler guards alone would leave apparently active controls that do nothing. The staged-filter test now checks both disabled buttons and the post-Apply state. |
| VG4 | Notification can apply draft filters | medium | patch | `RefreshFromNotificationAsync` called `LoadAsync`, which reads edited fields before Apply. It now defers that refresh while `_filtersDirty`; a notification test waits for the callback and checks no query. |
| BH1 | `requestAnimationFrame` timestamp precedes paint | high | patch | An animation-frame callback runs before that frame paints. v4 records from the next frame after the matched rows and pager remain present. |
| BH2 | Row match ignores loading and pager completion | high | patch | A Ready row snapshot can precede completion of `NextPageAsync` or `PreviousPageAsync`. The action endpoint now requires the expected enabled pager as well as Ready rows. |
| BH3 | Fallback mode does not itself change UI page size | false | reject | The approved sequence calls for a code change to 25 rows *after* a valid miss. No valid v4 miss exists yet; `prepare-run` selects the rerun mode and intentionally fails if UI rows remain at 50. |
| BH4 | Projection notification applies pending filters | medium | patch | Same reachable notification path as VG4. The dirty-state guard and callback test cover it. |
| BH5 | Invalid draft hides the confirmed grid | false | reject | The prior Story 5.1 safety contract explicitly requires invalid local filters to hide stale success chrome and avoid a query; `TryCreateRequest` implements that behavior. |
| BH6 | Editing back to the prior value still shows pending | low | reject | A user can encounter the extra Apply step, but the request remains safe and Apply clears pending state. Canonical applied-filter comparison adds state and branches for a negligible inconvenience. |
| BH7 | Response count is not independent of displayed rows | false | reject | `_snapshot.Rows.Count` is the validated response's row count, which is the requested effective response count. The contract does not require a second independent transport counter; the browser separately checks exact references and rendered count. |
| BH8 | Browser semantic gate checks too little | medium | patch | A visible grid and field counts alone do not check named headers or live state. The gate now checks critical columnheader names, the polite Ready status, and named pager navigation. |
| BH9 | Browser run does not tamper with a protected cursor | false | reject | Caller, tenant, date-range, and category cursor isolation are exercised by `TenantQueryCursorCodecTests` and `TenantsProjectionActorTests`; the approved contract allows separate functional gates outside the timing browser script. |
| BH10 | Forced-color browser check does not inspect focus styling | false | reject | The performance change adds no color or focus styling. The original Story 5.1 browser evidence exercised keyboard focus under forced colors, and focused UI tests inspect forced-color rules; this timing tier keeps a media-mode smoke check. |
| BH11 | Browser checks only one French label | false | reject | EN/FR resource parity and localized state/action behavior are covered by the original Story 5.1 UI tests and browser evidence. This performance tier checks the active French grid, not the entire localization inventory. |
| BH12 | Safe-output regex is narrow | false | reject | The representative seed contains only synthetic approved values; hostile payload rejection is covered by the prior gateway, row, and receipt tests. The browser regex is an additional smoke check, not the sole safety gate. |
| BH13 | Generic setup failures leave no result marker | medium | patch | `set -e` exited on build or install failure without writing `setup-failure.txt`. An ERR trap now records a safe line and exit code while cleanup still stops the AppHost. |
| BH14 | Archived source patch has dirty submodule gitlinks | maybe-false | defer | The patch cannot show whether the guest's EventStore, FrontComposer, or Memories dirt was source or generated output. The next dedicated run must capture nested status/diffs or start from clean dependency trees to settle reproducibility. |
| BH15 | Decision document says no evidence exists | low | patch | Its body contradicted the new evidence link and status. The body now states that a run must measure every approved endpoint, and the status explains why v3 does not close acceptance. |
| EC1 | Pager can remain unusable after the timed row paint | high | patch | Same endpoint defect as VG1 and BH2. v4 waits for the expected usable pager after paint. |
| EC2 | Fallback mode expects 25 while UI requests 50 | false | reject | Same conditional sequence as BH3: a valid v4 miss first authorizes a UI code change and full rerun; the mode guard does not claim to edit production page size. |
| EC3 | Notification applies pending filters with an old cursor | medium | patch | Same reachable draft-filter path as VG4. Deferring the notification prevents that request until Apply clears paging. |
| EC4 | Tenant navigation retains pending state | medium | patch | The tenant-change branch cleared paging but left `_filtersDirty`, disabling the new tenant's pager. It now clears pending state; the rebinding test checks a usable new-tenant Next button. |
| EC5 | Keycloak password containing `=` is truncated | low | patch | `split("=")[1]` dropped the suffix of a possible configured password. `ltrimstr` now preserves the full value without exposing it. |
| EC6 | Unrelated refresh can satisfy action feedback | medium | patch | The old observer accepted any status or row change after a click, including a projection nudge. v4 accepts only the action's Loading state or its exact expected rows, after a painted frame. |

The four result-endpoint findings (VG1, BH1, BH2, EC1) share the incomplete paint and pager milestone. VG4, BH4, and EC3 share draft filters leaking through notification refresh. The remaining accepted findings have distinct causes. BH14 is deferred because the historical guest's nested working-tree contents are unavailable. No accepted finding requires changing the approved intent.

## Verification

**Historical v3 evidence, 2026-09-24:** The [evidence record](../evidence/story-5-1-performance-evidence.md) links the command, dataset, environment, six raw 40-sample batches, and [v3 summary](../evidence/story-5-1-performance-vm-authoritative-2026-09-24/summary.json). The Release Chromium command exited 0 after 33.6 minutes, but row-paint timestamps preceded the painted, usable pager required by the approved contract. These percentiles do not establish a pass or a no-fallback decision. The archived source diff also contains three unexplained dirty submodule gitlinks.

**Review corrections, 2026-09-24:** The v4 browser script waits for rows, Ready state, and the expected enabled pager through a later animation frame. Feedback is tied to the clicked action's loading or expected rows. The UI defers projection notifications while filters await Apply and clears pending state on tenant navigation. The runner preserves a safe setup-failure marker and parses Keycloak credentials containing `=`. Focused checks passed: `npm run typecheck --prefix tests/performance/tenant-audit`; `npm run test:mode --prefix tests/performance/tenant-audit` (4/4); `bash -n scripts/run-tenant-audit-performance.sh`; `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Debug -m:1 --no-restore` (0 warnings/errors); and `tests/Hexalith.Tenants.UI.Tests/bin/Debug/net10.0/Hexalith.Tenants.UI.Tests -class Hexalith.Tenants.UI.Tests.Components.TenantAuditPageTests -parallelMode none` (91/91).

**Accepted v4 evidence, 2026-09-24:** The [dedicated run](../evidence/story-5-1-performance-evidence.md) on a clean 4-vCPU/8-GiB Linux VM exited 0 with `referenceRunner=true`, five warmups per viewport, six raw 40-sample batches, 5,040 failure-free samples, 126 passing nearest-rank percentile groups, and ten passing browser functional gates. Independent recomputation matched every percentile. The largest result-completion p95 was 226.6 ms against the 3,000 ms budget; initial-ready p95 was 849.7 ms against 4,000 ms; feedback p95 was 100.7 ms against 500 ms. The 50-row candidate passed; the conditional 25-row fallback did not trigger. The first setup attempt failed before timing on an unrelated concurrent test and is recorded separately.

**Earlier non-authoritative smoke, 2026-09-23:** The shared 24-CPU WSL2 smoke used one sample in one batch per viewport. Its raw samples and ten passing gates were wiring evidence only; it was never an acceptance result or fallback trigger.

**Fallback rerun guard:** The runner now accepts an explicit original-run directory only after validating a complete authoritative 3×40 baseline with a raw-sample percentile miss. It replays the exact original projection and manifest SHA-256, then expects 25 UI rows. The default remains 50 rows; `AUDIT_PERF_PAGE_SIZE=25` without the validated source is rejected. Focused mode tests pass 4/4 and the seed's replay verification reproduces the recorded 500-entry smoke hash. The shared-machine smoke cannot trigger this mode.

**Commands:**
- `dotnet build Hexalith.Tenants.slnx --configuration Release -m:1 --no-restore` -- expected: zero warnings and errors after any fallback code change.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -class Hexalith.Tenants.UI.Tests.Components.TenantAuditPageTests -parallelMode none` -- expected: all focused audit page cases pass after any fallback code change.
- `AUDIT_PERF_DEDICATED_RUNNER=1 AUDIT_PERF_RESULT_DIR="$HOME/tenants/_bmad-output/implementation-artifacts/story-5-1-performance-v4-authoritative-2026-09-24" scripts/run-tenant-audit-performance.sh` from the dedicated guest repository root -- passed: `1 passed (24.1m)`, full 3×40 contract, no self-skip or failed gate; exact environment and shell setup are recorded in the evidence document.


## Accepted scope from the v6 epic

As an authorized Tenants user,
I want to browse a tenant's audit trail as a flat, filtered, cursor-paginated list,
So that I can inspect recorded activity without relying on hidden event or command payloads.

**Acceptance Criteria:**

**Given** an authorized user opens `/tenants/{TenantId}/audit` with explicit tenant scope
**When** the audit list loads
**Then** the InteractiveServer BFF queries fixed `GET /api/tenants/{tenantId}/audit` through the direct Tenants read client and renders the approved flat DataGrid fallback
**And** no browser backend call, backend token storage, generic EventStore query route, new audit endpoint, global audit inventory, or separate shell navigation entry is introduced.

**Given** authorized audit entries are returned
**When** rows render
**Then** they are stably ordered by the authoritative timestamp and tie-breaker contract and cursor-paginated without client-side resorting that changes server order
**And** the grid preserves tenant scope, absolute timestamp, actor, target, `AuditEventCategory`, outcome, projection marker/freshness, and support-safe reference context.

**Given** the user sets an absolute from/to date or category filter
**When** `Access`, `Administrative`, or the unfiltered category is applied
**Then** the BFF restarts at page 1 using the authorized server filter contract and clears incompatible cursor history
**And** invalid date ranges or category values receive localized validation without issuing an unsafe or ambiguous query.

**Given** cursor paging is used
**When** next, previous, refresh, filter change, caller change, tenant change, or cursor invalidation occurs
**Then** cursors remain opaque, protected, authenticated-scope/filter-bound, absent from visible copy/logs/telemetry/selectors, and never converted to offset/limit
**And** an invalidated or rejected cursor restarts honestly at page 1 with a localized list-refreshed notice rather than a generic failure or silent data jump.

**Given** the audit result is loading, empty, filtered-empty, error, stale, degraded, unauthorized, invalid-cursor, or unavailable
**When** the list state renders
**Then** every applicable state remains distinct, accessible, localized, and paired with reset, refresh, continue-read-only, request-permission, or escalation recovery
**And** none is styled, copied, or announced as success or fabricated evidence.

**Given** a stale or degraded refresh occurs for the same authorized tenant/filter/cursor scope
**When** last-confirmed rows remain safe to show
**Then** those rows stay visually distinct from refresh/error state with authoritative freshness/projection provenance
**And** rows are never reused across a different tenant, caller, date range, category, or incompatible cursor scope.

**Given** an audit row contains structured `NarrativePayload` and reference fields
**When** the BFF maps the row model
**Then** it emits only the approved support-safe actor, target, tenant, category, outcome, absolute timestamp, projection marker, and reference presentation fields
**And** raw `NarrativePayload`, event bodies, command payloads, tokens, internal correlations, protected cursors, ETags, raw metadata, stack traces, decoded claims, or unapproved PII never reach rendered/copied/announced/logged component output.

**Given** the flat audit grid is Story 5.1's scope
**When** a row is displayed
**Then** it provides sufficient safe context for later receipt and correction entry stories without claiming that a row itself is an Audit Evidence Receipt
**And** Story 5.1 submits no correction command, fabricates no proof, and does not expose later Story 5.2–5.7 actions prematurely.

**Given** the Product/Operations audit-performance decision record is not approved
**When** Story 5.1 readiness is evaluated
**Then** the story remains not Ready and makes no numeric render, interaction, percentile, throughput, or event-count performance claim
**And** historical measurements or typical tenant-list budgets cannot substitute for the missing decision.

**Given** Product/Operations prepares the audit-performance decision
**When** it is approved
**Then** it names the representative dataset shape, page size and filter mix, reference environment/network assumptions, initial-render and interaction percentile budgets, authoritative test tier, repeatability method, and fallback trigger
**And** the approved record—not an inferred implementation target—becomes the acceptance authority for performance evidence.

**Given** approved representative-load testing runs
**When** the flat grid meets or misses the approved contract
**Then** exact commands, environment, dataset, repetitions, percentiles, and results are recorded, and a miss activates the approved stricter-page-size or virtualization fallback
**And** fallback preserves stable order, cursor truth, safety-critical fields, accessibility, and support safety without building a generic `<AuditTimeline>` inside Tenants.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** filters, grid, paging, states, references, and return navigation render
**Then** timestamp, actor, outcome, category, freshness/projection context, and reference remain available through pinning, stable widths, wrapping, or safe horizontal overflow with complete table semantics and visible focus
**And** the read-only mobile audit reference never hides critical context or introduces high-impact correction controls.

**Given** English and French cultures
**When** title, filters, columns, list states, validation, timestamps, paging, invalidation notices, and recoveries render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware absolute timestamp formatting
**And** stable selectors identify route scope, filters, grid, rows, safety-critical fields, states, paging, refresh, and recoveries without depending on audit text or color.

**Given** historical Story 5.1 implementation evidence
**When** this corrected Story 5.1 contract is verified
**Then** the existing tenant audit page, flat grid, cursor/filter state, localization, support-safe mapping, and tests are retained where they satisfy the current contract
**And** historical completion does not waive direct REST routing, authoritative provenance, corrected performance governance, accessibility, responsive safety, or current evidence requirements.

**Given** the completed tenant audit trail slice and an approved performance decision
**When** focused direct-read, authorization, stable-order, date/category-filter, opaque-cursor, invalidation, state, support-safety, performance-contract, fallback, localization, accessibility, responsive, and E2E tests run
**Then** authorized, empty, filtered-empty, stale, degraded, unauthorized, invalid-cursor, error, and representative-load scenarios pass with exact evidence recorded
**And** no test accepts a raw payload, offset paging, scope-leaking cursor, fabricated proof, unapproved numeric budget, or unsafe responsive omission.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-5-1-browse-tenant-audit-trail-2.md)

## Prior builds

### spec-5-1-browse-tenant-audit-trail.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-5-1-browse-tenant-audit-trail.md)

### 5-1-tenant-audit-trail-datagrid.md

[Full prior build, review, and implementation history](../../../archive-v6/5-1-tenant-audit-trail-datagrid.md)

## Acceptance Criteria

1. Given an authorized user opens a tenant audit surface, when the audit list loads, then the UI queries `GET /api/tenants/{tenantId}/audit` through the server-side BFF and renders a flat AuditDataGrid, and the browser never calls the backend directly or stores backend access tokens.
2. Given audit entries are available, when the audit grid renders, then entries are stably ordered, cursor-paginated, and filterable by absolute date range and `AuditEventCategory`, and the surface targets about 500 events without unacceptable degradation.
3. Given audit list data is loading, empty, filtered-empty, stale, degraded, unauthorized, invalid-cursor, or errored, when that state occurs, then the UI renders a distinct localized, accessible state, and no state is collapsed into false Success or fabricated proof.
4. Given an audit cursor becomes invalid or scope-bound data changes, when the user refreshes or pages, then the BFF re-queries page 1 and the UI shows an honest list-refreshed notice, and invalidation is not treated as a generic error.
5. Given audit rows contain actor, target, tenant scope, outcome, timestamp, projection marker, category, and reference data, when the row renders, then only support-safe fields derived from structured audit data are shown, and raw event payloads, serialized command payloads, raw EventStore metadata, stack traces, tokens, internal correlation ids, and PII are never displayed or copied.
6. Given the audit grid is viewed at desktop, tablet, or mobile widths, when layout changes, then safety-critical columns, category, timestamp, outcome, freshness, and reference context remain visible or the surface fails closed with visible reason, and stable selectors such as `data-testid="tenants-audit-grid"` and `data-testid="tenants-audit-filter-category"` are present.
7. Given this story is complete, when verification is run, then unit/component tests cover BFF audit query mapping, date/category filters, cursor paging, invalid cursor refresh, empty/filtered-empty/stale/degraded/error states, support-safe row mapping, and stable selectors.
8. Given accessibility or E2E verification is run, then keyboard filtering, paging, forced-colors-safe statuses, live-region announcements, responsive safety, and no raw payload exposure are verified.
