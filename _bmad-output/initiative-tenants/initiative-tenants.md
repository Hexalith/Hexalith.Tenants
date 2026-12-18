---
type: initiative
title: Tenants
status: done
sources:
- _bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md
companions:
- _bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md
- _bmad-output/initiative-tenants/ux-tenants-2026-06-02/DESIGN.md
- _bmad-output/initiative-tenants/ux-tenants-2026-06-02/EXPERIENCE.md
---

# Tenants

## Description

The Tenants Management UI gives platform operators and tenant owners scoped operational and self-service workflows for tenant discovery, membership, lifecycle, configuration, and corrective audit.

## Outcome

Users can understand current access, change it safely, and prove the outcome without presenting stale data or rewriting history.

## Requirements

- R1 (FR-1): Browse and triage the tenant list — A platform operator can scan, search, filter, sort, and page through tenants. Realizes UJ-1.
- R2 (FR-2): Open a tenant and return with context preserved — A user can open a tenant's detail and return to the list with prior selection and filters intact. Realizes UJ-1.
- R3 (FR-3): Self-audit "My Tenants" — A signed-in user can view the tenants they belong to and their role in each. Realizes UJ-5.
- R4 (FR-4): Look up a user's memberships — An operator can search for a user and view that user's tenant memberships, and reach a user from a member row. Realizes UJ-2.
- R5 (FR-5): View tenant overview — A user can view a tenant's status, metadata, and member/configuration summaries on one surface.
- R6 (FR-6): View tenant configuration (read-only) — An authorized user can view approved configuration entries grouped by namespace. Each displayed key must appear on the exact display-safe key list. Tenant-scoped callers also need an authorized prefix that matches the key using ordinal comparison. A global administrator bypasses only the prefix check.
- R7 (FR-7): Copy support-safe identifiers — A user can copy a full identifier (which may be visually truncated on screen) and any support-safe reference.
- R8 (FR-8): Review the member table — A user can review a tenant's members with role, owner count, status, freshness, and orphan context, read-only.
- R9 (FR-9): See action availability and reasons — A user can see, per member, which actions would be available and — when one is not — a plain-language **Unavailable Action Reason**. *(Reflective in MVP; actions arrive in later phases.)* Realizes UJ-2.
- R10 (FR-10): Add a user to a tenant *(Phase 2b)* — An authorized user can add a user to a tenant with an explicit role, by user id. Realizes UJ-6, UJ-5.
- R11 (FR-11): Change a member's role *(Phase 2b)* — On an active tenant, a tenant owner or global administrator can change a member’s role. For example, an owner can promote a reader to contributor. Realizes UJ-5.
- R12 (FR-12): Remove a user from a tenant *(Phase 2c)* — An authorized user can remove a user's tenant access, with Consequence Preview, fail-closed gating, elevated-friction handling, and proof via audit. Realizes UJ-3.
- R13 (FR-13): Create a tenant *(Phase 2b)* — Only a global administrator can create a new tenant; the domain enforces this authorization rule. Realizes UJ-6.
- R14 (FR-14): Edit tenant metadata *(Phase 2b)* — A tenant contributor, tenant owner or global administrator can edit an active tenant’s metadata.
- R15 (FR-15): Disable or enable a tenant *(Phase 2c)* — An authorized operator (**global administrator only**) can disable or enable a tenant (high-impact, platform-wide), with Consequence Preview.
- R16 (FR-16): Set a configuration value *(Phase 2c)* — An authorized user can set a namespaced configuration key/value, with Consequence Preview required for every eligible configuration mutation in v1.
- R17 (FR-17): Remove a configuration key *(Phase 2c)* — An authorized user can remove a configuration key, with Consequence Preview required for every eligible configuration removal in v1.
- R18 (FR-18): Review global administrators *(Phase 2a / MVP, read)* — An authorized operator can review who holds global-administrator access, separate from any tenant membership. Realizes UJ-2.
- R19 (FR-19): Grant or remove a global administrator *(Phase 2c, high-impact, platform-wide)* — An authorized operator can grant a global administrator, or remove one **except the last**.
- R20 (FR-20): Browse a tenant's audit trail — A user can browse a tenant's audit entries as a flat, stably ordered list with date and `AuditEventCategory` (`Access` / `Administrative`) filters. Realizes UJ-4.
- R21 (FR-21): Reach audit from context — A user can reach audit evidence from a tenant row, tenant detail, a user lookup, and a command result — contextual entry points, not a separate nav area (§5.1).
- R22 (FR-22): View an Audit Evidence Receipt — A user can view a support-safe receipt for a recorded action (actor, target, tenant scope, outcome, timestamp, projection marker, audit/command reference).
- R23 (FR-23): Distinguish audit availability states — A user can tell apart `audit pending`, `audit delayed`, `audit unavailable`, and `missing implementation support`, each with a stated recovery.
- R24 (FR-24): Start a compensating command — From audit evidence, an authorized user can start a correction ("restore intended access" / "start correction").
- R25 (FR-25): Preview a correction and verify its audit evidence — The operator previews against current state. The correction is confirmed when a fresh, ordered projection reaches the verified command’s committed sequence and shows its intended effect. The UI reports audit evidence separately.

