---
ticket: 2
status: done
type: chore
migrated_from: _bmad-output/implementation-artifacts/spec-4-2-grant-global-administrator-with-projection-confirmation-3.md
title: '4.2 Synchronize Completed Story Status'
created: '2026-09-22'
route: 'oneshot'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-4-2-grant-global-administrator-with-projection-confirmation.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-4-2-grant-global-administrator-with-projection-confirmation-2.md'
---


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 4.2 is implemented, reviewed, and marked done in both completed 4.2 specifications, but its exact sprint-status key remains `in-progress` from the last repair cycle and now misreports the repository's evidenced state.

**Approach:** Synchronize only `4-2-grant-global-administrator-with-projection-confirmation` to `done`, preserving the completed specifications, production code, recorded operator actions, deferred risks, other story states, and Epic 4's still-active status.

</frozen-after-approval>

## Implementation Notes

- Reconciled the exact Story 4.2 sprint key from `in-progress` to `done` and refreshed the tracker timestamp after verifying that the primary feature spec and the source-reference follow-up are both done, the final repair commit closed every reopened patch finding, and no later commit introduced unfinished Story 4.2 scope.
- Left Epic 4 `in-progress` because Story 4.3 remains active. Preserved production code, prior specifications, operator actions, deferred risks, and every other sprint-status entry.
- Added both completed 4.2 specifications as traceable context after independent review identified that the initial context list named only the primary feature artifact.

## Review Triage Log

- `low` / `patch` -- The context list omitted the completed source-reference follow-up even though it contributed completion evidence. Added the `-2.md` artifact without changing historical content.
- `false` / `reject` -- The primary spec's recorded source-reference operator action is historical provenance, not proof of current unfinished work: the later `-2.md` artifact explicitly records the alignment and verification as complete. Preserving both completed artifacts avoids rewriting history and does not block the sprint key from being done.


## Accepted scope from the v6 epic

As an authorized global administrator,
I want to grant platform-wide authority directly to another user,
So that the authority change is explicit, fixed-scope, and confirmed by the authoritative projection.

**Acceptance Criteria:**

**Given** Story 4.1 reports grant eligible on the authorized review surface
**When** the grant form renders
**Then** Fluent controls collect a literal caller-supplied UserId and clearly name the platform-wide `global-administrators` authority being granted
**And** no tenant id, tenant role, tenant membership, invitation, directory autocomplete, generated CRUD form, or raw interactive control is presented as part of the command.

**Given** UserId is empty or whitespace
**When** validation runs
**Then** localized field guidance blocks submission and associates the error with the input
**And** a valid meaningful identifier remains case-sensitive and is never generated, normalized, parsed, or reformatted as a GUID or ULID.

**Given** authorization, direct-read freshness, fixed-scope command support, authoritative re-query support, preview readiness, aggregate admission, or viewport safety is stale, missing, unknown, or indeterminate
**When** grant availability is evaluated
**Then** submission fails closed with the applicable canonical localized inline reason and named recovery
**And** server-side API/domain authorization remains the enforcement boundary without revealing hidden administrator data.

**Given** grant eligibility gates pass for a literal target UserId
**When** the BFF assembles the grant consequence preview
**Then** it supplies all ten platform-governance items: fixed platform scope, target UserId, current complete administrator count, resulting count impact, the specific platform authority being granted, authoritative freshness, the recovery path (deliberate removal as the forward correction), the audit expectation, caller/target platform context, and known consequences versus known unknowns
**And** the redacted support-safe preview introduces no new backend endpoint and blocks confirmation while any required item is missing.

**Given** the complete high-impact grant preview is open
**When** the user reviews, cancels, presses Escape, or explicitly confirms
**Then** focus is trapped while open, cancel and Escape dispatch nothing, deliberate confirmation friction is required before dispatch, and focus returns to the launching control
**And** grant is never a primary/casual or bulk action and remains unavailable on layouts that cannot preserve the full safety context.

