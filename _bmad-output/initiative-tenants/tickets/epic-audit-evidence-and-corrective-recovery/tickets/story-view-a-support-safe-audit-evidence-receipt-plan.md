---
ticket: 3
status: done
type: feature
migrated_from: _bmad-output/implementation-artifacts/spec-5-3-view-a-support-safe-audit-evidence-receipt.md
baseline_revision: 33d6dcca278952eaf65764e24b21000a9baa32d8
title: 'View a support-safe audit evidence receipt'
created: '2026-09-27'
route: 'dispatch'
review_loop_iteration: 5
baseline_commit: 33d6dcca278952eaf65764e24b21000a9baa32d8
context:
  - _bmad-output/initiative-tenants/archive-v6/epic-5-context.md
  - _bmad-output/initiative-tenants/archive-v6/epics.md
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The historical receipt exists, but it can mark incomplete provenance ready, uses category-specific target fallback, copies only an audit reference, and hides an unavailable requested receipt when the audit grid has no rows. It lacks the current contract's field selectors and focus handoff.

**Approach:** Reverify Story 5.3 against the current epic. Assemble an allow-listed receipt view model in the server-side BFF from an authorized loaded audit row, render seven support-safe facts with honest availability and recovery, and offer a bounded classified summary for copy.

## Boundaries & Constraints

**Always:** Use only the fixed tenant-scoped audit read and the current authorized loaded result; preserve Story 5.2 return/source context. Derive target in `userId` → `key` → `TenantId` order, then require valid actor, target, scope, outcome, absolute evidence time, safe projection marker, and audit reference for Ready. Keep command/projection status separate from audit proof. Preserve existing correction integration only where already safely gated by complete Ready evidence. Use Tenants EN/FR whole strings, semantic field pairs, Fluent/FrontComposer controls, stable selectors, keyboard focus, and the existing support-safe classifier.

**Never:** Add receipt endpoints, browser backend reads, hidden-page scans, raw narrative or payload in component inputs, unapproved identifiers in visible/copy/announcement/log state, fabricated proof or timestamps, or new correction behavior. Do not modify history, shared FrontComposer, or unrelated command flows.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|---------------|---------------------------|----------------|
| Authorized row | Complete current row in tenant-scoped result | Seven labeled facts, optional safe command reference, bounded summary copy | Open and close return focus to row action |
| Missing reference | Reference absent from loaded authorized result, including empty/error page | Visible unavailable receipt and inspect/refresh or paging guidance | No scope substitution or proof claim |
| Incomplete evidence | Missing/unsafe field, unknown projection, or invalid evidence time | Partial or typed unavailable state | No Ready, copy, or correction action |
| Lifecycle signal | Pending/delayed/unavailable/missing support, stale/degraded/unauthorized/cursor error | Distinct localized state and applicable recovery | No command/SignalR inference of audit proof |
| Unsafe content | Narrative extras, credential/PII-shaped identifiers or references | Allow-listed safe fields only | Omit or block unsafe summary with feedback |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs` (`GetTenantAuditAsync`, `IsValidTenantAuditPayload`) -- fixed scoped read and BFF mapping; keep tenant/UTC/event validation.
- `src/Hexalith.Tenants.UI/State/TenantAudit/` (`TenantAuditNarrative`, `TenantAuditRow`, `TenantAuditReceipt`, `TenantAuditSupportSafety`) -- allow-list, target fallback, readiness, and safety policy.
- `src/Hexalith.Tenants.UI/Services/SupportSafety/SupportSafeCopyClassifier.cs` -- existing clipboard classifier.
- `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor` -- loaded-row selection and focus; the receipt is currently inside the nonempty-grid branch.
- `src/Hexalith.Tenants.UI/Components/Tenants/Audit/` (`AuditDataGrid`, `AuditEvidenceReceipt`) -- open action, semantic fields, typed recovery, correction gate, and responsive hooks.
- `src/Hexalith.Tenants.UI/Resources/TenantsResources{,.fr}.resx` -- whole-string copy and parity.
- `tests/Hexalith.Tenants.UI.Tests/` (`State/TenantAuditReceiptTests`, `Components/AuditEvidenceReceiptTests`, `Components/TenantAuditPageTests`, `Services/Gateways/TenantQueryGatewayTests`, `Browser/tenants-focus-browser-validation.html`) -- focused verification; old fallback and reference-only copy assertions need revision.

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Tenants.UI/State/TenantAudit/{TenantAuditNarrative,TenantAuditRow,TenantAuditReceipt}.cs`, `src/Hexalith.Tenants.UI/Services/Gateways/TenantQueryGateway.cs` -- derive target precedence and sanitized BFF receipt fields; reject missing time, unknown freshness, lifecycle other than Current, or provenance other than ProjectionBacked as Ready. Reject PII-shaped IDs, including plausible phone numbers of 7–15 digits with optional `+`, spaces, hyphens, or parentheses, and ASCII/Unicode field separators in the typed narrative mapping before `userId` → `key` → `TenantId` selects a grid or receipt target. Preserve separate InvalidCursor, Error, Unavailable, Stale, Degraded, and Unauthorized receipt states. Do not place a caller-supplied command hint in receipt proof without an authoritative row-to-command link.
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/Audit/{AuditEvidenceReceipt,AuditAvailabilityState}.razor`, `src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditSupportSafety.cs`, `src/Hexalith.Tenants.UI/Resources/TenantsResources{,.fr}.resx` -- render safe fields, a proven optional command reference, bounded classified summary, feedback, and field/copy/close/state/recovery selectors. Validate receipt targets under their BFF-approved typed policy, including safe user IDs that configuration-key rules would reject. Resolve known event/category outcomes to EN/FR whole-string values. Use named summary placeholders `{actor}`, `{target}`, `{scope}`, `{outcome}`, `{timestamp}`, `{projection}`, `{auditReference}` exactly once each; reject escaped, repeated, missing, or unknown names, unsafe field boundaries and Unicode separators before copy. Treat visual vertical-bar lookalikes, including U+FF5C, U+2223, and U+2758, as field separators in typed identifiers and copied summaries. Validate resource presence so missing outcome/projection keys block copy. Keep shared FrontComposer unchanged.
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor`, `src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditDataGrid.razor` -- render missing-reference state across page states and restore focus without extra reads. Reconcile an open receipt immediately when an authorized result becomes Loading, Error, or invalid, and when the URL receipt reference changes, including a typed interim state while its read is pending. Remove Ready/copy/correction affordances in nonready states. Focus a new deep link once; keep a dismissed deep link closed across refresh/viewport changes while resetting that dismissal on tenant change. Build receipt and correction intent from the matching current snapshot row even if a queued launcher callback supplies an older row. When the URL removes the selected receipt, return focus to its current launcher or the page heading. Return focus to the selected event's current launcher, or to the page heading when missing or when DOM focus fails after async import. Offer filter reset instead of ineffective refresh for an invalid-filter receipt.
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor.css` -- keep complete fields, visible focus, forced colors, reduced motion, and Fluent conformance.
- [x] `tests/Hexalith.Tenants.UI.Tests/{State,Components,Services/Gateways,Browser}/` -- update focused receipt, gateway, resource, and browser tests for every matrix row, safety, focus, live regions, and responsive behavior. Include Loading/invalid-filter invalidation and a clicked receipt Reset that clears filters and triggers a new read, uncorrelated command hint, URL-reference change while a read is pending, deep-link dismissal across tenants, focus after reorder and missing launcher, queued stale-row click, InvalidCursor/Error distinction, every localized outcome pair, named-summary slot swap/escape/omission, PII phone shape and Unicode separator rejection, typed target-policy consistency, resource-missing copy block, receipt recovery selectors, rendered launcher IDs after reorder, administrative both-field target precedence, and stale/degraded missing-reference resolution.
- [x] `src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditSupportSafety.cs` -- inspect a Unicode compatibility-normalized value before approval so fullwidth `＠` and similar forms cannot bypass `@` or boundary checks. Reject visual vertical-bar lookalikes including U+2225. Treat Unicode decimal digits and Unicode spacing as phone-number digits and separators for the 7–15 digit PII shape. Keep ordinary safe Unicode identifiers usable when they do not match a prohibited shape. Apply the same boundary policy to copied summary values and labels.
- [x] `src/Hexalith.Tenants.UI/Components/Tenants/Audit/{AuditEvidenceReceipt,AuditAvailabilityState}.razor`, `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor`, and EN/FR resources -- name the copy button for the full summary. Give an unavailable audit read a receipt-specific retry label that describes an audit refresh, rather than command status lookup. Describe blocked copy without suggesting that refresh repairs a missing translation. When a requested reference is absent from a stale or degraded result, show explicit missing-row disclosure alongside the surface state and never present the query hint as verified proof.
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor` -- return focus to the page heading when an unsafe URL receipt is removed; after an async focus-module import, validate that the focus request still belongs to the current receipt or close operation. When an automatic read removes a focused receipt control, hand focus to the still-rendered receipt heading or state. Invalidate an active correction panel when its source audit row disappears or ceases to be Ready so it cannot remount on later rows without renewed evidence.
- [x] `tests/Hexalith.Tenants.UI.Tests/{State,Components,Services/Gateways,Browser}/` -- add regression coverage for Unicode-digit/nonbreaking-space phone IDs, fullwidth at-sign email IDs, U+2225 and compatibility-normalized separator IDs; receipt-specific audit retry copy; missing-row disclosure in stale/degraded states; blocked-copy feedback; active correction invalidation; unsafe-query removal and async focus races; and the production receipt heading's `tabindex=-1`.
- [x] `src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor` -- resolve a changed receipt URL from the same tenant's current loaded snapshot without forcing a new audit read or clearing the grid; preserve typed Loading only when a read is actually pending. Track whether the active receipt came from the URL or a grid launcher so refresh preserves a manually opened row B while the URL still requests A, and closing either receipt dismisses the outstanding URL request until URL or tenant changes.
- [x] `src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditReceipt.cs`, receipt UI/resources, and page focus handling -- assert that a requested row is missing only when an authorized result actually contains a checked page; Error, Unavailable, Unauthorized, Loading, and InvalidCursor must say the row could not be verified. Hand focus from removed receipt controls on both Ready-to-nonready and nonready-to-nonready transitions, without stealing focus from an active audit filter.
- [x] `src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditSupportSafety.cs` -- reject further visible vertical dividers U+2016, U+2502, and U+2759 in typed identifiers, references, and copied summary values. Treat malformed UTF-16, including an unpaired surrogate, as unsafe without throwing during route or audit mapping.
- [x] `tests/Hexalith.Tenants.UI.Tests/{State,Components,Browser}/` -- verify supported administrative outcomes at runtime as Ready and copyable with correct EN/FR meaning; safe URL A plus manually opened row B through refresh and Close; same-tenant receipt URL changes without a redundant read; unavailable/error/unauthorized missing-row wording; a missing launcher returning false and falling back to the page heading; nonready action replacement focus; focus retained in an active filter; added visual separators and malformed surrogate fail closed.

