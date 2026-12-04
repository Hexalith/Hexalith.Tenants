---
ticket: 9
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-1-9-authoritative-memories-search-with-protected-paging.md
baseline_revision: 85838fbbb4efcd131a44d4ac4535110b1a9d3217
title: 'Story 1.9: Authoritative Memories Search with Protected Paging'
created: '2026-07-21'
final_revision: '7d4007638612eef4a74f067e45f40bdd53a653b3'
review_loop_iteration: 4
followup_review_recommended: false
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/epic-1-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-1-8-support-safe-identifier-copy-and-read-experience-evidence.md'
warnings:
  - oversized
---


<intent-contract>

## Intent

**Problem:** Non-empty tenant search currently ignores the term, reloads the ordinary cursor list, and reports search unavailable. Operators need whole-set Memories search without allowing indexed, hidden, or cursor data to become authoritative or client-readable.

**Approach:** Use server-side `MemoriesClient.SearchAsync` only for ordered `tenant:{id}` candidates, hydrate and authorize every survivor through the existing Tenants query seam, and page raw hits with the platform-protected cursor codec held only in the Blazor server circuit. Preserve ordinary cursor-list fallback and Story 1.10's honestly `unknown` freshness boundary.

## Boundaries & Constraints

**Always:** Count every raw hit toward the next offset; keep first-occurrence candidate order before authoritative filtering; recheck exact status and deterministically sort hydrated visible rows with ordinal tenant-id tie-breaking; bind cursors to authenticated user, canonical search, status, sort, direction, and page size; treat every decode failure as invalid/expired/invalidation recovery; use Fluent/FrontComposer, stable selectors, EN/FR whole strings, and support-safe state. Forbidden/not-found candidates are silently indistinguishable from absent results; only operational hydration loss may add a generic degraded state.

**Block If:** The consumed Memories package cannot perform the specified syntactic offset search or structured status filtering, the consumed EventStore package cannot provide `IQueryCursorCodec`/`QueryCursorScope`, or authorization-correct hydration requires a new public/platform contract or any edit under `references/`.

**Never:** Render or serialize Memories content, scores, attributes, source URIs, raw offsets, protected search cursors, credentials, cryptographic failures, or dropped identities; put search cursors in URLs/DOM/browser storage; call Memories from a component/browser; hand-roll cryptography; backfill dropped hits; add a tenant-search endpoint; imitate whole-set search by filtering the ordinary loaded page; claim direct-REST provenance or current freshness before Story 1.10.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|---------------|---------------------------|----------------|
| Whole-set search | Canonical non-empty query, optional exact status, sort, direction, page size | One syntactic `tenants-index` request; valid unique candidates are authorized, hydrated, status-rechecked, and page-sorted from Tenants truth | Unsafe index fields never enter the snapshot |
| Sparse raw page | Malformed, duplicate, forbidden, missing, and valid hits | Consume all raw hits, retain only authorized hydrated rows, do not backfill, protect the raw next offset | Hidden/not-found drops create no distinguishable notice or count; operational hydration loss is generically degraded |
| Cursor misuse | Tampered, cross-user, wrong-scope, expired, rotated-key, or invalid cursor | Reject reuse, query raw offset zero exactly once, clear search history, announce localized list refresh | Expose no failure reason, scope, cursor, or candidate data |
| Index lag | Indexed fields disagree with hydrated tenant | Render only current authorized Tenants fields and preserve returned freshness state | Stale index data cannot resurrect or alter a row |
| Search outage | Timeout, invalid response, unavailable service, or `Degraded=true` | Run the ordinary authorization-safe list and show the non-blocking search-unavailable notice | Search availability never blocks tenant browsing |
| Empty search | Empty or whitespace-only canonical state | Use unchanged Story 1.2 list paging with zero Memories calls | No loaded-page search filtering |

</intent-contract>

## Code Map

- `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs` -- current BFF gateway and deliberate search-unavailable fallback; existing detail reads are the authoritative hydration seam.
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantSearchCursorScopes.cs`, `ITenantSearchCursorCodec.cs`, `TenantSearchCursorCodec.cs`, and `TenantSearchCursorPosition.cs` -- fixed-size collision-safe scope values and a purpose-isolated wrapper over the platform codec.
- `src/Hexalith.Tenants.UI/State/TenantList/` -- request, snapshot, reason, and canonical URL state; search cursors must remain outside URL state.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs` -- scoped server-circuit paging continuity across workspace/detail navigation.
- `src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor` -- cancellation, server-held search paging, notices, focus, and list rendering.
- `src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs` and `Program.cs` -- Memories and DataProtection-backed query-cursor registration for embedded and standalone hosts.
- `tests/Hexalith.Tenants.UI.Tests/` -- gateway, state, outer-component, localization, accessibility, and support-safety evidence.

## Tasks & Acceptance

**Execution:**
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantSearchCursorScopes.cs`, `src/Hexalith.Tenants.UI/Services/Gateways/ITenantSearchCursorCodec.cs`, `src/Hexalith.Tenants.UI/Services/Gateways/TenantSearchCursorCodec.cs`, and `src/Hexalith.Tenants.UI/Services/Gateways/TenantSearchCursorPosition.cs` -- build the seven-field scope with fixed-length SHA-256 values for unbounded user/search inputs; wrap a dedicated `QueryCursorCodec` purpose so pre-existing unkeyed `IQueryCursorCodec` registrations cannot replace search protection; accept only non-negative canonical raw offsets and do not invent a TTL.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantListRequest.cs`, `src/Hexalith.Tenants.UI/State/TenantList/TenantListSnapshot.cs`, and `src/Hexalith.Tenants.UI/State/TenantList/TenantListReason.cs` -- represent search paging/recovery and operational partial hydration, and provide support-safe diagnostic formatting that omits ordinary/search cursors and index material.
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs` -- replace the quarantine branch with exact Memories request/response validation, including axes/truncation/null/count invariants; recover once at raw page zero when a formerly valid offset exceeds a shrunken result set; parse/dedupe raw hits; hydrate with bounded concurrency while preserving raw order; silently drop forbidden/not-found candidates; reject null/mismatched details; preserve authoritative status/freshness and `Pending=Unknown` absent proof; sort with an ordinal tenant-id tie-breaker; protect the consumed raw offset; and sanitize operational partial/fallback behavior while propagating caller cancellation.
- `src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs` and `src/Hexalith.Tenants.UI/Program.cs` -- register the dedicated search codec and scoped paging state in both host compositions; retain server-side Memories endpoint/token configuration and call `RemoveAllLoggers()` on its `IHttpClientBuilder` so raw query/offset values cannot enter default HttpClient logs.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantWorkspaceState.cs` -- keep canonical search/status/sort state and ordinary cursors, but reject/remove any `cursor` query value whenever non-empty search is active.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs` and `src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor` -- retain search next/previous state in a scoped circuit service across detail navigation, reset it on every query-identity change, recover honestly when retained state is invalid, cancel/dispose obsolete loads, pass cancellation through Memories and hydration, base semantics on `snapshot.IsAuthoritativeSearch` so fallback never claims whole-index behavior, and preserve Fluent pager, focus, announcements, truth markers, safety columns, and selectors.
- `src/Hexalith.Tenants.UI/Resources/TenantsResources.resx` and `src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx` -- add exact-parity whole strings for partial search and refreshed search while retaining the existing search-unavailable fallback copy.
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs` and `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantSearchCursorTests.cs` -- cover the full matrix, exact request, response invariant failures, null/mismatched/degraded/stale hydration, raw-hit/no-backfill accounting, authoritative pending/freshness/status, every sort direction, all scope mismatches, pre-existing codec isolation, cross-user denial, key invalidation, index-shrink page-one recovery, each fallback exception family, caller cancellation, bounded concurrency, zero-call blank search, and support-safe diagnostic/logging behavior.
- `tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs`, `tests/Hexalith.Tenants.UI.Tests/Components/TenantDetailSurfaceTests.cs`, `tests/Hexalith.Tenants.UI.Tests/State/TenantWorkspaceStateTests.cs`, `tests/Hexalith.Tenants.UI.Tests/TenantsWorkspaceTests.cs`, `tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs`, and `tests/Hexalith.Tenants.UI.Tests/DomainUiFluentConformanceTests.cs` -- exercise authoritative and fallback Next/Previous paging, query-identity reset after page two, server-only cursor state, detail round-trip continuity, sparse/partial/empty/fallback/recovery states, fallback-versus-search semantics, EN/FR parity, keyboard/live-region behavior, responsive safety columns, stable selectors, and support-safety scans.
- `_bmad-output/implementation-artifacts/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-21.md` and `tests/test-summary.md` -- record immutable revisions, per-criterion evidence, exact commands/results, cross-tenant negative proof, and honest browser/NVDA or runtime blockers.