**Given** the complete preview remains current and deliberate confirmation succeeds
**When** the server-side gateway dispatches the command
**Then** it sends `SetGlobalAdministrator(UserId)` through fixed `POST /api/v1/commands` with tenant `system`, domain `global-administrators`, aggregate id `global-administrators`, and a client-generated ULID `messageId` idempotency key
**And** the payload contains no tenant context and no new endpoint, browser backend call, or reshaped command contract is introduced.

**Given** the fixed global-administrator aggregate accepts a grant attempt
**When** its command lock is active
**Then** all grant and removal actions for that aggregate in the interactive circuit remain unavailable through terminal evidence
**And** unrelated tenant aggregates may proceed while bulk grant, multi-target submission, concurrent platform-authority commands, and toast batching remain prohibited.

**Given** the target already holds global-administrator authority
**When** the backend returns `GlobalAdministratorAlreadyExists`
**Then** the lifecycle shows a safe localized rejected state with refresh or inspect-current-authority recovery
**And** it is never represented as a NoOp, `already applied`, duplicate confirmation, successful grant, or tenant-membership outcome.

**Given** the caller lacks current global-administrator authority, authorization changes during submission, or another domain rejection occurs
**When** the BFF maps the response
**Then** `InsufficientPermissions` or the applicable platform-governance rejection is shown safely while last-confirmed rows remain unchanged
**And** the response does not reveal hidden administrator identities, count, policy details, raw Problem Details, payloads, claims, tokens, correlations, metadata, or stack traces.

**Given** the grant command is accepted
**When** status polling or SignalR produces a nudge
**Then** submitted, accepted, and projection-pending remain distinct while the BFF re-queries `GET /api/global-administrators` in the fixed authorized scope
**And** status completion, SignalR, submitted UserId, or an optimistic row cannot confirm the grant.

**Given** authoritative global-administrator data is re-queried after submission
**When** grant reconciliation evaluates the result
**Then** `confirmed` requires the target UserId to appear plus fixed-projection version advancement or safe command-specific audit provenance beyond the pre-submit baseline
**And** unrelated row/count changes cannot confirm, a pre-existing/concurrent target without qualifying provenance cannot become success, and unavailable evidence becomes `unable to verify`.

**Given** projection confirmation and audit evidence become available independently
**When** the inline lifecycle panel updates
**Then** accepted, projection-pending, confirmed, rejected, audit-pending, audit-delayed, audit-unavailable, and missing-support states remain distinct with applicable recovery
**And** the story fabricates neither an Audit Evidence Receipt nor `audit available` without an authorized evidence source.

**Given** refresh, rerender, circuit reconnect, retry, or duplicate interaction occurs while the grant is in flight
**When** state is restored
**Then** the flow preserves the literal target, last-confirmed rows, attempt identity, fixed-aggregate lock, and honest lifecycle without double-dispatching
**And** stale intent never inserts or overwrites authoritative administrator data.

**Given** validation failure, rejection, timeout, transport failure, authorization loss, degradation, or unable-to-verify occurs
**When** recovery is presented
**Then** the flow offers the applicable refresh, wait, retry status lookup, continue read-only, request permission, inspect audit, deliberate new attempt, or escalation path
**And** it never promises tenant-role changes, invitation completion, undo, rollback, hidden editing, or automatic grant replay.

**Given** the user cancels, submission fails, permission is lost, or terminal evidence is reached
**When** focus and announcements are handled
**Then** focus returns to the grant launcher or moves to the relevant invalid/failure region without becoming stranded
**And** routine progress uses polite intent, blockers/rejections/failures use appropriate assertive intent, and success is announced only after qualified projection confirmation.

**Given** desktop, tablet, mobile, keyboard, screen-reader, forced-colors, high-contrast, and reduced-motion use
**When** form, lifecycle, and recovery render
**Then** supported layouts preserve target, fixed platform scope, freshness, focus order, aggregate lock, no-color-only feedback, and stable reading context while mobile/unsafe widths fail closed visibly
**And** no target identity or authority state is conveyed solely through truncation, color, icon, placement, or animation.