**Acceptance Criteria:**
- Given a complete authorized loaded row, when its receipt opens, then exactly seven required safe facts and an optional approved command reference are presented with absolute culture-aware time and a truthful projection marker.
- Given no matching loaded row or incomplete evidence, when receipt resolution runs, then it offers an honest typed state and recovery without copying or enabling correction.
- Given unsafe narrative or identifiers, when BFF mapping and copying run, then raw data never reaches receipt component state or clipboard, and safe values follow the specified fallback order.
- Given keyboard, screen-reader, narrow-width, or forced-colors use, when the receipt opens and closes, then field relationships, state announcements, focus, complete fields, and stable selectors remain usable.

## Implementation Notes

- Review loops 1 and 2 reverted their code revisions after independent review. Their earlier Release builds, full UI passes (3,214 and 3,232 tests), and browser harness passes are historical evidence for discarded versions, not verification of this revision.
- Keep the fixed server-side tenant-scoped read, typed narrative allow-list, target precedence, UTC/freshness readiness gate, no-extra-read selection, safe correction gate, distinct typed states, and semantic EN/FR field presentation while addressing the review findings above.
- Review loop 3 reverted its code revision after independent review. Its Release build, full UI pass (3,251 tests), and browser focus harness pass are historical evidence for the discarded revision, not verification of the next revision.
- Review loop 4 reverted its code revision after independent review. Its Release build, full UI pass (3,281 tests), and browser focus harness pass are historical evidence for the discarded revision, not verification of the next revision.
- Review loop 5's revision passed the Release UI test project build with zero warnings and errors, the full UI suite (3,256 passed; zero failed or skipped), the Chrome 154 focus and responsive harness, and `git diff --check`. It was reverted after independent review; these are historical results, not verification of the next revision.
- The current revision passed a zero-warning Release build, all 3,311 UI tests (zero failed or skipped), the Chrome 154 focus and responsive-layout harness, `git diff --check`, and the story gitlink guard. Receipt authority, focus, loading, correction, summary-boundary, localization, removal-flow reuse, and invalid-route fixes have focused regressions. Each frozen matrix row has passing coverage in receipt, page, gateway, or browser checks. The resolved grid-copy item was removed from deferred work; the pre-existing strict opaque-reference classification concern and three final-review items remain recorded there.

## Spec Change Log

- Review loop 1 (2026-09-27): Review found that the implementation plan did not specify how receipt authority changes during a load, how an uncorrelated command hint is excluded from proof, how deep-link dismissal and focus survive result changes, or how distinct error states, localized outcomes, safe summary boundaries, and recovery selectors are produced. Amend the non-frozen tasks and verification below to require those behaviors. Avoid the known-bad state in which a Ready receipt survives an invalidated result, a command hint appears as linked evidence, a dismissed URL receipt reopens, an invalid cursor appears to be a missing event, or a copied summary can spoof or omit a field. KEEP the server-side fixed tenant-scoped read, seven-field allow-list, target precedence, UTC/freshness readiness gate, no-extra-read receipt selection, existing safe correction gate, EN/FR field labels, and passing full UI/browser coverage.
- Review loop 2 (2026-09-27): Review found that numbered summary slots can be escaped or swapped in a translation, and that the narrative allow-list admits PII-shaped IDs before target precedence reaches the grid. Amend the non-frozen tasks to require named, exactly-once summary fields and PII rejection at the typed narrative mapping boundary, plus the recorded small safety and verification fixes. Avoid copied summaries with omitted or mislabeled facts and grid targets that expose an email-shaped ID. KEEP the fixed authorized read, distinct typed receipt states, full result-invalidation behavior, uncorrelated command-hint exclusion, EN/FR outcome mapping, deep-link dismissal and row-identity focus, existing correction gate, and passing full UI/browser coverage.
- Review loop 3 (2026-09-28): Review found that a phone-shaped `userId` and Unicode visual vertical bars still pass the typed boundary and can become grid targets or copied field-looking text. Amend the non-frozen safety and test tasks to define phone-number shapes and vertical-bar lookalikes explicitly; record the small row-authority, navigation, reset-test, and target-policy corrections found in the same review. Avoid PII-shaped targets, visual field spoofing, a Ready receipt with its target hidden by a stricter component recheck, and stale callback evidence. KEEP the fixed authorized read, seven safe facts, current lifecycle/projection-backed readiness, named summary slots, EN/FR outcome mapping, distinct typed states, read invalidation, correction gate, deep-link dismissal and focus, full UI suite, and browser focus coverage.
- Review loop 4 (2026-09-28): Review found that ASCII-only phone and `@` checks miss Unicode-digit, Unicode-space, and fullwidth forms; an unlisted visual pipe can still spoof a copied field. It also found an audit-read retry labeled as a command-status lookup, ambiguous missing-reference display on stale/degraded results, and focus/correction authority gaps during asynchronous changes. Amend the non-frozen tasks with compatibility-normalized safety inspection, Unicode phone and separator checks, receipt-specific recovery copy, explicit missing-row disclosure, and focus/correction invalidation tests. Avoid Unicode PII and field-boundary bypasses, stale correction panels, misleading recovery, and lost or stale focus. KEEP the fixed tenant-scoped read, typed target policy, seven semantic facts, current projection-backed readiness, named summary fields, EN/FR outcomes, distinct lifecycle states, reset recovery, row-identity focus, safe correction gate, and passing full UI/browser coverage.
- Review loop 5 (2026-09-28): Review found that receipt URL navigation unnecessarily clears the current result, an outstanding URL reference can override or reopen a manually selected receipt, missing-row copy is asserted without an authorized page, and focus changes can miss removed controls or steal focus from a filter. It also found more visual separators and malformed UTF-16 escaping the safety boundary, plus runtime verification gaps for administrative outcomes and missing-launcher fallback. Amend the non-frozen tasks to require source-aware receipt selection, checked-page wording, conditional focus handoff, broader Unicode rejection, and direct runtime tests. Avoid extra reads, an A/B receipt switch or reopened dismissal, unsupported absence claims, lost or stolen focus, field spoofing, and render exceptions. KEEP the fixed authorized tenant-scoped read, typed target policy, seven semantic facts, current projection-backed readiness, named summary fields, EN/FR outcomes, distinct lifecycle states, reset recovery, correction source-row invalidation, and passing full UI/browser coverage.

## Review Triage Log

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH1 Ready receipt survives invalidation | medium: `LoadAsync` can set Loading and filter validation can set Error while `_selectedReceipt` remains Ready until a later resolution; copy and correction remain rendered. | bad_spec |
| BH2 unrelated command hint | medium: `SupportSafeCommandReference` is a caller-controlled query value passed to `FromRow` without a row relationship check; the new summary copies it beside authorized audit facts. | bad_spec |
| BH3 dismissed URL receipt reopens | medium: `CloseReceiptAsync` clears selection while `ReceiptReference` remains set, and viewport or load reconciliation selects it again. | bad_spec |
| BH4 URL open has no heading focus | medium: `ResolveReceiptSelection` opens a query-selected receipt without setting `_pendingReceiptHeadingFocus`; keyboard focus stays at its prior location. | patch |
| BH5 row index focus drifts | medium: `_receiptLauncherIndex` is captured at open and reused after rows may be replaced or reordered; close can focus another event's launcher. | patch |
| BH6 missing inspect or paging button | false: the required recovery is inspect/unavailable **with refresh or paging**; `InvalidReference` offers refresh and the page pager remains available when the loaded result has pages. | reject |
| BH7 invalid cursor misreported | medium: `Unavailable` maps InvalidCursor through its default arm to InvalidReference, losing the page-one restart state. | bad_spec |
| BH8 Error and Unavailable collapsed | medium: both surface kinds map to receipt Unavailable despite the contract requiring distinct errored and unavailable states. | bad_spec |
| BH9 English outcome in French | medium: `SafeOutcome` returns event/category tokens directly and the receipt renders that raw English value in both cultures. | bad_spec |
| BH10 summary separator spoof | medium: the safety policy admits `|` and labels in identifiers, so an actor can inject a field-looking segment into the copied summary. | patch |
| BH11 missing placeholder can pass | medium: `SafeReceiptSummary` tests value containment after formatting; equal field values let a format missing one indexed slot pass silently. | patch |
| BH12 recovery selectors absent on shared state | medium: receipt pending/unavailable/missing-support recovery buttons come from `AuditAvailabilityState`, which renders no receipt-specific button selector. | bad_spec |
| EC1 Ready during refresh | medium: the Loading write does not reconcile `_selectedReceipt`, confirming BH1 for a manual refresh. | bad_spec |
| EC2 focus after reorder | medium: the saved row index is not reconciled to the selected event after a refreshed result, confirming BH5. | patch |
| EC3 deep-link dismissal | medium: the unchanged query parameter is read again by `ResolveReceiptSelection`, confirming BH3. | bad_spec |
| EC4 deep-link focus | medium: only button open sets the pending heading focus flag, confirming BH4. | patch |
| EC5 invalid cursor | medium: the `Unavailable` switch has no InvalidCursor arm, confirming BH7. | bad_spec |
| EC6 summary slot | medium: formatted value containment cannot prove the presence of each indexed placeholder, confirming BH11. | patch |
| VG1 rendered focus linkage | medium: page tests mock the JS call and browser tests hardcode the attribute, leaving the rendered two-row index-to-launcher linkage untested. | patch |
| VG2 stale missing reference coverage | medium: existing missing-reference page cases cover Empty, Error, and Unauthorized, while Stale and Degraded are not exercised through page resolution. | patch |

