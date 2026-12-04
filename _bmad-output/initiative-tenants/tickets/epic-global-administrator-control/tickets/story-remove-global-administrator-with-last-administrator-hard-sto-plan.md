---
ticket: 3
status: done
type: chore
migrated_from: _bmad-output/implementation-artifacts/spec-4-3-remove-global-administrator-with-last-administrator-hard-stop-2.md
title: '4.3 Synchronize Completed Removal Story and Epic Status'
created: '2026-09-23'
route: 'oneshot'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-4-3-remove-global-administrator-with-last-administrator-hard-stop.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The completed Story 4.3 removal specification records all tasks and verification as done, but sprint tracking still marks Story 4.3 and Epic 4 in progress. That leaves the handoff inconsistent with the completed work.

**Approach:** Reconcile the exact Story 4.3 and Epic 4 status entries to done after confirming all Epic 4 stories and its retrospective are complete. Preserve the completed implementation, its verification and deferred findings, and every unrelated status entry.

</frozen-after-approval>

## Implementation Notes

- Confirmed the primary Story 4.3 specification is done, every execution task is checked, and its final evidence records passing UI, direct-assembly server, integration, browser, solution-build, and gitlink checks. The project-level server `dotnet test` command still exits 5 with zero tests under Microsoft.Testing.Platform; the primary spec records that limitation. The working tree was clean at the start of this run.
- Updated only the exact Story 4.3 and Epic 4 sprint entries to `done` and refreshed the tracker timestamp. Stories 4.1 and 4.2 were already `done`. The Epic 4 retrospective entry is also `done`, but its document covers the earlier four-story numbering; Epic completion here follows the tracker's definition that all current Epic 4 stories are complete.
- Kept the completed removal specification and its historical deferred findings unchanged; this tracking correction does not claim new implementation or test evidence.

## Review Triage Log

- `[low]` `[patch]` The new correction record was still `in-progress` while the tracker said `done`; finalized the record as `done` after review.
- `[low]` `[patch]` The verification note could imply the project-level server test command passed; clarified that the direct assembly passed and the Microsoft.Testing.Platform command remains blocked.
- `[low]` `[patch]` The retrospective entry uses historical story numbering; clarified that the current epic status follows completion of all current stories, not a new retrospective claim.


## Accepted scope from the v6 epic

As an authorized global administrator,
I want to remove another user's platform authority only when the last-administrator invariant remains safe,
So that governance access is withdrawn deliberately without ever leaving the platform with no global administrator.

**Acceptance Criteria:**

**Given** the authorized fixed-scope review has current complete administrator data
**When** removal availability is evaluated for a visible target
**Then** it uses authoritative freshness, target presence, complete current count, caller authority, fixed-scope command support, preview readiness, aggregate admission, and viewport safety
**And** any stale, unknown, incomplete, paged-without-total, unauthorized, or indeterminate input fails closed with a canonical localized inline reason.

**Given** authoritative complete data proves exactly one global administrator remains
**When** removal availability is calculated for that target
**Then** removal is unavailable with the safe last-global-administrator reason before any preview or confirmation can open
**And** it is never represented as elevated friction, override, warning-only, `already applied`, or a disabled-looking but callable action.

**Given** more than one administrator is authoritatively proven and the visible target is eligible
**When** the BFF assembles the removal consequence preview
**Then** it supplies all ten platform-governance items: fixed platform scope, target UserId, current complete administrator count, resulting count/last-administrator impact, specific authority removed, authoritative freshness, recovery path, audit expectation, caller/target platform context, and known consequences versus known unknowns
**And** the redacted support-safe preview introduces no new backend endpoint and blocks confirmation if any required item is missing.

**Given** the removal target is also the current caller
**When** the complete preview renders
**Then** it explicitly identifies self-removal and the potential loss of future platform-governance access as a known consequence
**And** it does not claim immediate session/token invalidation, tenant-membership loss, or other runtime effects that are not proven.

