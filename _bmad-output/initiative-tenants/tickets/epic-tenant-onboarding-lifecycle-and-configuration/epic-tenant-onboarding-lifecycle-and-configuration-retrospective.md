---
epic: epic-tenant-onboarding-lifecycle-and-configuration
title: Tenant Onboarding, Lifecycle, and Configuration retrospective
---

# Tenant Onboarding, Lifecycle, and Configuration retrospective

## epic-3-retro-2026-06-29

[Unchanged v6 source](../../archive-v6/epic-3-retro-2026-06-29.md)

# Epic 3 Retrospective: Tenant Lifecycle and Configuration Control

Date: 2026-06-29
Mode: Autonomous evidence-based retrospective
Facilitator: Amelia (Developer)
Project lead: Administrator

## Epic Summary

Epic 3 is story-complete from the current sprint-status perspective. Stories 3.1 through 3.5 are marked `done`, and this retrospective was requested for Epic 3.

Epic 3 delivered:

- Story 3.1: lifecycle command availability and blocked-state guardrail.
- Story 3.2: disable or enable tenant through high-impact confirmation and projection proof.
- Story 3.3: set tenant configuration key/value with consequence preview.
- Story 3.4: remove tenant configuration key with consequence preview.

The Epic 3 ledger now includes the completed defect-fix story that materially affects readiness:

- Story 3.5: Tenant Query Gateway REST Routing.

Story 3.5 is listed in the current `sprint-status.yaml` as `3-5-tenant-query-gateway-rest-routing: done`. Its story record is complete and materially affects Epic 3 readiness because it retired the failed projection-actor read path and restored REST-backed tenant reads with ETag/freshness behavior.

## Participants

- Amelia (Developer): retrospective facilitator and implementation evidence synthesis.
- John (Product Manager): product outcome and scope discipline.
- Winston (System Architect): architecture and boundary review.
- Murat (Test Architect): quality, risk, and regression evidence.
- Paige (Technical Writer): documentation drift and handoff review.
- Sally (UX Designer): high-impact flow, focus, and consequence-preview usability.
- Administrator (Project Lead): represented by autonomous decisions derived from sprint status, story records, planning artifacts, and implementation evidence.

## Epic Review Dialogue

Amelia (Developer): "Epic 3 moved tenant lifecycle and configuration from guarded read/action availability into projection-confirmed command flows."

John (Product Manager): "The main product win is that FR15, FR16, and FR17 are now usable through honest UI flows instead of raw command calls."

Winston (System Architect): "The important architectural correction was Story 3.5. The UI had to stop routing tenant reads through the retired projection actor and use the Tenants REST endpoints as the architecture required."

Murat (Test Architect): "Quality improved across the epic, but the same classes of issues kept appearing in review: command lock release, focus containment, and accurate unavailable reasons."

Sally (UX Designer): "The high-impact flows got safer as they matured. Typed confirmation, focus return, inline reasons, and support-safe preview content became repeatable patterns rather than one-off fixes."

Paige (Technical Writer): "The docs and sprint tracking needed cleanup. Story 3.5 exists as a completed Epic 3 defect fix, and the current sprint-status file now tracks it."

Administrator (Project Lead): "Proceed with a retrospective that captures the evidence, closes Epic 3, and records the follow-up work without rewriting unrelated sprint-status history."

## What Went Well

- The team preserved projection truth across lifecycle and configuration flows. Lifecycle status and configuration values only move to confirmed after authoritative re-query evidence.
- Story 3.1 created a useful blocked-state guardrail before Story 3.2 enabled FR15. That avoided exposing lifecycle controls as casual actions while the governance decision was still unresolved.
- The approved inline consequence-preview fallback was applied consistently to high-impact lifecycle and configuration flows without building a generic FrontComposer replacement inside Tenants.
- Support-safety stayed visible in the implementation: raw payloads, tokens, correlation ids, ETags, cursors, stack traces, and sensitive values were kept out of user-facing copy.
- Tests grew with the risk surface. Story evidence records UI executable passes from 340 tests in Story 3.1 through 446 tests in Story 3.4, and Story 3.5 later records 652 UI tests plus focused REST/query-handler coverage.
- Story 3.5 corrected a real architectural regression: tenant reads now use Tenants REST endpoints instead of a retired projection actor path.