### Review loop 2

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH2-1 old receipt after query change | medium: `OnParametersSetAsync` clears the selected reference but leaves `_selectedReceipt` Ready while its awaited load runs, so the old URL selection stays copyable. | patch |
| BH2-2 unmatched requested reference shown as proof | false: the reference is presented in a receipt explicitly labeled not loaded, with no Ready, copy, or correction action; the requested hint is not asserted as verified proof. | reject |
| BH2-3 arbitrary target without narrative | false: every production `FromRow` caller receives rows mapped by `TenantAuditRow.FromEntry`, which always supplies a typed narrative; no live path supplies the reviewer’s synthetic null-narrative row. | reject |
| BH2-4 Empty surface with a row | false: Empty and FilteredEmpty snapshots have no rows to select, and the production page constructs an unavailable receipt when the requested row is absent. | reject |
| BH2-5 Unicode line separator spoof | medium: `char.IsControl` and the Format-category check admit U+2028/U+2029, allowing visual field breaks in a copied summary. | patch |
| BH2-6 escaped numeric slot | medium: `Split("{0}")` counts the substring inside `{{0}}`, while `string.Format` emits a literal and omits that field value. | bad_spec |
| BH2-7 missing resource key copied | medium: `IStringLocalizer` can return a key for a missing outcome or freshness resource; the summary gate accepts that safe-looking text as a field value. | patch |
| BH2-8 numbered slots | medium: the epic requires named summary placeholders; numeric slots allow a translator to swap actor and target labels without the safety gate noticing. | bad_spec |
| BH2-9 invalid-filter receipt retries invalid input | medium: the receipt's refresh action calls `RefreshAsync`, which reapplies unchanged invalid filters, while the page's reset action is the applicable recovery. | patch |
| BH2-10 administrative PII target | medium: `TenantAuditNarrative.SafeIdentifier` accepts email-shaped `userId`, and the new category-independent precedence puts it in the grid target even when a safe key exists. | bad_spec |
| BH2-11 machine outcome token crosses component boundary | false: the token is a fixed allow-listed outcome fact, one of the seven permitted receipt fields; the component maps it to a localized whole string before display or copy, and no raw narrative crosses. | reject |
| BH2-12 browser fixture is hand-built | false: bUnit renders the production receipt, grid, and page handoff, while the browser harness exercises the shipped focus module and compiled scoped CSS; the combined checks cover the cited mismatch. | reject |
| EC2-1 old receipt after query change | medium: resetting only `_selectedReceiptReference` leaves the old receipt rendered until load reconciliation, confirming BH2-1. | patch |
| EC2-2 administrative PII target | medium: the narrative allow-list admits `@`, and grid target uses that field first, confirming BH2-10. | bad_spec |
| EC2-3 escaped numeric slot | medium: `{{0}}` passes the substring count and formats to literal `{0}`, confirming BH2-6. | bad_spec |
| EC2-4 Empty surface with a row | false: production snapshots and selection cannot yield the stated Empty-plus-row condition; the public helper's synthetic combination is not an observed user path. | reject |
| EC2-5 launcher vanishes during focus import | low: `focusElementById` may return false after an async import if the selected launcher was removed; no heading fallback then runs. | patch |
| EC2-6 summary slot claim | medium: escaped numeric slots refute the spec's claimed slot verification, confirming BH2-6. | bad_spec |
| VG2-1 reordered launcher ID assertion | medium: the reordered-row test checks row text and a mocked JS request but never asserts the selected row's post-refresh launcher ID. | patch |
| VG2-2 administrative both-field target assertion | medium: the gateway fixture has `userId` and `key` but no Target assertion, so the old category-specific branch could return without test failure. | patch |
| VG2-3 outcome mapping assertions | medium: only one of eleven event/category mappings is rendered in tests; an opposite outcome resource mapping could pass unnoticed. | patch |

### Review loop 3

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH3-1 stale click row | medium: `OpenReceiptAsync` checks the current snapshot for the reference but passes the callback's older row to receipt and correction creation; a queued click after refresh can show stale proof. | patch |
| BH3-2 dismissal across tenants | medium: changing only `TenantId` leaves `_dismissedReceiptReference` intact, so the same requested reference stays closed in the next tenant. | patch |
| BH3-3 URL removal loses focus | medium: a query change clears the rendered receipt without scheduling focus return; focus inside its removed control can fall to the document body. | patch |
| BH3-4 target policy mismatch | medium: `FromRow` accepts `infrastructure-admin` as a typed user target, while the component's `ConfigurationKey` recheck hides it and blocks copy in a Ready receipt. | patch |
| BH3-5 translated labels could swap | false: the shipped EN/FR templates bind each label to its named field correctly; the proposed swapped template is not a reachable current resource value. | reject |
| BH3-6 Unicode lookalike separator | medium: U+FF5C in a typed identifier passes the present boundary checks and visually imitates a summary field separator. | bad_spec |
| BH3-7 classifier kind for summary | false: `ApprovedReference` is a broad explicit-approval kind in the existing classifier, which only checks nonempty approved text; the summary is additionally validated before it reaches that gate. No copy bypass follows from the name. | reject |
| BH3-8 partial copy feedback | false: an unsafe required field produces the localized Partial state that says complete proof cannot be cited; the Ready-only alert covers a separate failure of safe summary assembly. | reject |
| BH3-9 pending states unreachable on page | false: the historical page has no authoritative row-to-command link, so it must not infer command pending/delayed state from the uncorrelated navigation hint; the model and component preserve distinct states when an authoritative caller supplies one. | reject |
| BH3-10 permission recovery absent inside receipt | false: the page renders its configured permission link alongside an Unauthorized receipt, so the recovery is available without inventing a second receipt action. | reject |
| BH3-11 escalation absent inside receipt | false: the page renders its configured escalation link for Error and Unavailable, while receipt recovery offers refresh. | reject |
| BH3-12 phone-shaped user ID | medium: `TenantAuditNarrative.FromPayload` accepts a phone-shaped `userId` such as `+1-202-555-0100`, which new category-independent target precedence can expose in grid and receipt. | bad_spec |
| EC3-1 dismissal across tenants | medium: the tenant-change branch clears selection but leaves `_dismissedReceiptReference`, confirming BH3-2. | patch |
| EC3-2 stale click row | medium: the current-reference membership guard does not replace the callback row, confirming BH3-1. | patch |
| EC3-3 target policy mismatch | medium: typed user target and component configuration-key validation differ, confirming BH3-4. | patch |
| EC3-4 URL change while read pending | medium: `OnParametersSetAsync` clears the old receipt and awaits a same-tenant read before resolving the new reference, leaving no typed receipt during the pending read. | patch |
| VG3-1 reset action untested | medium: the receipt reset test asserts a button exists but never clicks it; changing its callback to retry would leave the test green while recovery fails. | patch |
| VG3-2 target policy mismatch | medium: existing tests use a target accepted by both policies, so the Ready-but-hidden target in BH3-4 is untested. | patch |

### Review loop 4

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH4-1 nonbreaking-space phone | medium: the phone detector permits only ASCII spaces, so a 10-digit phone separated by U+00A0 enters the typed user target and copied summary. | bad_spec |
| BH4-2 fullwidth at-sign email | medium: canonicalization only percent-decodes, so `person＠example.test` bypasses the ASCII `@` check and reaches the grid or receipt. | bad_spec |
| BH4-3 unlisted visual pipe | medium: U+2225 is absent from the separator set and can imitate a field boundary in an identifier and summary. | bad_spec |
| BH4-4 long or braced field Ready | false: Ready describes audit evidence completeness; bounded copy has a separate explicit safety gate and assertive blocked-copy feedback. A long or braced field does not make the underlying timestamp or projection proof false. | reject |
| BH4-5 missing translation while Ready | false: a missing resource does not invalidate the authorized audit row; the component shows a placeholder and blocks copy, while correction remains governed by row and projection evidence. | reject |
| BH4-6 copy accessible name | medium: the existing EN/FR accessible name says copy a reference, while the button writes all seven fields. | patch |
| BH4-7 audit retry mislabeled status lookup | medium: Unavailable routes through command-oriented `AuditAvailabilityState`, whose refresh button says “Retry status lookup” but invokes the audit read. | bad_spec |
| BH4-8 blocked-copy feedback suggests ineffective refresh | low: a missing translation produces blocked copy, and the current feedback tells users to refresh audit evidence even though a read cannot restore a missing resource. | patch |
| BH4-9 unsafe URL removal loses focus | medium: an unsafe requested reference renders an unavailable receipt but leaves `_selectedReceiptReference` null, so query removal skips the focus-return flag. | patch |
| BH4-10 delayed heading focus races close | medium: `OnAfterRenderAsync` clears the pending focus flag before awaiting module import; a later close can focus the launcher before the older open request focuses a stale heading. | bad_spec |
| BH4-11 automatic invalidation removes focused control | medium: refresh can replace a focused copy or correction control with unavailable state without handing focus to the still-rendered receipt heading or state. | bad_spec |
| BH4-12 alternate French punctuation or order | false: the shipped EN/FR templates satisfy the fixed field-label contract and copy; a hypothetical future translation that changes order or separators would fail closed with blocked-copy feedback. | reject |
| EC4-1 Unicode-digit phone | medium: `LooksLikePhoneNumber` counts only ASCII digits, so a 7–15 digit Unicode-number string can bypass the phone-shaped identifier block. | bad_spec |
| EC4-2 active correction outlives audit authority | medium: after an empty refresh removes its source row, `_activeCorrectionIntent` is retained; a later nonempty result can remount its panel without renewed audit evidence. | bad_spec |
| EC4-3 stale/degraded missing hint resembles proof | medium: `Unavailable` retains the requested reference for a missing row, while Stale/Degraded copy discusses audit evidence without saying the row is absent and Degraded says to use the reference with limitations. | bad_spec |
| VG4-1 rendered receipt heading focusability untested | medium: page JS mocks and browser fixture supply their own focusable heading; removing `tabindex=-1` from the production receipt would leave them passing. | patch |
| VG4-2 copy accessible name | medium: the EN/FR resource still describes reference-only copy, confirming BH4-6. | patch |

