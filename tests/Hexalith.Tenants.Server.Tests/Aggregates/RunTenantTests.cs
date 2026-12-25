using System.Security.Claims;
using System.Text.Json;

using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Projections;
using Hexalith.Tenants.Queries.Handlers;
using Hexalith.Tenants.Server.Aggregates;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.Telemetry;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

using Xunit;

namespace Hexalith.Tenants.Server.Tests.Aggregates;

public sealed partial class RunTenantTests
{
    private const string Target = "run-check1";
    private const string Actor = "creator";
    private const string Origin = "eventstore:run-tenant-origin";
    private const string Grant = "eventstore:run-tenant-grant";
    private readonly InMemoryReadModelStore _store = new();

    [Fact]
    public async Task VerifiedCreatorCanReadThenCloseOnlyItsOwnMarkedRun()
    {
        DomainServiceWireResult created = await ProcessAsync(Request([]));
        created.IsRejection.ShouldBeFalse();
        created.Events.Count.ShouldBe(2);
        var creation = JsonSerializer.Deserialize<TenantCreated>(created.Events[0].Payload, JsonSerializerOptions.Web)!;
        creation.RunActorId.ShouldBe(Actor);
        creation.IsSynthetic.ShouldBe(true);
        JsonSerializer.Deserialize<UserAddedToTenant>(created.Events[1].Payload, JsonSerializerOptions.Web)
            .ShouldBe(new UserAddedToTenant(Target, Actor, TenantRole.TenantReader));
        await ProjectAsync(created.Events);
        (await ReadAsync(Actor)).Success.ShouldBeTrue();
        (await ReadAsync("other")).Success.ShouldBeFalse();
        var index = (await _store.GetAsync<TenantIndexReadModel>("statestore", "projection:tenant-index:singleton",
            TestContext.Current.CancellationToken)).Value.ShouldNotBeNull();
        index.Tenants[Target].IsSynthetic.ShouldBe(true);
        index.Tenants[Target].IsRun.ShouldBeTrue();
        index.UserTenants.ShouldBeEmpty();

        (await ProcessAsync(Request(created.Events, "other"))).IsRejection.ShouldBeTrue();
        DomainServiceWireResult cleanup = await ProcessAsync(Request(created.Events));
        cleanup.IsRejection.ShouldBeFalse();
        cleanup.Events.Select(e => e.EventTypeName).ShouldBe([typeof(UserRemovedFromTenant).FullName, typeof(TenantDisabled).FullName]);
        DomainServiceWireEvent[] history = [.. created.Events, .. cleanup.Events];
        await ProjectAsync(history);
        var closed = (await _store.GetAsync<TenantReadModel>("statestore", "projection:tenants:" + Target,
            TestContext.Current.CancellationToken)).Value.ShouldNotBeNull();
        closed.Status.ShouldBe(TenantStatus.Disabled);
        closed.Members.ShouldBeEmpty();
        (await ReadAsync(Actor)).Success.ShouldBeFalse();
        (await ProcessAsync(Request(history))).IsRejection.ShouldBeTrue();
    }

    [Fact]
    public async Task UnverifiedOrRetargetedCommandsCannotUseTheRunPath()
    {
        DomainServiceRequest request = Request([]);
        await Should.ThrowAsync<UnauthorizedAccessException>(() => ProcessAsync(request with { CompleteSource = null }));
        await Should.ThrowAsync<UnauthorizedAccessException>(() => ProcessAsync(request with
        {
            Command = request.Command with { UserId = "other" },
        }, Principal(request)));
        var command = new CreateRunTenant(Target, true);
        CommandEnvelope envelope = request.Command;
        TenantAggregate.Handle(command, null, envelope).IsRejection.ShouldBeTrue();
        TenantAggregate.Handle(new DisableRunTenant(Target), null, envelope).IsRejection.ShouldBeTrue();
        foreach (var invalid in new[] {
            envelope with { Extensions = null }, envelope with { Extensions = [] },
            envelope with { Extensions = new() { [Origin] = "synthetic-service" } },
            envelope with { Extensions = new(envelope.Extensions!) { ["actor:globalAdmin"] = "true" } },
            envelope with { AggregateId = "run-other" }, envelope with { Domain = "other" }, envelope with { TenantId = "other" } })
            TenantAggregate.CreateRun(command, null, invalid, request.CompleteSource! with { Identity = invalid.AggregateIdentity }).IsRejection.ShouldBeTrue();

        TenantAggregate.CreateRun(command, null, envelope, request.CompleteSource! with { Identity = new("system", "tenants", "run-other") })
            .IsRejection.ShouldBeTrue();
        TenantAggregate.CreateRun(command with { IsSynthetic = false }, null, envelope, request.CompleteSource).IsRejection.ShouldBeTrue();
        TenantAggregate.CreateRun(command, new TenantState { TenantId = Target }, envelope, request.CompleteSource).IsRejection.ShouldBeTrue();
        var closed = new TenantState();
        closed.Apply(new TenantCreated(Target, Target, null, DateTimeOffset.UnixEpoch, true) { RunActorId = Actor });
        closed.Apply(new TenantDisabled(Target, DateTimeOffset.UtcNow));
        TenantAggregate.Handle(new EnableTenant(Target), closed, envelope with { Extensions = new() { ["actor:globalAdmin"] = "true" } })
            .IsRejection.ShouldBeTrue();
        var fixedTenant = envelope with { AggregateId = "fixed" };
        TenantAggregate.CreateRun(new CreateRunTenant("fixed", true), null, fixedTenant,
            request.CompleteSource! with { Identity = fixedTenant.AggregateIdentity }).IsRejection.ShouldBeTrue();
    }

