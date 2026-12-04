---
epic: epic-safe-tenant-membership-management
title: Safe Tenant Membership Management retrospective
---

# Safe Tenant Membership Management retrospective

## epic-2-retro-2026-06-06

[Unchanged v6 source](../../archive-v6/epic-2-retro-2026-06-06.md)

# Epic 2 Retrospective: Tenant Membership and Tenant Record Management

Date: 2026-06-06
Mode: YOLO autonomous retrospective
Facilitator: Amelia (Developer)
Project lead: Administrator

## Epic Summary

Epic 2 is story-complete. Sprint status shows Stories 2.1 through 2.5 as `done`; this retrospective was auto-confirmed for Epic 2 from `_bmad-output/initiative-tenants/archive-v6/sprint-status.yaml`.

Epic 2 delivered the first mutation-capable Tenants UI slice:

- Story 2.1: create tenant through the Tenants command gateway and projection-confirmed lifecycle.
- Story 2.2: add a user to a tenant with explicit role and safe rejection handling.
- Story 2.3: change a member role, including explicit `already applied` same-role handling.
- Story 2.4: remove a member through the approved inline consequence-preview fallback.
- Story 2.5: edit tenant metadata with validation, no optimistic overwrite, and no same-state suppression assumption.

The epic completed FR10 through FR14 in the current scope without adding backend endpoints, browser-side backend calls, DTO clones, EventStore plumbing, generic command infrastructure, or shared FrontComposer components inside Tenants.

## Participants

- Amelia (Developer): retrospective facilitator and implementation evidence synthesis.
- Alice (Product Owner): product outcome and scope discipline.
- Winston (System Architect): architecture and boundary review.
- Murat (Test Architect): quality, test evidence, and risk review.
- Paige (Technical Writer): documentation drift and handoff review.
- Administrator (Project Lead): represented by autonomous decisions derived from sprint status, story records, planning artifacts, and implementation evidence.

## What Went Well

- Story 2.1 created a reusable Tenants command foundation without leaking generic infrastructure into the domain module. Later stories extended `ITenantCommandGateway`, `TenantCommandGateway`, `UnavailableTenantCommandGateway`, and `TenantCommandLifecycleState` instead of adding parallel command paths.
- Projection truth stayed central. Create, add-member, change-role, remove-member, and metadata edit all kept submitted intent separate from last-confirmed projection data and only moved to `confirmed` after authoritative re-query evidence.
- Domain semantics were preserved. Existing-member add remained a rejection, same-role change became `already applied`, last-owner removal stayed allowed with elevated friction, and metadata update did not invent same-state suppression.
- Support-safety improved over the epic. Reviews caught and fixed cross-command rejection copy leaks and expanded redaction for bearer/JWT/cursor/ETag markers.
- The remove-member flow proved the approved inline consequence-preview fallback in real UI code, including the ten required preview items, known unknowns, duplicate prevention, and honest audit handoff.
- UI test coverage scaled with each command flow. The UI suite grew through focused gateway, state, component, resource parity, and preservation tests, with final Story 2.5 evidence showing 316 UI tests passing via the xUnit v3 executable.

## Challenges

- Shared command status mapping was deceptively easy to get wrong. Stories 2.2 and 2.3 both found command-specific rejection text leaking through the shared status path until the code moved to command-neutral shared-status copy.
- Build/test execution had recurrent tooling friction. `dotnet test` repeatedly hit the known .NET 10 Microsoft.Testing.Platform/VSTest incompatibility, so validation depended on Release builds plus the generated xUnit v3 executable.
- Authorization reflection remains incomplete at the page wiring layer. Components expose `IsAuthorized` and command-surface parameters and fail closed when passed false, but `TenantDetailPage` still defaults several per-action authorization inputs rather than using a complete server-side reflection service.
- One-at-a-time command locking is not fully symmetrical. Story 2.5 locks member flows while metadata edit is active, but member command activity does not yet lock metadata editing because `MemberAccessReview` does not expose command-activity callbacks.
- Story 2.4 surfaced a UX decision point: after a confirmed removal, the target row disappears and the lifecycle panel unmounts, so confirmed/audit-pending feedback is not durable on the happy path.
- Story 2.4 used an inline preview panel with focus-on-open, Escape-to-close, and exact-row focus return, but not a hard keyboard focus trap. This is acceptable in current implementation evidence but narrower than the earlier modal-focused wording.

## Key Learnings

- Shared status lookup needs command-neutral copy by default. Command-specific rejection copy is safe only at submission time, where command context is known.
- Command state vocabulary must be richer than the original planning shorthand. `Previewed`, `DuplicatePrevented`, `AlreadyApplied`, `AuditDelayed`, and `MissingSupport` are necessary to avoid false success and false failure in real flows.
- Page-level authorization reflection should become explicit before Epic 3 high-impact flows. Component-level fail-closed behavior is not enough for lifecycle/configuration controls that carry broader blast radius.
- A delivered fallback should be reflected in planning docs quickly. The remove-member journey and historical backlog still described the inline consequence fallback as deferred even after Story 2.4 proved it.
- Test documentation should name the xUnit executable fallback. Repeating the same `dotnet test` failure across stories wastes review attention unless the documented local workflow reflects current SDK behavior.

## Previous Retrospective Follow-Through

Epic 1 committed to five action items:

