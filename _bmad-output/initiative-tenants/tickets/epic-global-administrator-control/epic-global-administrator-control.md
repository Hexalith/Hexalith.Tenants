---
type: epic
title: Global Administrator Control
parent: initiative-tenants
status: done
covers:
- R19
sources:
- _bmad-output/initiative-tenants/initiative-tenants.md
after:
- epic-trustworthy-tenant-discovery-and-access-review
---

# Global Administrator Control

## Description

Authorized operators can grant and remove platform-wide administrators while preserving the fixed aggregate scope and last-administrator invariant.

## Outcome

Builds on Epic 1's authorized read surface and delivers fixed-scope global-administrator mutation independently of tenant membership, including projection confirmation and the last-administrator hard stop.

## Requirements

- R1 (parent R19): Grant or remove a global administrator *(Phase 2c, high-impact, platform-wide)* — An authorized operator can grant a global administrator, or remove one **except the last**.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Grant or remove a global administrator *(Phase 2c, high-impact, platform-wide)* meets R1.

## References

- [Parent initiative and requirements](../../initiative-tenants.md)

## Notes

- Retrospective: [Historical retrospective](epic-global-administrator-control-retrospective.md)