## Challenges

- Lifecycle scope changed during the epic. FR15 started as blocked by high-impact governance and was later reclassified as reversible lifecycle availability control, while hard tenant deletion remained out of scope.
- One-at-a-time command locking had to be fixed more than once. Story 3.2 and Story 3.4 both needed review fixes to hold command activity through accepted/projection-pending states until projection truth resolved.
- Focus management was repeatedly under-specified in implementation. Story 3.2 and Story 3.4 both needed focus-loop or modal/focus-trap hardening during review.
- Degraded, unavailable, and unknown projection states were sometimes mapped to authorization failures. Story 3.1 and Story 3.3 both needed reason-honesty fixes.
- Configuration preview scope remains conservative because the PRD still leaves open whether every configuration edit needs a preview or only high-risk keys.
- Sprint tracking drift was identified and reconciled. Story 3.5 is a completed Epic 3 artifact, and the current sprint-status file lists it with Stories 3.1 through 3.4.

## Previous Retro Follow-Through

Epic 2 committed to five action items:

- Documentation drift fixes: partially completed. Several planning and architecture documents were updated later, Story 3.5 tracking drift has been reconciled, and historical wording still requires audit.
- Epic 3 command-readiness guardrail: completed. Story 3.1 established fail-closed lifecycle availability before Story 3.2 enabled lifecycle commands.
- Keep shared command status mapping command-neutral: completed in the Epic 3 command flows, with configuration-specific safe mapping kept at command-aware boundaries.
- Decide durable lifecycle feedback behavior for row-removal happy paths: partially addressed through projection-confirmed lifecycle and configuration snapshots, but it remains a pattern to preserve in future disappearing-row or correction flows.
- Track command-locking symmetry as a shared UI follow-up: completed locally for Epic 3 after review fixes, but the repeated late fixes show the pattern needs a reusable guard.

## Key Learnings

1. Guardrail stories are useful when governance is unclear. Story 3.1 let the UI be honest before Story 3.2 was safe to implement.
2. Command locks must be tied to projection truth, not just gateway completion. Accepted and projection-pending states still block other tenant command surfaces.
3. Focus containment is a high-impact flow invariant. A flow that claims destructive or high-impact confirmation needs tested focus-loop/focus-return behavior.
4. Unavailable reasons must describe the real system state. Data unavailability is not the same thing as missing permission.
5. Defect-fix stories that change architecture-critical behavior need sprint-status visibility, even when they are not part of the canonical epic feature list.

## Next Epic Preparation

At the Epic 3 handoff point, Epic 4 was the next epic: Global Administrator Governance. It is now already marked `done`, so these preparation notes should be treated as retrospective validation points for global-administrator work and future corrections.

Dependencies from Epic 3 into Epic 4:

- Reuse the projection-confirmed command lifecycle pattern.
- Reuse the one-at-a-time command lock, including retention during accepted/projection-pending states.
- Keep global-administrator authority separate from tenant membership.
- Use fixed `global-administrators` scope for global administrator reads and commands.
- Treat last-global-administrator removal as a hard unavailable state, not as elevated friction.
- Keep support-safe literal user identifiers and no raw command/status payload exposure.

Preparation gaps that remain useful for future global-administrator or correction work:

- Verify every global-administrator correction path uses fixed global-administrator command scope.
- Keep last-admin protection tested at both pre-submit availability and backend rejection reconciliation.
- Audit old planning language that might still conflate tenant membership correction with global-administrator correction.

## Significant Discoveries

- FR15 disable/enable is reversible lifecycle availability control, not hard tenant deletion. Hard tenant deletion remains out of scope for the UI.
- The Tenants UI read path could not depend on `TenantsProjectionActor`; it had to use the Tenants REST read endpoints and preserve ETag/freshness metadata.
- Command-lock retention and focus containment are not incidental implementation details. They are shared safety requirements for all high-impact command surfaces.
- Sprint-status regeneration can hide completed defect-fix stories. That creates retrospective and readiness ambiguity unless reconciled explicitly.

## Action Items