## Constraints

- C1: Apply scope and action authority on the server. Never broaden visibility in the UI.
- C2: Distinguish acceptance, notification, projection confirmation, and audit availability. Do not display unverified outcomes as success.
- C3: Correct forward through compensating commands without editing source events or the state store.
- C4: Compose the UI through FrontComposer and Fluent UI Blazor, with the read and command boundaries in the PRD and architecture.
- C5: Use literal caller-supplied tenant and user IDs, localized whole phrases, and support-safe evidence without private payloads.

## Done when

- Operators and members can find and inspect authorized tenants and access, with freshness and availability visible.
- Authorized mutations require the specified preview, scope, and proof. Projection evidence confirms completion.
- Audit evidence is contextual and safely redacted. Forward corrections preserve original history and link both outcomes.

## Boundaries

- No hard tenant deletion, direct evidence correction, or unauthorized cross-tenant reads.

## References

- [PRD](prd-tenants-2026-06-02/prd-tenants-2026-06-02.md)
- [Architecture](architecture-tenants/architecture-tenants.md)
- [Design](ux-tenants-2026-06-02/DESIGN.md)
- [Experience](ux-tenants-2026-06-02/EXPERIENCE.md)
- [Deployment readiness test summary (legacy path retained for consumers)](../implementation-artifacts/tests/test-summary.md)

## Notes

Decision: 2026-12-18 — **Block hosted Folders 5.13 dispatch and McpCli 6.1 enrollment.** Tenants 8.1.3 omits the signed stream-read purpose required by Gateway 7.1.0. Tenants Release owns the [successor qualification and EventStore #455 handoff](../backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md). The completed UI stories and three deployment checks below retain their existing dispositions.

## Deployment handoff

**4 December 2026 — Ready for deployment-owner verification. Runtime sign-off is pending.** The delivery board is done. The latest published release is `v8.1.3` at `793d805d7220fc0e40f8d4bedcd371bd480e9927`. The GitHub `production` job published packages and containers. It did not verify a running deployment, and the target environment and its installed revision have not been confirmed for this handoff. [Published release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) · [Publication job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/46633421124/job/142598196127)

All four hosted CI suites (`rest`, `persisted`, `anonymous-ui`, and `authenticated-ui`) passed on that release revision. The dedicated performance job was skipped. CI results do not close any target-environment check below. [Exact-revision CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/46627446936)

The deployment owner confirms the target environment alias and exact deployed revision or package version before the owners collect evidence. The three checks can proceed independently once the target is confirmed. [Original handoff](sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#deployment-handoff) · [Open action records](archive-v6/sprint-status.yaml)

- **Target environment alias** — Awaiting confirmation
- **Deployed revision or package version** — Awaiting confirmation

| Open check | Evidence needed to close it |
| --- | --- |
| First enforcing consumer (`audit-2026-11-20-consumer-rollout`) | On the deployed durable shared store and authorized history service, show denied access during a sequence gap, record the repaired checkpoint sequence, and show that access remains denied after restart and replay of the earlier grant. [Consumer walkthrough](../../docs/sample-consuming-service-walkthrough.md#production-store-guidance) |
| Production identity (`audit-2026-11-20-identity-rollout`) | Through the deployed ingress, verify issuer, audience, TLS discovery, signing-key rotation, and authorized and denied requests. [Production auth guide](../../docs/production-auth-readiness.md) |
| Tenant-index capacity (`audit-2026-11-20-index-capacity`) | Record tenant and membership counts, index size, change rate, concurrent writers, write conflicts, exhausted retries, and p95 update latency over a representative window. Compare p95 with the deployment freshness target before deciding whether to partition. [Capacity guide](../../docs/deployment-readiness.md#shared-tenant-index-capacity) |

| Check | Owner | UTC observation time | Reviewer and verdict | Redacted evidence link |
| --- | --- | --- | --- | --- |
| First enforcing consumer | Consumer deployment owner | Pending | Pending | Pending |
| Production identity | Deployment owner | Pending | Pending | Pending |
| Tenant-index capacity | Deployment owner | Pending | Pending | Pending |

Each owner supplies the redacted evidence link, UTC observation time, and reviewer alias and verdict for the confirmed deployment. The Product Owner updates each existing action once its evidence is accepted. Runtime sign-off stays pending until all three checks have accepted evidence. [Deployment evidence template](../../docs/deployment-readiness.md#evidence-template)