**Given** English and French cultures
**When** labels, validation, platform-scope copy, rejection, lifecycle, unavailable-reason, and recovery copy render
**Then** Tenants-owned whole-string resources remain parity-checked with named placeholders and culture-aware formatting
**And** stable selectors identify entry, UserId, submit/cancel, fixed scope, lock, lifecycle states, and recoveries without depending on target text or color.

**Given** historical Story 4.3 implementation evidence
**When** this corrected Story 4.2 contract is verified
**Then** the existing grant gateway, form, lifecycle model, direct fixed-scope re-query, localization, and tests are retained where they satisfy the current contract
**And** historical completion does not waive fixed routing, aggregate locking, duplicate-rejection semantics, provenance-qualified confirmation, reconnect, support-safety, accessibility, or current evidence requirements.

**Given** the completed global-administrator grant flow
**When** focused fixed-payload, literal-identity, validation, authorization, complete-preview, confirmation-friction, existing-target rejection, idempotency, aggregate-lock, lifecycle, projection-provenance, audit handoff, reconnect, localization, accessibility, responsive, support-safety, and E2E tests run
**Then** grant, safe refusal, duplicate, degraded, and unconfirmable scenarios pass with exact commands/results recorded
**And** no test accepts tenant context, command acceptance, optimistic insertion, a pre-existing target, or unrelated projection activity as grant success.

## Migration evidence

- [Unchanged original record](../../../archive-v6/spec-4-2-grant-global-administrator-with-projection-confirmation-3.md)
- The current plan has no established historical start. The original source is preserved without backfilling a baseline.

## Prior builds

### spec-4-2-grant-global-administrator-with-projection-confirmation-2.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-4-2-grant-global-administrator-with-projection-confirmation-2.md)

### spec-4-2-grant-global-administrator-with-projection-confirmation.md

[Full prior build, review, and implementation history](../../../archive-v6/spec-4-2-grant-global-administrator-with-projection-confirmation.md)

### 4-3-grant-global-administrator-with-projection-confirmation.md

[Full prior build, review, and implementation history](../../../archive-v6/4-3-grant-global-administrator-with-projection-confirmation.md)

## Acceptance Criteria

1. Given an authorized global administrator opens the grant flow, when the form renders, then it accepts a caller-supplied user id, uses Tenants-owned localized labels and validation copy, and names the platform authority scope, and it does not model the target as a tenant member or route the action through a tenant aggregate.
2. Given authorization, freshness, read support, command support, and one-at-a-time policy are eligible, when the grant command is submitted, then the command gateway submits `SetGlobalAdministrator` through the existing command endpoint with a client-generated `messageId` ULID idempotency key, and the UI shows success only after authoritative projection re-query confirms the user appears in the fixed `global-administrators` scope.
3. Given the target user is already a global administrator, when the backend returns `GlobalAdministratorAlreadyExists`, then the command lifecycle shows a safe localized rejected state, and the UI does not treat the response as a NoOp or show Success.
4. Given the caller lacks global-administrator authority or authorization is indeterminate, when the grant action is evaluated or submitted, then the flow fails closed with a visible unavailable reason or safe `InsufficientPermissions` rejection, and hidden platform authority data is not revealed.
5. Given command confirmation is accepted, pending, rejected, failed, degraded, unable to verify, audit pending, delayed, unavailable, or missing support, when the lifecycle panel renders, then each state remains distinct, accessible, localized, and support-safe, and SignalR is only a freshness nudge and never the source of command success.
6. Given the grant flow completes, fails, or is cancelled, when focus and feedback are handled, then focus returns to the launching control, live-region politeness matches the state, and no raw payloads or internal correlation ids are exposed, and stable selectors such as `data-testid="tenants-global-admin-grant"` are present.
7. Given this story is complete, when verification is run, then unit/component tests cover command payload mapping, fixed-scope routing, idempotency key creation, `GlobalAdministratorAlreadyExists`, `InsufficientPermissions`, projection-confirmed grant, audit unavailable states, one-at-a-time locking, and no tenant membership conflation.
8. Given accessibility or E2E verification is run, then keyboard submission, focus return, live-region behavior, forced-colors status rendering, support-safe copy, and stable selectors are verified.