1. Reconcile Epic 3 story tracking with the completed Story 3.5 defect-fix artifact.
   Owner: Amelia (Developer) and Paige (Technical Writer)
   Status: done (2026-06-29) - `sprint-status.yaml` tracks `3-5-tenant-query-gateway-rest-routing: done`, and `epics.md` names Story 3.5 as a completed Epic 3 defect-fix record.
   Success criteria: sprint tracking or an explicit tracking note names whether Story 3.5 is part of Epic 3 status, and future retrospectives do not need to rediscover it from loose artifacts.

2. Promote command-lock retention into a shared command-flow guard.
   Owner: Amelia (Developer) and Murat (Test Architect)
   Success criteria: representative command-flow tests prove accepted/projection-pending work keeps sibling command surfaces unavailable until projection truth or a terminal non-pending state.

3. Promote focus containment into the high-impact/destructive-flow checklist.
   Owner: Sally (UX Designer), Murat (Test Architect), and Amelia (Developer)
   Success criteria: every high-impact/destructive flow has tested focus-loop or equivalent containment, Escape/cancel no-commit behavior, and launcher focus return.

4. Add reason-honesty regression checks for degraded/unavailable/unknown projection states.
   Owner: Murat (Test Architect) and Amelia (Developer)
   Success criteria: command surfaces map data-availability failures to stale/degraded/unavailable copy, not to missing-permission copy unless authorization is actually the failing gate.

5. Resolve and document configuration preview scope.
   Owner: John (Product Manager), Sally (UX Designer), and Winston (System Architect)
   Success criteria: PRD/UX or a decision record states whether all configuration edits require consequence preview or only a defined high-risk subset.

6. Audit Epic 3 planning and evidence docs for retired projection-actor and FR15 hard-delete drift.
   Owner: Paige (Technical Writer) and Winston (System Architect)
   Success criteria: docs no longer imply Tenants UI reads route through the retired projection actor or that FR15 implements hard tenant deletion.

## Readiness Assessment

Testing and quality:

- Story 3.1 evidence: UI project build passed and xUnit v3 UI tests passed 340/340.
- Story 3.2 evidence: UI project build passed and xUnit v3 UI tests passed 370/370 after review fixes.
- Story 3.3 evidence: UI project build passed and xUnit v3 UI tests passed 417/417 after review fixes.
- Story 3.4 evidence: UI project build passed and xUnit v3 UI tests passed 446/446 after review fixes.
- Story 3.5 evidence: affected builds passed, UI tests passed 652/652, focused REST/query-handler/controller suites passed, and broader remaining caveats were documented as unrelated.
- Current retrospective did not rerun tests; it relies on recorded story evidence.

Deployment and release state:

- No production deployment evidence was reviewed for this retrospective.
- AppHost/UI read routing was corrected by Story 3.5, and later test-summary evidence records broader regression recovery.

Stakeholder acceptance:

- No direct stakeholder feedback was available in the artifacts reviewed.
- Acceptance is inferred from story statuses, senior review outcomes, and sprint-status completion.

Technical health:

- Epic 3 is complete enough to close, but the repeated review fixes around command locks, focus containment, and reason honesty should become reusable gates.
- The sprint-status/story-artifact mismatch for Story 3.5 has been resolved; future sprint-status regeneration should preserve the explicit defect-fix entry.

## Commitments And Next Steps

- Close Epic 3 in sprint status.
- Record the six action items above in `sprint-status.yaml`.
- Preserve the current simplified sprint-status structure and avoid reintroducing unrelated historical tracking unless a separate tracking-reconciliation task owns it.
- Apply the action items before introducing new high-impact tenant, global-administrator, or correction command flows.

## Closing Dialogue

Amelia (Developer): "Epic 3 is reviewed. The feature stories are complete, and the defect-fix story is important enough to keep visible."

Winston (System Architect): "The architecture lesson is clear: Tenants UI reads belong on Tenants REST endpoints, not the generic projection-actor gateway."

Murat (Test Architect): "The quality lesson is just as clear: command locks and focus behavior need to be reusable checks, not review-time discoveries."

John (Product Manager): "The product lesson is that safe enable/disable is reversible lifecycle control. Hard deletion stays out of this UI."

Paige (Technical Writer): "I will treat Story 3.5 and FR15 wording as documentation audit points."

Amelia (Developer): "Meeting closed. Epic 3 is ready to mark reviewed."
