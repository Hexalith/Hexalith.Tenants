using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Rest;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Tenants.Contracts.Commands;

/// <summary>Requests a marked, staging-only tenant for the enrolled run.</summary>
/// <param name="TenantId">Canonical run tenant address.</param>
/// <param name="IsSynthetic">Required exclusion marker. Only true is accepted.</param>
[RestRoute(RestVerb.Post, "{tenantId}/run", ApiScope = "tenants")]
public sealed record CreateRunTenant(string TenantId, bool IsSynthetic) : ICommandContract
{
    /// <inheritdoc/>
    public static string Domain => TenantIdentity.Domain;
    /// <inheritdoc/>
    public static string CommandType => "create-run-tenant";
    /// <inheritdoc/>
    public string AggregateId => TenantId;
}
