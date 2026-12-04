---
type: epic
title: Trustworthy Tenant Discovery and Access Review
parent: initiative-tenants
status: done
covers:
- R1
- R2
- R3
- R4
- R5
- R6
- R7
- R8
- R9
- R18
sources:
- _bmad-output/initiative-tenants/initiative-tenants.md
---

# Trustworthy Tenant Discovery and Access Review

## Description

Operators, owners, and members can find authorized tenants, understand freshness, inspect tenant details and configuration, review memberships, and see honest action availability.

## Outcome

Delivers the complete Phase 2a read-only product, including authorized global-administrator review, even when search is degraded. Existing implementation is reverified rather than blindly rebuilt, and platform-owned freshness, split-reference, direct-read, protected-search-cursor, and operations work packages remain explicit external gates tied to the affected user outcomes.

## Requirements

- R1 (parent R1): Browse and triage the tenant list — A platform operator can scan, search, filter, sort, and page through tenants. Realizes UJ-1.
- R2 (parent R2): Open a tenant and return with context preserved — A user can open a tenant's detail and return to the list with prior selection and filters intact. Realizes UJ-1.
- R3 (parent R3): Self-audit "My Tenants" — A signed-in user can view the tenants they belong to and their role in each. Realizes UJ-5.
- R4 (parent R4): Look up a user's memberships — An operator can search for a user and view that user's tenant memberships, and reach a user from a member row. Realizes UJ-2.
- R5 (parent R5): View tenant overview — A user can view a tenant's status, metadata, and member/configuration summaries on one surface.
- R6 (parent R6): View tenant configuration (read-only) — An authorized user can view approved configuration entries grouped by namespace. Each displayed key must appear on the exact display-safe key list. Tenant-scoped callers also need an authorized prefix that matches the key using ordinal comparison. A global administrator bypasses only the prefix check.
- R7 (parent R7): Copy support-safe identifiers — A user can copy a full identifier (which may be visually truncated on screen) and any support-safe reference.
- R8 (parent R8): Review the member table — A user can review a tenant's members with role, owner count, status, freshness, and orphan context, read-only.
- R9 (parent R9): See action availability and reasons — A user can see, per member, which actions would be available and — when one is not — a plain-language **Unavailable Action Reason**. *(Reflective in MVP; actions arrive in later phases.)* Realizes UJ-2.
- R10 (parent R18): Review global administrators *(Phase 2a / MVP, read)* — An authorized operator can review who holds global-administrator access, separate from any tenant membership. Realizes UJ-2.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C4: Compose the UI through FrontComposer and Fluent UI Blazor, with the read and command boundaries in the PRD and architecture.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Browse and triage the tenant list meets R1.
- Open a tenant and return with context preserved meets R2.
- Self-audit "My Tenants" meets R3.
- Look up a user's memberships meets R4.
- View tenant overview meets R5.
- View tenant configuration (read-only) meets R6.
- Copy support-safe identifiers meets R7.
- Review the member table meets R8.
- See action availability and reasons meets R9.
- Review global administrators *(Phase 2a / MVP, read)* meets R10.

## References

- [Parent initiative and requirements](../../initiative-tenants.md)

## Notes

- Retrospective: [Historical retrospective](epic-trustworthy-tenant-discovery-and-access-review-retrospective.md)