    private async Task ProjectAsync(IReadOnlyList<DomainServiceWireEvent> history)
    {
        ProjectionEventDto[] events = history.Select((e, i) => new ProjectionEventDto(e.EventTypeName, e.Payload,
            "json", i + 1, DateTimeOffset.UnixEpoch, "correlation", "event-" + i, Actor)).ToArray();
        await new TenantProjectionHandler(_store).ProjectAsync(new("system", "tenants", Target, events), TestContext.Current.CancellationToken);
    }

    private async Task<QueryResult> ReadAsync(string actor)
    {
        var handler = new GetTenantQueryHandler(_store, Substitute.For<ITenantsGlobalAdministratorAuthority>(),
            new QueryCursorCodec(new EphemeralDataProtectionProvider(), "run-read"), new TenantTelemetry(new EventStoreDomainDiagnostics("tenants")),
            NullLogger<GetTenantQueryHandler>.Instance);
        return await handler.ExecuteAsync(new QueryEnvelope(Target, handler.Domain, Target,
            handler.QueryType, [], "correlation", actor, Target), TestContext.Current.CancellationToken);
    }

    private static async Task<DomainServiceWireResult> ProcessAsync(DomainServiceRequest request, ClaimsPrincipal? principal = null)
    {
        using var services = new ServiceCollection().AddEventStoreCompleteCommandSourceVerification("eventstore", ["tenants"])
            .AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal ?? Principal(request) } })
            .AddKeyedSingleton<IDomainProcessor>("tenants", new TenantAggregate()).BuildServiceProvider();
        return await DomainServiceRequestRouter.ProcessAsync(services, request, TestContext.Current.CancellationToken);
    }

    private static ClaimsPrincipal Principal(DomainServiceRequest request)
    {
        var claims = new List<Claim> { new(EventStoreWorkloadAuthenticationDefaults.WorkloadClaimType, "eventstore"),
            new(EventStoreWorkloadAuthenticationDefaults.OperationClaimType, EventStoreWorkloadOperations.DomainServiceProcess) };
        if (request.CompleteSource is not null)
            claims.AddRange(CommandSourceAuthorityBinding.Bind(request).Select(pair => new Claim(pair.Key, pair.Value)));
        return new(new ClaimsIdentity(claims, EventStoreWorkloadAuthenticationDefaults.WorkloadScheme));
    }

    private static DomainServiceRequest Request(IReadOnlyList<DomainServiceWireEvent> history, string actor = Actor)
    {
        var identity = new AggregateIdentity("system", "tenants", Target);
        var native = NativeSourceProofCodec.CreateSeed(identity, "01ARZ3NDEKTSV4RRFFQ69G5FAV");
        var sourceEvents = new List<StreamReadEvent>();
        var events = new List<EventEnvelope>();
        for (int i = 0; i < history.Count; i++)
        {
            DomainServiceWireEvent entry = history[i];
            string message = "event-" + i;
            string digest = new('a', 64);
            native = NativeSourceProofCodec.ExtendDigest(native, identity, i + 1, message, digest);
            var item = new StreamReadEvent(i + 1, entry.EventTypeName, entry.Payload, "json", 1, message, "correlation",
                "cause", DateTimeOffset.UtcNow, Actor) { NativeEventDigest = digest };
            sourceEvents.Add(item);
            events.Add(new(new(message, Target, "Tenant", "system", "tenants", i + 1, 0,
                item.Timestamp, "correlation", "cause", Actor, "v1", item.EventTypeName, 1, "json"), item.Payload, null));
        }
        var now = DateTimeOffset.UtcNow;
        object payload = history.Count == 0 ? new CreateRunTenant(Target, true) : new DisableRunTenant(Target);
        return new(new("command", "system", "tenants", Target, history.Count == 0 ? CreateRunTenant.CommandType : DisableRunTenant.CommandType,
            JsonSerializer.SerializeToUtf8Bytes(payload), "correlation", null, actor, new() { [Origin] = "synthetic-service", [Grant] = "grant" }),
            new DomainServiceCurrentState(null, events, 0, events.Count))
        { CompleteSource = new(identity, "epoch-1", now, now.AddMinutes(1), native, sourceEvents) };
    }
}
