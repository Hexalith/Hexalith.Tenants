using System.Text.Json;

using Hexalith.EventStore.Contracts.Serialization;
using Hexalith.EventStore.Testing.Integration.Benchmarking;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.IntegrationTests.Fixtures;
using Hexalith.Tenants.Server.Aggregates;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

/// <summary>Checks the benchmark's event distribution and snapshot boundaries without a sidecar.</summary>
public sealed class SnapshotBenchmarkDatasetTests
{
    [Fact]
    public void DefaultStreamPreservesCommandMixAndFoldedState()
    {
        const string tenant = "benchmark-tenant";
        BenchmarkAggregateDefinition stream = SnapshotBenchmarkDataset.CreateStream(tenant, 100);
        stream.Identity.ShouldBe(TenantIdentity.ForTenant(tenant));
        stream.AggregateType.ShouldBe(TenantFoldedSnapshotQualification.AggregateType);
        stream.Events.Count.ShouldBe(500);
        stream.Events.Select(e => e.MessageId).Distinct().Count().ShouldBe(500);
        stream.Events[0].EventTypeName.ShouldBe(typeof(TenantCreated).FullName);
        stream.Events.Count(e => e.EventTypeName == typeof(TenantUpdated).FullName).ShouldBe(166);
        stream.Events.Count(e => e.EventTypeName == typeof(UserAddedToTenant).FullName).ShouldBe(166);
        stream.Events.Count(e => e.EventTypeName == typeof(TenantConfigurationSet).FullName).ShouldBe(167);

        BenchmarkSnapshotDefinition snapshot = stream.Snapshot.ShouldNotBeNull();
        snapshot.SequenceNumber.ShouldBe(500);
        TenantState state = snapshot.State.Deserialize<TenantState>(EventStorePayloadSerialization.Options).ShouldNotBeNull();
        state.TenantId.ShouldBe(tenant);
        state.Name.ShouldBe("Perf Tenant benchmark-tenant v497");
        state.Status.ShouldBe(TenantStatus.Active);
        state.HasMembershipHistory.ShouldBeTrue();
        state.Users.Count.ShouldBe(166);
        state.Users["user-498"].ShouldBe(TenantRole.TenantReader);
        state.Configuration.Count.ShouldBe(100);
        state.Configuration["config-key-99"].ShouldBe("value-499");
    }

    [Fact]
    public void SnapshotExcludesEventsInTheReplayTail()
    {
        BenchmarkAggregateDefinition stream = SnapshotBenchmarkDataset.CreateStream("tail-tenant", 120);
        BenchmarkSnapshotDefinition snapshot = stream.Snapshot.ShouldNotBeNull();
        snapshot.SequenceNumber.ShouldBe(480);
        TenantState state = snapshot.State.Deserialize<TenantState>(EventStorePayloadSerialization.Options).ShouldNotBeNull();
        state.Name.ShouldBe("Perf Tenant tail-tenant v479");
        state.Users.ContainsKey("user-498").ShouldBeFalse();
        state.Configuration["config-key-99"].ShouldBe("value-199");
        TenantConfigurationSet last = JsonSerializer.Deserialize<TenantConfigurationSet>(stream.Events[^1].Payload).ShouldNotBeNull();
        last.Value.ShouldBe("value-499");
    }

    [Fact]
    public void NoSnapshotIsSeededBeforeTheFirstInterval()
        => SnapshotBenchmarkDataset.CreateStream("unsnapshotted", 501).Snapshot.ShouldBeNull();
}
