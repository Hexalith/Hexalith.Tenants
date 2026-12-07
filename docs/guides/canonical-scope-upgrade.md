# Canonical scope upgrade (7.0.0)

Tenants administration and cross-tenant catalog operations now use declared platform scopes. The public `system` tenant is reserved; existing `system` stream identities remain an internal storage detail behind the authenticated EventStore workload route.

The 7.0.0 package cohort requires EventStore 4.0.4 and McpCli.Abstractions 2.0.0. Builds using the bootstrap catalog select public EventStore 6.0.0 and McpCli.Abstractions 6.0.0 by default. Tenant-access recovery requires EventStore 5.3.0, 5.3.1, 5.4.0, 5.5.1, 5.5.2, 5.6.0, 5.7.1, 5.8.0 or the selected catalog SDK; historical archive admission retains earlier qualified cohorts. Upgrade those producers first, then upgrade all Tenants packages together. Update callers that supplied `system` as a public tenant or expected a per-call tenant for a platform-scoped operation. The catalog includes the global administrator audit query as a separate platform operation.
