---
type: epic
title: Safe Tenant Membership Management
parent: initiative-tenants
status: done
covers:
- R10
- R11
- R12
sources:
- _bmad-output/initiative-tenants/initiative-tenants.md
---

# Safe Tenant Membership Management

## Description

Authorized users can add members, change roles, and remove access through projection-confirmed, fail-closed flows with last-owner safeguards and minimum removal proof.

## Outcome

Delivers tenant membership management end to end, including minimum removal proof (`WP-2A`). It reuses the shared command lifecycle, confirmation, and aggregate-lock posture and does not depend on Epic 5 to complete FR12.

## Requirements

- R1 (parent R10): Add a user to a tenant *(Phase 2b)* — An authorized user can add a user to a tenant with an explicit role, by user id. Realizes UJ-6, UJ-5.
- R2 (parent R11): Change a member's role *(Phase 2b)* — On an active tenant, a tenant owner or global administrator can change a member’s role. For example, an owner can promote a reader to contributor. Realizes UJ-5.
- R3 (parent R12): Remove a user from a tenant *(Phase 2c)* — An authorized user can remove a user's tenant access, with Consequence Preview, fail-closed gating, elevated-friction handling, and proof via audit. Realizes UJ-3.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Add a user to a tenant *(Phase 2b)* meets R1.
- Change a member's role *(Phase 2b)* meets R2.
- Remove a user from a tenant *(Phase 2c)* meets R3.

## References

- [Parent initiative and requirements](../../initiative-tenants.md)

## Notes

- Retrospective: [Historical retrospective](epic-safe-tenant-membership-management-retrospective.md)
