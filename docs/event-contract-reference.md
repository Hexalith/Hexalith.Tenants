[Back to README](../README.md)

# Event Contract Reference

Comprehensive reference for all tenant domain commands, events, and rejection events in Hexalith.Tenants. Use this document to design integrations, build event handlers, and understand the contract between the Tenant service and consuming services.

## Table of Contents

- [Event Delivery Model](#event-delivery-model)
- [Identity Scheme](#identity-scheme)
- [Contract Inventory](#contract-inventory)
- [Three-Outcome Model](#three-outcome-model)
- [Event Envelope Metadata](#event-envelope-metadata)
- [Serialization Shape](#serialization-shape)
- [Contract Stability](#contract-stability)
- [Enums](#enums)
    - [TenantRole](#tenantrole)
    - [TenantStatus](#tenantstatus)
    - [AuditEventCategory](#auditeventcategory)
- [TenantAggregate](#tenantaggregate)
    - [Tenant Lifecycle](#tenant-lifecycle)
    - [User-Role Management](#user-role-management)
    - [Tenant Configuration](#tenant-configuration)
- [GlobalAdministratorsAggregate](#globaladministratorsaggregate)
- [Rejection Events](#rejection-events)
    - [Rejection Table](#rejection-table)
    - [InsufficientPermissionsRejection Detail](#insufficientpermissionsrejection-detail)
    - [RFC 7807 Problem Details](#rfc-7807-problem-details)
- [Query API Reference](#query-api-reference)
- [Quick Reference](#quick-reference)
- [Idempotency](#idempotency)

---

## Event Delivery Model

All events are published via DAPR pub/sub as [CloudEvents 1.0](https://cloudevents.io/) on the shared topic **`tenants.events`**. Consumers filter by event type by registering typed handlers such as `AddEventStoreDomainEventHandler<UserAddedToTenant, MyHandler>()`; do not create one topic per event type.

The durable EventStore stream is the source of truth. Pub/sub publication happens after event storage and is asynchronous. If pub/sub is temporarily unavailable after a tenant event is stored, the command can still be accepted, the event remains committed, and EventStore drain recovery republishes the stored sequence range when the channel recovers. Operators should monitor `PublishFailed` command status transitions and related structured logs/metrics as delivery diagnostics, not as evidence that the source event was rolled back.

For command-status timing, subscriber lag, stale reads, and recovery guidance, see [Cross-Aggregate Timing](cross-aggregate-timing.md). For explicit correction workflows after mistaken access, role, configuration, or lifecycle changes, see [Compensating Commands](compensating-commands.md).

Commands that encounter infrastructure failures during processing (e.g., state rehydration errors, event persistence failures) produce events routed to the dead letter topic **`deadletter.tenants.events`**. Operators should monitor this topic for processing failures. Note: DAPR pub/sub may also have its own dead letter behavior for subscriber delivery failures, configured at the DAPR component level.

DAPR pub/sub is at-least-once delivery. Consumers must be idempotent and may see duplicate deliveries after retry or recovery. Do not depend on exactly-once publication or cross-service subscriber delivery order; use `MessageId` for duplicate detection and use `SequenceNumber` only as aggregate-local ordering metadata within one aggregate stream.

The Client package's built-in local projection is runtime state for the consuming service. It lets the service answer tenant-aware access, lifecycle, and configuration behavior checks from its own process/store instead of synchronously querying Tenants for every decision. `UserAddedToTenant`, `UserRoleChanged`, `UserRemovedFromTenant`, `TenantDisabled`, `TenantEnabled`, `TenantConfigurationSet`, and `TenantConfigurationRemoved` are applied by `TenantProjectionEventHandler` to `TenantLocalState`; the projection also keeps bounded `LastEvent` metadata for diagnostics: last message ID, aggregate-local sequence number, timestamp, and correlation ID. EventStore remains the durable source of truth, and each consuming service processes `tenants.events` independently; lifecycle/configuration reactions are eventually consistent with the tenant event stream, so do not assume immediate read-after-write visibility or matching observation time across services. Consumers enforcing membership need a healthy checkpointed projection backed by authoritative history. Use shared delivery markers when duplicate suppression must survive restarts. [Consumer registration and access checks](idempotent-event-processing.md#local-projection-semantics)

Commands are submitted through the EventStore command gateway. See the [Quickstart Guide](quickstart.md) for command submission details.

## Supported tenant-access recovery

`RefreshTenantAccess` is submitted through the authenticated command gateway with public scope
`platform:tenants`, exact catalog permission `tenants:refresh-access`, wire command type
`refresh-tenant-access`, and the managed tenant as aggregate target. Its generated REST adapter is
`POST /api/tenants/{tenantId}/refresh-access`. The body `TenantId` must match the admitted aggregate.
Current `TenantOwner` membership is checked against authoritative aggregate state; administrator
hints require the existing verified administrator boundary. A disabled tenant remains disabled.

`TenantAccessRefreshed` contains the complete current `Status`, `Members` mapping from principal ID
to `TenantRole`, and `ConfigurationKeys` names. Configuration values are never copied. It changes no
aggregate business fields. Contiguous durable Tenants consumers advance their checkpoints without replacing
business read-model fields. Legacy non-checkpointed consumers skip this access-only event and retain their
business-state checkpoint so delayed membership revocations remain applicable. Projects replaces its access evidence atomically at the new sequence.

EventStore's reusable snapshot budget allows at most 4096 combined member/key entries and 262144
UTF-8 JSON bytes. Rejection emits only `TenantAccessSnapshotLimitExceededRejection`, with `TenantId`,
`Limit` (`entries` or `serialized-bytes`), `Actual` (an observed cost, possibly a lower bound), and
`Maximum`. If authoritative historical tenant state contains a malformed `Status` (other than
`Active` or `Disabled`), a `null` `Users` or `Configuration` collection, a blank member key or
non-assignable member role, or a blank configuration key, recovery fails closed and emits only
`TenantAccessStateMalformedRejection`, with `TenantId` and `Field` (`status`, `members`, or
`configurationKeys`). Evaluation checks `Status` and `null` `Users`/`Configuration` collections before
the `entries > MaxEntries` budget guard, which in turn precedes element-level member and configuration
key scanning. No partial access snapshot or raw secret value is emitted and replay changes no business
state.

Use one fresh operation/message ID for a recovery and reuse that ID across all retries of that
operation. A later recovery requires a new ID, including after a subscriber marker survived a lost
consumer projection. Poll terminal command status and the outer Projects list with a deadline;
command completion alone does not prove subscriber convergence. An older snapshot never overwrites
later membership removals or disabled status. If live delivery overtakes an incomplete recovery,
Projects denies until a fresh recovery operation establishes a newer complete snapshot.

## Historical tenant projection schema changes

For a change that reinterprets historical tenant events, follow the [coordinated
projection schema rebuild procedure](tenant-projection-schema-rebuild.md). Ordinary
replay preserves persisted aggregate watermarks and cannot update historical logic
below them. Rebuild tenant details, their owner-isolated audit models and the shared
index together from authoritative histories in isolation, fence every writer, validate
persisted state and cut over with a verified rollback plan. A populated legacy index
without an owner watermark requires this procedure; detail freshness cannot authorize
its initialization. Production execution requires separate operator authorization.

## Identity Scheme

All tenant domain events use the following identity components:

| Field           | Value                                                            | Description                                          |
| --------------- | ---------------------------------------------------------------- | ---------------------------------------------------- |
| Internal storage tenant | `system`                                                 | Retained event-stream identity behind authenticated workload routes |
| Domain          | `tenants` or `global-administrators`                             | The aggregate domain; both publish to `tenants.events` |
| Aggregate ID    | Managed tenant ID (e.g., `acme-corp`) or `global-administrators` | Identifies the specific aggregate instance           |

The canonical composite identity is `system:tenants:{managedTenantId}` for managed tenant aggregates and `system:global-administrators:global-administrators` for the global administrator aggregate. Both aggregate families publish on the shared `tenants.events` topic; consumers filter by event type rather than by topic.

These are internal storage identities. Public requests reserve `system`: tenant-management commands and cross-tenant reads use their declared platform scope, while single-tenant reads require an explicit canonical tenant. EventStore maps authorized requests to the retained storage identities. See the [canonical scope upgrade](guides/canonical-scope-upgrade.md).

Command contracts expose REST-generation metadata members: `AggregateId` maps the command payload to the EventStore aggregate identity, `CommandType` provides the stable kebab-case command name, and `Domain` identifies the command aggregate family (`tenants` or `global-administrators`). Tenant-scoped commands return `TenantId` for `AggregateId`, while global-administrator commands return `global-administrators`. These members are adapter metadata for generated API hosts; EventStore still persists commands under the canonical composite identity above.

## Contract Inventory

All public contracts in this reference are owned by package `Hexalith.Tenants.Contracts`. The tables below are the source-backed index for commands, success events, rejections, queries, DTOs, and enums. Detailed field tables appear in the aggregate, rejection, query, and enum sections that follow.

The package also declares the Hexalith McpCli module `tenants` (String identifiers) through `Hexalith.McpCli.Abstractions`. Its contract metadata decorates ten commands (`RefreshTenantAccess`, `CreateTenant`, `UpdateTenant`, `DisableTenant`, `EnableTenant`, `AddUserToTenant`, `RemoveUserFromTenant`, `ChangeUserRole`, `SetTenantConfiguration`, `RemoveTenantConfiguration`) and five queries (`ListTenantsQuery`, `GetTenantQuery`, `GetTenantUsersQuery`, `GetUserTenantsQuery`, `GetTenantAuditQuery`) with their interface routing. Commands and cross-tenant reads declare `platform:tenants`; per-tenant reads require the caller's explicit canonical tenant. The per-tenant queries route to the `TenantId` aggregate and the list queries to the constant aggregate `index`. The global-administrator commands, `GetGlobalAdministratorsQuery`, `GetGlobalAdministratorAuditQuery`, and `ResolveTenantOwnerAuthority` are not exposed through these McpCli decorations. Decoration does not enroll a command in the native McpCli runtime. `RefreshTenantAccess` is supported through the authenticated REST/SDK command paths; it is not enrolled in the retained native cohort. Native enrollment requires its own exact package/source binding, approved inventory and authorization, replay and persisted-behavior qualification. The 14 frozen Story 4.8 conformance vectors in `tests/conformance-vectors/mcpcli-v1/` retain their recorded cohort unchanged; the module-owned canonical v1 vector `tests/conformance-vectors/mcpcli-v1/refresh-tenant-access.json` qualifies `RefreshTenantAccess` wire routing, canonical scopes (`platform:tenants` for commands and `<tenantId>` for single-tenant postcondition queries), and echoed `idempotencyKey` independently of native McpCli cohort enrollment.

### Command Contracts

| Contract | Package | Owning aggregate/domain | Fields | Intended caller | Success or rejection outcome |
| --- | --- | --- | --- | --- | --- |
| `CreateTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `Name`, `Description?` | Trusted global administrator through the command gateway | `TenantCreated`; `TenantAlreadyExistsRejection`, `InsufficientPermissionsRejection` |
| `CreateRunTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `IsSynthetic` | Admitted staging service actor with `tenants:create-run` | `TenantCreated` and `UserAddedToTenant`, or `InsufficientPermissionsRejection` |
| `DisableRunTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId` | Same actor with `tenants:cleanup-run` | `UserRemovedFromTenant` and `TenantDisabled`, or `InsufficientPermissionsRejection` |
| `CreateSyntheticTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId` | Verified global administrator through the internal lifecycle task | `TenantCreated` with `IsSynthetic` true, or no-op on rerun; `TenantAlreadyExistsRejection`, `SyntheticTenantIdInvalidRejection`, `InsufficientPermissionsRejection` |
| `UpdateTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `Name`, `Description?` | Tenant contributor/owner or trusted global administrator | `TenantUpdated`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `InsufficientPermissionsRejection` |
| `DisableTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId` | Trusted global administrator | `TenantDisabled`; `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection` |
| `EnableTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId` | Trusted global administrator | `TenantEnabled`; `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection` |
| `RefreshTenantAccess` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId` | Current tenant owner or verified global administrator, including disabled tenants | `TenantAccessRefreshed`; `TenantNotFoundRejection`, `InsufficientPermissionsRejection`, `TenantAccessSnapshotLimitExceededRejection`, `TenantAccessStateMalformedRejection` |
| `AddUserToTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `UserId`, `Role` | Current tenant owner or verified global administrator. Only a verified global administrator can add the first member. | `UserAddedToTenant`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserAlreadyInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection` |
| `RemoveUserFromTenant` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `UserId` | Tenant owner or trusted global administrator | `UserRemovedFromTenant`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `InsufficientPermissionsRejection` |
| `ChangeUserRole` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `UserId`, `NewRole` | Tenant owner or trusted global administrator | `UserRoleChanged`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection` |
| `SetTenantConfiguration` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `Key`, `Value` | Tenant owner or trusted global administrator | `TenantConfigurationSet`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyRequiredRejection`, `ConfigurationLimitExceededRejection`, `InsufficientPermissionsRejection` |
| `RemoveTenantConfiguration` | `Hexalith.Tenants.Contracts` | `TenantAggregate` / `tenants` | `TenantId`, `Key` | Tenant owner or trusted global administrator | `TenantConfigurationRemoved`; `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyNotFoundRejection`, `InsufficientPermissionsRejection` |
| `BootstrapGlobalAdmin` | `Hexalith.Tenants.Contracts` | `GlobalAdministratorsAggregate` / `global-administrators` | `UserId` | Startup/bootstrap host configuration or operator bootstrap path, not a public REST shortcut | `GlobalAdministratorSet`; `GlobalAdminAlreadyBootstrappedRejection` |
| `SetGlobalAdministrator` | `Hexalith.Tenants.Contracts` | `GlobalAdministratorsAggregate` / `global-administrators` | `UserId` | Existing global administrator | `GlobalAdministratorSet`; `InsufficientPermissionsRejection`, `GlobalAdministratorAlreadyExistsRejection` |
| `RemoveGlobalAdministrator` | `Hexalith.Tenants.Contracts` | `GlobalAdministratorsAggregate` / `global-administrators` | `UserId` | Existing global administrator | `GlobalAdministratorRemoved`; `InsufficientPermissionsRejection`, `GlobalAdministratorNotFoundRejection`, `LastGlobalAdministratorRejection` |

### Success Event Contracts

Every success event below is published to `tenants.events`. The EventStore envelope contains the event identity and version metadata; the payload contains the managed tenant identity as top-level `TenantId`. For global-administrator events that managed tenant identity is the platform tenant `system`.

| Contract | Package | Producing command(s) | Payload fields | Timestamp fields | Intended consumer use |
| --- | --- | --- | --- | --- | --- |
| `TenantCreated` | `Hexalith.Tenants.Contracts` | `CreateTenant`, `CreateSyntheticTenant`, `CreateRunTenant` | `TenantId`, `Name`, `Description?`, `CreatedAt`, `IsSynthetic?`, `RunActorId?` | `CreatedAt` | Create or refresh local tenant lifecycle/configuration projections |
| `TenantUpdated` | `Hexalith.Tenants.Contracts` | `UpdateTenant` | `TenantId`, `Name`, `Description?`, `UpdatedAt` | `UpdatedAt` | Refresh tenant display metadata |
| `TenantDisabled` | `Hexalith.Tenants.Contracts` | `DisableTenant` | `TenantId`, `DisabledAt` | `DisabledAt` | Stop tenant-scoped access or background work |
| `TenantEnabled` | `Hexalith.Tenants.Contracts` | `EnableTenant` | `TenantId`, `EnabledAt` | `EnabledAt` | Resume tenant-scoped access or background work |
| `UserAddedToTenant` | `Hexalith.Tenants.Contracts` | `AddUserToTenant` | `TenantId`, `UserId`, `Role` | None | Grant local access for the user/tenant pair |
| `UserRemovedFromTenant` | `Hexalith.Tenants.Contracts` | `RemoveUserFromTenant` | `TenantId`, `UserId` | None | Revoke local access for the user/tenant pair |
| `UserRoleChanged` | `Hexalith.Tenants.Contracts` | `ChangeUserRole` | `TenantId`, `UserId`, `OldRole`, `NewRole` | None | Update local authorization decisions |
| `TenantConfigurationSet` | `Hexalith.Tenants.Contracts` | `SetTenantConfiguration` | `TenantId`, `Key`, `Value` | None | Apply namespaced tenant configuration values |
| `TenantConfigurationRemoved` | `Hexalith.Tenants.Contracts` | `RemoveTenantConfiguration` | `TenantId`, `Key` | None | Remove local configuration values |
| `TenantAccessRefreshed` | `Hexalith.Tenants.Contracts` | `RefreshTenantAccess` | `TenantId`, `Status`, `Members`, `ConfigurationKeys` | Fresh envelope timestamp | Atomically replace consumer authorization evidence; preserve source business state |
| `GlobalAdministratorSet` | `Hexalith.Tenants.Contracts` | `BootstrapGlobalAdmin`, `SetGlobalAdministrator` | `TenantId`, `UserId`, `ActorUserId`, `SetAt` | `SetAt` | Update support/admin authorization projections |
| `GlobalAdministratorRemoved` | `Hexalith.Tenants.Contracts` | `RemoveGlobalAdministrator` | `TenantId`, `UserId`, `ActorUserId`, `RemovedAt` | `RemovedAt` | Update support/admin authorization projections |

### Query and DTO Contracts

The seven read-model query contracts below implement `IQueryContract`; controllers are REST adapters that dispatch through EventStore `SubmitQuery`. Query request members are explicit bindable adapter fields: `TenantId` and `UserId` come from route segments where applicable, paged queries accept `Cursor` and `PageSize`, and audit queries additionally accept `Category`, `From`, and `To` filters. Query response DTOs are public contracts in the same package and are safe for consumers to deserialize by property name. The delegated owner-evidence request is documented separately in [Delegated TenantOwner Evidence](#delegated-tenantowner-evidence).

| Query contract | Package | `QueryType` | `Domain` | `ProjectionType` | Response shape | Intended REST adapter | Intended consumer |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `ListTenantsQuery` | `Hexalith.Tenants.Contracts` | `list-tenants` | `tenants` | `tenant-index` | `PaginatedResult<TenantSummary>` | `GET /api/tenants` | Administrative tenant list screens and service inventory jobs |
| `GetTenantQuery` | `Hexalith.Tenants.Contracts` | `get-tenant` | `tenants` | `tenants` | `TenantDetail` | `GET /api/tenants/{tenantId}` | Tenant details, lifecycle, membership, and configuration readers |
| `GetTenantUsersQuery` | `Hexalith.Tenants.Contracts` | `get-tenant-users` | `tenants` | `tenants` | `PaginatedResult<TenantMember>` | `GET /api/tenants/{tenantId}/users` | Tenant access review screens and owner tooling |
| `GetUserTenantsQuery` | `Hexalith.Tenants.Contracts` | `get-user-tenants` | `tenants` | `tenant-index` | `PaginatedResult<UserTenantMembership>` | `GET /api/users/{userId}/tenants` | User access review screens and self-service access views |
| `GetTenantAuditQuery` | `Hexalith.Tenants.Contracts` | `get-tenant-audit` | `tenants` | `tenants` | `PaginatedResult<TenantAuditEntry>` | `GET /api/tenants/{tenantId}/audit` | Support, audit, and compliance evidence workflows |
| `GetGlobalAdministratorAuditQuery` | `Hexalith.Tenants.Contracts` | `get-global-administrator-audit` | `tenants` | `tenants` | `PaginatedResult<TenantAuditEntry>` | `GET /api/global-administrators/audit` | Global-administrator audit evidence through `platform:tenants` with `tenants:read` permission |
| `GetGlobalAdministratorsQuery` | `Hexalith.Tenants.Contracts` | `get-global-administrators` | `global-administrators` | `global-administrators` | `PaginatedResult<GlobalAdministratorSummary>` | `GET /api/global-administrators` | Platform governance review screens |

| DTO | Fields |
| --- | --- |
| `PaginatedResult<T>` | `Items`, `Cursor?`, `HasMore` |
| `TenantSummary` | `TenantId`, `Name`, `Status` |
| `TenantDetail` | `TenantId`, `Name`, `Description?`, `Status`, `Members`, `Configuration`, `CreatedAt` |
| `TenantMember` | `UserId`, `Role` |
| `UserTenantMembership` | `TenantId`, `Name`, `Status`, `Role` |
| `TenantAuditEntry` | `EventId`, `EventType`, `Category`, `ActorId`, `Timestamp`, `TenantId`, `NarrativePayload`, computed `Target`, computed `Scope`, computed `Outcome`, `CommandCorrelationId`, `AggregateSequence` (authorized command provenance only on `system` global-administrator set/removed rows; null elsewhere; keep out of operator-facing copy) |
| `GlobalAdministratorSummary` | `UserId` |

For audit-based global-administrator correction on an existing installation, first complete the [audit storage rollout and replay prerequisites](audit-stream-rollout.md). Deploy compatible readers and separated writers together, stop old writers, preserve legacy evidence and resolve ownership uncertainty before any separately authorized replay. The singleton and literal tenant `system` have distinct durable histories and dedicated audit keys; replaying only the singleton cannot restore previously lost tenant evidence. Keep correction unavailable until authorized, complete global-administrator and explicit global audit reads report ordered `tenant-sequence:<number>` provenance covering the committed sequence. Do not substitute wall time, a combined-stream version or a similar audit event. This change performs no production replay or migration.

#### Delegated TenantOwner Evidence

`ResolveTenantOwnerAuthority` is a delegated request served by `TenantOwnerAuthorityQueryHandler` in the `tenants` domain. It uses the `TenantAggregate` source stream to establish current owner evidence for the bound requester and operation. Its static `QueryType` is `Hexalith.Tenants.Contracts.Queries.ResolveTenantOwnerAuthority`. It is a plain request record served through the domain-service query dispatcher; the seven read-model `IQueryContract` adapters above remain the canonical REST read inventory.

| Contract | Package | Fields | Intended caller or consumer |
| --- | --- | --- | --- |
| `ResolveTenantOwnerAuthority` | `Hexalith.Tenants.Contracts` | `TenantId`, `PrincipalId`, `Operation`, `ActorClass`, `Origin`; static `QueryType` | Delegated `chatbot` or `projects` workloads requesting owner evidence |
| `TenantOwnerAuthorityResult` | `Hexalith.Tenants.Contracts` | `TenantId`, `PrincipalId`, `Operation`, `ActorClass`, `Origin`, `Allowed`, `SourceVersion`, `ObservationId`, `ObservedAt` | The requesting workload's authorization decision |

The request's `TenantId` must match the envelope's `AggregateId`, while the envelope's `TenantId` is `system`. `PrincipalId` must equal both the authenticated `UserId` and delegated `OriginalActorId`. `ActorClass` must be `human`; `Operation` and `Origin` accept any nonblank values and are echoed in the result. The requesting workload still enforces operation-specific authorization. The envelope must identify an authenticated `chatbot` or `projects` workload with `IsDelegated` set.

The handler uses `JsonSerializerDefaults.Web`: request/response payload properties use camelCase, such as `tenantId`, `principalId`, `actorClass`, `allowed`, and `sourceVersion`. A successful `QueryResult` carries the UTF-8 JSON in `PayloadBytes`, with `ProjectionType = null` and `Metadata.Provenance = HandlerComputed`. Invalid binding or an unavailable, incomplete or invalid source returns `Success = false` with `ErrorMessage = "Forbidden"` and no payload. Once endpoint authorization and administrator verification succeed, the SDK's `/query` endpoint wraps that handler result in HTTP 200; callers must inspect `Success` before reading the payload. A successful query whose payload has `Allowed = false` is a valid non-owner verdict rather than a source failure.

On a complete valid source, `Allowed` is true only for an active tenant whose membership history currently assigns `TenantOwner` to that principal. A valid source can return `Allowed = false` after removal or another non-owner state. `SourceVersion` is the source stream head, `ObservationId` identifies the source observation, and `ObservedAt` is its observation timestamp. The response contains authorization evidence only; keep its internal provenance out of operator-facing copy and do not substitute a retained read-model snapshot for a fresh authority check.

Runtime prerequisites are a Base64-encoded PKCS#8 RSA private key of at least 2048 bits in `Authentication:BoundStreamRead:PrivateKey`, a workload assertion issuer trusted by EventStore for `eventstore:stream-read`, and EventStore validation of the matching bound-stream proof. The [source gateway](../src/Hexalith.Tenants/Authorization/TenantOwnerSourceGateway.cs) sends the assertion and `X-Hexalith-Bound-Stream-Read-Proof` to the workload stream-read route; missing credentials or trust makes the source unavailable. The [host registration](../src/Hexalith.Tenants/Program.cs) gives the complete source observation ten seconds. The shared reader limits each source walk to 10,000 events and 16 MiB of event payload bytes; exceeding these bounds fails closed even when the principal is an owner.

#### Delegated Tenant Read Evidence

`ResolveTenantReadAuthority` is the content-free delegated read served by `TenantReadAuthorityQueryHandler`. Its static `QueryType` is `Hexalith.Tenants.Queries.ResolveTenantReadAuthority.v1`. The request payload is empty. The response contract is `TenantReadAuthorityResult`.

| Contract | Package | Fields | Intended caller or consumer |
| --- | --- | --- | --- |
| `ResolveTenantReadAuthority` | `Hexalith.Tenants.Contracts` | static `QueryType` | Delegated `projects`, `conversations`, or `folders` workloads requesting current Read evidence |
| `TenantReadAuthorityResult` | `Hexalith.Tenants.Contracts` | `TenantId`, `PrincipalId`, `Allowed`, `NativeProof`, `VerifiedAt` | The requesting workload's Read decision |

`NativeProof` is the native prefix folded for the decision. `VerifiedAt` is the final native source verification instant. The response contains authorization evidence only and does not return roster or grant contents.

### Rejection and Enum Contracts

The rejection table later in this document lists all 14 public rejection contracts, their structured fields, and HTTP boundary mappings. Public enum contracts are `TenantRole`, `TenantStatus`, and `AuditEventCategory`; their values and serialization behavior are documented in [Enums](#enums).

## Three-Outcome Model

Every command produces exactly one of three outcomes:

| Outcome       | Description                                 | Events Produced                                     |
| ------------- | ------------------------------------------- | --------------------------------------------------- |
| **Success**   | Command accepted, state changed             | One or more domain events                           |
| **Rejection** | Business rule violated                      | A rejection event (e.g., `TenantNotFoundRejection`) |
| **NoOp**      | Command is valid but redundant (idempotent) | No events produced                                  |

## Event Envelope Metadata

All events are wrapped in EventStore's event envelope, which provides CloudEvents 1.0 compliance. Each envelope includes metadata fields: `MessageId`, `SequenceNumber`, `Timestamp`, `CorrelationId`, `CausationId`, `UserId`, and more.

Consumers commonly need these envelope fields:

| Metadata | Meaning for consumers |
| --- | --- |
| CloudEvents `id` | DAPR CloudEvents event identifier. Tenants publication stamps it from the command correlation ID plus aggregate-local sequence number. |
| CloudEvents `source` | Event source, currently `hexalith-eventstore/{tenantId}/{domain}`. |
| CloudEvents `type` | Fully-qualified event payload type name. Use it for event type filtering. |
| CloudEvents `specversion` | CloudEvents version; DAPR pub/sub uses CloudEvents 1.0. |
| EventStore `MessageId` | Stable persisted event identifier. Prefer this for deduplication. |
| EventStore `SequenceNumber` | Aggregate-local stream sequence/aggregate version. Use only within one aggregate stream. |
| EventStore `Timestamp` | Server persistence timestamp. |
| EventStore `CorrelationId` | Request/trace correlation ID from the command pipeline. |
| EventStore `CausationId` | Originating command message ID/idempotency key. |
| EventStore `UserId` | Authenticated actor user ID captured by EventStore. |

This document covers the **payload fields** — the domain-specific content inside each event. For the full envelope schema, see the [EventStore Event Envelope documentation](../references/Hexalith.EventStore/docs/concepts/event-envelope.md) ([GitHub link](https://github.com/Hexalith/Hexalith.EventStore/blob/main/docs/concepts/event-envelope.md)).

## Serialization Shape

Event payload bytes persisted by EventStore use `System.Text.Json` with default `System.Text.Json` options, so the domain payload examples in this reference use PascalCase contract property names such as `TenantId`, `CreatedAt`, `ActorUserId`, and `UpdatedAt` rather than REST/web camelCase. EventStore gateway HTTP command requests and some REST responses use web defaults at their own boundary; do not infer event payload casing from command-request examples.

Tenant contract enums add explicit converters:

- `TenantRole` uses `[JsonConverter(typeof(JsonStringEnumConverter<TenantRole>))]`, so values serialize by name, for example `"TenantContributor"`.
- `TenantStatus` uses `TenantStatusJsonConverter`, so values serialize by name and unknown or non-string input reads as `TenantStatus.Unknown`.
- `AuditEventCategory` appears in query DTOs and API responses by enum name at the HTTP boundary.

Timestamp fields are `DateTimeOffset`. Examples use an explicit offset such as `"2026-03-19T14:30:00+00:00"` so subscribers preserve timezone information.

## Contract Stability

> **Pre-v1.0 notice:** Schemas may change before v1.0. After v1.0, only additive changes (new fields with defaults) will be made.

**Example of a backward-compatible change:** In a future v1.1, a new optional field `tags` could be added to `TenantCreated`. Existing subscribers continue working because System.Text.Json ignores unknown properties by default (`JsonSerializerOptions.UnmappedMemberHandling` defaults to `Skip`).

**Forward-compatible enum handling (fail-closed):** Enums serialize **by name** and reserve ordinal `0` as a non-privileged `Unknown` sentinel (TEN-1/TEN-2). A payload with a missing role/status deserializes to `Unknown`; an unrecognized role name throws `JsonException`, while an unrecognized tenant status name materializes as `TenantStatus.Unknown`. Subscribers must treat `Unknown` (and any unrecognized value) as **fail-closed** — deny access and do not treat the tenant as active — never as a usable role or as `Active`. Do **not** map unknown roles to `TenantReader`. Phase 2 may add roles; new names are additive and old payloads remain decodable by name.

---

## Enums

### TenantRole

Defines the permission level of a user within a tenant. Serialized **by name** (e.g. `"TenantOwner"`) in both event payloads and query responses via `[JsonConverter(typeof(JsonStringEnumConverter<TenantRole>))]`. Ordinal `0` is the non-privileged `Unknown` sentinel: a missing or unrecognized role fails closed rather than mapping to a privileged role (TEN-1).

| Ordinal | Name                | Description                                                        |
| ------- | ------------------- | ------------------------------------------------------------------ |
| `0`     | `Unknown`           | Non-privileged sentinel — rejected by the aggregate, never granted |
| `1`     | `TenantOwner`       | Full administrative control over the tenant                        |
| `2`     | `TenantContributor` | Can perform operations within the tenant                           |
| `3`     | `TenantReader`      | Read-only access to tenant data                                    |

### TenantStatus

Defines the operational state of a tenant. Serialized **by name** (e.g. `"Active"`) via `TenantStatusJsonConverter`. Ordinal `0` is the non-active `Unknown` sentinel: an absent or unrecognized status never defaults to `Active` (TEN-2).

| Ordinal | Name       | Description                                                          |
| ------- | ---------- | -------------------------------------------------------------------- |
| `0`     | `Unknown`  | Non-active sentinel — absent/unrecognized status is never active     |
| `1`     | `Active`   | Tenant is operational                                                |
| `2`     | `Disabled` | Tenant is suspended — commands that modify tenant state are rejected |

### AuditEventCategory

Categorizes audit query rows. It is used by `TenantAuditEntry.Category` and the `GetTenantAuditQuery` REST adapter filter.

| Name | Description |
| --- | --- |
| `Access` | Access and role management event |
| `Administrative` | Tenant administration and configuration event |

---

## TenantAggregate

Commands and events for managing individual tenants. Each tenant is an aggregate instance identified by its tenant ID (e.g., `acme-corp`).

### Tenant Lifecycle

#### CreateTenant

Creates a new tenant. Requires trusted global administrator authority from the server-populated command envelope. The aggregate uses the envelope aggregate ID as the canonical managed tenant ID; command payload fields cannot retarget the operation.

**Command fields:**

| Field         | Type    | Description                      |
| ------------- | ------- | -------------------------------- |
| `TenantId`    | string  | Unique identifier for the tenant |
| `Name`        | string  | Display name                     |
| `Description` | string? | Optional description             |

**Success event:** `TenantCreated`

| Field         | Type           | Description                         |
| ------------- | -------------- | ----------------------------------- |
| `TenantId`    | string         | The created tenant's ID             |
| `Name`        | string         | Display name                        |
| `Description` | string?        | Optional description                |
| `CreatedAt`   | DateTimeOffset | Server-generated creation timestamp |
| `IsSynthetic` | bool?         | Immutable exclusion marker for the fixed tenant and marked staging runs. |
| `RunActorId` | string? | Verified creator of a run tenant. Other tenants omit this field. |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "Name": "Acme Corporation",
    "Description": "Primary business tenant",
    "CreatedAt": "2026-03-19T14:30:00+00:00"
}
```

</details>

**Rejections:** `TenantAlreadyExistsRejection`, `InsufficientPermissionsRejection`

---

#### CreateSyntheticTenant

Creates the environment's synthetic tenant. The command is internal and has no REST route; the `create-synthetic-tenant` lifecycle task submits it (see [Create the environment's synthetic tenant](synthetic-tenant-task.md)). The aggregate checks the verified global administrator authority first, then requires the envelope aggregate ID to be canonical and not `system`, then checks existing state.

**Command fields:**

| Field      | Type   | Description                                  |
| ---------- | ------ | -------------------------------------------- |
| `TenantId` | string | Canonical identifier of the synthetic tenant |

**Success event:** `TenantCreated` with `IsSynthetic` set to `true`, the tenant ID as `Name`, and no `Description`. The marker is set only at creation and never changes. A rerun for a tenant that is already synthetic is a no-op and produces no event.

Global administrator tenant lists omit synthetic tenants. Members still see their own synthetic tenant.

**Rejections:** `InsufficientPermissionsRejection`, `SyntheticTenantIdInvalidRejection`, `TenantAlreadyExistsRejection` (the ID belongs to a tenant that is not synthetic)

---

#### UpdateTenant

Updates a tenant's name and description.

**Command fields:**

| Field         | Type    | Description      |
| ------------- | ------- | ---------------- |
| `TenantId`    | string  | Target tenant ID |
| `Name`        | string  | New display name |
| `Description` | string? | New description  |

**Success event:** `TenantUpdated`

| Field         | Type    | Description             |
| ------------- | ------- | ----------------------- |
| `TenantId`    | string  | The updated tenant's ID |
| `Name`        | string  | New display name        |
| `Description` | string? | New description         |
| `UpdatedAt`   | DateTimeOffset | Server-generated update timestamp |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "Name": "Acme Corporation International",
    "Description": "Updated business tenant",
    "UpdatedAt": "2026-03-19T15:45:00+00:00"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `InsufficientPermissionsRejection` (minimum role: `TenantContributor`)

---

#### DisableTenant

Disables a tenant. Disabled tenants reject modification commands.

**Command fields:**

| Field      | Type   | Description      |
| ---------- | ------ | ---------------- |
| `TenantId` | string | Target tenant ID |

**Success event:** `TenantDisabled`

| Field        | Type           | Description                        |
| ------------ | -------------- | ---------------------------------- |
| `TenantId`   | string         | The disabled tenant's ID           |
| `DisabledAt` | DateTimeOffset | Server-generated disable timestamp |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "DisabledAt": "2026-03-19T15:00:00+00:00"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection`
**Duplicate lifecycle state:** If the tenant is already disabled, `TenantLifecycleStateAlreadySetRejection` is produced with the current and requested status.

> Requires trusted global administrator authority.

---

#### EnableTenant

Re-enables a previously disabled tenant.

**Command fields:**

| Field      | Type   | Description      |
| ---------- | ------ | ---------------- |
| `TenantId` | string | Target tenant ID |

**Success event:** `TenantEnabled`

| Field       | Type           | Description                       |
| ----------- | -------------- | --------------------------------- |
| `TenantId`  | string         | The enabled tenant's ID           |
| `EnabledAt` | DateTimeOffset | Server-generated enable timestamp |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "EnabledAt": "2026-03-19T15:30:00+00:00"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection`
**Duplicate lifecycle state:** If the tenant is already active, `TenantLifecycleStateAlreadySetRejection` is produced with the current and requested status.

> Requires trusted global administrator authority.

---

### User-Role Management

#### AddUserToTenant

Adds a user to an active tenant with a specified role. A verified global administrator or a current tenant owner can add members. Only a verified global administrator can add the first member or add members when the tenant has no current owner. The server verifies administrator authority against the native global-administrator source. The requested role describes the member being added, not the caller's authority. A refused command emits only the rejection and leaves membership unchanged.

**Command fields:**

| Field      | Type             | Description                                             |
| ---------- | ---------------- | ------------------------------------------------------- |
| `TenantId` | string           | Target tenant ID                                        |
| `UserId`   | string           | User to add                                             |
| `Role`     | TenantRole (string) | Role to assign: `"TenantOwner"`, `"TenantContributor"`, or `"TenantReader"` |

**Success event:** `UserAddedToTenant`

| Field      | Type             | Description    |
| ---------- | ---------------- | -------------- |
| `TenantId` | string           | The tenant ID  |
| `UserId`   | string           | The added user |
| `Role`     | TenantRole (string) | Assigned role  |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "UserId": "jane-doe",
    "Role": "TenantContributor"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserAlreadyInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection`

---

#### RemoveUserFromTenant

Removes a user from a tenant.

**Command fields:**

| Field      | Type   | Description      |
| ---------- | ------ | ---------------- |
| `TenantId` | string | Target tenant ID |
| `UserId`   | string | User to remove   |

**Success event:** `UserRemovedFromTenant`

| Field      | Type   | Description      |
| ---------- | ------ | ---------------- |
| `TenantId` | string | The tenant ID    |
| `UserId`   | string | The removed user |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "UserId": "jane-doe"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `InsufficientPermissionsRejection`

---

#### ChangeUserRole

Changes a user's role within a tenant.

**Command fields:**

| Field      | Type             | Description        |
| ---------- | ---------------- | ------------------ |
| `TenantId` | string           | Target tenant ID   |
| `UserId`   | string           | Target user        |
| `NewRole`  | TenantRole (string) | New role to assign |

**Success event:** `UserRoleChanged`

| Field      | Type             | Description                          |
| ---------- | ---------------- | ------------------------------------ |
| `TenantId` | string           | The tenant ID                        |
| `UserId`   | string           | The user whose role changed          |
| `OldRole`  | TenantRole (string) | Previous role (from aggregate state) |
| `NewRole`  | TenantRole (string) | New role                             |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "UserId": "jane-doe",
    "OldRole": "TenantContributor",
    "NewRole": "TenantOwner"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection`
**NoOp:** If `NewRole` equals the user's current role, no event is produced.

---

### Tenant Configuration

#### SetTenantConfiguration

Sets a configuration key-value pair on a tenant. Requires a tenant owner or trusted global administrator; tenant contributors cannot change tenant configuration. Keys follow a dot-delimited namespace convention (e.g., `billing.plan`, `parties.maxContacts`). The namespace shape is a convention, not a regex-enforced contract; the service preserves accepted key text exactly. Keys must be present and non-empty, but whitespace-only keys are currently accepted for backward compatibility. Subscribing services should filter their local projection reads by owned prefix to process only their own namespace - for example, `key.StartsWith("billing.", StringComparison.Ordinal)` for the Billing service. The sample consumer uses the same pattern for `sample.` keys and ignores unrelated namespaces without polling, sync jobs, or per-request Tenants API calls.

**Command fields:**

| Field      | Type   | Description                                 |
| ---------- | ------ | ------------------------------------------- |
| `TenantId` | string | Target tenant ID                            |
| `Key`      | string | Configuration key (dot-delimited namespace) |
| `Value`    | string | Configuration value                         |

**Success event:** `TenantConfigurationSet`

| Field      | Type   | Description         |
| ---------- | ------ | ------------------- |
| `TenantId` | string | The tenant ID       |
| `Key`      | string | Configuration key   |
| `Value`    | string | Configuration value |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "Key": "billing.plan",
    "Value": "enterprise"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyRequiredRejection`, `ConfigurationLimitExceededRejection`, `InsufficientPermissionsRejection`
**NoOp:** If a valid key already exists with the same value, no event is produced.

The empty-key rejection applies in the aggregate, including when a native
`set-tenant-configuration` command reaches it. REST route or payload validation
can reject an empty key earlier. This does not change which keys a removal route accepts.

**Configuration limits:** A tenant can store up to 100 configuration keys. A key must contain 1 to 256 `string.Length` characters. An empty key produces `ConfigurationKeyRequiredRejection` without changing configuration. A value can contain 0 to 1024 `string.Length` characters. `ConfigurationLimitExceededRejection.LimitType` uses `KeyCount`, `KeyLength`, or `ValueSize`; `CurrentCount` reports the current key count or submitted key/value length, and `MaxAllowed` reports the configured limit. Oversized values are not stored in the rejection payload.

---

#### RemoveTenantConfiguration

Removes a configuration key from a tenant. Requires a tenant owner or trusted global administrator; tenant contributors cannot remove tenant configuration.

**Command fields:**

| Field      | Type   | Description                 |
| ---------- | ------ | --------------------------- |
| `TenantId` | string | Target tenant ID            |
| `Key`      | string | Configuration key to remove |

**Success event:** `TenantConfigurationRemoved`

| Field      | Type   | Description               |
| ---------- | ------ | ------------------------- |
| `TenantId` | string | The tenant ID             |
| `Key`      | string | Removed configuration key |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "Key": "billing.plan"
}
```

</details>

**Rejections:** `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyNotFoundRejection`, `InsufficientPermissionsRejection`
**Missing key:** If the key does not exist in the tenant's configuration, `ConfigurationKeyNotFoundRejection` is produced and no `TenantConfigurationRemoved` event is produced.

---

## GlobalAdministratorsAggregate

Commands and events for managing global administrators. The GlobalAdministratorsAggregate is a **singleton** using aggregate ID `global-administrators`.

> **Note:** GlobalAdmin commands do **not** include a `TenantId` field. The `TenantId` field in GlobalAdmin events is always `"system"` (the platform tenant context).

> **Authorization:** `BootstrapGlobalAdmin` is the only first-administrator path. `SetGlobalAdministrator` and `RemoveGlobalAdministrator` require the actor in the trusted command envelope to already be present in `GlobalAdministratorsState`.

#### BootstrapGlobalAdmin

Bootstraps the first global administrator. Can only be called once.

**Command fields:**

| Field    | Type   | Description                             |
| -------- | ------ | --------------------------------------- |
| `UserId` | string | User to designate as first global admin |

**Success event:** `GlobalAdministratorSet`

| Field         | Type           | Description                                                |
| ------------- | -------------- | ---------------------------------------------------------- |
| `TenantId`    | string         | Always `"system"`                                          |
| `UserId`      | string         | The designated administrator                               |
| `ActorUserId` | string         | Actor recorded for audit; for bootstrap this is `UserId`   |
| `SetAt`       | DateTimeOffset | Server-generated timestamp for the assignment              |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "system",
    "UserId": "admin-user",
    "ActorUserId": "admin-user",
    "SetAt": "2026-03-19T14:30:00+00:00"
}
```

</details>

**Rejections:** `GlobalAdminAlreadyBootstrappedRejection`

> **Note:** `BootstrapGlobalAdmin` and `SetGlobalAdministrator` produce the same event type (`GlobalAdministratorSet`).

---

#### SetGlobalAdministrator

Designates a user as a global administrator.

**Command fields:**

| Field    | Type   | Description                       |
| -------- | ------ | --------------------------------- |
| `UserId` | string | User to designate as global admin |

**Success event:** `GlobalAdministratorSet`

| Field         | Type           | Description                                   |
| ------------- | -------------- | --------------------------------------------- |
| `TenantId`    | string         | Always `"system"`                             |
| `UserId`      | string         | The designated administrator                  |
| `ActorUserId` | string         | Existing global administrator making the call |
| `SetAt`       | DateTimeOffset | Server-generated timestamp for the assignment |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "system",
    "UserId": "sofia-admin",
    "ActorUserId": "admin-user",
    "SetAt": "2026-03-19T15:00:00+00:00"
}
```

</details>

**Rejections:** `InsufficientPermissionsRejection`, `GlobalAdministratorAlreadyExistsRejection`

---

#### RemoveGlobalAdministrator

Removes a user from the global administrator list.

**Command fields:**

| Field    | Type   | Description                           |
| -------- | ------ | ------------------------------------- |
| `UserId` | string | User to remove from global admin role |

**Success event:** `GlobalAdministratorRemoved`

| Field         | Type           | Description                                   |
| ------------- | -------------- | --------------------------------------------- |
| `TenantId`    | string         | Always `"system"`                             |
| `UserId`      | string         | The removed administrator                     |
| `ActorUserId` | string         | Existing global administrator making the call |
| `RemovedAt`   | DateTimeOffset | Server-generated timestamp for the removal    |

Published on topic: `tenants.events`

<details>
<summary>JSON example</summary>

```json
{
    "TenantId": "system",
    "UserId": "sofia-admin",
    "ActorUserId": "admin-user",
    "RemovedAt": "2026-03-19T15:30:00+00:00"
}
```

</details>

**Rejections:** `InsufficientPermissionsRejection`, `GlobalAdministratorNotFoundRejection`, `LastGlobalAdministratorRejection`

---

## Rejection Events

Rejection events are produced when a command violates a business rule. All rejections implement `IRejectionEvent` and are persisted in the event store alongside success events, providing a complete audit trail.

### Rejection Table

| Rejection                                      | Fields                                                       | HTTP Status | HTTP Boundary Corrective Action                                                                 |
| ---------------------------------------------- | ------------------------------------------------------------ | ----------- | ----------------------------------------------------------------------------------------------- |
| `TenantAlreadyExistsRejection`                 | `TenantId`                                                   | 409         | Use a different identifier or treat the existing resource as the current state.                  |
| `SyntheticTenantIdInvalidRejection`             | `TenantId`                                                   | 422         | Supply a canonical synthetic tenant identifier. |
| `TenantNotFoundRejection`                      | `TenantId`                                                   | 404         | Verify the identifier and tenant context, then retry with an existing resource.                  |
| `TenantDisabledRejection`                      | `TenantId`                                                   | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `TenantLifecycleStateAlreadySetRejection`      | `TenantId`, `CurrentStatus`, `RequestedStatus`, `CommandName` | 409         | Use a different identifier or treat the existing resource as the current state.                  |
| `GlobalAdminAlreadyBootstrappedRejection`      | `TenantId`                                                   | 409         | Use a different identifier or treat the existing resource as the current state.                  |
| `GlobalAdministratorAlreadyExistsRejection`    | `TenantId`, `UserId`                                         | 409         | Use a different identifier or treat the existing resource as the current state.                  |
| `GlobalAdministratorNotFoundRejection`         | `TenantId`, `UserId`                                         | 404         | Verify the identifier and tenant context, then retry with an existing resource.                  |
| `LastGlobalAdministratorRejection`             | `TenantId`, `UserId`                                         | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `UserAlreadyInTenantRejection`                 | `TenantId`, `UserId`, `ExistingRole`                         | 409         | Use a different identifier or treat the existing resource as the current state.                  |
| `UserNotInTenantRejection`                     | `TenantId`, `UserId`                                         | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `RoleEscalationRejection`                      | `TenantId`, `UserId`, `AttemptedRole`                        | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `InsufficientPermissionsRejection`             | `TenantId`, `ActorUserId`, `ActorRole?`, `CommandName`        | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `ConfigurationKeyRequiredRejection`           | `TenantId`                                                   | 422         | Supply a key with at least one character. |
| `ConfigurationLimitExceededRejection`          | `TenantId`, `LimitType`, `CurrentCount`, `MaxAllowed`         | 422         | Review the rejection detail, correct the request, and retry when appropriate.                    |
| `TenantAccessSnapshotLimitExceededRejection` | `TenantId`, `Limit`, `Actual`, `Maximum` | 422 | Reduce source access snapshot size before starting a fresh recovery. |
| `TenantAccessStateMalformedRejection` | `TenantId`, `Field` | 422 | Remediate malformed historical tenant access state before starting a fresh recovery. |
| `ConfigurationKeyNotFoundRejection`            | `TenantId`, `Key`                                             | 404         | Verify the configuration key and tenant context, then retry with an existing key.                |

<details>
<summary>Structured rejection JSON example</summary>

```json
{
    "TenantId": "acme-corp",
    "CurrentStatus": "Disabled",
    "RequestedStatus": "Disabled",
    "CommandName": "DisableTenant"
}
```

</details>

### InsufficientPermissionsRejection Detail

The `ActorRole` field is **nullable**:

- **`null`** — the actor is not a member of the tenant at all. Corrective action: add the user to the tenant first with `AddUserToTenant`.
- **Non-null** — the actor has the specified role but it is insufficient. Corrective action: the user has role `{ActorRole}` but needs `TenantOwner` or `GlobalAdministrator` for this command.

### RFC 7807 Problem Details

Domain command rejections returned from `POST /api/v1/commands` use [RFC 7807 Problem Details](https://www.rfc-editor.org/rfc/rfc7807). The `type` field is a stable domain-rejection URI, not just the event type name. The URI suffix is the `reasonCode`, derived from the rejection event type.

```json
{
    "type": "https://hexalith.io/problems/domain-rejections/tenant-not-found-rejection",
    "title": "Tenant Not Found Rejection",
    "detail": "The command referenced a domain resource that does not exist in the requested tenant context.",
    "status": 404,
    "instance": "/api/v1/commands",
    "correlationId": "abc-123",
    "tenantId": "system",
    "reasonCode": "tenant-not-found-rejection",
    "rejectionType": "Hexalith.Tenants.Contracts.Events.Rejections.TenantNotFoundRejection",
    "correctiveAction": "Verify the identifier and tenant context, then retry with an existing resource."
}
```

The `title`, `detail`, HTTP status, and `correctiveAction` are composed by EventStore's HTTP boundary/catalog. Persisted rejection events remain structured data only. Problem Details responses must not echo raw command payload JSON, serialized rejection event payload JSON, bearer tokens, stack traces, local paths, or sensitive tenant/user values.

### Optimistic Concurrency Conflicts

Persistence-level optimistic concurrency conflicts are EventStore command-pipeline outcomes, not Tenants domain rejection events. EventStore retries state-store conflicts that occur before a successful `EventsStored` checkpoint up to `EventStore:CommandConcurrency:MaxPersistenceConflictRetries` times; the default is `1`.

Each retry rehydrates the latest aggregate state and invokes Tenants domain logic again, so membership, role, and configuration commands evaluate against the ordered event sequence already committed by the winning command. If the retry limit is exhausted, command status is `Rejected` with `FailureReason == "ConcurrencyConflict"`, and the public command endpoint returns sanitized HTTP `409` ProblemDetails with `Retry-After: 1` and the request correlation ID. The response does not expose aggregate IDs, tenant IDs, state-store keys, ETags, payloads, stack traces, tokens, or local paths.

Idempotency records are written only after a terminal command result is known. Replaying a duplicate causation ID after success, domain rejection, no-op, publish-failed, or terminal concurrency conflict returns the cached terminal result and does not append duplicate tenant events.

---

## Query API Reference

Tenant query endpoints are protected REST read adapters over in-process domain query handlers. Controllers validate route/query input, derive the authenticated user from JWT `sub`, validate signed opaque cursors, then dispatch through the Tenants query dispatcher to the relevant `IDomainQueryHandler`. Query authorization and row filtering are handled by the query handler path.

| Endpoint | Query contract | Response |
| --- | --- | --- |
| `GET /api/tenants` | `ListTenantsQuery` | `PaginatedResult<TenantSummary>` |
| `GET /api/tenants/{tenantId}` | `GetTenantQuery` | `TenantDetail` |
| `GET /api/tenants/{tenantId}/users` | `GetTenantUsersQuery` | `PaginatedResult<TenantMember>` |
| `GET /api/users/{userId}/tenants` | `GetUserTenantsQuery` | `PaginatedResult<UserTenantMembership>` |
| `GET /api/tenants/{tenantId}/audit` | `GetTenantAuditQuery` | `PaginatedResult<TenantAuditEntry>` |
| `GET /api/global-administrators/audit` | `GetGlobalAdministratorAuditQuery` | `PaginatedResult<TenantAuditEntry>` |
| `GET /api/global-administrators` | `GetGlobalAdministratorsQuery` | `PaginatedResult<GlobalAdministratorSummary>` |

Paginated responses use the standard shape `{ "items": [...], "cursor": "...", "hasMore": true }`. Standard query endpoints default to page size `20` and clamp at `100`. Audit queries default to page size `100` and clamp at `1000`.

Cursors are signed, opaque, and bound to the query type and authorization scope. A cursor generated for a different tenant, target user, requester, date range, category, or query shape is rejected with a safe validation error and must not reveal embedded tenant IDs, user IDs, filters, or internal state.

Generic gateway callers, such as the Hexalith McpCli `tenants` module, send query payloads with the contracts' CLR member names and page through the gateway envelope (`SubmitQueryRequest.Paging`). When envelope paging is present it alone governs the page: payload paging fields are ignored, the same page-size bounds, signed cursors and cursor scopes apply, offset paging is rejected with `invalid-page`, and every page returns `metadata.paging` with `pageSize`, `hasMore`, and `nextCursor` when another page exists. Without envelope paging only the camelCase `cursor` and `pageSize` fields written by the REST controllers apply; CLR-named `Cursor` and `PageSize` payload members never govern paging. The audit query honors the `From`, `To`, and `Category` filters under either spelling with the same validation, and two spellings of one filter that disagree are rejected with `invalid-envelope`. McpCli `tenants.get-user-tenants` requires a JSON object with a nonblank string `UserId`, including for callers listing their own memberships. Supply the target user's identity-provider subject. McpCli rejects a null payload or an omitted, null, empty, or whitespace-only user identifier before any Gateway call. An entity identifier distinct from the aggregate key `index` must match the payload target or the query is rejected with `invalid-envelope`. REST still takes the user from `GET /api/users/{userId}/tenants`, including the literal user ID `index`, and does not require a query payload. Visibility rules are unchanged. This source contract does not change the currently enrolled McpCli release cohort.

`GET /api/tenants/{tenantId}/audit` accepts optional `from`, `to`, `category`, `cursor`, and `pageSize` query parameters. Audit rows are projection-backed and include:

| Field | Meaning |
| --- | --- |
| `eventId` | Event reference used for stable ordering and support correlation |
| `eventType` | Tenant event type that produced the audit row |
| `category` | Audit category, serialized by enum name |
| `actorId` | Support-safe actor identifier from event metadata |
| `timestamp` | Event timestamp |
| `tenantId` | Tenant scope for the audit row |
| `target` | Best-effort target derived from narrative payload (`userId`, `key`, or tenant ID) |
| `scope` | Tenant scope for the row |
| `outcome` | Event type outcome |
| `narrativePayload` | Support-safe key/value summary, not a raw event payload dump |

Global-administrator events are projected under `audit-global-administrators:singleton`; retained historical tenant `system` evidence uses `audit-tenants:system`. Other tenants retain `audit:{tenantId}`. The old `audit:system` record remains immutable legacy evidence and is read through strict ownership classification. Unknown or conflicting ownership fails closed; existing recognized evidence is preserved. These storage keys do not authorize public use of the reserved tenant `system`.

Public tenant audit reads isolate their canonical tenant. Global-administrator audit reads use the separate `GET /api/global-administrators/audit` route; `GetGlobalAdministratorAuditQuery` accepts `From`, `To`, `Category`, `Cursor`, and `PageSize`, and binds the retained global owner internally. The nullable `Stream` member of `GetTenantAuditQuery` remains an internal compatibility selector and cannot select global evidence through the public tenant route. Cursors, validators and retained snapshots bind the selected owner. Combined historical system versions are opaque; only an explicit canonical global stream can provide ordered global audit provenance. See [storage compatibility, rollout and replay](audit-stream-rollout.md) for safe operational prerequisites and remaining limits.

---

## Quick Reference

| Command                     | Success Event                | Possible Rejections                                                                                                                                 |
| --------------------------- | ---------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| `CreateTenant`              | `TenantCreated`              | `TenantAlreadyExistsRejection`, `InsufficientPermissionsRejection`                                                                                  |
| `CreateSyntheticTenant`     | `TenantCreated` or no-op     | `InsufficientPermissionsRejection`, `SyntheticTenantIdInvalidRejection`, `TenantAlreadyExistsRejection`                                             |
| `UpdateTenant`              | `TenantUpdated`              | `TenantNotFoundRejection`, `TenantDisabledRejection`, `InsufficientPermissionsRejection`                                                            |
| `DisableTenant`             | `TenantDisabled`             | `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection`                                            |
| `EnableTenant`              | `TenantEnabled`              | `TenantNotFoundRejection`, `TenantLifecycleStateAlreadySetRejection`, `InsufficientPermissionsRejection`                                            |
| `RefreshTenantAccess`       | `TenantAccessRefreshed`      | `TenantNotFoundRejection`, `InsufficientPermissionsRejection`, `TenantAccessSnapshotLimitExceededRejection`, `TenantAccessStateMalformedRejection`  |
| `AddUserToTenant`           | `UserAddedToTenant`          | `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserAlreadyInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection` |
| `RemoveUserFromTenant`      | `UserRemovedFromTenant`      | `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `InsufficientPermissionsRejection`                                |
| `ChangeUserRole`            | `UserRoleChanged`            | `TenantNotFoundRejection`, `TenantDisabledRejection`, `UserNotInTenantRejection`, `RoleEscalationRejection`, `InsufficientPermissionsRejection`     |
| `SetTenantConfiguration`    | `TenantConfigurationSet`     | `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyRequiredRejection`, `ConfigurationLimitExceededRejection`, `InsufficientPermissionsRejection`                     |
| `RemoveTenantConfiguration` | `TenantConfigurationRemoved` | `TenantNotFoundRejection`, `TenantDisabledRejection`, `ConfigurationKeyNotFoundRejection`, `InsufficientPermissionsRejection`                       |
| `BootstrapGlobalAdmin`      | `GlobalAdministratorSet`     | `GlobalAdminAlreadyBootstrappedRejection`                                                                                                           |
| `SetGlobalAdministrator`    | `GlobalAdministratorSet`     | `InsufficientPermissionsRejection`, `GlobalAdministratorAlreadyExistsRejection`                                                                      |
| `RemoveGlobalAdministrator` | `GlobalAdministratorRemoved` | `InsufficientPermissionsRejection`, `GlobalAdministratorNotFoundRejection`, `LastGlobalAdministratorRejection`                                      |

## Idempotency

All events include `MessageId` and `SequenceNumber` in the event envelope. Consumers should use `MessageId` for deduplication.

DAPR pub/sub guarantees **at-least-once delivery**, not exactly-once. Network retries, sidecar restarts, and redelivery can cause the same event to arrive multiple times. Without deduplication, this can lead to incorrect state.

`SequenceNumber` can help reason about ordering inside one aggregate stream, such as one managed tenant aggregate. It must not be treated as global ordering across services, tenants, aggregate types, subscriber instances, or redelivery attempts. The sample-consuming-service and Client projection rely on idempotent set/remove operations and bounded last-event metadata rather than global ordering.

For detailed idempotent processing patterns, including message-level deduplication and handler-level idempotency, see [Idempotent Event Processing](idempotent-event-processing.md).

## Staging run tenants

The proposed `tenant-run-lifecycle` flow uses the `tenant-api` surface. The original `tenant-management` flow and operator-only fixed synthetic tenant task retain their administrator requirements. A matching EventStore source build exposes the new commands only on the service surface. With the current released SDK they fail closed under the unsupported step-up policy.

1. Send `CreateRunTenant` to `POST {tenantId}/run` with `platform:tenants`, the canonical run target and boolean `isSynthetic` set to true. A verified empty native source and gateway grant are required. The server records the initiating subject and grants that actor only `TenantReader`. The detail model tracks the reader. Ordinary membership lists omit the run, and the synthetic index marker excludes it from administrator lists.
2. Use `get-tenant` on that target with the same actor. Both current gateway authority and projected reader membership are required. The subject never receives global administration or a general run tenant grant.
3. Send `DisableRunTenant` to `POST {tenantId}/run/cleanup` with `platform:tenants` and only the same tenant ID. The original two-event prefix must still name that creator. Cleanup removes the reader and disables the tenant in one batch. Retain the disabled record for audit and refuse re-enablement. Verify the disabled state and empty membership independently. If confirmation is unavailable, report the opaque run and tenant references as outstanding cleanup.

The EventStore actor must enroll the exact managed stream and Tenants must verify its complete command source against the configured platform workload. An unverified caller cannot supply this authority through command extensions. The flow still requires owner review, a compatible published SDK, live realm admission and matched release qualification.