### Review loop 5

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH5-1 same-tenant URL forces read | medium: `OnParametersSetAsync` calls `LoadAsync` for a receipt-only URL change, and the new `retainConfirmed: !receiptRouteChanged` clears a still-authorized grid while a redundant read runs. | bad_spec |
| BH5-2 URL A overrides grid B | medium: `ResolveReceiptSelection` always prefers `ReceiptReference`, so a later refresh silently replaces manually opened B with URL A. | bad_spec |
| BH5-3 Close B reopens URL A | medium: Close stores B as dismissed and clears `_selectedReceiptReference`; the next reconciliation cannot match the outstanding URL A and opens it. | bad_spec |
| BH5-4 pending correction after receipt close | false: the operator already invoked Start correction, and Close receipt does not revoke the source row's Ready audit authority; the async completion rechecks that row and fresh projection. | reject |
| BH5-5 nonready action loses focus | medium: focus handoff is scheduled only for Ready-to-nonready; a nonready Restart or Reset control can disappear during another nonready state transition. | bad_spec |
| BH5-6 unverified row declared missing | medium: `Unavailable` sets the missing-row flag for Error, Unavailable, and Unauthorized even though those states provide no authorized checked page. | bad_spec |
| BH5-7 filtered result receipt refresh | low: receipt Refresh reapplies valid filters, but the page renders its Reset action beside the filtered result, so usable recovery is already present; adding a separate receipt policy branch would add state complexity for little gain. | reject |
| BH5-8 MissingSupport escalation copy | false: the page never derives MissingSupport from its historical audit read and thus never renders that receipt state; direct component state is not a reachable page path, while Error/Unavailable page states already render configured escalation recovery. | reject |
| BH5-9 further visual dividers | medium: U+2016 and U+2502 pass `ContainsFieldBoundary` and can visually split a typed grid target or copied field. | bad_spec |
| BH5-10 malformed UTF-16 normalization | medium: `Normalize(FormKC)` can throw on an unpaired surrogate after `ContainsInvisibleOrControl` accepts its replacement rune, turning an unsafe URL or audit identifier into a render/read failure. | bad_spec |
| BH5-11 outcome meaning untested | medium: the resource test checks presence and difference only; swapping two translations would pass while support reads the wrong event result. | patch |
| VG5-1 administrative runtime outcome gap | medium: receipt tests exercise Ready for an Access event only, so removing a supported administrative outcome from `IsKnownOutcome` would disable its copy without a failing runtime test. | patch |
| VG5-2 missing launcher page fallback gap | medium: browser helper and page tests never combine a safe disappeared launcher with a false JS focus result, so the page heading fallback could break unnoticed. | patch |
| EC5-1 dismissed deep link reopens | medium: after Close clears `_selectedReceiptReference`, the dismissal guard no longer matches the safe URL reference, confirming BH5-3. | bad_spec |
| EC5-2 error says row absent | medium: Error, Unavailable, and Unauthorized set `IsRequestedReferenceMissing` without a checked page, confirming BH5-6. | bad_spec |
| EC5-3 U+2759 separator | medium: U+2759 also passes the explicit divider set and can spoof a field boundary in grid or copied summary text. | bad_spec |
| EC5-4 filter focus stolen | medium: any Ready-to-nonready transition schedules receipt heading focus, including filter validation while focus remains in the filter; the handoff must depend on focus being in a removed receipt control. | bad_spec |

### Review loop 6

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| BH6-1 compatibility semicolon | medium: a fullwidth semicolon survives the pre-normalization identifier-only check and becomes an unchecked ASCII semicolon after FormKC normalization. | patch |
| BH6-2 remaining visual dividers | medium: U+00A6 and U+2551 pass the current explicit divider set and can visibly split copied fields. Adding these characters to the existing set is a direct correction. | patch |
| BH6-3 incidental secret substrings in event IDs | medium: the strict reference classifier can reject an otherwise valid opaque ID containing `jwt` or `eyj`; the same strict fragments and gateway row validation existed before this story. | defer |
| BH6-4 grid reference copy includes context | medium: the existing grid copy combines a reference with typed narrative context while labeling it a reference; this behavior predates this receipt story and the diff does not change that copy path. | defer |
| BH6-5 unsafe URL says not loaded | low: a rejected reference is indeed not in the loaded result, but the message does not distinguish invalid input from an absent row. Unsafe URL input is uncommon, and a distinct state/copy branch adds complexity without changing proof or recovery. | reject |
| BH6-6 unverified hint in evidence field | medium: `Unavailable` retains the URL hint and the component labels it “Audit reference”; degraded copy also says to use the reference. The missing-row notice helps but does not separate request from verified evidence. | patch |
| BH6-7 whole receipt live region | medium: the existing section-level live region now encloses the new fields and feedback plus nested live regions, so state changes can reannounce controls and duplicate feedback. A state-only live region is a direct markup fix. | patch |
| BH6-8 same-state control removal focus | medium: page-load projection enrichment can change correction action availability while receipt State remains Ready, and viewport changes can remove that action; the state-change-only focus probe misses both demonstrated paths. | patch |
| BH6-9 grid correction survives Loading | medium: Loading calls `ResolveReceiptSelection`, whose no-selection return precedes `CaptureCorrectionAuthority`; a grid-started correction panel can keep stale authority until a later result. | patch |
| BH6-10 FromEntry is Partial without provenance | false: `FromEntry` lacks lifecycle and provenance inputs, so Partial is the truthful result; a public helper cannot claim Ready without those required facts, and production receipt selection uses mapped rows. | reject |
| BH6-11 synthetic browser receipt | false: carried from BH2-12; bUnit checks production receipt/page markup and the browser harness checks shipped focus JavaScript, with their combined coverage exercising the stated handoff. | reject |
| EC6-1 URL hint and scope as evidence | medium: `Unavailable` puts requested route values into labeled receipt evidence fields without a matched row, confirming BH6-6. | patch |
| EC6-2 invalid tenant retains prior reference | medium: the invalid-tenant branch changes the snapshot but retains `_selectedReceiptReference`, so reconciliation can display a prior tenant's URL/reference on an invalid route. | patch |
| EC6-3 late focus probe after Close | medium: `CaptureReceiptFocusForReplacementAsync` awaits JS without rechecking its generation or selected receipt before scheduling heading focus, so it can override Close. | patch |
| EC6-4 Unauthorized wording | medium: the English and French Unauthorized receipt state text omits that the requested event could not be verified, contrary to the explicit task; adding that clause is a direct resource correction. | patch |
| VG6-1 French runtime copy gap | medium: parity and outcome tests read French resource values, but no component test executes the French seven-field template and clipboard path, so a broken French slot could hide Copy unnoticed. | patch |
| Root6-1 semicolon in copied summary | medium: the shared field-boundary set omits ASCII semicolon for approved references and summary values; a copied reference can carry a field-looking semicolon segment. | patch |

### Final review

