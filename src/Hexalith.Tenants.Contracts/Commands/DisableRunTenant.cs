using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Rest;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Tenants.Contracts.Commands;

/// <summary>Removes the initiating reader and disables its run tenant without erasing history.</summary>
/// <param name="TenantId">Canonical run tenant address.</param>
[RestRoute(RestVerb.Post, "{tenantId}/run/cleanup", ApiScope = "tenants")]
public sealed record DisableRunTenant(string TenantId) : ICommandContract
{
    /// <inheritdoc/>
    public static string Domain => TenantIdentity.Domain;
    /// <inheritdoc/>
    public static string CommandType => "disable-run-tenant";
    /// <inheritdoc/>
    public string AggregateId => TenantId;
}
