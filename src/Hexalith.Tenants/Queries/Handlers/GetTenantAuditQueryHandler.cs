using Hexalith.Tenants.Authorization;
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
/// Serves the <c>get-tenant-audit</c> query: the paginated audit trail for a tenant, restricted to
/// global administrators and defended in depth against cross-tenant row leakage.
/// </summary>
public class GetTenantAuditQueryHandler(
    IReadModelStore store,
    ITenantsGlobalAdministratorAuthority administratorAuthority,
    IQueryCursorCodec cursorCodec,
    TenantTelemetry telemetry,
    ILogger<GetTenantAuditQueryHandler> logger,
    IOptions<ReadModelFreshnessOptions>? freshnessOptions = null,
    TimeProvider? timeProvider = null,
    IOptions<TenantReadModelStorageOptions>? storageOptions = null)
    : TenantQueryHandlerBase(store, administratorAuthority, cursorCodec, telemetry, logger, freshnessOptions, timeProvider, storageOptions) {
    // Stable EventStore wire value: the current source symbol is absent from the pinned package.
    private const string ResponseMismatch = "actor-response-mismatch";

    /// <inheritdoc/>
    /// <summary>Gets the offline route declaration from the same owner metadata as runtime dispatch.</summary>
    public static Hexalith.EventStore.Contracts.Routing.RouteContractDeclaration CatalogDeclaration =>
        Hexalith.Tenants.Server.Routing.TenantCatalogCapabilities.HandlerQueries.Single(route => route.MessageType == GetTenantAuditQuery.QueryType);

    public override string QueryType => CatalogDeclaration.MessageType!;

    /// <summary>Gets an owner selector enforced by a dedicated audit route.</summary>
    protected virtual string? RequiredStream => null;

    /// <inheritdoc/>
    protected override async Task<QueryResult> ExecuteCoreAsync(QueryEnvelope envelope, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(envelope);
        // CRITICAL: Check GlobalAdmin FIRST — non-admins must get 403, not 501
        if (!await IsGlobalAdminAsync(envelope, cancellationToken).ConfigureAwait(false)) {
            return new QueryResult(false, default, ErrorMessage: "Forbidden");
        }

        // QueryEnvelope.ctor enforces non-empty AggregateId, so the "audit:" shared-key vector
        // raised in review is unreachable through any constructor path.

        // Present envelope paging alone governs the page, so the legacy payload paging fields are not read.
        TenantAuditQueryPayload query = DeserializeAuditPayload(envelope.Payload, includePaging: envelope.Paging is null);
        if (RequiredStream is { } owner)
        {
            if (envelope.AggregateId != "system" || query.Stream is not null && query.Stream != owner)
                return new QueryResult(false, default, ErrorMessage: QueryAdapterFailureReason.InvalidEnvelope);
            query = query with { Stream = owner };
        }
        if (query.ErrorMessage is not null || !TenantAuditOwnership.IsValidSelector(query.Stream, envelope.AggregateId)) {
            return new QueryResult(false, default, ErrorMessage: query.ErrorMessage ?? QueryAdapterFailureReason.InvalidEnvelope);
        }

        TenantQueryPaginationPayload pagination = ResolveAuditPagination(envelope, query);
        if (pagination.ErrorMessage is not null) {
            return new QueryResult(false, default, ErrorMessage: pagination.ErrorMessage);
        }

        string scope = TenantQueryCursorScopes.GetTenantAudit(
            envelope.UserId,
            envelope.AggregateId,
            query.From,
            query.To,
            query.Category,
            query.Stream);
        if (!CursorCodec.TryDecode(pagination.Cursor, QueryType, scope, out string? cursor, out string? failureReason)) {
            return InvalidCursorResult(QueryType, QueryType, envelope.AggregateId, envelope.UserId, failureReason);
        }

        cancellationToken.ThrowIfCancellationRequested();
        TenantAuditReadModel? model;
        string? eTag;
        if (envelope.AggregateId == "system")
        {
            bool available;
            (model, eTag, available) = await TenantSystemAuditReader.ReadAsync(
                ReadModelStore, ConfiguredStateStoreName, query.Stream, cancellationToken).ConfigureAwait(false);
            if (!available)
            {
                return new QueryResult(false, default, ErrorMessage: ResponseMismatch);
            }
        }
        else
        {
            ReadModelEntry<TenantAuditReadModel>? auditEntry = await GetStateEntryAsync<TenantAuditReadModel>(
                TenantAuditStreams.GetTenantKey(envelope.AggregateId), cancellationToken).ConfigureAwait(false);
            model = auditEntry?.Value;
            eTag = auditEntry?.ETag;
        }
        cancellationToken.ThrowIfCancellationRequested();

        // NFR5 defense-in-depth: a projection bug must not leak rows from another tenant.
        IEnumerable<TenantAuditEntry> entries = (model?.Entries ?? [])
            .Where(e => string.Equals(e.TenantId, envelope.AggregateId, StringComparison.Ordinal));
        if (query.From is not null) {
            entries = entries.Where(e => e.Timestamp >= query.From.Value);
        }

        if (query.To is not null) {
            entries = entries.Where(e => e.Timestamp <= query.To.Value);
        }

        if (query.Category is not null) {
            entries = entries.Where(e => e.Category == query.Category.Value);
        }

        cancellationToken.ThrowIfCancellationRequested();
        PaginatedResult<TenantAuditEntry> result = ProtectCursor(
            PaginateAuditEntries(entries, cursor, pagination.PageSize, cancellationToken,
                distinguishOwners: envelope.AggregateId == "system" && query.Stream is null),
            QueryType,
            scope);
        cancellationToken.ThrowIfCancellationRequested();
        return CreateSuccessResult(
            SerializeToElement(result),
            "tenants",
            model,
            eTag,
            TenantQueryEnvelopePaging.CreateMetadata(pagination, result));
    }
}