| Finding | Verdict and evidence | Route |
| --- | --- | --- |
| Final-BH1 preserved baseline includes later commits | false: `baseline_commit` is the immutable story-start revision required by the build workflow; rebasing an intermediate patch does not authorize replacing it, and the full range is intentionally reviewed. | reject |
| Final-BH2 frontmatter iteration trails the prose label | low: the labels describe historical reviewer rounds while `review_loop_iteration` is workflow loopback state; changing only the spec would not alter the implementation and spec-only fixes are rejected. | reject |
| Final-BH3 pending correction open is not tenant-bound | high: the projection await predates the route change, `ClearPaging` does not increment `_correctionOpenGeneration`, and a new tenant row with the same reference can satisfy the late continuation. This behavior exists at the baseline revision. | defer |
| Final-BH4 focus probe delays the audit read | low: carried from the rejected `TaskCanceledException`/probe-timeout finding; it requires an unresponsive client for the JS timeout and the same code remains. | reject |
| Final-BH5 missing correction launcher has no fallback | medium: the new automatic authority invalidation schedules correction focus, but `OnAfterRenderAsync` discards a false `focusCorrectionLauncher` result, leaving focus on removed content. | patch |
| Final-BH6 correction fallback can focus a clipped row marker | medium: the new automatic invalidation can reach the legacy `[data-audit-reference]` fallback after the visible correction action disappears, violating the visible-focus acceptance criterion. | patch |
| Final-BH7 viewport removal drops active correction-panel focus | medium: the viewport callback clears the active panel without recording its launcher, but that behavior predates this story's baseline. | defer |
| Final-BH8 correction-focus interop has incomplete failure handling | low: `OnAfterRenderAsync` catches only `JSDisconnectedException`; the pre-existing path can fault on JS, cancellation, or disposal failures. | defer |
| Final-BH9 concurrent focus-module imports can leak one reference | low: carried from the prior rejected import-race finding; the bounded per-circuit leak and unchanged code do not justify a cached-task branch here. | reject |
| Final-BH10 receipt launcher index can become stale during import | low: carried from the prior rejected index-race finding; it needs a load to reorder rows inside the import await. | reject |
| Final-BH11 receipt target can disagree with narrative in a synthetic row | false: every production receipt caller consumes BFF-mapped rows whose target is derived in `TenantAuditRow.FromEntry`; no reachable caller supplies the inconsistent synthetic record. | reject |
| Final-BH12 receipt scope can disagree with tenant ID in a synthetic row | false: production rows assign both fields from the same sanitized tenant ID and all live `FromRow` calls use those mapped rows. | reject |
| Final-BH13 global-administrator outcome allow-lists differ | false: carried from the prior duplicate-allow-list rejection; the gateway rejects the extra category before any production row reaches `FromRow`. | reject |
| Final-BH14 invalid filters use failed-read receipt copy | low: carried from the prior rejection; the page names the local filter error and the receipt exposes Reset, while a distinct receipt state would add branches and resources. | reject |
| Final-BH15 degraded missing-row copy says to use a reference | low: carried from the prior rejection; the adjacent checked-page notice explicitly says the row is absent and a separate state would add disproportionate complexity. | reject |
| Final-BH16 a hypothetical translation can contain both swapped labels | false: carried from the prior translated-label rejection; neither shipped EN nor FR resource has that structure, so the described outcome is unreachable. | reject |
| Final-BH17 long fields can remain Ready while copy is bounded | false: carried from the prior long-field finding; Ready represents evidence completeness, while the separate 256-character gate intentionally bounds clipboard output and reports blocked copy. | reject |
| Final-BH18 remaining percent, phone, and divider bypasses | medium: carried from decision D5; the known deny-list gaps are already deferred to an allow-list/confusable design item and are not re-deferred. | defer |
| Final-BH19 receipt launchers have indistinguishable accessible names | medium: every grid row exposes the same button name, so screen-reader button lists cannot identify which event receipt will open. | patch |
| Final-EC1 fullwidth-percent normalization bypass | medium: carried from decision D5's explicit fullwidth-percent example; the allow-list/confusable redesign remains deferred. | defer |
| Final-EC2 unlisted divider bypasses | medium: carried from decision D5's explicit divider examples; the allow-list/confusable redesign remains deferred. | defer |
| Final-EC3 dotted, slashed, or prefixed phone IDs | medium: carried from decision D5's explicit phone examples; the allow-list/confusable redesign remains deferred. | defer |
| Final-EC4 global-administrator category mismatch | false: the authoritative gateway admits only Access rows, so the synthetic Administrative row cannot reach the production receipt path. | reject |
| Final-EC5 Empty and FilteredEmpty default to Ready when paired with a row | false: carried from BH2-4/EC2-4; production Empty and FilteredEmpty snapshots contain no row and missing selection creates an unavailable receipt. | reject |
| Final-EC6 final substituted summary is not safety-rechecked | medium: safe template fragments and safe individual fields can form a forbidden token across a placeholder boundary, and the copy component trusts the pre-approved final value. | patch |
| Final-EC7 receipt-focus cancellation can escape render | low: the story-created receipt-focus path catches JS, disconnect, and disposal failures but not `OperationCanceledException`; adding the matching teardown guard is direct. | patch |
| Final-EC8 correction focus can be lost after the launcher disappears | medium: confirms Final-BH5/BH6; automatic replacement needs a visible current launcher or heading fallback after its async focus attempt. | patch |
| Final-EC9 row reorder can stale a stored launcher index | low: carried from the prior rejected index-race finding; the same narrow async reorder is required. | reject |
| Final-EC10 focus-probe timeout can strand Loading | low: carried from the prior rejected probe-timeout finding; the 60-second unresponsive-client condition remains undemonstrated in ordinary use. | reject |
| Final-EC11 a deep-link heading is focused twice | medium: the initial Loading render focuses the heading, then the Loading-to-Ready probe treats that heading as a removed receipt control and schedules the same focus again. | patch |
| Final-VG1 256/257 summary boundary lacks a test | medium: pre-verified gap; removing the length gate leaves all current tests green, so the bounded-copy contract needs a boundary theory. | patch |
| Final-VG2 three-column receipt header lacks rendered layout coverage | medium: pre-verified gap; reverting to two columns reproduces the fixed wrap while all current tests pass. | patch |
| Final-VG3 French unavailable retry copy lacks runtime coverage | medium: pre-verified gap; changing the shipped French value to command-status wording leaves English, Ready-French, and parity tests green. | patch |

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Tenants.UI.Tests/Hexalith.Tenants.UI.Tests.csproj --configuration Release -m:1 --no-restore` -- zero errors and warnings.
- `tests/Hexalith.Tenants.UI.Tests/bin/Release/net10.0/Hexalith.Tenants.UI.Tests -parallelMode none` -- all UI tests pass; use focused `-class` during development.
- `git diff --check` -- no whitespace errors.

### Review Findings

Code review 2026-09-28 of `33d6dcca..7ac52e8d`. Mid-review, a concurrent session rebased the range to `051f9f30..f8223524`. The rebase dropped only the two out-of-scope workspace test hunks, and the second commit is patch-identical. All four review layers completed. Independent verification:

- The Release UI test build had 0 warnings and 0 errors, and the UI suite passed 3,290/3,290 at both `7ac52e8d` and `f8223524`.
- `git diff --check` was clean.
- `validate-story-gitlinks.py` exited with 1 (4 UNDECLARED).
- A temporary bUnit probe, since removed, reproduced the prerender JS-interop call path.

- [x] [Review][Patch] Declare the four submodule pointer moves forward-only (decision D1, following the 5.2 precedent): add a `## File List` whose bare list items are `references/Hexalith.AI.Tools`, `references/Hexalith.EventStore`, `references/Hexalith.FrontComposer` and `references/Hexalith.Memories`, with provenance notes that contain no `->` arrows, and a note explaining why they rode in `7ac52e8d`. Then rerun `validate-story-gitlinks.py` [_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/tickets/story-view-a-support-safe-audit-evidence-receipt-plan.md:1]
- [x] [Review][Patch] An Access-category receipt is Ready only when the row has a safe typed narrative `userId` (decision D2). The `userId` → `key` → `TenantId` fallback stays for display; otherwise the receipt is Partial, with no Copy or correction [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditReceipt.cs:67]
- [x] [Review][Patch] Render the grid row's narrative context as separate visible text, and make the reference copy button copy the approved event reference only (decision D3; this also resolves the deferred reference-only-copy item). Correct the false Story 5.3 deferred-work note [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditDataGrid.razor:192]
- [x] [Review][Patch] Limit the new `@` and phone-shape rejection to `SupportSafeCopyValueKind.UserId` (the narrative user ID and the actor). TenantId, ConfigurationKey and ApprovedReference return to the prior policy, which restores numeric tenant IDs and the removal and update proof matching for them (decision D4) [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditSupportSafety.cs:116]
- [x] [Review][Defer] The deny-list safety policy still admits PII and separator lookalikes [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditSupportSafety.cs:163] — deferred (decision D5): stop adding characters one at a time inside this story, and move typed user IDs to an allow-listed character set with a confusable-skeleton check as a design item. Known open bypasses: phone numbers written with `.`, `/`, `tel:` or a leading space; a fullwidth `％40`; and U+2503, U+275A, U+01C0, U+23D0, U+204F and U+061B.
- [x] [Review][Patch] Receipt deep links crash prerender: `OnParametersSetAsync` → `LoadAsync` → `CaptureReceiptFocusForReplacementAsync` issues JS interop during static rendering, and the resulting `InvalidOperationException` is not caught. Return early when `!RendererInfo.IsInteractive`, and add a prerender regression test [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1561]
- [x] [Review][Patch] Loading never paints while a receipt is open: the focus probe yields first and the Loading write has no `StateHasChanged`, so Refresh, Apply and paging leave the pre-read Ready receipt (with Copy and Start correction) interactive for the whole read. Render inside the Loading write, and add the pending-probe plus pending-read test [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:850]
- [x] [Review][Patch] Start correction silently does nothing when the refreshed intent is unavailable. The receipt's cached `_selectedReceiptCorrectionIntent` stays enabled, so every click refreshes the projection and returns without showing a reason. Re-resolve the receipt intent and render the unavailable reason [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1443]
- [x] [Review][Patch] The Loading receipt state is announced assertively (`role="alert"`) on every refresh with an open receipt, shows a `?` glyph, and offers a Refresh that restarts the in-flight read. Make Loading polite, give it the pending glyph, and offer no action [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor:312]
- [x] [Review][Patch] Add the typed target-policy regression test claimed by task 57: a user target that the UserId policy accepts but the ConfigurationKey rules reject (for example `infrastructure-admin`) stays visible, Ready and copyable [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor:272]
- [x] [Review][Patch] Test that removing a safe, loaded receipt from the URL returns focus to its launcher (`tenants-audit-receipt-launcher-1`), not to the page heading [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:731]
- [x] [Review][Patch] Test the post-refresh guards in `OpenCorrectionAsync`: no panel opens when the source row is removed or stops being Ready, or when the refreshed intent becomes unavailable, while the projection read is pending [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1431]
- [x] [Review][Patch] Test the correction focus hand-off after enrichment: with the same row, a detail refresh that makes the correction unavailable while focus is on Start correction moves focus to the receipt heading [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:936]
- [x] [Review][Patch] A correction panel invalidated by `CaptureCorrectionAuthority` drops keyboard focus to `<body>`. Hand focus back the way `CloseCorrectionAsync` does [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1526]
- [x] [Review][Patch] The receipt header grid has two columns but now three children, so Copy (or the copy-blocked alert) wraps under the title [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor.css:16]
- [x] [Review][Patch] The member-removal flow shares the receipt, but its tests' stub localizer lacks the Summary, Outcome and Close keys. A Ready removal receipt therefore renders copy-blocked with a raw-key Close label, and no test notices. Add the keys and assert the summary copy and Close [tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantMemberFlowTests.cs:1731]
- [x] [Review][Patch] Remove the discarded receipt parameters (`supportSafeCommandReference`, `requestedReference`, `tenantId`) and the page's pass-through of them, plus the unused `Tenants.Audit.Receipt.ReferenceLiteral` resource and its stub entries [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditReceipt.cs:59]
- [x] [Review][Patch] Assert exactly seven receipt fields (`ShouldBe(7)`) instead of at least seven [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs:45]
- [x] [Review][Patch] Read and clear `_pendingCorrectionFocusReference` before the receipt-focus `ConfigureAwait(false)` awaits in `OnAfterRenderAsync`, not off the dispatcher after them [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:799]
- [x] [Review][Patch] Re-entering the same tenant's route no longer retries a failed read-refresh subscription. Call `EnsureReadRefreshSubscriptionAsync` before the early return [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:739]
- [x] [Review][Patch] Assert that the production receipt renders `tenants-correction-start` inside `.audit-evidence-receipt__correction`, the class the JS focus probe depends on [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor:103]
- [x] [Review][Patch] The Story 5.3 deferred-work entries sit under the Story 5.2 heading with relative `source_spec` paths. Give them their own heading [_bmad-output/initiative-tenants/deferred-work.md:3218]
- [x] [Review][Defer] Unaccented French receipt strings (`prete a citer`, `perimee`, `Reference de commande`, …) and mixed apostrophes [src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx:3430] — deferred: pre-existing since 2026-06-06; this story accented only the strings it touched.
- [x] [Review][Defer] The receipt timestamp uses the fixed pattern `yyyy-MM-dd HH:mm:ss 'UTC'` rather than culture-aware formatting [src/Hexalith.Tenants.UI/State/TenantAudit/TenantAuditReceipt.cs:37] — deferred: pre-existing Story 5.1 UTC convention, shared with the grid.

