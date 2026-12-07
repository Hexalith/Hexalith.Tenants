using Hexalith.Tenants.Authorization;
using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Tenants.Configuration;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.Telemetry;

using Microsoft.Extensions.Options;

namespace Hexalith.Tenants.Queries.Handlers;

/// <summary>
/// Serves the <c>get-tenant-users</c> query: the paginated members of a tenant with their roles, gated
/// by tenant membership or global-administrator role.
/// </summary>
public sealed class GetTenantUsersQueryHandler(
    IReadModelStore store,
    ITenantsGlobalAdministratorAuthority administratorAuthority,
    IQueryCursorCodec cursorCodec,
    TenantTelemetry telemetry,
    ILogger<GetTenantUsersQueryHandler> logger,
    IOptions<ReadModelFreshnessOptions>? freshnessOptions = null,
    TimeProvider? timeProvider = null,
    IOptions<TenantReadModelStorageOptions>? storageOptions = null)
    : TenantQueryHandlerBase(store, administratorAuthority, cursorCodec, telemetry, logger, freshnessOptions, timeProvider, storageOptions) {
    /// <inheritdoc/>
    /// <summary>Gets the offline route declaration from the same owner metadata as runtime dispatch.</summary>
    public static Hexalith.EventStore.Contracts.Routing.RouteContractDeclaration CatalogDeclaration =>
        Hexalith.Tenants.Server.Routing.TenantCatalogCapabilities.HandlerQueries.Single(route => route.MessageType == GetTenantUsersQuery.QueryType);

    public override string QueryType => CatalogDeclaration.MessageType!;

    /// <inheritdoc/>
    protected override async Task<QueryResult> ExecuteCoreAsync(QueryEnvelope envelope, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        TenantQueryPaginationPayload pagination = ResolveStandardPagination(envelope);
        if (pagination.ErrorMessage is not null)
        {
            return new QueryResult(false, default, ErrorMessage: pagination.ErrorMessage);
        }

        string scope = TenantQueryCursorScopes.GetTenantUsers(envelope.AggregateId);
        if (!CursorCodec.TryDecode(pagination.Cursor, GetTenantUsersQuery.QueryType, scope, out string? cursor, out string? failureReason)) {
            return InvalidCursorResult(GetTenantUsersQuery.QueryType, "get-tenant-users", envelope.AggregateId, envelope.UserId, failureReason);
        }

        ReadModelEntry<TenantReadModel>? tenantEntry = await GetStateEntryAsync<TenantReadModel>(
            TenantProjectionKeyPrefix + envelope.AggregateId, cancellationToken).ConfigureAwait(false);
        TenantReadModel? model = tenantEntry?.Value;
        cancellationToken.ThrowIfCancellationRequested();

        if (model is null || string.IsNullOrEmpty(model.TenantId)) {
            return await IsGlobalAdminAsync(envelope, cancellationToken).ConfigureAwait(false)
                ? new QueryResult(false, default, ErrorMessage: "Tenant not found")
                : new QueryResult(false, default, ErrorMessage: QueryAdapterFailureReason.Forbidden);
        }

        if (!await IsAuthorizedForTenantAsync(envelope, model, cancellationToken).ConfigureAwait(false)) {
            return new QueryResult(false, default, ErrorMessage: "Forbidden");
        }

        PaginatedResult<TenantMember> result = ProtectCursor(
            Paginate(
                GetConcreteMembers(model),
                cursor,
                pagination.PageSize,
                kvp => kvp.Key,
                kvp => new TenantMember(kvp.Key, kvp.Value),
                cancellationToken),
            GetTenantUsersQuery.QueryType,
            scope);

        cancellationToken.ThrowIfCancellationRequested();
        JsonElement payload = SerializeToElement(result);
        return CreateSuccessResult(payload, "tenants", model, tenantEntry?.ETag, TenantQueryEnvelopePaging.CreateMetadata(pagination, result));
    }
}
