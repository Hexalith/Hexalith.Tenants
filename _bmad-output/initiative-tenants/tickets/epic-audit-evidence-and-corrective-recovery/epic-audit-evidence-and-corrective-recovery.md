---
type: epic
title: Audit Evidence and Corrective Recovery
parent: initiative-tenants
status: done
covers:
- R20
- R21
- R22
- R23
- R24
- R25
sources:
- _bmad-output/initiative-tenants/initiative-tenants.md
after:
- epic-safe-tenant-membership-management
- epic-tenant-onboarding-lifecycle-and-configuration
- epic-global-administrator-control
---

# Audit Evidence and Corrective Recovery

## Description

Users can inspect contextual audit evidence, understand proof availability, and correct mistakes forward through linked compensating commands.

## Outcome

Generalizes evidence browsing, availability, receipts, and forward correction across the completed command domains. Readiness is gated by the Product/Operations audit-performance decision, while approved fallback and historical implementation evidence still require story-specific reverification.

## Requirements

- R1 (parent R20): Browse a tenant's audit trail — A user can browse a tenant's audit entries as a flat, stably ordered list with date and `AuditEventCategory` (`Access` / `Administrative`) filters. Realizes UJ-4.
- R2 (parent R21): Reach audit from context — A user can reach audit evidence from a tenant row, tenant detail, a user lookup, and a command result — contextual entry points, not a separate nav area (§5.1).
- R3 (parent R22): View an Audit Evidence Receipt — A user can view a support-safe receipt for a recorded action (actor, target, tenant scope, outcome, timestamp, projection marker, audit/command reference).
- R4 (parent R23): Distinguish audit availability states — A user can tell apart `audit pending`, `audit delayed`, `audit unavailable`, and `missing implementation support`, each with a stated recovery.
- R5 (parent R24): Start a compensating command — From audit evidence, an authorized user can start a correction ("restore intended access" / "start correction").
- R6 (parent R25): Preview a correction and verify its audit evidence — The operator previews against current state. The correction is confirmed when a fresh, ordered projection reaches the verified command’s committed sequence and shows its intended effect. The UI reports audit evidence separately.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C3: Correct forward through compensating commands without editing source events or the state store.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Browse a tenant's audit trail meets R1.
- Reach audit from context meets R2.
- View an Audit Evidence Receipt meets R3.
- Distinguish audit availability states meets R4.
- Start a compensating command meets R5.
- Preview a correction and verify its audit evidence meets R6.

## References

- [Parent initiative and requirements](../../initiative-tenants.md)

## Notes

- Retrospective: [Historical retrospective](epic-audit-evidence-and-corrective-recovery-retrospective.md)