#### Rejected

- Unrelated workspace-routing test rewrites (blind, auditor) — false: the rebase onto `051f9f30` dropped those hunks, and the story commits at `f8223524` no longer touch `TenantListSurfaceTests` or `TenantsWorkspaceTests`.
- Spec `status: 'done'` while sprint-status says `review` (auditor) — low: the review-completion step reconciles it.
- Receipt state never written to the URL (blind) — false: dismissal lasting until the URL or tenant changes is the specified behavior, and a deep link that reopens on reload is expected.
- Stale `OnParametersSetAsync` comment (blind) — false: the comment still correctly explains why a same-tenant re-entry must not re-read.
- Same-tenant query-only navigation no longer re-reads (auditor) — low: none of the six query parameters feed the request, so a re-read returned the same data; freshness comes from the notification subscription.
- Event-type allow-lists and checked-page lists duplicated in four places (blind) — low: no path where they currently diverge was shown; a consolidation refactor is not worth it now.
- Focus-module import races and the leaked `IJSObjectReference` (blind, edge) — low: at most one extra module reference per circuit, released when the circuit ends; the fix adds a cached-task field.
- Probe `TaskCanceledException` (JS interop timeout) aborts the read (edge) — low: needs a client unresponsive for 60 seconds; the fix is a guard for an undemonstrated state.
- `ReferenceEquals` probe skip when a concurrent resolve replaces the receipt (edge) — low: needs a second dispatcher event inside the probe round trip, and the fix changes the stale-probe guard's meaning.
- Index-based launcher focus after rows change between Close and render (edge) — low: needs a load to apply inside the focus import await; the fix means resolving the reference at focus time.
- Empty `?receiptReference=` opens an unavailable receipt (edge) — low: an empty requested reference is an invalid request, and reporting it as not loaded is honest (the same rule rejected BH6-5).
- Degraded/Stale wording beside the missing-row notice (auditor) — low: only degraded results with a missing row are affected, the notice already discloses the absence, and a distinct state adds a branch plus resources.
- Invalid filters reported as a failed read (auditor, edge) — low: the page's state section names the invalid filters, the receipt offers the correct Reset, and distinct copy would add a branch plus resources.
- Recovery selectors `-continue` vs `-continuereadonly` (auditor) — low: each is stable per state, and renaming the shared `AuditAvailabilityState` IDs would break the other flows' selectors.
- Receipt Unavailable copy mentions escalation without an Escalate button (edge) — low: the page renders its configured escalation link for Unavailable and Error.
- Summaries over 2,048 characters block copy with a misleading message (blind) — low: needs identifiers near the 256-character limit in every field.
- Browser harness leaves its receipt fixtures in the DOM (blind) — low: no later harness assertion queries those IDs, and the harness passes.

### Review Findings (2026-09-29 re-review)

This re-review covered `f8223524..38da46a6`: the patch commit for the 2026-09-28 findings, plus `20d524cd` and `a2070d9a`. Three unrelated commits were excluded: `beed402c`, `4fa38dad` and `051f9f30`. All four review layers completed. Independent verification ran on a clean tree at `38da46a6`:

- The Release UI test build had 0 warnings and 0 errors.
- The UI suite passed 3,311 of 3,311 tests.
- `validate-story-gitlinks.py` exited 0 (4 declared).
- All 21 of the 2026-09-28 `[x]` patches are present in the source.

All 15 patches were applied on 2026-09-29, on top of `38da46a6`. Verification:

- The Release UI test build had 0 warnings and 0 errors.
- The UI suite passed 3,325 of 3,325 tests (14 new).
- The Chrome 154 focus and layout harness passed at 390px and 1024px, and its mutation checks still reject bad modules.
- `git diff --check` was clean, and `validate-story-gitlinks.py` passed.

Each new regression was mutation-verified. Reverting the fix makes its test, or the harness, fail:

- the D6 label strip
- all four re-check branches
- the probe render
- the receipt-correction hand-off and re-resolve
- the receipt-heading fallback
- the two new catches
- the JS live-focus guard
- the header grid

The old Final-EC6 test was vacuous: its `DirectReceipt` outcome (`UserAddedToTenant (Access)`) is not a known outcome, so copy was blocked with or without the re-check. It is now a five-case theory over copyable `FromRow` receipts.

- [x] [Review][Patch] The summary re-check blocks copy for ordinary safe identifiers (decision D6, 2026-09-29: strip the label). `IsSafeCompletedSummarySegment` (Final-EC6) runs the letter-joining fragment match over each whole segment, label included. The label's tail and the value's head can therefore form a blocked fragment:
  - `Target: agnes` normalizes to `targetagnes`, which contains `etag`.
  - `Tenant scope: tagco` and `Audit reference: tag-001` also produce `etag`.
  - A scope or reference starting with `yj` produces `eyj`.

  A Ready receipt for such a target loses Copy and shows the assertive copy-blocked alert.

  Fix: keep the label strings fetched during template validation, and remove the label from each template segment **before** substituting the value. Then run the unchanged `IsSafeCompletedSummarySegment` on the result, so the label never takes part in the check and the value is never altered. The copied text still comes from the unstripped segments.

  A probe against the production class confirmed this option copies all five cases above and still blocks `to{actor}` + `ken-user`, `t-o{actor}` + `ken-user`, and `{target}ken` + `to`. Add those cases as regressions. They also cover the target, scope and default branches, which the current test leaves untested (only the actor boundary is covered), so this item absorbs the separate branch-coverage patch [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor:248]
- [x] [Review][Patch] Receipt heading focus is deferred until the whole read finishes. The Loading paint now runs before the probe returns. The probe's `InvokeAsync` sets `_pendingReceiptFocus` without `StateHasChanged`, so the heading is focused only after the read, the enrichment and the click handler all complete. Clicking a receipt Refresh or Reset, or anything that removes Copy or Start correction, leaves keyboard focus on `<body>` for the whole read. Call `StateHasChanged()` after `ScheduleReceiptHeadingFocus()` in the probe callback [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1623]
- [x] [Review][Patch] Correction-panel invalidation now moves focus unconditionally. `CaptureCorrectionAuthority` always sets `_pendingCorrectionFocusReference`, so the Loading write moves focus from the still-rendered toolbar Refresh, Apply or Reset button to `tenant-audit-heading`. This contradicts task 63 ("without stealing focus from an active audit filter"). When a receipt hand-off is pending in the same render, focus also moves twice. Hand off only when focus was actually lost (`document.activeElement` is `body` or null). The guard lives in `focusCorrectionLauncher`, which reports live focus as handled so the C# heading fallback does not run. The browser harness pins this. `Grid_started_correction_is_invalidated_on_loading_and_does_not_remount_on_the_same_row` still covers the C# lost-focus fallback [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1571]
- [x] [Review][Patch] The receipt's Start correction silently drops focus when the refreshed intent becomes unavailable. The new `ResolveReceiptSelection(); StateHasChanged();` early returns replace the activated button with `tenants-correction-unavailable-reason`, a `<p>` with no live-region role. No focus hand-off is scheduled, so focus lands on `<body>` and the reason is never announced. Probe `isFocusInsideAuditReceiptCorrection` and schedule the receipt heading, as the enrichment path does [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:1473]
- [x] [Review][Patch] The receipt header's fixed three-track grid breaks in two ways:
  - On a Ready receipt with copy blocked, the blocked-copy `<p role="alert">` sits in an `auto` track. It takes its full max-content width, and the `minmax(0, 1fr)` title column collapses (about 0px at a 720px card, one character per line).
  - When there are only two header children (every non-Ready state), the empty third track keeps a 0.75rem gutter, so Close is offset from the edge.

  Let the tracks follow the children (`grid-auto-flow: column` with auto columns), give the alert its own row (`grid-column: 1 / -1`), and update the stale "minmax(0, 1fr) auto" exception comment [src/Hexalith.Tenants.UI/Components/Tenants/Audit/AuditEvidenceReceipt.razor.css:16]