**Acceptance Criteria:**
- Given a non-empty search with lagging, duplicate, malformed, hidden, and visible candidates, when the tenant list renders, then every visible field comes from an authorized Tenants hydration, exact status and requested stable sort apply within the page, all raw hits advance paging without backfill, and no output reveals hidden candidates or index payload data.
- Given active search paging, when Next or Previous is invoked or any user/query/status/sort/direction/page-size scope changes, then paging uses only server-held protected cursors, scope changes restart page one, and no search cursor or offset appears in URL, DOM, clipboard, logs, telemetry, or serialized client state.
- Given another user, tampering, scope mismatch, expiry, or key invalidation, when a search cursor is reused, then page one is requested exactly once, paging history is cleared, and a polite localized list-refreshed notice appears without unsafe diagnostics.
- Given Memories or authoritative hydration is operationally degraded, when the surface resolves, then authorized rows remain honest where possible, otherwise the ordinary list stays usable under the localized non-blocking fallback, and freshness remains `unknown` unless the existing Tenants seam proves otherwise.
- Given empty search, when the list loads, then Story 1.2 authorization-safe cursor paging runs unchanged with no Memories request and no page-local whole-set imitation.
- Given an authoritative search page is opened before tenant detail, when the operator returns within the same server circuit, then the protected page/history and safe focus context are restored without putting cursor material in the URL; if retained paging cannot be validated, page one loads with a polite localized refresh notice.
- Given rapid query changes or a maximum-size raw page, when search loads, then obsolete work is canceled, hydration concurrency is bounded, authoritative result order remains deterministic, and canceled caller requests are not converted into fallback results.
- Given the Story 1.9 evidence lanes, when focused gateway/cursor, cross-user denial, bUnit, localization, responsive, accessibility, support-safety, and relevant runtime checks run, then every criterion has dated passing evidence or an exact owner, consequence, and reopen trigger; Story 1.8 history and Story 1.10 work are not treated as waivers.

## Spec Change Log

### 2026-07-21 — Review repair 1
- Triggering findings: the first four-layer review found that component-owned paging lost context across detail navigation; unkeyed `IQueryCursorCodec` registration could silently defeat the intended search purpose; serial uncancelled hydration could turn a 100-hit search into a request storm; cursor/raw-offset diagnostic and default HttpClient logging channels were not closed; pending state was asserted as `None` without proof; unbounded scope material could exceed cursor limits; index shrink, contradictory/truncated/null responses, and detail-shape failures were underspecified; and fallback semantics plus the verification matrix did not cover the changed branches precisely enough.
- Amendment: expanded the Code Map, execution tasks, acceptance, verification coverage, and design notes to require a dedicated codec wrapper, fixed-size scope values, scoped circuit paging continuity, bounded/cancellable hydration, support-safe diagnostic formatting and default HTTP-log suppression, conservative pending truth, explicit response/invalidation recovery, snapshot-driven copy, and named outer-surface tests.
- Known-bad state avoided: valid search cursors being protected by the wrong service purpose, stale/unsafe paging and diagnostic leakage, page-one loss after detail navigation, false no-pending claims, unbounded serial work, unrelated ordinary-list fallback after normal index shrink, and a green suite that missed those behaviors.
- KEEP: Memories remains index-only; candidate order, raw-hit accounting, no backfill, silent authorization drops, authoritative Tenants hydration/status/freshness, seven-field cursor scope, server-only search cursor state, ordinary-list fallback, Fluent/FrontComposer composition, EN/FR parity, stable selectors, and Story 1.10's unknown-freshness boundary must survive re-derivation.

## Review Triage Log

### 2026-07-21 — Review pass
- intent_gap: 0
- bad_spec: 23: (high 7, medium 16, low 0)
- patch: 0
- defer: 0
- reject: 5: (high 0, medium 4, low 1)
- addressed_findings:
  - `[medium]` `[bad_spec]` Added outer fallback Next/Previous paging coverage.
  - `[medium]` `[bad_spec]` Added query-identity reset coverage after protected page-two state exists.
  - `[medium]` `[bad_spec]` Named each handled search failure family and caller-cancellation behavior for verification.
  - `[medium]` `[bad_spec]` Required every malformed pagination-response guard to be observed.
  - `[medium]` `[bad_spec]` Required null, not-modified, mismatched, degraded, stale, and failed detail hydration coverage.
  - `[medium]` `[bad_spec]` Required all primary sort columns, directions, and tenant-id tie-breakers to be asserted.
  - `[medium]` `[bad_spec]` Required rendered active-search and fallback semantics/accessibility copy tests.
  - `[medium]` `[bad_spec]` Moved protected paging continuity from component-only fields into scoped circuit state across detail navigation.
  - `[high]` `[bad_spec]` Required `Pending=Unknown` when authoritative search hydration has no pending-state proof.
  - `[medium]` `[bad_spec]` Required null Memories elements to degrade safely.
  - `[medium]` `[bad_spec]` Required null authoritative members to degrade safely.
  - `[medium]` `[bad_spec]` Required index-shrink offsets to recover once from page zero with an honest notice.
  - `[medium]` `[bad_spec]` Required fixed-length scope values for unbounded authenticated-user and search inputs.
  - `[high]` `[bad_spec]` Replaced the unkeyed shared codec registration with a dedicated purpose-isolated search wrapper.
  - `[medium]` `[bad_spec]` Required direct gateway inputs to be safely canonicalized or rejected before Memories/cursor use.
  - `[high]` `[bad_spec]` Closed raw Memories offset/query exposure through default HttpClient logging.
  - `[high]` `[bad_spec]` Required cursor-bearing request and snapshot diagnostic formatting to omit cursor values.
  - `[high]` `[bad_spec]` Required bounded authoritative hydration rather than up to 100 serial network calls.
  - `[high]` `[bad_spec]` Required cancellation of obsolete UI loads and propagation of caller cancellation.
  - `[medium]` `[bad_spec]` Required contradictory Memories axis/index metadata to fail safe.
  - `[medium]` `[bad_spec]` Required truncation/omission metadata to preserve raw-consumption guarantees or fail safe.
  - `[medium]` `[bad_spec]` Made fallback semantics depend on authoritative-search state rather than the non-empty query alone.
  - `[high]` `[bad_spec]` Narrowed evidence claims and required runtime-relevant sentinel guards for cursor/index/log/telemetry safety.

