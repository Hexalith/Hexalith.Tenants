---
title: "Refresh writer and operator authority independently"
template: decision-record
version: 1.4.0
status: final
decision_status: accepted
decision_scope: "Hexalith.Tenants architecture"
joint_approval: pending
created: "2026-12-29"
updated: "2026-12-31"
review_basis:
  tenants: ecd9ccd5bece180e858c4b98e35230fd00cfd8ae
  parties: ede14d892381c76855c542430a1e5c346e0a73ef
  platform: 8409b119102b3f131e1202a1da382b9cd62cace3
  eventstore: 99f477ce6bfe9d0038213d09cf5f60a0da9eadcc
---

# Refresh writer and operator authority independently

## Status

**Accepted for Hexalith.Tenants on 31 December 2026.** The requester approved the 30 December design in the Tenants architecture review. Option A uses one internal EventStore query with two independently refreshed decisions. Separate contracts (B) remain the fallback.

The Parties maintainer approved the compatibility scenarios. The [project owner’s local approvals](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/_bmad-output/backlog/story-maintain-current-human-bindings.md#local-approvals) cover the lifecycle choices and test cases. Joint agreement and a separate project-owner start decision are pending. Hexalith.Parties Story #11 remains blocked. Keep Human binding writes disabled.

## Context

Maintaining a current Human binding requires a permitted workload and an independently verified active human administrator. Either principal can lose authority during Party replay or key access. Neither change needs to move the Party head. A successful check just before save still leaves time for revocation to commit first.

The [owner handler](../../src/Hexalith.Tenants/Queries/Handlers/TenantOwnerAuthorityQueryHandler.cs#L51-L74) serves delegated human requesters from `chatbot` and `projects`. The [read handler](../../src/Hexalith.Tenants/Queries/Handlers/TenantReadAuthorityQueryHandler.cs#L38-L74) serves a fixed read purpose for `projects`, `conversations` and `folders`. The [catalog](../../src/Hexalith.Tenants.Contracts/Routing/TenantCatalogDeclarations.cs#L126-L128) requires delegated context for both. The [administrator verifier](../../src/Hexalith.Tenants/Authorization/TenantsGlobalAdministratorAuthority.cs#L36-L49) reuses the verified set within a request. A second Boolean lookup can return the first observation.

## Decision drivers

Preserve the existing caller restrictions, authorize only the requested operation, and invalidate stale attempts even if a removed permission has since been restored. Keep Tenants responsible for membership and administrator semantics. Keep transport and commit ordering in EventStore.

## Options considered

| Option | Benefit | Cost and disposition |
| --- | --- | --- |
| **A. One versioned query, two decisions** | One authenticated route and one scope check. Each source can refresh separately. | Both decisions share a contract lifecycle. Selected for Tenants. |
| **B. Separate writer and operator contracts** | Independent enrollment and versioning. | Two routes and duplicated scope checks. Choose if EventStore requires separate caller boundaries or the contracts must evolve independently. |
| **C. Extend delegated contracts** | Reuses existing handlers. | The original human and read purposes cannot express this two-principal admission. Preserving their restrictions requires a separate context anyway. Reuse the folds only. |
| **D. Compose existing checks** | No new route. | Claims, read models and cached answers lack complete fresh evidence. No supported direct Parties path was identified. Keep writes off if no extension is available. |

## Decision

Tenants selected `Hexalith.Tenants.Queries.ResolveOperationAuthority.v1` because both decisions concern the same operation and can share one authenticated scope without sharing a lifetime. Only EventStore’s protected admission path may call it. Require a verified operation context distinct from delegated owner queries. Reject direct Parties, workload, UI and public requests.

Enroll the computed route and its result explicitly as internal, with no public or agent exposure. The [current catalog](../../src/Hexalith.Tenants.Contracts/Routing/TenantCatalogDeclarations.cs#L30-L64) uses delegated context to classify the existing computed queries as internal. Removing that requirement alone would leave the new query subject to public defaults. Preserve both delegated routes and all six [protected identity operations](https://github.com/Hexalith/Hexalith.EventStore/blob/99f477ce6bfe9d0038213d09cf5f60a0da9eadcc/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs).

Allow only `Writer`, `Operator` and `WriterAndOperator` selections. The combined selection returns two observations. Each can refresh without renewing the other. A protected mutation or receipt release requires **both** current decisions for the same scope. A missing, denied or indeterminate decision prevents authorization.

| Decision | Platform evidence to verify | Tenants source and predicate |
| --- | --- | --- |
| Writer | Authenticated allowlisted workload, exactly one membership mapping for this tenant, current mapping revision and independent exact operation permissions | `system/tenants/{tenantId}` must establish an active managed tenant, current mapped membership and the approved operation-specific role |
| Operator | Authenticated human subject mapped unambiguously to the exact stable operator and administrator identity, current active registry revision and separate `identity-operator` proof over the intent | `system/global-administrators/global-administrators` must contain the mapped administrator. Require neither a Party nor local tenant membership for this administrator. |

The workload and human must be distinct. Never infer identity from matching strings or accept a role claim as membership. Platform owns mappings, registry status and permission checks. Tenants evaluates the source predicates against the authenticated context. Parties owns Person eligibility, erasure, binding continuity and protected receipts.

### Operation and purpose

For **every mutation**, Platform must match the requested actor revision to the freshly verified revision of the exact stable target. Resolve by stable ID only. Require an explicit status and positive revision. A missing entry cannot establish disablement. Parties checks the expected Party head and binding version and requires an active, unrestricted, unerased Person with no pending erasure.

| Exact operation | Required writer permission | Additional target condition |
| --- | --- | --- |
| `EstablishHumanActorBinding` | Establish | Active target |
| `RebindHumanActorBinding`, including explicit renewal | Rebind | Active successor |
| `RevokeHumanActorBinding` against an active target | Revoke | Exact live predecessor. Current revision at least the grant revision. |
| Same revoke against a disabled target | Revoke and disabled cleanup | Exact live predecessor. The disabled revision must exceed the grant revision. The operator must observe the disabled revision before approving the UTC boundary T. Preserve both revisions. |

A disabled revoke closes only the matching binding. Preserve the existing legacy path without this exception. Refuse all binding writes on mixed streams. Disablement immediately bars use even while cleanup waits. For example, a revoke approved at disabled revision 18 fails after reactivation at 19, even if the grant was at 17 and the Party head is unchanged. A new active revoke requires fresh approval at 19. Neither reactivation nor an alias change restores eligibility under the old grant. See the [revision rules](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/docs/decisions/disabled-actor-revocation.md#revision-and-eligibility-rules).

**Role policy remains open.** Prefer dedicated operation permissions with an explicitly approved membership rule. `TenantOwner` carries membership-management powers. `TenantContributor` reduces those powers but still grants unrelated tenant updates. A dedicated narrow entitlement reduces privilege further at the cost of a new grant and revocation lifecycle. Neither existing role alone authorizes binding work. Deny operations without an approved rule.

### Evidence and refresh

1. Authenticate the issuer, audience, contract, exact operation and signed `Mutation` or `ReceiptOnly` purpose before dispatch or cache access. Bind managed tenant, `party` domain, Party ID, principals, target, status and revisions, expected Party head and binding version, approved UTC boundary T, policy and trust revisions, logical ID, fresh delivery ID and exact payload digest. Reject duplicate, ambiguous, unknown or substituted scope before Party access.
2. Tenants derives each [source identity](../../src/Hexalith.Tenants.Contracts/Identity/TenantIdentity.cs#L18-L22) and uses the [native and metadata readers](../../src/Hexalith.Tenants/Authorization/TenantOwnerSourceGatewayRegistration.cs#L17-L30) through the [bound gateway](../../src/Hexalith.Tenants/Authorization/TenantOwnerSourceGateway.cs#L24-L67). Retain the invocation fence and [reader bounds](https://github.com/Hexalith/Hexalith.EventStore/blob/99f477ce6bfe9d0038213d09cf5f60a0da9eadcc/src/Hexalith.EventStore.Client/Streams/AuthoritativeEventStreamReader.cs#L30-L33) of 10,000 events and 16 MiB per source. Refuse an over-limit or incomplete replay.
   Replay every position from 1 through a positive head. Require an authenticated, unerased source, known codec, incarnation, retained floor 1, head message ID and cumulative prefix digest. Reconfirm matching metadata after replay. Require durable nonregression across restart and restore. Reject gaps, forks, unexpected incarnation changes and unverifiable continuity.
3. Return a separate outcome, subject and scope binding, source proof, mapping and policy revisions, observation ID, UTC observation, issue time, exclusive expiry and EventStore ordering condition per selection. Keep raw proofs, identities and rosters out of public results and logs.
4. After a wait, Tenants rereads each affected source. Bypass the request-local administrator cache for this query only. For each decision require `request start ≤ refresh start ≤ source observation ≤ final metadata observation ≤ issue < expiry` in UTC. Refreshing one decision leaves the other’s observation and expiry unchanged. Before commit or release, reconfirm both decisions and Platform evidence. If any condition has changed, discard the attempt. Keep the original expected revisions.
5. For mutation require `trusted operator request start ≤ T ≤ gateway proof issue ≤ commit < earliest applicable expiry`. Rebind and revoke require T strictly inside the predecessor interval and a live predecessor at commit. Reject the mutation if the request is canceled, the deadline has passed, the clock moves backward or required evidence is unavailable.

### Receipt recovery

For signed `ReceiptOnly`, separate the original business intent from the observations that authorize this delivery.

| Comparison | Required evidence |
| --- | --- |
| Match the protected original | Under the tenant, Party and logical ID, compare operation, policy, writer, operator, stable target, original target revision, expected Party head, binding version, T and all business fields. Preserve T without testing it against the retry’s time window. |
| Authorize the new delivery | Require a fresh delivery ID, proof and observation. Reauthorize the original writer and operator for the original permissions. If the target was active at revocation, require revoke permission even after disablement. If the target was disabled at revocation, require both revoke and disabled cleanup permissions even after reactivation. |
| Release the result | Reconfirm current authority, registry observation, Party head and erasure state before the earliest applicable expiry. Compare the original intent with the receipt even if the current head or target revision has advanced since commit. A change during lookup, cancellation, deadline expiry or clock rollback blocks release. Pending or completed erasure blocks release. |

For example, after a rebind advances the Party from position 11 to 12, an authorized retry of the original establishment at 11 returns the position 11 receipt. If the head changes during lookup, discard the result. Return only the original outcome, position, version, operation, boundaries and logical ID. A miss, conflict or outage cannot dispatch a write. Never convert a denied mutation into an automatic lookup.

### Ordering against durable append

**EventStore's atomic conditional append remains unapproved and undemonstrated.** Prefer the full native head, incarnation and prefix proof of each source as the initial conditions. Every writer must participate synchronously in the same ordering protocol as the Party append. A source change must advance its condition with the durable mutation, including a multi-event batch.

| Source | Mandatory participants |
| --- | --- |
| [Tenant aggregate](../../src/Hexalith.Tenants.Server/Aggregates/TenantAggregate.cs) | Creation including synthetic and run tenants, initial membership, add, remove, role change, disable including run tenants, enable and every later append |
| [Global administrators](../../src/Hexalith.Tenants.Server/Aggregates/GlobalAdministratorsAggregate.cs) | Bootstrap, set, remove, re-grant through set and every later append |
| Platform and other authority owners | Workload enrollment, mappings, permissions, operator and target registry changes, role policy, trust and applicable key lifecycle changes |

At one durable ordering point EventStore must validate all required conditions, current deadline and cancellation alongside the Party head, binding version, eligibility and erasure checks. Append one protected transition and its receipt together or neither. An earlier invalidation defeats the attempt, even after restoration at a newer revision. A prior commit stands. Later disablement bars use immediately.

EventStore must also order receipt release and the two [eligibility reads](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/_bmad-output/backlog/story-separate-caller-and-approver-resolution.md#requirements). Caller verification checks the authenticated subject against the exact binding. Predefined approver resolution accepts only a scoped Party ID from an authorized resolver. Both require a live binding, eligible Party and active actor at exactly the grant revision. Recheck the read’s own authority, source head, binding, registry and erasure state after waits and at release. Discard changed observations. A write receipt grants no read authority.

A final remote read, signature, single-use token or command-source epoch alone cannot establish ordering. If participation or release ordering cannot be demonstrated, keep binding writes disabled and withhold unverified eligibility results. Preserve emergency authority removal. Add no Parties lock, token registry, mirrored authority store or cleanup worker.

## Consequences

Full-head comparison can invalidate work after unrelated changes, including persisted rejections. Fresh replay adds latency. Measure conflicts before considering finer revisions. Preserve the existing cached Boolean contract and share the verified fold. Resolve EventStore packages from each applicable Builds catalog through `$(HexalithEventStoreVersion)`. Qualify one compatible revision set and verifying readers before issuance.

The four reviewed revisions are comparison inputs. Tenants’ design approval leaves the shared contract and deployment unqualified. The owners must agree on one compatible set and record the date, approvers, contract revisions and accepted cases before clearing any dependency.

| Owner | Pending agreement |
| --- | --- |
| Tenants | Internal enrollment, membership and role matrix, independent refresh limits, replay bounds and source conditions |
| Platform identity | Workload and operator mappings, operation permissions, registry evidence and proof lifetimes |
| EventStore | Signed purposes, caller enforcement, atomic participation by every writer and ordered release |
| Parties domain, Security and release with the key-service owner | Binding eligibility, protected receipts, key retirement, replay and rollback. Parties coordinates the joint race tests. |

## Confirmation

These are proposed checks. No execution or installed qualification is claimed. Use two synthetic tenants, protected persistence, a controlled clock and independent inspection before and after restart. Record source conditions, durable ordering outcomes, both Party heads, binding versions, intervals, receipts, key state and foreign access counts.

First verify that only the enrolled admission path can invoke the new internal query. Check the catalog, dispatch and result mapping. Confirm that existing delegated restrictions and protected operations still hold. Refresh each decision alone and let the other expire. Both mutation and receipt release must refuse the expired pair.

| Case | Required observation |
| --- | --- |
| **R-3 · Retry and conflict** | Lose replies, replace A with B, retire A's key and restart. Fresh exact retries return unchanged receipts without opening A or appending. Change any immutable field or principal under the same logical ID and require refusal without a write. A later Party deactivation may allow exact recovery. Tenant disablement, expired authority or erasure during lookup blocks even cached results. |
| **R-4 · Races** | Run the schedule below in both orders. Race rebind against revoke at the same head. Require one winner, no half-rebind and no loser retiring the winner’s key. A delayed revoke or retry cannot affect the successor. |
| **R-6 · Isolation** | Permit a Party-free administrator and a distinct authorized writer. Swap tenants, subjects, targets, proofs, payloads and purposes across restart. Deny role-only, reader, provisioner and missing-cleanup attempts. Introduce a gap in either authority stream or an ambiguous principal mapping. Require denial. Require zero foreign Party reads and mutations. |
| **R-7 · Refusal** | Try Organization, inactive or restricted Person, pending or completed erasure, expired or duplicate predecessor, stale version, canceled wait, unavailable authority, regressed or replaced source, changed prefix and replay beyond either reader limit. Probe one tick before, at and after expiry. No unauthorized transition or usable evidence. |

### R-4 race schedule

1. Prime the request-local administrator cache with a successful check. Pause independently after admission, during key work and immediately before save.
2. At each pause, vary one condition at a time. Disable the tenant or grant target, reactivate the target, remove the writer’s membership or role, or remove the administrator. Repeat after restoring each permission at a later revision. Also change a mapping, registry entry, trust, policy, key status or Party head, start erasure, cancel or reach the deadline.
3. When invalidation wins, require zero binding transitions and zero success receipts. When commit wins, require exactly one transition with its original receipt. Later disablement must immediately block both eligibility reads.
4. Repeat relevant authority changes and erasure immediately before receipt release, caller verification and approver resolution return. Require fresh checks despite cached success. A changed observation yields no usable result. Verify both tenants’ state and zero foreign Party access across restart.

## Links

The review uses the Parties [Story #11 requirements](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/_bmad-output/backlog/story-maintain-current-human-bindings.md), [owner handoff, prompts 1B and 4](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/_bmad-output/initiative-parties/handoff-current-human-binding-owners.md) and both v1.4.0 drafts including [protection confirmation](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/docs/decisions/protected-current-human-bindings.md#confirmation) and [revocation confirmation](https://github.com/Hexalith/Hexalith.Parties/blob/ede14d892381c76855c542430a1e5c346e0a73ef/docs/decisions/disabled-actor-revocation.md#confirmation).

Compare [Platform admission](https://github.com/Hexalith/Hexalith.Platform/blob/8409b119102b3f131e1202a1da382b9cd62cace3/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs#L35-L113) with [EventStore's single-source comparison](https://github.com/Hexalith/Hexalith.EventStore/blob/99f477ce6bfe9d0038213d09cf5f60a0da9eadcc/src/Hexalith.EventStore.Server/Actors/AggregateActor.CommandSource.cs#L127-L157) and [final save](https://github.com/Hexalith/Hexalith.EventStore/blob/99f477ce6bfe9d0038213d09cf5f60a0da9eadcc/src/Hexalith.EventStore.Server/Actors/AggregateActor.cs#L1929-L1939). The reviewed paths do not demonstrate joint ordering.
