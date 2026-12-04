---
type: epic
title: Tenant Onboarding, Lifecycle, and Configuration
parent: initiative-tenants
status: done
covers:
- R13
- R14
- R15
- R16
- R17
sources:
- _bmad-output/initiative-tenants/initiative-tenants.md
---

# Tenant Onboarding, Lifecycle, and Configuration

## Description

Authorized users can create and configure tenants, edit metadata, and safely enable or disable tenant operation.

## Outcome

Delivers complete tenant onboarding and ongoing metadata, lifecycle, and configuration control through the shared command posture. Hard tenant deletion and broader audit generalization are not required for this outcome.

## Requirements

- R1 (parent R13): Create a tenant *(Phase 2b)* — Only a global administrator can create a new tenant; the domain enforces this authorization rule. Realizes UJ-6.
- R2 (parent R14): Edit tenant metadata *(Phase 2b)* — A tenant contributor, tenant owner or global administrator can edit an active tenant’s metadata.
- R3 (parent R15): Disable or enable a tenant *(Phase 2c)* — An authorized operator (**global administrator only**) can disable or enable a tenant (high-impact, platform-wide), with Consequence Preview.
- R4 (parent R16): Set a configuration value *(Phase 2c)* — An authorized user can set a namespaced configuration key/value, with Consequence Preview required for every eligible configuration mutation in v1.
- R5 (parent R17): Remove a configuration key *(Phase 2c)* — An authorized user can remove a configuration key, with Consequence Preview required for every eligible configuration removal in v1.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Create a tenant *(Phase 2b)* meets R1.
- Edit tenant metadata *(Phase 2b)* meets R2.
- Disable or enable a tenant *(Phase 2c)* meets R3.
- Set a configuration value *(Phase 2c)* meets R4.
- Remove a configuration key *(Phase 2c)* meets R5.

## References

- [Parent initiative and requirements](../../initiative-tenants.md)

## Notes

- Retrospective: [Historical retrospective](epic-tenant-onboarding-lifecycle-and-configuration-retrospective.md)