### 2026-07-26 — Review pass
- intent_gap: 0
- bad_spec: 0
- patch: 17: (high 1, medium 11, low 5)
- defer: 1: (high 0, medium 1, low 0)
- reject: 6: (high 1, medium 5, low 0)
- addressed_findings:
  - `[medium]` `[patch]` Forced every unsuccessful search-cursor decode to raw page zero regardless of the codec's out value.
  - `[medium]` `[patch]` Recovered the equality boundary when a positive retained offset lands on an empty shrunken result set.
  - `[medium]` `[patch]` Restricted retained paging restoration to an exact, normalized detail-return context instead of fresh same-scope visits.
  - `[medium]` `[patch]` Bound pending recovery notices to the active scope and cleared them across cancellation, identity changes, disposal, and terminal results.
  - `[low]` `[patch]` Suppressed secondary notice rendering when no mapped localized message and stable test id exist.
  - `[medium]` `[patch]` Suppressed duplicate primary and secondary notice ids and polite announcements.
  - `[high]` `[patch]` Removed exact search/fallback history counts from support diagnostics because page depth reconstructs protected raw offsets.
  - `[medium]` `[patch]` Corrected purpose-isolation evidence to use one Data Protection provider and vary only the codec purposes.
  - `[medium]` `[patch]` Added positive nonzero-cursor coverage for a valid short final Memories page.
  - `[medium]` `[patch]` Added previous-only pager coverage for an empty final authoritative page.
  - `[medium]` `[patch]` Added outer workspace coverage proving recovery clears only the applicable paging mode.
  - `[medium]` `[patch]` Proved protected Previous history survives detail navigation and component recreation.
  - `[low]` `[patch]` Corrected the evidence inventory to distinguish workflow-owned spec metadata edits from implementation edits.
  - `[low]` `[patch]` Replaced the inaccurate no-public-contract claim with the exact public UI state-surface addition and unchanged published/backend contracts.
  - `[low]` `[patch]` Added a separate whitespace check for the untracked evidence artifact.
  - `[low]` `[patch]` Qualified red-phase history as an implementation-session report rather than an auditable retained artifact.
  - `[medium]` `[patch]` Added direct-visit and validated return-context tests so retained hidden paging cannot attach to an unrelated navigation.

## Design Notes