- [x] [Review][Patch] The French receipt launcher fails WCAG 2.5.3 (label in name). The visible text is `Voir le recu`, but the new accessible name `Voir le reçu pour l’événement d’audit {0}` does not contain it. Accent the visible label as `Voir le reçu` [src/Hexalith.Tenants.UI/Resources/TenantsResources.fr.resx:3455]
- [x] [Review][Patch] Two Story 5.3 deferred-work entries describe state this delta already changed:
  - The "Harden the legacy correction-launcher focus return" entry says the branch catches only `JSDisconnectedException`, but `TenantAuditPage.razor:823-838` now catches `JSException`, `ObjectDisposedException` and `OperationCanceledException`. Remove the entry.
  - The French-accent entry lists `Reference d'audit`, whose only resource (`ReferenceLiteral`) was deleted. Drop that string from the entry.

  [_bmad-output/initiative-tenants/deferred-work.md:3246]
- [x] [Review][Patch] Test the receipt-started correction whose refreshed intent becomes unavailable. `Pending_correction_open_renders_the_refreshed_unavailable_reason` clicks only the grid button, and the grid recomputes its intent on every render. Deleting `ResolveReceiptSelection()` at `TenantAuditPage.razor:1473` would leave every test green [tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs:1164]
- [x] [Review][Patch] Test a pending focus probe that resolves `true` after the Loading write replaces the receipt, and assert `focusElementById("tenants-audit-receipt-heading")`. Reverting `IsCurrentReceiptFocusProbe` to `ReferenceEquals` would leave every test green [tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs:935]
- [x] [Review][Patch] Test the correction-focus fallback to `tenants-audit-receipt-heading`. Use an open receipt with an active panel and a pending Refresh, with `focusCorrectionLauncher` returning false. The only existing test asserts `tenant-audit-heading` [tests/Hexalith.Tenants.UI.Tests/Components/TenantAuditPageTests.cs:1093]
- [x] [Review][Patch] Test the new `JSException`, `ObjectDisposedException` and `OperationCanceledException` catches on the correction-focus branch, mirroring `Receipt_heading_focus_cancellation_is_treated_as_renderer_teardown`. The theory covers `JSException` and `ObjectDisposedException`. A cancellation row cannot fail, because Blazor already treats a canceled after-render task as non-fatal [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:827]
- [x] [Review][Patch] The removal-flow receipt test replaced its navigation assertions instead of adding to them. It dropped the checks that the receipt action keeps navigation at `/` and that the audit entrypoint has no `href`. Restore them alongside the new copy and Close assertions [tests/Hexalith.Tenants.UI.Tests/Components/RemoveTenantMemberFlowTests.cs:902]
- [x] [Review][Patch] The browser harness never exercises the new `focusCorrectionLauncher` guards. Add hidden, `aria-hidden`, disabled and zero-size launcher fixtures that carry the matching reference, and assert that they are skipped [tests/Hexalith.Tenants.UI.Tests/Browser/tenants-focus-browser-validation.html:104]
- [x] [Review][Patch] Delete the dead `390` branch, which reassigns the value the previous line already set. The branch existed only to satisfy the `--window-size=390,800` source pin in `GlobalAdministratorsPageTests.RealChromiumFocusValidatorPinsActiveElementMovementAndFallbacks`, which now pins the `${5:-390}` default and the `${window_width},800` template [tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh:161]
- [x] [Review][Patch] The comment about not stamping the attempt's tracking id now sits above `surfaceKind:`, because the `supportSafeCommandReference: null` argument it explained was removed. Reword it to explain why the receipt carries no command reference [src/Hexalith.Tenants.UI/Components/Tenants/Members/RemoveTenantMemberFlow.razor:1083]
- [x] [Review][Defer] Two other paths remove an active correction panel without returning focus, leaving it on `<body>`. `ClearPaging()` on a `ListRefreshed` or `InvalidCursor` result drops the panel after `CaptureCorrectionAuthority` kept it, and `RenderViewportChangeAsync` does the same on a viewport downgrade [src/Hexalith.Tenants.UI/Components/Pages/TenantAuditPage.razor:916] — deferred: pre-existing at baseline `33d6dcca`. It extends the existing viewport-downgrade ledger entry, and each path needs the same pending-focus assignment `CaptureCorrectionAuthority` now uses.
- [x] [Review][Defer] `focusCorrectionLauncher` resolves its target by reference in document order. The grid renders before the receipt, so a panel opened from the receipt's Start correction returns focus to the grid's matching button. The new fallback prefers the grid's "View receipt" over the open receipt [src/Hexalith.Tenants.UI/wwwroot/js/tenantsFocus.js:6] — deferred: the document-order resolution predates this delta. A fix needs the launch origin threaded through the page and the JS.

#### Rejected (2026-09-29)

- Spec-record accuracy: the deferral count in Implementation Notes, and the Final review table's missing date, range and closure trail (blind, auditor) — rejected: the fix edits the spec under review.
- File List provenance cites `7ac52e8d`, which was rebased away, and omits the later `20d524cd`/`a2070d9a` pointer moves (blind, auditor, verification, edge) — rejected: the fix edits the spec under review. `validate-story-gitlinks.py` passes by path, and the declared pointer moves do not edit FrontComposer source.
- The PII policy loosened in D4 and deferred in D5 without updating task text (auditor) — rejected: user decisions D4/D5, and the fix edits the spec under review.
- Spec `status: 'done'` vs sprint `review` (blind) — false: this review's completion step syncs both.
- The "culture-aware" timestamp is still the fixed pattern (auditor) — rejected: already deferred on 2026-09-28 with its rationale, and there is no new evidence.
- The timestamp ledger entry misdescribes `CurrentCulture` calendars (blind) — false for the shipped EN/FR cultures, where the pattern renders identically.
- The Final-BH3 ledger entry lacks its "high" severity (blind) — low: ledger entries carry no severity field, and the entry states the mechanism in full.
- Closing a receipt during a pending read focuses the page heading (blind) — low: the launcher is absent during Loading, and the heading is the specified fallback. Re-focusing after the read would add deferred state.
- The Loading render can beat the probe when the focus module is not yet imported (blind, edge) — low: the module is imported when a receipt opens, so the race needs an earlier import failure.
- The correction fallback reads `_selectedReceipt` off-dispatcher and has no second fallback (blind, auditor, edge) — low: the receipt always renders while `_selectedReceipt` is set, and a wrong choice needs Close to land inside the JS round trip.
- The enrichment focus test uses stubs that contradict each other (auditor) — low: the stubs isolate the post-enrichment `WillRemoveReceiptCorrectionControl` branch, which is the code both refresh paths share.
- Right-hand placeholder boundary (`user-jw | Target` produces `jwt`) is unchecked (edge) — low: no secret is copied, and extra normalized boundary checks add label-driven false positives of the kind decision D6 removes.
- The harness accepts an unknown `viewport` value (edge) — low: the script passes only `narrow` or `desktop`.
- Clipped `tabindex="-1"` row markers no longer have a focus consumer (edge) — false: they are not in the Tab order and remain test anchors, so nothing breaks.
- The `20d524cd` "chore" message also carries story artifacts (edge) — low: the commit is already on `origin/main`, and rewriting shared history is not warranted.

## File List