- Documentation drift fixes: partially completed. Architecture and PRD had already been reconciled for InteractiveServer, contextual Users, literal IDs, and FC readiness; Epic 2 found new drift around the remove-member fallback and test workflow.
- Epic 2 command-foundation readiness check: completed. Story 2.1 built the command gateway/lifecycle foundation before the later command stories extended it.
- Promote repeated review findings into a checklist: completed in practice. Later stories repeatedly tested resource parity, selectors, no false success, support-safe redaction, focus recovery, and File List reality.
- Track pre-existing test-environment blockers separately: completed. Story records consistently separated UI acceptance evidence from Server/AppHost/DAPR documentation failures.
- Reuse support-safe copy/redaction patterns: completed with improvements. Epic 2 added command-status redaction for additional unsafe markers.

## Next Epic Preview

Epic 3 is "Tenant Lifecycle and Configuration Control". It includes lifecycle availability, disable/enable tenant, set configuration, and remove configuration. It builds directly on Epic 2's command gateway, command lifecycle snapshots, one-at-a-time policy, projection re-query confirmation, resource parity tests, and fail-closed unavailable reasons.

Epic 3 raises the risk level: lifecycle and configuration flows are higher-impact than add/change/remove member and metadata edit. The implementation should not start from the old planning assumption that a component or fallback is unavailable if Epic 2 has already proven a local pattern, but it also should not treat tenant-member removal proof as blanket approval for every high-impact flow.

## Significant Discoveries

- The approved inline consequence-preview fallback is implementation-ready for tenant-member removal. Docs that still say `ui-14` is blocked by a deferred inline fallback are stale for the delivered Epic 2 flow.
- The canonical feedback model needs implementation refinements for duplicate-prevented and audit-delayed states. These states exist in code and tests and should be treated as first-class in future command stories.
- Shared command status cannot safely infer the originating command from a correlation id alone. Shared rejection handling must stay command-neutral unless the status API adds command context.
- Server-side action availability reflection is still an architectural gap at the UI page wiring boundary. Epic 3 should address this before exposing tenant lifecycle/configuration controls.

## Action Items

1. Update verified documentation drift from Epic 2 implementation.
   Owner: Paige (Technical Writer)
   Success criteria: docs no longer claim Story 2.4's inline consequence fallback is deferred, and local test guidance documents the xUnit v3 executable fallback.

2. Add an Epic 3 command-readiness guardrail before Story 3.1.
   Owner: Amelia (Developer) and Winston (System Architect)
   Success criteria: lifecycle/configuration stories name how authorization reflection, command-surface availability, consequence-preview policy, and one-at-a-time locking are wired before implementation.

3. Keep shared command status mapping command-neutral.
   Owner: Amelia (Developer)
   Success criteria: new command stories add regression tests proving shared status lookup does not surface another command's copy.

4. Decide durable lifecycle feedback behavior for row-removal happy paths.
   Owner: Alice (Product Owner) and Sally (UX Designer)
   Success criteria: Epic 3 story files either preserve row-disappears-on-confirm behavior intentionally or specify a stable post-confirmation feedback area.

5. Track command-locking symmetry as a shared UI follow-up.
   Owner: Winston (System Architect)
   Success criteria: command activity from member flows and metadata/lifecycle/configuration flows can drive a common availability signal, or each story records why one-direction locking is sufficient.

## Critical Path Before Epic 3

- Documentation drift fixes from this retrospective are applied or explicitly deferred with owner and reason.
- Story 3.1 validates page-level action availability and fail-closed wiring instead of relying only on component defaults.
- Story 3.2 does not assume the Story 2.4 inline preview is sufficient for platform-wide lifecycle impact without story-specific consequence content.
- New command stories preserve the Epic 2 command gateway and lifecycle tests instead of forking command infrastructure.

## Readiness Assessment

- Testing and quality: Epic 2 UI build and UI tests are green in story records; `dotnet test` remains blocked by the current .NET 10 VSTest path and the xUnit executable fallback is the verified local path.
- Deployment: AppHost includes the UI host from Epic 1; Epic 2 command flows use the server-side BFF gateway and existing EventStore command endpoint.
- Stakeholder acceptance: no direct stakeholder input was available in YOLO mode; acceptance is inferred from all story statuses being `done` and review outcomes approving the story scope.
- Technical health: stable enough for Epic 3 planning, with action-availability reflection and command-locking symmetry as the main carried risks.
- Unresolved blockers: no Epic 2 story blocker remains inside UI scope; Server/AppHost/DAPR documentation failures remain separate from Epic 2 UI acceptance.

## Documentation Audit

The retrospective identified these docs for drift verification:

- `README.md`: verified discrepancy. It recommended `dotnet test` without the verified .NET 10 xUnit executable fallback and included a time prediction.
- `docs/quickstart.md`: verified discrepancy. It included time predictions and lacked the verified xUnit executable fallback.
- `docs/tenants-ui-truth-state-and-action-availability-spec.md`: verified discrepancy. It did not reflect Epic 2's implemented duplicate-prevented and audit-delayed refinements.
- `docs/tenants-ui-remove-user-from-tenant-journey-spec.md`: verified discrepancy. It still described the inline consequence fallback as deferred/not implementation-ready for the remove-member row.
- `docs/tenants-ui-phase-2-story-backlog.md`: verified discrepancy. It already warned that the table is historical, but did not mention Story 2.4 superseding the `ui-14` blocked row.
- `_bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md`: checked and left unchanged. It already records InteractiveServer, FC readiness, approved FC-CNS/FC-AUD/FC-CNC fallbacks, command endpoint shape, and projection-confirmation rules.

## Closing

Epic 2 turned the Tenants UI from read-only inspection into projection-confirmed mutation. The main lesson for Epic 3 is that the command foundation is usable, but high-impact controls need stronger page-level availability wiring and story-specific consequence evidence before they are exposed.
