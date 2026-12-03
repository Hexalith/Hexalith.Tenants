namespace Hexalith.Tenants.Contracts.Events.Rejections;

/// <summary>Rejects a configuration write with an empty key.</summary>
/// <param name="TenantId">The managed tenant identifier.</param>
public sealed record ConfigurationKeyRequiredRejection(string TenantId) : IRejectionEvent;