Search state remains canonical in the URL, but search paging state does not. `TenantWorkspaceState.Cursor` continues to serve ordinary list/My Tenants/users paging only; active search owns scoped server-circuit state that survives in-circuit detail navigation and canonicalizes away incoming `cursor=` values. The search wrapper constructs its own `QueryCursorCodec` purpose instead of competing for the host's unkeyed `IQueryCursorCodec`; fixed-size SHA-256 scope values bind unbounded canonical user/search inputs without exposing them or risking oversized cursors. Platform codec rejection covers tampered, mismatched, expired, and invalidated inputs; this story does not invent a wall-clock TTL absent from the platform contract. Hydration uses a named maximum concurrency while retaining the raw candidate ordinal for final stable ordering, and cancellation never becomes a search-unavailable result.

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Release --no-restore -warnaserror -m:1 -nr:false` -- expected: zero warnings/errors.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -noLogo -noColor -parallel none -class Hexalith.Tenants.UI.Tests.Services.Gateways.TenantQueryGatewayTests -class Hexalith.Tenants.UI.Tests.Services.Gateways.TenantSearchCursorTests -class Hexalith.Tenants.UI.Tests.Components.TenantListSurfaceTests -class Hexalith.Tenants.UI.Tests.State.TenantWorkspaceStateTests -class Hexalith.Tenants.UI.Tests.TenantsWorkspaceTests -class Hexalith.Tenants.UI.Tests.TenantsUiCompositionTests -class Hexalith.Tenants.UI.Tests.DomainUiFluentConformanceTests` -- expected: all focused tests pass.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -noLogo -noColor -parallel none` -- expected: full UI suite passes.
- `dotnet build samples/Hexalith.Tenants.Sample.Tests/Hexalith.Tenants.Sample.Tests.csproj --configuration Release --no-restore -warnaserror -m:1 -nr:false && samples/Hexalith.Tenants.Sample.Tests/bin/Release/net10.0/Hexalith.Tenants.Sample.Tests -noLogo -noColor -parallel none -class Hexalith.Tenants.Sample.Tests.Handlers.MemoriesSearchIndexEventPublisherTests` -- expected: index handoff tests pass.
- `dotnet build Hexalith.Tenants.slnx --configuration Release --no-restore -warnaserror -m:1 -nr:false` -- expected: zero warnings/errors.

**Manual checks (if no CLI):**
- Retain authenticated EN/FR browser evidence for whole-set next/previous paging, page-one recovery, partial/fallback states, keyboard focus/announcements, narrow widths, forced colors, reduced motion, and clean console/network output; record human NVDA or Memories-runtime proof as blocked unless a dated session is available.

## Auto Run Result

Status: done

### Summary

Implemented authoritative whole-set tenant search using Memories only for ordered candidates, authoritative Tenants hydration for every rendered row, Data Protection-backed server-circuit paging, honest sparse/partial/fallback behavior, deterministic status/sort handling, bounded cancellation-aware hydration, and support-safe EN/FR UI states. The review pass hardened invalid-cursor/index-shrink recovery, detail-return continuity, paging-mode isolation, notice behavior, and diagnostic safety.

### Files Changed

- `_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/tickets/story-authoritative-memories-search-with-protected-paging-plan.md` — workflow state, review triage, verification, and final run result.
- `_bmad-output/initiative-tenants/deferred-work.md` — one pre-existing accessible-label mismatch deferred for separate attention.
- `_bmad-output/implementation-artifacts/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-21.md` — dated acceptance evidence, exact gates, negative proof, and external blockers.
- `src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor` — protected paging continuity, cancellation, scoped recovery, honest notices, and sparse pager behavior.
- `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs` — validated Memories search, authoritative hydration, bounded concurrency, sorting, recovery, and ordinary-list fallback.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantListSnapshot.cs` — separate support-safe paging notice state.
- `src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs` — scoped search/fallback history with mode-specific recovery and non-reconstructable diagnostics.
- `tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs` — outer paging, continuity, cancellation, notice, and safety coverage.
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs` — full response, hydration, sort, cursor, concurrency, cancellation, and fallback matrix.
- `tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantSearchCursorTests.cs` — scope, purpose, invalidation, and paging-state evidence.
- `tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs` — host composition, purpose isolation, logging guards, and EN/FR copy.
- `tests/test-summary.md` — Story 1.9 test-evidence addendum.

Changed additionally by the 2026-07-27 backlog-closure session (see "Backlog closure — 2026-07-27"):

- `src/Hexalith.Tenants.UI/Program.cs` — standalone host composes `AddHexalithTenantsUiModule` instead of hand-duplicating its registrations.
- `tests/Hexalith.Tenants.UI.Tests/LocalizerDoubleParityTests.cs` — constructor-independent discovery, rule-pinned controls, French check ordering.

### Review Findings

- Patches applied: 17 (high 1, medium 11, low 5).
- Items deferred: 1 pre-existing accessible-name mismatch recorded in `deferred-work.md`.
- Items rejected: 6 duplicate, already-disclosed, or non-actionable findings.
- Follow-up review recommendation: true. Patch score = `3 × 11 + 1 × 5 = 38`; the pass also contained one high-severity patch.

> **Superseded counts.** The figures in this block and the Verification block below are the 2026-07-26
> pass-2 record and are retained as history only. They are **not** the current state: this story has
> since been through a third review pass. The authoritative counts are in
> "Review Findings — code review 2026-07-27 (pass 3)" at the end of this file and in
> `story-1-9-…-evidence-2026-07-27.md`. Four documents previously carried four different test totals for
> the same work; that is what this note exists to stop.

### Verification (2026-07-26 pass-2 record — superseded)

- UI Release build: passed with 0 warnings and 0 errors.
- Exact seven-class focused UI executable: 349 passed, 0 failed, 0 skipped.
- Full UI executable: 1,096 passed, 0 failed, 0 skipped.
- Memories index-handoff lane: 7 passed, 0 failed, 0 skipped after a warning-clean Release build.
- Full `Hexalith.Tenants.slnx` Release build: passed with 0 warnings and 0 errors.
- `git diff --check`: passed.
- Untracked evidence whitespace check: expected content-diff exit 1 with no whitespace diagnostics.
- Matrix audit: every intent-contract row is covered by an enabled test in the passing focused/full lanes.

### Residual Risks

- Live authenticated AppHost/Memories runtime proof remains blocked by AppHost restore startup timeout and the local untrusted OpenSSL certificate; the evidence report records owner, consequence, logs, and reopen trigger.
- Authenticated EN/FR browser evidence and human NVDA evidence remain unavailable and are recorded with exact owners and reopen triggers.
- The pre-existing visible/accessibility status-label mismatch is deferred; it was not introduced by this review-repair diff.

## Review Findings — code review 2026-07-27

Four blind review layers (adversarial, edge-case, verification-gap, acceptance-audit) over
`main...feat/authoritative-memories-search` (9,379 reviewable lines, excluding the two
reverted-attempt patch archives). 52 raw findings, 43 after merge. Severities re-rated against
the shipped source. All findings re-verified as live on `main` after PR #30 merged.

Resolved during review: the controlling spec was restored to this path from `1af283b^`
(deleted without explanation by `1af283b`, whose message names only localizer parity tests).

### Patch

- [x] [Review][Patch] Re-derive the evidence report: six materially false claims [_bmad-output/implementation-artifacts/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-26.md:141]
- [x] [Review][Patch] Evidence certifies two coverage-gate tests that do not exist; shipped tests assert the opposite [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1063]
- [x] [Review][Patch] Evidence describes terminal-surface "withheld pending decision" that is the inverse of shipped code [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:962]
- [x] [Review][Patch] Evidence names non-existent member SearchPagingInvalidationPending and omits Lifecycle [src/Hexalith.Tenants.UI/State/TenantList/TenantListSnapshot.cs:17]
- [x] [Review][Patch] Three mutually inconsistent verification records (349/1096, 396/1145, 447/1208) [_bmad-output/implementation-artifacts/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-26.md:126]
- [x] [Review][Patch] Hydration concurrency bound asserted against itself; literal 8 pinned nowhere [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:2981]
- [x] [Review][Patch] Support-safety gate evaded four times inside the directory it scans [tests/Hexalith.Tenants.UI.Tests/SupportSafetyEvidenceGateTests.cs:17]
- [x] [Review][Patch] Purpose-isolation test observes the container's provider, never the codec's [tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs:146]
- [x] [Review][Patch] Crossing test's headline assertion cannot fail in either direction [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:735]
- [x] [Review][Patch] D2 resolved fail-closed: report HasMore=false when an authoritative page yields zero authorized rows [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:829]
- [x] [Review][Patch] D3 resolved: narrow the no-telemetry guarantee to caller-side HttpClient suppression; record server-log and OTel-span channels as owned open risks [src/Hexalith.Tenants.UI/Extensions/TenantsUiServiceCollectionExtensions.cs:79]
- [x] [Review][Patch] Search term neither trimmed nor length-bounded, unlike every peer normalizer [src/Hexalith.Tenants.UI/State/TenantList/TenantWorkspaceState.cs:338]
- [x] [Review][Patch] Genuine zero-match rendered as a per-page verification failure with no reset affordance [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:851]
- [x] [Review][Patch] Unparseable index query is indistinguishable from a genuine no-match [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:733]
- [x] [Review][Patch] Status filter Unknown plus search always returns zero, asymmetric with the ordinary list [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:710]
- [x] [Review][Patch] One projection with a null Name disables whole-set search and shows the unfiltered list [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:890]
- [x] [Review][Patch] Per-page candidate dedup lets one tenant render on two consecutive pages [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:781]
- [x] [Review][Patch] No in-flight guard; handlers read IsAuthoritativeSearch off the Loading() snapshot [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:795]
- [x] [Review][Patch] Dispose() erases the pending recovery notice circuit scope existed to preserve [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:1077]
- [x] [Review][Patch] Browser Back from a detail page silently discards protected paging with no notice [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:571]
- [x] [Review][Patch] Search-path Lifecycle aggregation and per-row stamp have zero assertions [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:849]
- [x] [Review][Patch] Seven new Lifecycle bindings unverified end-to-end on any real surface [src/Hexalith.Tenants.UI/Components/Tenants/TenantDataGrid.razor:76]
- [x] [Review][Patch] Log-sink non-disclosure assertions are blind to the Exception argument [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:3750]
- [x] [Review][Patch] HasUsableMembers null-collection branch untested on both hydration paths [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:1008]
- [x] [Review][Patch] Required-service resolution asserted only by a code comment [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:392]
- [x] [Review][Patch] Pending-recovery scope binding indistinguishable from clear-on-state-change [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1032]
- [x] [Review][Patch] Secondary notice bar's message and testid guards are unreachable in the test [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1266]
- [x] [Review][Patch] "Components never call Memories" has no enforcing test [tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs:390]
- [x] [Review][Patch] Standalone-host composition test asserts nothing meaningful; Program.cs hand-duplicates the module registration [src/Hexalith.Tenants.UI/Program.cs:93]
- [x] [Review][Patch] NextPageAsync advances paging history even with no next cursor [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:799]
- [x] [Review][Patch] Fallback never reports search failure when the ordinary list is also terminal [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:962]
- [x] [Review][Patch] ShowPager reads the circuit-scoped service on the prerender pass it is forbidden on [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:387]
- [x] [Review][Patch] JS-interop identifier scan has no control case and misses module-call spellings [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1627]
- [x] [Review][Patch] Localizer parity gate silently skips doubles it cannot construct; one double asserts ResourceManager against itself [tests/Hexalith.Tenants.UI.Tests/LocalizerDoubleParityTests.cs:148]
- [x] [Review][Patch] Protected search cursor history grows without bound inside the circuit [src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs:65]
- [x] [Review][Patch] Delete the two reverted-attempt patch archives (976 KB) from implementation artifacts [_bmad-output/implementation-artifacts/spec-1-9-review-repair-3-reverted-attempt.patch:1]

### Defer

- [x] [Review][Defer] Single-live-region proof is a bUnit artefact; real Fluent bars nest their own live regions [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1866] — deferred, blocked on open BROWSER-SEARCH-1.9 / AT-NVDA-1.9
- [x] [Review][Defer] Short-page advance rule rests on a Memories server premise no test here can witness [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:828] — deferred, pre-existing, blocked on MEMORIES-RUNTIME-1.9
- [x] [Review][Defer] Detail read path does not adopt the shared null-member guard [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:65] — deferred, pre-existing
- [x] [Review][Defer] Unmapped TenantListReason renders its raw resource key as user-visible copy [src/Hexalith.Tenants.UI/Components/Shared/ListSurfaceStates.razor:79] — deferred, pre-existing
- [x] [Review][Defer] Pager unmounts on every load, dropping keyboard focus from the pressed button [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:416] — deferred, needs browser lane
- [x] [Review][Defer] Surfacing codec exceptions escape to circuit teardown [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:1019] — deferred, documented deliberate design
- [x] [Review][Defer] Codec argument guard straddles the contained/surfacing partition [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:1025] — deferred, unreachable from current call sites
- [x] [Review][Defer] CI package-boundary gate asserts the fixture it generates from its own allowlist [tests/Hexalith.Tenants.Contracts.Tests/CiQualityGateScriptTests.cs:309] — deferred, pre-existing gate design

### Dismissed

- Degraded search page keeps per-row Current badges: false positive. The cited siblings are the
  user-membership and global-administrator grids; the ordinary tenant-list path
  (`TenantQueryGateway.cs:1174`) passes rows through untouched in exactly the same way, so the two
  tenant-list paths are symmetric, which is what this story required.

### Application status — 2026-07-27

Applied and validated (UI suite 1222/1222, `Hexalith.Tenants.slnx` Release build 0 warnings /
0 errors, all commands re-run after every batch):

- Nine patch items checked off above, across commits `332e26f`, `de2ded0`, `fe84d51`.
- The tightened support-safety scanner found **three further evading sites** that neither the
  original gate nor the review layers had identified (stringified locals asserted on a later line).
- `TenantDetailSnapshot` and `TenantConfigurationProjectionProof` were classes without a `ToString`
  override, so every absence assertion against them ran on a bare type name and could not fail.
  Both now carry a support-safe fixed-shape override and every site is pinned by equality.
- The codec provider-identity guard was mutation-verified: a codec that builds its own
  `EphemeralDataProtectionProvider` now fails the composition test, and passed it before.

Reclassified during application, with reasons:

- **Unparseable index query indistinguishable from no-match — dismissed, false positive.** The
  Memories server escapes every user term via `RediSearchQueryEscaper.EscapeText` on all three
  paths of `BuildSearchTermsQuery` (`SyntacticSearchService.cs:267-291`), so metacharacters are
  treated literally and cannot produce a syntax error returned as an empty page. Adding escaping in
  Tenants would double-escape and break search.
- **Per-page dedup lets one tenant render on two consecutive pages — deferred.** Closing it needs
  either an index uniqueness guarantee (upstream, barred by this spec's Block-If) or a cross-page
  seen-set carried in the cursor, which would place reconstructable index material into protected
  state and violate the story's own cursor constraints.

Not yet applied — the remaining patch items above are unchecked and still open. They were reviewed
and are actionable as written; the work was stopped for session capacity, not because of any
blocker found in them.

### Final application status — 2026-07-27

> **Corrected accounting (pass-3 review, 2026-07-27).** The counts in this section do not match the
> checklist above it. The Patch list holds **36** items — **29 `[x]`** and **7 `[ ]`** — not 32, and two of
> the 29 checked (the unparseable-index-query dismissal and the per-page dedup deferral) were
> reclassified rather than applied, so **27 were genuinely applied** at the time of writing. The header's
> "52 raw findings, 43 after merge" also does not match the 36 + 8 + 1 = **45** items actually listed.
> The 7 remaining unchecked items below are **still unchecked**: the pass-3 review examined the pass-2
> repair delta, not this backlog, so nothing in that pass addressed them.

**25 of 32 patch findings applied**, plus both reclassifications, across commits `fd16df3`,
`332e26f`, `de2ded0`, `fe84d51`, `feb71e0`, `dc2094c`, `ff759c7`, `acfb22c`.

Validation at each commit: UI **1231/1231**, Contracts **114/114**, Sample **39/39**,
`Hexalith.Tenants.slnx` Release **0 warnings / 0 errors**, `git diff --check` clean.

Three guards were mutation-verified rather than assumed: the codec provider-identity proof (a
self-built provider now fails), the grid lifecycle binding (deleting it fails all four theory rows),
and the tightened support-safety scanner (which found three evading sites the review had not).

**Seven patch findings remained unchecked above** at the time of writing, all test-efficacy rather than
behaviour. They were closed in the 2026-07-27 backlog-closure session recorded below; the list is kept
here as the record of what was outstanding.

- The crossing test's headline assertion still cannot fail in either direction.
- Log-sink assertions still do not capture the `Exception` argument, where a realistic disclosure
  regression would land.
- The pending-recovery scope-binding is still not distinguished from clear-on-state-change.
- The secondary notice bar's message and testid guards are still unreachable in their test.
- The standalone-host composition test still asserts no codec identity or round trip, while
  `Program.cs` hand-duplicates the module registration.
- The JS-interop identifier scan still has no control case and misses module-call spellings.
- The localizer parity gate still silently skips doubles it cannot construct.

None was blocked; the work was stopped for session capacity.

## Backlog closure — 2026-07-27 (test-efficacy findings)

All **seven** remaining pass-2 patch findings are applied and checked off above. Every one is a
test-efficacy defect, so each fix was **mutation-verified**: a defect was planted in the code the
assertion claims to guard, the strengthened assertion was shown to fail on it, and the plant was
reverted. In four cases the pre-existing assertion was additionally shown to pass over the same plant,
which is the precise sense in which it certified nothing.

| Finding | Fix | Mutation that now fails (and previously passed) |
|---|---|---|
| Crossing test's headline assertion | Every page mints a distinct cursor; assertions moved onto the **outgoing** mode's own request field, plus loads 5-6 that decide the resurrection rule | Request builder stops carrying retained cursors — both theory rows fail; the old `.ShouldBeNull()` on the other mode's field passed trivially |
| Log-sink blind to `Exception` | `CapturingLogger` records the exception argument; new `Disclosures` channel and a shared `ShouldNotDisclose` helper that also asserts **no exception object reached the sink at all** | Attaching the caught exception to `SignalSearchDegradation` — 10+ tests fail; previously invisible because the default formatter drops it |
| Pending-recovery scope binding | New counterpart test: same superseded-load setup, scope changed mid-flight, owed notice must be **dropped** not deferred | A scope-blind `_recoveryPending` flag — fails only the new test, still passes the same-scope sibling |
| Secondary notice bar guards | New theory with a **mapped** primary reason so the duplicate-reason guard cannot fire and the bar's own empty-message/testid guards are the only thing left | Deleting those two guards — only the new rows fail; the original three stay green |
| Standalone host vs `Program.cs` | `Program.cs` now calls `AddHexalithTenantsUiModule`, deleting ~35 lines of duplicated registration; the standalone test asserts a real round trip, scope binding, host-provider identity and purpose isolation | Codec ignoring its injected provider — the standalone test fails; lifetime-only assertions did not |
| JS-interop scan | Scans root **and module** invocation channels, adds `indexedDB`, and adds an identifier control per channel | A `localStorage.setItem` planted through the **module** — caught; the root-only scan could not see module calls at all |
| Localizer parity gate | Discovery no longer filters on a parameterless constructor; construction failure is a gate failure; the gate returns its findings so controls pin the exact rule | Restoring the constructor filter — the new discovery test fails |

Two further defects surfaced while pinning the controls, and are fixed here:

- `FrenchlessLocalizerDouble` was being rejected by the **neutral-bundle** rule, not the French one: a key
  absent from `TenantsResources.resx` short-circuited the French check via `continue`. The French check now
  runs first, so the gate no longer under-reports and the control proves the rule it names.
- `HiddenIndexerLocalizerDouble` read its "shipped" value back from the same `ResourceManager` the gate
  compares against, making that half of the control tautological. It now carries the literal value.

The two `[Review][Decision]` checkboxes under "Original decision detail" are checked as well: both were
resolved during the pass-3 review and carried into that pass's Patch list as its first two items, which
are applied. They were left unchecked as historical text and were a further source of the count
mismatch this file has repeatedly had to correct.

### Verification — 2026-07-27 backlog closure

| Gate | Result |
|---|---|
| UI Release build, `-warnaserror` | **0 warnings / 0 errors** |
| Full UI executable | **1266 / 1266** passed, 0 failed, 0 skipped |
| Focused seven-class lane | **486 / 486** passed, 0 failed, 0 skipped |
| Memories index-handoff lane (`MemoriesSearchIndexEventPublisherTests`) | **7 / 7** passed |
| `Hexalith.Tenants.slnx` Release build, `-warnaserror` | **0 warnings / 0 errors** |
| `git diff --check` | clean (exit 0) |

Counts rose from 1231 to 1266 (+35) and the focused lane from 461 to 486 (+25): the new discrimination
test, the reachable secondary-bar theory, the localizer discovery test, and the extra theory rows.

### Blocker — repository-wide, not owned by this story

`references/Hexalith.Builds` at gitlink `0e464b5` pins
`HexalithEventStoreVersion = 999.1.20-proof.fa2d1c9910f8` (`Props/Directory.Packages.props:8`, submodule
commit `8f32f12` "pin approved EventStore proof catalog"). That version is not published to nuget.org, so
the default package-mode restore fails `NU1102` for every project in this repository. It arrived with
today's `fix/release-stale-source-guard` merge (`8e84bf1`) and is unrelated to Story 1.9 — a bare
`dotnet restore src/Hexalith.Tenants.UI/Hexalith.Tenants.UI.csproj` fails identically with no Story 1.9
file involved in the restore graph.

Release + source references is not an escape either: `references/Hexalith.Memories/Directory.Build.props:95`
rejects `UseHexalithProjectReferences=true` in Release by design.

**Every gate above was therefore run with `-p:HexalithEventStoreVersion=3.82.0`** — the published version
matching the EventStore submodule's own tag base (`v3.82.0-60-g737b3e5a`) — supplied as an MSBuild property
and, for the tests that shell out to `dotnet restore` in a subprocess, as the `HexalithEventStoreVersion`
environment variable. Without it,
`TenantsUiCompositionTests.TenantsUiProject_DoesNotHostGeneratedRestApiOrReferenceExternalApiHost(useProjectReferences: False)`
fails on the subprocess restore, for the pin and nothing else.

- **Owner:** the `Hexalith.Builds` / EventStore release owner.
- **Consequence:** CI restore fails repository-wide until the pin resolves or the gitlink is corrected.
- **Reopen trigger:** re-run any gate above without the override; it fails `NU1102` while the pin stands.

## Review Findings — code review 2026-07-27 (pass 3)

Four blind review layers (adversarial, edge-case, verification-gap, acceptance-audit) over
`main...docs/restore-story-1-9-spec` restricted to `src/Hexalith.Tenants.UI` and
`tests/Hexalith.Tenants.UI.Tests` — 1,203 lines, 14 files, 603 insertions / 114 deletions. This is
the repair delta for the 2026-07-27 pass-2 review and had not been reviewed before. 64 raw findings,
32 after merge. Severities re-rated against the shipped source at `5fdbc80`; every anchor below was
opened and read. Gates re-run at HEAD: UI Release build 0 warnings / 0 errors, full UI executable
**1231/1231**, focused seven-class lane **461/461**.

Scope note: commits `332e26f`, `de2ded0` and `feb71e0` carry unrelated release/packaging work
(`.github/workflows/release.yml`, `PackageGovernanceTests.cs`, `spec-gh-actions-*`) and two
`references/` gitlink bumps under story-1.9 subjects. That work is outside this review's scope.

### Decision — resolved 2026-07-27

Both decisions were resolved by the story owner during this review and are carried into the Patch list
below as the first two items.

- **Fail-closed `HasMore` → option A: collapse only on hidden/absent.** The drop reason is threaded out
  of hydration and paging stops only when every candidate was forbidden or not-found. Status-filtered,
  null-`Name` and malformed-hit windows keep advancing, so reachability and AC1 both hold and **no spec
  amendment is required** — the `Always` clause, the Sparse-raw-page matrix row and AC1 stay as written.
  Accepted residual: a mixed window still advertises that something was excluded, without a count.
- **Partial-window disclosure → out of scope, accept and record.** The behaviour at
  `TenantQueryGatewayTests.cs:2996` stands. The `TenantQueryGateway.cs:857-863` comment must stop
  claiming the disclosure is closed and say that only the all-hidden case is, and the partial-window
  channel is recorded as an open risk beside TELEMETRY-SEARCH-1.9.

### Original decision detail

- [x] [Review][Decision] The fail-closed `HasMore` rule contradicts an unamended acceptance criterion, and collapses on empties that are not authorization — `TenantQueryGateway.cs:864` ships `rows.Count > 0 && nextOffset < result.TotalCount`. The `<intent-contract>` still says verbatim "Count every raw hit toward the next offset", the *Sparse raw page* matrix row still says "protect the raw next offset", and AC1 still says "all raw hits advance paging without backfill"; there is no 2026-07-27 Spec Change Log entry. Worse, `rows.Count == 0` at that line has four causes, only one of which is authorization: the operator's own status recheck (`:942`), a dropped null-`Name` row (`:938`), malformed/duplicate hits (`:809`), and per-tenant 403/404 (`:970`). With `TotalCount=30`, `PageSize=20` and the first 20 dropped by the status recheck, accessible matching tenants at offsets 20-29 become unreachable while the surface asserts "No tenants you can access match this search" — and on a mid-set page it makes that global claim with Previous still enabled and four pages of matches just displayed. Options: (a) restrict the collapse to authorization/absence drops and keep advancing otherwise; (b) keep the collapse and record a spec amendment accepting unreachability; (c) revert to `TotalCount`-derived `HasMore` and close the disclosure elsewhere. Also resolves the now-unreachable `SearchPageEmptySnapshot(hasMore: true)` fixture at `TenantListSurfaceTests.cs:1531`.
- [x] [Review][Decision] The disclosure the fail-closed change cites is still fully open for partial windows — `TenantQueryGatewayTests.cs:2996` asserts, as intended behaviour, `HasMore = true` with a minted cursor at offset 6 after 5 of 6 candidates were dropped (forbidden, not-found, null detail, id mismatch, degraded). One row plus a live Next discloses exactly the "existence and page-granular count" that `TenantQueryGateway.cs:857-863` claims to have closed. The change therefore trades reachability away without closing the leak. Same axis as the finding above: decide whether partial-window disclosure is in scope, out of scope, or accepted with a recorded rationale.

### Patch

- [x] [Review][Patch] Collapse paging only when every candidate was hidden or absent: thread the drop reason out of hydration so status-filtered, null-`Name` and malformed-hit windows keep advancing [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:864]
- [x] [Review][Patch] Stop claiming the page-granular disclosure is closed: only the all-hidden case is, and the partial-window channel must be recorded as an open risk [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:857]
- [x] [Review][Patch] The reset button added to the empty-search surface is wired to nothing and clicking it does nothing [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:194]
- [x] [Review][Patch] Neither fail-closed test drives an actually-hidden window; the evidence report cites the wrong pair as proof of the central non-disclosure equivalence [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantQueryGatewayTests.cs:3412]
- [x] [Review][Patch] Evidence report's immutable source pins are wrong at HEAD, and the commit that added the report bumped the two gitlinks it pins [_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/evidence/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-27.md:18]
- [x] [Review][Patch] Evidence report is materially stale: describes `d59dd59` and none of the four commits after it (452/1222/21-unapplied against 461/1231/7) [_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/evidence/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-27.md:16]
- [x] [Review][Patch] `Reason` overrides the new single-cause copy, re-distinguishing a dropped-candidate window from a genuine no-match [src/Hexalith.Tenants.UI/Components/Shared/ListSurfaceStates.razor:80]
- [x] [Review][Patch] `status=Unknown`: dropping the index push-down does not deliver the claimed cross-surface agreement because the authoritative recheck still filters it out [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:942]
- [x] [Review][Patch] Terminal Error/Unauthorized surface carries "You can continue browsing the authorized tenant list" over a list that just failed [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:1016]
- [x] [Review][Patch] A search term over 256 characters is silently discarded, the input is blanked mid-typing, and the unfiltered list loads with no notice [src/Hexalith.Tenants.UI/State/TenantList/TenantWorkspaceState.cs:347]
- [x] [Review][Patch] Next stays enabled while `NextPageAsync` silently refuses: enablement reads `_snapshot.HasMore`, the handler requires a cursor, and the ordinary path passes both through unchecked [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:251]
- [x] [Review][Patch] The history cap drops the page-one sentinel, stranding the operator on page two with Previous disabled and no notice [src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs:89]
- [x] [Review][Patch] Support-safety gate Rule 2 has no failure proof and is evaded by `string?`, bare assignment, line-wrapped chains, and `$"{x}"` interpolation [tests/Hexalith.Tenants.UI.Tests/SupportSafetyEvidenceGateTests.cs:124]
- [x] [Review][Patch] The "components never call Memories" guard misses the service-locator idiom `TenantsWorkspace` itself uses [tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs:440]
- [x] [Review][Patch] `_pagingInFlight` has zero coverage and guards only pager-initiated loads, narrower than the race its own comment describes [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:313]
- [x] [Review][Patch] `MoveNext`'s null-cursor refusal and `MaximumRetainedHistoryDepth` are asserted only by prose; every call site discards the new bool [src/Hexalith.Tenants.UI/State/TenantList/TenantSearchPagingState.cs:82]
- [x] [Review][Patch] The `detail.Name is null` reclassification has zero coverage; `TenantDetail.Name` is non-nullable and no test constructs `Name = null!` [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:938]
- [x] [Review][Patch] Pending-recovery scope: the `Dispose` removal is unpinned, the surviving clear is a guaranteed no-op on the path that needs it, and the pass-2 reversal is unrecorded [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:1092]
- [x] [Review][Patch] Verification and finding-count bookkeeping is inconsistent four ways and the checklist totals do not match the claims [_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/tickets/story-authoritative-memories-search-with-protected-paging-plan.md:309]
- [x] [Review][Patch] The per-page dedup reclassification was recorded as deferred in the spec but never entered the deferred-work ledger [_bmad-output/initiative-tenants/deferred-work.md:421]
- [x] [Review][Patch] The two 256-character search bounds are an unenforced "mirror": neither constant is pinned, the 257 boundary is untested, and nothing ties them [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:40]
- [x] [Review][Patch] The browser-Back discard notice claims a protected search page was unavailable when it was available, and uses that copy for fallback-mode discards too [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:584]
- [x] [Review][Patch] `ListSurfaceStates.HasMore` is read by nothing but documented as retained for callers and layout decisions, and is still computed and passed [src/Hexalith.Tenants.UI/Components/Shared/ListSurfaceStates.razor:39]
- [x] [Review][Patch] Misplaced XML doc block: the new `ToString()` took over the `Unavailable` factory's documentation, leaving duplicate tags, a `<param>` for a nonexistent parameter, and an undocumented public factory [src/Hexalith.Tenants.UI/State/TenantDetail/TenantConfigurationProjectionProof.cs:26]
- [x] [Review][Patch] `Workspace_refuses_to_render_without_the_circuit_scoped_paging_service` accepts any `InvalidOperationException`, so an unrelated fixture failure keeps it green [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1907]
- [x] [Review][Patch] The new `IsInteractiveCircuit` prerender guard on `HasPreviousPage` is unverified; the one static-render test never asserts the button's disabled state [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:394]

### Defer

- [x] [Review][Defer] `[x]` "Seven new Lifecycle bindings unverified end-to-end" is closed for 1 of 13 binding sites [src/Hexalith.Tenants.UI/Components/Tenants/TenantDataGrid.razor:76] — deferred, the other 12 sites belong to other stories' surfaces; the pass-2 checkbox should be corrected to reflect partial closure

### Dismissed

- Support-safety Rule 1 "over-blocks genuine record evidence" (`TenantListRow` and other `sealed record`
  types whose compiler-generated `ToString` does print every property): the gate's stated policy is that a
  `ToString` substring check is never acceptable evidence regardless of type, and must be replaced by an
  assertion on a real disclosure surface. Deliberate, not a defect.
- `stringifiedLocals` is tracked per file rather than per method, so a local named `text` can flag an
  unrelated later test: fails closed — it can only ever produce extra findings, never miss one, and the
  gate is green today.
- The gate's self-exemption matches on bare file name, so any file anywhere named
  `SupportSafetyEvidenceGateTests.cs` would be exempt: theoretical, no second such file exists and the
  planted-file test writes to a temp directory outside the scan root.
- "Degraded search page keeps per-row Current badges": already dismissed as a false positive in the
  pass-2 review for the same reason (the two tenant-list paths are symmetric).
- The three items the verification-gap layer explicitly checked and cleared — the `wholeCollectionNull`
  theory case at `TenantQueryGatewayTests.cs:2542`, the `MaximumHydrationConcurrency` independent-literal
  pin, and the foreign-provider codec assertions at `TenantsUiCompositionTests.cs:173-181` — are genuine
  strengthenings that now fail on the mutations they name. Not defects; recorded so they are not
  re-litigated.

## Code Review — 2026-07-27 (pass 4)

### Review Findings

- [x] [Review][Decision] The Story 1.9 dependency graph was unrestorable and violated the story's reference boundary — Commit `60b4336` moved `references/Hexalith.Builds` from a catalog using published EventStore `3.82.0` to `999.1.20-proof.fa2d1c9910f8`, while the intent contract says to block on unavailable consumed packages and on any edit under `references/`. Resolved 2026-07-27: the owner published EventStore `3.83.0`; the default command `dotnet restore Hexalith.Tenants.slnx -m:1 -nr:false -p:NuGetAudit=false` then exited 0 without a version override, and `src/Hexalith.Tenants.UI/obj/project.assets.json` confirms the EventStore packages resolved at `3.83.0`. [references/Hexalith.Builds:1]
- [x] [Review][Patch] Mixed malformed-or-duplicate and hidden raw windows are misclassified as hidden-only and stop before later authorized matches [src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs:880]
- [x] [Review][Patch] Over-length search state is not recomputed or cleared on parameter-driven navigation, causing both silent rejection and stale false notices [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:513]
- [x] [Review][Patch] The over-length notice can render on Error or Unauthorized while falsely claiming the full authorized list is shown [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:726]
- [x] [Review][Patch] A non-terminal empty raw window claims that no accessible tenant matches even though its enabled Next page can contain authorized results [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:201]
- [x] [Review][Patch] The split-local support-safety scanner still misses `text.Contains(...).ShouldBeFalse()` after `text = value.ToString()` [tests/Hexalith.Tenants.UI.Tests/SupportSafetyEvidenceGateTests.cs:194]
- [x] [Review][Patch] The component-to-Memories boundary guard is bypassed by an alias or neutrally named service-locator wrapper outside the scanned component tree [tests/Hexalith.Tenants.UI.Tests/TenantsUiCompositionTests.cs:513]
- [x] [Review][Patch] The storage-sink proof inspects JS invocation names but cannot observe `indexedDB` or cookie use inside the imported clipboard module [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:1824]
- [x] [Review][Patch] The evidence report's revision and three submodule pins are stale, and its blocker attribution excludes the Story 1.9 commit that introduced the unpublished catalog [_bmad-output/initiative-tenants/tickets/epic-trustworthy-tenant-discovery-and-access-review/evidence/story-1-9-authoritative-memories-search-with-protected-paging-evidence-2026-07-27.md:16]
- [x] [Review][Patch] The candidate-existence guard that omits `Reason` from SearchPageEmpty has no regression test with a non-None reason [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:201]
- [x] [Review][Patch] SearchAndListUnavailable reaches gateway snapshots but its terminal rendered message and stable selector are unverified [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:478]
- [x] [Review][Patch] Ordinary-fallback retained-position recovery stores its paging mode but no rendered test proves it selects SearchPagingRestarted copy [src/Hexalith.Tenants.UI/Components/Pages/TenantsWorkspace.razor:705]
- [x] [Review][Patch] The pager double-click regression test depends on a fixed 200 ms scheduler delay [tests/Hexalith.Tenants.UI.Tests/Components/TenantListSurfaceTests.cs:2143]

### Pass 4 Resolution

All 12 patch findings were applied. Default restore and solution build pass without a version override;
the focused four-class run passed 419/419, the full UI suite passed 1,276/1,276, contracts passed
115/115, and the sample suite passed 39/39.


## Accepted scope from the v6 epic

As a platform operator,
I want to search the complete tenant set by name or identifier without trusting stale index data as row truth,
So that I can find the right tenant quickly while preserving authorization, freshness, and paging safety.

**Acceptance Criteria:**

**Given** the operator submits a non-empty normalized search term
**When** the server-side BFF performs tenant search
**Then** it calls `MemoriesClient.SearchAsync` against `tenants-index` using the approved syntactic/BM25 mode and treats results only as ordered tenant-id candidates
**And** no browser component calls Memories or receives a Memories credential, raw response, score payload, or internal offset.

**Given** Memories returns candidate hits
**When** the BFF processes the page
**Then** tenant ids are parsed from the approved `tenant:{id}` source identity, malformed ids are dropped, duplicates are removed in first-returned order, and every surviving candidate is authorization-filtered and hydrated through the authoritative Tenants read path
**And** Memories content, score, attributes, or lag never supplies displayed tenant name, status, counts, pending state, or freshness.

**Given** hydrated authorized candidates are available
**When** the visible page is composed
**Then** the requested deterministic sort is applied to the authoritative rows within the page and exact status filtering uses the supported structured attribute when available or authoritative hydrated status in the documented interim
**And** status filtering is never implemented as fuzzy text matching.

**Given** malformed, duplicate, unauthorized, missing, or unhydrated hits occur
**When** the next search position is calculated
**Then** the internal offset advances by every raw Memories hit consumed, including dropped hits, and dropped rows are not backfilled from later offsets
**And** partial hydration produces an honest degraded state explaining what still works without revealing hidden candidate existence.

**Given** a search page has a next position
**When** the paging cursor is issued
**Then** the raw Memories offset is wrapped by the approved server-side cursor codec/DataProtection path and bound to authenticated user, normalized query, exact status, sort, direction, and page size
**And** neither the raw offset nor protected cursor appears in visible copy, DOM attributes, clipboard values, logs, telemetry tags, or client-readable state.

**Given** a cursor is tampered with, decoded by another user, used with a different search scope, expired, or invalidated
**When** the next page is requested
**Then** the server rejects cursor reuse, restarts the search from page 1, and shows an honest localized list-refreshed notice
**And** no cross-user candidates, cursor contents, cryptographic details, or generic unsafe error are disclosed.

**Given** the operator submits an empty or whitespace-only term
**When** search state is normalized
**Then** the unchanged authorization-safe cursor list from Story 1.2 is used
**And** no Memories request or in-memory loaded-page re-filter is performed.

**Given** Memories is unavailable, times out, returns invalid data, or is degraded
**When** search handles the failure
**Then** the normal cursor list remains usable with a non-blocking localized notice and distinct degraded/error behavior
**And** tenant list access is never blocked by search-index availability.

**Given** a tenant is newly created, renamed, disabled, or absent from a lagging index
**When** search results are rendered
**Then** the UI honestly tolerates eventual search-index consistency while every rendered row reflects current authorized Tenants data
**And** index lag cannot resurrect deleted/hidden row truth or suppress freshness warnings on hydrated data.

**Given** keyboard, screen-reader, responsive, localization, and support-safety requirements
**When** the search, paging, notices, loading, partial, empty, error, and fallback states render
**Then** controls use Fluent/FrontComposer primitives, focus and announcements are appropriate, safety columns remain visible, and EN/FR whole-string parity holds
**And** stable selectors do not depend on tenant text, search results, scores, or color.

**Given** the protected search implementation
**When** focused unit, gateway, cursor-codec, cross-user isolation, tampering, scope-mismatch, malformed/duplicate/drop-accounting, authorization, hydration, fallback, bUnit, localization, responsive, accessibility, and support-safety tests run
**Then** the SEARCH-CURSOR-1 contract and every edge path pass
**And** exact commands, results, and any Memories-server handoff blocker are recorded without weakening fallback behavior.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-1-9-authoritative-memories-search-with-protected-paging.md)