**Given** the complete high-impact preview is open
**When** the user reviews, cancels, presses Escape, or explicitly confirms
**Then** focus is trapped while open, cancel and Escape dispatch nothing, exact typed target identity or approved operation phrase supplies deliberate confirmation friction, and focus returns to the launching row control
**And** removal is never a primary/casual or bulk action and remains unavailable on layouts that cannot preserve the full safety context.

**Given** preview data remains current, more than one administrator remains, and confirmation succeeds
**When** the server-side gateway submits
**Then** it dispatches `RemoveGlobalAdministrator(UserId)` through fixed `POST /api/v1/commands` with tenant `system`, domain `global-administrators`, aggregate id `global-administrators`, and the retained ULID attempt id
**And** the payload contains no tenant context while the fixed-aggregate lock blocks every grant/removal action through terminal evidence.

**Given** a race leaves the target as the last global administrator before domain handling
**When** `LastGlobalAdministrator` is returned
**Then** the lifecycle shows a safe localized hard-blocked rejection with refresh/continue-read-only recovery and leaves last-confirmed rows unchanged
**And** it never offers override, elevated retry, tenant-member removal, success, NoOp, or `already applied` semantics.

**Given** the target is no longer a global administrator when the command is handled
**When** `GlobalAdministratorNotFound` is returned
**Then** the lifecycle shows a safe localized rejected state with refresh or inspect-current-authority recovery
**And** pre-existing absence is never represented as successful removal, a NoOp, duplicate confirmation, or proof that this attempt changed authority.

**Given** caller authority is lost or another platform-governance rejection occurs
**When** the BFF maps the result
**Then** `InsufficientPermissions` or the applicable safe rejection is shown without disclosing hidden administrator identities, count, policy internals, or authority facts
**And** raw Problem Details, payloads, claims, tokens, correlations, metadata, ETags, cursors, stack traces, or PII are not disclosed.

**Given** the removal command is accepted
**When** status polling or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while the BFF re-queries `GET /api/global-administrators` in the fixed authorized scope
**And** status completion, SignalR, removal intent, or optimistic row deletion cannot confirm removal.

**Given** authoritative global-administrator data is re-queried after submission
**When** removal reconciliation evaluates the result
**Then** `confirmed` requires the target UserId to be absent plus fixed-projection version advancement or safe command-specific audit provenance beyond the pre-submit baseline that proved the target present
**And** unrelated row/count changes cannot confirm, absence without qualifying provenance becomes `unable to verify`, and no unrelated administrator is removed.

**Given** projection confirmation and audit evidence become available independently
**When** the inline lifecycle panel updates
**Then** accepted, projection-pending, confirmed, rejected, audit-pending, audit-delayed, audit-unavailable, and missing-support states remain distinct with applicable recovery
**And** the story fabricates neither an Audit Evidence Receipt nor `audit available` without an authorized evidence source.

**Given** refresh, rerender, circuit reconnect, retry, or duplicate interaction occurs during preview or command tracking
**When** state is restored
**Then** the flow preserves the support-safe target, preview/count baseline, last-confirmed rows, attempt identity, fixed-aggregate lock, and honest lifecycle without double-dispatching
**And** stale preview data blocks confirmation and never deletes or overwrites authoritative rows.

**Given** validation failure, hard-stop rejection, target-not-found, timeout, transport failure, authorization loss, degradation, or unable-to-verify occurs
**When** recovery is presented
**Then** the flow offers the applicable refresh, wait, retry status lookup, continue read-only, request permission, inspect audit, deliberate new attempt where safe, or escalation path
**And** it never promises undo, rollback, hidden editing, history deletion, tenant-role restoration, or automatic authority recreation.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** entry, preview, confirmation, lifecycle, and recovery render
**Then** supported layouts preserve fixed scope, target, complete count, all ten preview items, reading order, focus, modal semantics, lock state, no-color-only feedback, and dedicated live-region intent while mobile/unsafe widths fail closed visibly
**And** routine progress is polite, last-admin blockers/rejections/failures are appropriately assertive, and success is announced only after qualified projection confirmation.

