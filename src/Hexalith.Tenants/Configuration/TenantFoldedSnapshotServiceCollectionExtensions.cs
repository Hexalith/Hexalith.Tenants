using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.DomainService;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;
using Hexalith.Tenants.Server.Aggregates;

namespace Hexalith.Tenants.Configuration;

/// <summary>
/// Enrolls the Tenants domain-service host in bounded V1 event serialization and folded-snapshot capture
/// using the single immutable <see cref="TenantFoldedSnapshotQualification"/> declaration.
/// </summary>
public static class TenantFoldedSnapshotServiceCollectionExtensions {
    internal const int StandardEventPayloadMaximumBytes = 65_536;

    /// <summary>
    /// Registers the reviewed <see cref="TenantState"/> folded-snapshot qualification and complete bounded V1
    /// serializer inventory for the <c>tenants</c> domain.
    /// </summary>
    /// <param name="services">The domain-service dependency injection container.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddTenantFoldedSnapshotDomainQualification(this IServiceCollection services) {
        ArgumentNullException.ThrowIfNull(services);
        _ = services.AddEventStoreFoldedSnapshotQualification<TenantState>(
            TenantFoldedSnapshotQualification.Domain,
            TenantFoldedSnapshotQualification.AggregateType,
            TenantFoldedSnapshotQualification.ProfileId,
            TenantFoldedSnapshotQualification.ParityEvidenceId,
            TenantFoldedSnapshotQualification.Limits);
        _ = services.AddEventStoreBoundedV1DomainSerialization(
            TenantFoldedSnapshotQualification.Domain,
            ConfigureBoundedV1Serialization);
        return services;
    }

    internal static void ConfigureBoundedV1Serialization(BoundedV1DomainSerializerProfile profile) {
        ArgumentNullException.ThrowIfNull(profile);

        // Inventory every success and rejection event handled by TenantAggregate / TenantState.
        // Serialize with JsonSerializerOptions.Default to preserve byte-for-byte parity with
        // DomainServiceWireResult.FromDomainResult (legacy PascalCase UTF-8 JSON + CLR FullName alias).
        _ = AddJson<TenantCreated>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantUpdated>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantDisabled>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantEnabled>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<UserAddedToTenant>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<UserRemovedFromTenant>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<UserRoleChanged>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantConfigurationSet>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantConfigurationRemoved>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantAccessRefreshed>(profile, ProjectionSnapshotLimits.Default.MaxSerializedBytes);

        _ = AddJson<ConfigurationLimitExceededRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<ConfigurationKeyRequiredRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<ConfigurationKeyNotFoundRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<InsufficientPermissionsRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<RoleEscalationRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantAlreadyExistsRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<SyntheticTenantIdInvalidRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantDisabledRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantLifecycleStateAlreadySetRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantNotFoundRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<UserAlreadyInTenantRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<UserNotInTenantRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantAccessSnapshotLimitExceededRejection>(profile, StandardEventPayloadMaximumBytes);
        _ = AddJson<TenantAccessStateMalformedRejection>(profile, StandardEventPayloadMaximumBytes);
    }

    private static BoundedV1DomainSerializerProfile AddJson<TPayload>(
        BoundedV1DomainSerializerProfile profile,
        int maximumPayloadBytes)
        where TPayload : IEventPayload
        => profile.Add<TPayload>(
            typeof(TPayload).FullName!,
            "json",
            maximumPayloadBytes,
            static (payload, sink, token) => JsonSerializer.SerializeAsync(sink, payload, JsonSerializerOptions.Default, token));
}
