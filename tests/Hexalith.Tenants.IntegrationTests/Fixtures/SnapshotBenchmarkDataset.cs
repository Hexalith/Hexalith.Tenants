using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Contracts.Serialization;
using Hexalith.EventStore.Testing.Integration.Benchmarking;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.Server.Aggregates;

namespace Hexalith.Tenants.IntegrationTests.Fixtures;

/// <summary>Builds benchmark history with the same pure command handlers and state folds as the live actor.</summary>
internal static class SnapshotBenchmarkDataset
{
    internal const int TenantCount = 1_000;
    internal const int EventsPerTenant = 500;
    internal const int BatchSize = 50;
    internal const int ConfigurationKeyCount = 100;
    internal const int MaxConcurrentActors = 16;

    /// <summary>Constructs one stream and the last snapshot due under the fixture's policy.</summary>
    internal static BenchmarkAggregateDefinition CreateStream(string tenantId, int interval)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(interval);
        var state = new TenantState();
        var events = new List<BenchmarkEventDefinition>(EventsPerTenant);
        BenchmarkSnapshotDefinition? snapshot = null;
        int snapshotSequence = EventsPerTenant / interval * interval;

        Append<CreateTenant, TenantCreated>(
            new CreateTenant(tenantId, $"Perf Tenant {tenantId}", "Performance test seed"), TenantAggregate.Handle, state.Apply);
        for (int i = 1; i < EventsPerTenant; i++)
        {
            switch (i % 3)
            {
                case 0:
                    Append<AddUserToTenant, UserAddedToTenant>(
                        new AddUserToTenant(tenantId, $"user-{i}", TenantRole.TenantReader), TenantAggregate.Handle, state.Apply);
                    break;
                case 1:
                    Append<SetTenantConfiguration, TenantConfigurationSet>(
                        new SetTenantConfiguration(tenantId, $"config-key-{i % ConfigurationKeyCount}", $"value-{i}"), TenantAggregate.Handle, state.Apply);
                    break;
                default:
                    Append<UpdateTenant, TenantUpdated>(
                        new UpdateTenant(tenantId, $"Perf Tenant {tenantId} v{i}", $"Seed event {i}"), TenantAggregate.Handle, state.Apply);
                    break;
            }
        }

        return new(TenantIdentity.ForTenant(tenantId), TenantFoldedSnapshotQualification.AggregateType, events, snapshot);

        void Append<TCommand, TEvent>(TCommand command, Func<TCommand, TenantState?, CommandEnvelope, DomainResult> handle, Action<TEvent> apply)
            where TEvent : IEventPayload
        {
            CommandEnvelope envelope = CreateEnvelope(tenantId, command);
            if (handle(command, events.Count == 0 ? null : state, envelope).Events is not [TEvent payload])
            {
                throw new InvalidOperationException($"Expected one {typeof(TEvent).Name} during benchmark preparation.");
            }

            apply(payload);
            DateTimeOffset timestamp = DateTimeOffset.UtcNow;
            events.Add(new BenchmarkEventDefinition(
                UniqueIdHelper.GenerateSortableUniqueStringId(), timestamp, envelope.CorrelationId, envelope.MessageId,
                envelope.UserId, "1.0.0", typeof(TEvent).FullName!, 1, "json",
                JsonSerializer.SerializeToUtf8Bytes(payload), EventStorePayloadProtectionMetadata.Unprotected()));
            if (events.Count == snapshotSequence)
            {
                snapshot = new(snapshotSequence, JsonSerializer.SerializeToElement(state, EventStorePayloadSerialization.Options),
                    timestamp, EventStorePayloadProtectionMetadata.Unprotected());
            }
        }
    }

    /// <summary>Creates a command for the fixture's verified administrator.</summary>
    internal static CommandEnvelope CreateEnvelope<T>(string tenantId, T command)
        => new(UniqueIdHelper.GenerateSortableUniqueStringId(), TenantIdentity.DefaultTenantId, TenantIdentity.Domain,
            tenantId, typeof(T).Name, JsonSerializer.SerializeToUtf8Bytes(command),
            UniqueIdHelper.GenerateSortableUniqueStringId(), null, TenantsDaprTestFixture.VerifiedGlobalAdministrator,
            new Dictionary<string, string> { ["actor:globalAdmin"] = "true" });
}
