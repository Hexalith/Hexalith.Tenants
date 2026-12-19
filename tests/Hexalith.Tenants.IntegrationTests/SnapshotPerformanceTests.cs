#pragma warning disable CA2007

using System.Diagnostics;
using System.Text.Json;

using Dapr.Actors;
using Dapr.Actors.Client;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Events;
using Hexalith.EventStore.Testing.Integration.Benchmarking;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.IntegrationTests.Fixtures;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using static Hexalith.Tenants.IntegrationTests.Fixtures.SnapshotBenchmarkDataset;

namespace Hexalith.Tenants.IntegrationTests;

/// <summary>Measures one cold actor command against 500,000 events. Service restart readiness is a separate measurement.</summary>
[Collection("TenantsDaprTest")]
[DaprTestSerialization]
[Trait("Category", "Performance")]
public class SnapshotPerformanceTests : IDisposable
{
    private readonly IDisposable _daprTestLease;
    private readonly TenantsDaprTestFixture _fixture;

    /// <summary>Acquires the shared sidecar lease before any actor work.</summary>
    public SnapshotPerformanceTests(TenantsDaprTestFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
        fixture.PerformanceProgress.SetPhase(SnapshotPerformanceProgress.Phase.ExecutionGateWait);
        try { _daprTestLease = DaprTestExecutionGate.Enter(); }
        catch { fixture.PerformanceProgress.Failed(); throw; }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _daprTestLease.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Checks cold command latency and the event appended by the production actor.</summary>
    [DaprPerformanceFact]
    public async Task ColdActorCommand_CompletesWithin30Seconds_With500KEvents()
    {
        SnapshotPerformanceProgress progress = _fixture.PerformanceProgress;
        CancellationToken token = TestContext.Current.CancellationToken;
        try
        {
            progress.SetPhase(SnapshotPerformanceProgress.Phase.BenchmarkSetup);
            _fixture.SkipIfUnavailable();
            int interval = _fixture.BenchmarkSnapshotInterval;
            var factory = new ActorProxyFactory(new ActorProxyOptions { HttpEndpoint = _fixture.DaprHttpEndpoint });
            using var client = new HttpClient();
            var lifecycle = new DaprBenchmarkActorLifecycle(factory, client, new Uri(_fixture.AppEndpoint), _fixture.AggregateActorTypeName);
            using var builder = new BenchmarkDatasetBuilder(
                new Uri(_fixture.DaprHttpEndpoint),
                _fixture.HostServices.GetRequiredService<IGlobalPositionAllocator>(),
                _fixture.AggregateActorTypeName, lifecycle,
                new BenchmarkDatasetBuilderOptions { MaxConcurrentActors = MaxConcurrentActors });

            string[] tenantIds = [.. Enumerable.Range(0, TenantCount).Select(i => $"t-perf-{i:D4}-{Guid.NewGuid():N}")];
            progress.SetPhase(SnapshotPerformanceProgress.Phase.Seeding);
            foreach (string[] batch in tenantIds.Chunk(BatchSize))
            {
                token.ThrowIfCancellationRequested();
                BenchmarkAggregateDefinition[] streams = [.. batch.Select(id => CreateStream(id, interval))];
                var definition = new BenchmarkDatasetDefinition("tenants-cold-command", streams);
                BenchmarkDatasetReceipt receipt = await builder.SeedAsync(definition, token);
                receipt.AggregateCount.ShouldBe(batch.Length);
                int configurations = streams.Sum(stream => stream.Events.Count(e => e.EventTypeName == typeof(TenantConfigurationSet).FullName));
                progress.RecordBatch(receipt.AggregateCount, receipt.EventCount, configurations, receipt.SnapshotCount);
            }
            progress.SetPhase(SnapshotPerformanceProgress.Phase.SeedingComplete);

            string tenantId = tenantIds[Random.Shared.Next(tenantIds.Length)];
            var identity = TenantIdentity.ForTenant(tenantId);
            progress.SetPhase(SnapshotPerformanceProgress.Phase.TargetDeactivation);
            AggregateStreamMetadata metadata = await lifecycle.ActivateAsync(identity, token);
            metadata.CurrentSequence.ShouldBe(EventsPerTenant);
            await lifecycle.DeactivateAsync(identity, token);
            progress.SetPhase(SnapshotPerformanceProgress.Phase.TargetDeactivated);

            var update = new UpdateTenant(tenantId, "Rehydration Test", "Cold-start rehydration measurement");
            CommandEnvelope command = CreateEnvelope(tenantId, update);
            IAggregateActor actor = factory.CreateActorProxy<IAggregateActor>(new ActorId(identity.ActorId), _fixture.AggregateActorTypeName);
            progress.SetPhase(SnapshotPerformanceProgress.Phase.Rehydration);
            var stopwatch = Stopwatch.StartNew();
            CommandProcessingResult result = await actor.ProcessCommandAsync(command);
            stopwatch.Stop();
            progress.RecordRehydration(stopwatch.Elapsed);
            progress.SetPhase(SnapshotPerformanceProgress.Phase.RehydrationComplete);

            result.Accepted.ShouldBeTrue();
            result.EventCount.ShouldBe(1);
            stopwatch.Elapsed.TotalSeconds.ShouldBeLessThan(30);
            EventEnvelope appended = (await actor.ReadEventsRangeAsync(EventsPerTenant, EventsPerTenant + 1, 1)).ShouldHaveSingleItem();
            appended.SequenceNumber.ShouldBe(EventsPerTenant + 1);
            JsonSerializer.Deserialize<TenantUpdated>(appended.Payload)!.Name.ShouldBe(update.Name);
            progress.BenchmarkPassed();
        }
        catch { progress.Failed(); throw; }
    }
}