**Given** English and French cultures
**When** preview, hard-stop, confirmation, rejection, lifecycle, unavailable-reason, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify each row action, all ten preview items, confirm/cancel, fixed scope, count, lock, lifecycle states, and recoveries without depending on target text or color.

**Given** historical Story 4.4 implementation evidence
**When** this corrected Story 4.3 contract is verified
**Then** the existing remove gateway, hard-stop availability, preview, lifecycle model, direct fixed-scope re-query, localization, and tests are retained where they satisfy the current contract
**And** historical completion does not waive complete-count protection, complete preview, fixed-aggregate locking, rejection semantics, provenance-qualified confirmation, reconnect, support-safety, accessibility, or current evidence requirements.

**Given** the completed global-administrator removal flow
**When** focused complete-count, last-admin pre-block/race, self-removal, preview completeness, target-not-found, fixed-payload, authorization, idempotency, aggregate-lock, lifecycle, projection-provenance, audit handoff, reconnect, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** eligible removal, hard stop, safe refusal, duplicate, degraded, and unconfirmable scenarios pass with exact commands/results recorded
**And** no test accepts partial administrator data, elevated last-admin friction, tenant scope, command acceptance, pre-existing absence, optimistic deletion, or unrelated projection activity as removal success.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-4-3-remove-global-administrator-with-last-administrator-hard-stop-2.md)
- The current plan has no established historical start. The original source is preserved without backfilling a baseline.

## Prior builds

### spec-4-3-remove-global-administrator-with-last-administrator-hard-stop.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-4-3-remove-global-administrator-with-last-administrator-hard-stop.md)

### 4-4-remove-global-administrator-with-last-admin-hard-stop.md

[Full prior build, review, and implementation history](../../../archive-v6/4-4-remove-global-administrator-with-last-admin-hard-stop.md)

## Acceptance Criteria

1. Given the Global Administrators review surface has current projection data, when remove availability is computed for each administrator, then removing the last global administrator is unavailable with a visible localized reason before submission, and the UI does not render it as elevated friction, override, or completable confirmation.
2. Given a remove action is available for a non-last global administrator, when an authorized global administrator opens the remove flow, then the UI renders a high-impact Consequence Preview naming platform authority scope, target user id, current admin count, known consequences, known unknowns, audit/evidence expectation, and recovery path, and submission is blocked if any required preview item is unavailable.
3. Given the user confirms removal, when the command is submitted, then the command gateway submits `RemoveGlobalAdministrator` through the existing command endpoint, enforces one-at-a-time locking, tracks command status and SignalR nudges, and re-queries the fixed global-administrators projection, and the user is shown as removed only after projection confirmation.
4. Given a race condition makes the target the last global administrator before processing, when the backend returns `LastGlobalAdministrator`, then the lifecycle panel shows a safe localized hard-blocked rejection, and the UI does not show Success or retry as tenant-membership removal.
5. Given the target is not a global administrator, when the backend returns `GlobalAdministratorNotFound`, then the lifecycle panel shows safe localized rejection text, and the review surface remains based on last-confirmed projection truth.
6. Given the remove flow is cancelled, fails, is rejected, or cannot be verified, when result and audit/evidence state are rendered, then each state remains distinct, support-safe, accessible, and localized, and the action never edits tenant aggregates, tenant membership, events, projections, or state-store history.
7. Given this story is complete, when verification is run, then unit/component tests cover last-admin pre-submit unavailability, race-returned `LastGlobalAdministrator`, `GlobalAdministratorNotFound`, fixed-scope command mapping, projection-confirmed removal, audit unavailable states, one-at-a-time locking, and no tenant membership command.
8. Given accessibility or E2E verification is run, then destructive confirmation focus trap/return, keyboard complete-or-exit, live-region politeness, forced-colors rendering, responsive fail-closed behavior, support-safe errors, and stable selectors are verified.