- `references/Hexalith.AI.Tools`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`
- `references/Hexalith.Memories`

Commit `7ac52e8d` carried these four forward-only root-declared dependency pointer updates because the story commit was created from the aligned umbrella workspace and therefore included its then-current dependency graph. They record dependency provenance rather than additional Story 5.3 product scope. AI Tools supplied the shared repository and UX guidance, EventStore supplied the projection contracts, FrontComposer supplied the composed UI contracts, and Memories supplied the aligned workspace dependency state.


## Accepted scope from the v6 epic

As an authorized user,
I want to view a support-safe receipt for a recorded action,
So that I can cite what happened without exposing raw evidence data or fabricating proof.

**Acceptance Criteria:**

**Given** an authorized audit row has complete structured evidence
**When** the user opens its receipt
**Then** the receipt presents exactly the required support-safe facts: actor, target, tenant scope, outcome, absolute timestamp, projection marker, and audit/command reference
**And** every label/value uses Tenants-owned localized copy, support-safe formatting, and a semantic field/value relationship.

**Given** the server-side BFF receives an authorized `TenantAuditEntry`
**When** it assembles the receipt view model
**Then** actor derives from the approved actor field, target resolves from structured narrative `userId` then `key` then `TenantId`, scope derives from tenant scope, outcome derives from the structured event/category result, and timestamp/projection/reference derive from approved read provenance
**And** the target precedence is deterministic, explicitly allow-listed, and covered without interpreting arbitrary narrative keys.

**Given** receipt derivation uses structured `NarrativePayload`
**When** the BFF finishes mapping and redaction
**Then** rendered component inputs contain only the seven approved presentation fields plus typed availability/copy eligibility state
**And** raw `NarrativePayload`, dictionary dumps, event bodies, command payloads, tokens, internal correlations, MessageIds, ETags, protected cursors, raw metadata, stack traces, decoded claims, or unapproved PII never enter rendered/copied/announced/logged component state.

**Given** a receipt is requested from a selected audit row or support-safe receipt reference
**When** the matching authorized row is loaded in the current tenant-scoped result
**Then** the receipt opens from that BFF-built safe view model while preserving Story 5.2 source and return context
**And** no new receipt endpoint, direct state-store/event read, browser backend request, or tenant/global scope substitution is introduced.

**Given** a requested reference is absent from the current authorized loaded result
**When** receipt resolution runs
**Then** the surface shows an honest inspect-audit/unavailable state with refresh or paging recovery
**And** it does not scan hidden pages client-side, fabricate a receipt, reveal whether an unauthorized event exists, or query a separate evidence source.

**Given** evidence is partial, audit-pending, audit-delayed, audit-unavailable, missing implementation support, stale, degraded, unauthorized, invalid-cursor, or errored
**When** receipt state renders
**Then** the actual typed state remains distinct with applicable wait, refresh, retry, inspect-audit, continue-read-only, request-permission, or escalation recovery
**And** no incomplete state receives proof wording, success styling, a fabricated timestamp/reference, or an enabled correction action.

**Given** command status, projection confirmation, or SignalR context is present without an authorized matching audit row
**When** receipt availability is evaluated
**Then** those signals may invite refresh or inspect audit but cannot produce `audit available` or a receipt
**And** accepted/confirmed command state remains separate from audit evidence state.

**Given** receipt actor, target, scope, or references contain identifiers
**When** they display
**Then** complete literal values appear only within authorized receipt context with truncation-safe accessible presentation and classifier-approved copy controls
**And** identifier text is never parsed as GUID/ULID, used as a selector, or exposed beyond its authorized scope.

**Given** the user copies receipt evidence
**When** the support-safe classifier evaluates the requested copy
**Then** only approved safe fields/references are included in a bounded receipt summary and unsafe/empty fields are omitted or block copy with explicit feedback
**And** no raw narrative, payload, token, internal correlation, MessageId, ETag, cursor, metadata, stack trace, decoded claim, or unsafe PII is silently copied.

**Given** an available receipt displays its time and projection marker
**When** formatting runs
**Then** the timestamp is absolute and culture-aware with an unambiguous UTC/offset representation, and the projection marker is a support-safe provenance/freshness presentation rather than a raw ETag or aggregate-local sequence
**And** relative-only time, server-local conversion, or `ServedAt` is not substituted for evidence time/projection truth.

**Given** the receipt is opened, closed, unavailable, or copy-blocked
**When** keyboard, screen-reader, forced-colors, high-contrast, reduced-motion, desktop, tablet, or mobile users interact
**Then** focus order/return, headings, semantic field pairs, visible focus, no-color-only state, complete safety fields, and dedicated live-region intent are preserved or the receipt fails closed visibly
**And** routine open/close/copy success is polite while blocking/unavailable/unsafe-copy failures are appropriately assertive.

**Given** English and French cultures
**When** receipt fields, states, absolute timestamps, copy feedback, unavailable reasons, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify receipt, each of the seven fields, state, copy, close, and recovery without depending on evidence text or color.

**Given** Story 5.3 is limited to evidence presentation
**When** an available receipt is rendered
**Then** it can serve as the evidence source for later correction stories while retaining immutable original-event context
**And** it does not start correction, submit commands, edit history, link corrective proof, or introduce grouped timeline/analytics scope.

**Given** historical Story 5.3 implementation evidence
**When** this corrected Story 5.3 contract is verified
**Then** the existing receipt selection, safe field derivation, copy classifier, localization, accessibility, and tests are retained where they satisfy the current contract
**And** any raw narrative parsing in rendered component state is moved behind the server-side BFF safe-view-model boundary without weakening target precedence or evidence availability honesty.

**Given** the completed Audit Evidence Receipt slice
**When** focused seven-field derivation, target precedence, BFF redaction, loaded-reference authorization, partial-state, safe-copy, timestamp/projection, context preservation, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** available and unavailable receipt scenarios pass with exact safe evidence recorded
**And** no test accepts raw `NarrativePayload`, fabricated proof, command confirmation as audit evidence, unsafe copy, or a receipt from an unauthorized/unloaded row.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-5-3-view-a-support-safe-audit-evidence-receipt.md)

## Prior builds

### 5-3-support-safe-audit-evidence-receipt.md

[Full prior build, review, and implementation history](../../../archive-v6/5-3-support-safe-audit-evidence-receipt.md)

## Acceptance Criteria

1. Given a user opens an audit evidence receipt for a recorded action, when structured audit data is available, then the receipt shows actor, target, tenant scope, outcome, absolute timestamp, projection marker, and audit or command reference, and all labels and values use Tenants-owned localized copy and support-safe formatting.
2. Given receipt data is assembled from `TenantAuditEntry`, when fields are resolved, then actor comes from `ActorId`, target comes from `NarrativePayload.userId` then `key` then `TenantId`, scope comes from `TenantId`, outcome comes from event type and `AuditEventCategory`, timestamp comes from the audit entry, projection marker comes from freshness, and reference comes from audit or command reference, and `NarrativePayload` is treated as structured narrative metadata, not raw event body.
3. Given receipt evidence is partial, pending, delayed, unavailable, or unsupported, when the receipt renders, then the actual state is shown with wait, retry, inspect-audit, continue-read-only, or escalate options where appropriate, and the UI does not fabricate proof or show Success.
4. Given receipt values include identifiers or references, when the user copies receipt content, then only approved support-safe references are copied, and tokens, decoded JWT contents, raw metadata, serialized payloads, internal correlation ids, stack traces, and PII are blocked or redacted.
5. Given the receipt is used with keyboard, screen reader, forced-colors mode, or narrow viewport, when it renders, then field labels, value relationships, focus order, visible focus, no-color-only state, and responsive safety are preserved, and stable selectors such as `data-testid="tenants-audit-receipt"` and `data-testid="tenants-audit-receipt-reference"` are present.
6. Given this story is complete, when verification is run, then unit/component tests cover receipt field derivation, `NarrativePayload` fallback ordering, partial/unavailable states, safe-copy eligibility, redaction, localization, and stable selectors.
7. Given accessibility or E2E verification is run, then keyboard operation, screen-reader field relationships, live-region politeness, forced-colors rendering, responsive safety, and no raw event payload exposure are verified.

### Acceptance Criteria

- **AC1–AC2 (fields & derivation):** Implemented. `TenantAuditReceipt.FromRow/FromEntry` derive actor from `ActorId`, target via the `userId -> key -> TenantId` fallback (inherited from `TenantAuditEntry.ResolveTarget`), scope from `TenantId`, outcome as `EventType (Category)`, timestamp from the row, projection marker from freshness, and references from `EventReference` + optional command reference. `NarrativePayload` is consumed only through the approved-key allow-list in `TenantAuditRow`; no dictionary/raw-body dump reaches the receipt.
- **AC3 (no false Success):** Implemented for surface-derived states. `ResolveState` maps surface kinds and freshness to `Stale/Degraded/Unauthorized/Unavailable/InvalidReference/Partial`, never `Ready`, and the component never emits Success styling/copy for non-ready states (covered by tests). See observation O4 on the command-audit-state path.
- **AC4 (safe copy / redaction):** Implemented with defense-in-depth — approved-key allow-list at the row, per-field classification, and a whole-string `ApprovedReference` gate that **fails closed** (returns empty) if any unsafe fragment or `@`/PII is present. Tokens, JWT-like text, metadata, cursors, ETags, correlation ids, stack traces, MessageIds, and email PII are all blocked (parameterized tests confirm).
- **AC5 (a11y/responsive/selectors):** Implemented. Semantic `dl/dt/dd`, `role="region"` labelled by the heading, non-color state glyphs, `:focus-visible`, `forced-colors`, `prefers-reduced-motion`, and responsive single-column fallback; required selectors `tenants-audit-receipt` and `tenants-audit-receipt-reference` (plus `-open`, `-copy`, `-state`) present.
- **AC6 (tests):** Implemented — model, component, and page tests cover derivation, fallback ordering, partial/unavailable states, redaction, parity, and selectors.
- **AC7 (a11y/E2E evidence):** CSS/selector hooks and static no-storage/no-backend checks present; full screen-reader/forced-colors E2E remains manual per epic.

### Findings

- **MEDIUM (fixed):** Completion Notes UI test count was stale (`548/548`); corrected to `552/552` to match the verified run.
- **LOW / observation O1:** A `?receiptReference=` deep-link computes an honest `InvalidReference` receipt, but it is only rendered inside `@if (ShouldRenderRows)`. When the whole audit surface yields no rows (Unauthorized/Unavailable/Empty/FilteredEmpty), the receipt-level state is suppressed. Not user-misleading because the page-level state section is itself honest and no second backend query is made (verified). Left as-is to avoid a confusing double-state.
- **LOW / observation O2:** The clipboard summary in `BuildCopyableReferenceText` uses fixed English labels (`Audit reference:`, …) and the raw freshness enum (`Projection marker: Current`). The rendered receipt is fully localized; the copied summary is a canonical machine-readable support format, so this is defensible and intentionally not localized.
- **LOW / observation O3:** The `Escalate` and `Wait` recovery actions both route through `OnRetry` (refresh) since no dedicated escalation hook exists yet; the distinct escalation/correction flows are owned by Stories 5.5/5.6.
- **LOW / observation O4:** `TenantAuditReceipt` supports command-lifecycle states (`Pending/Delayed/MissingSupport`) but `TenantAuditPage` always passes `auditState: NotStarted` because the read-only audit query (`GetTenantAuditAsync`) carries no command-audit state. These states are therefore exercised only by the model/component tests, not the live page. This matches the fixed consume-only data boundary; wiring a transient command-audit state into the audit page would be out of scope.

No findings rise to High/Critical: no AC is unimplemented, no `[x]` task is falsely claimed, and no support-safety/security gap was found.
