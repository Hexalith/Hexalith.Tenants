using System.Text;
using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Configuration;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Projections;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Projections;
using Hexalith.Tenants.Queries.Handlers;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.Telemetry;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Configuration;

/// <summary>
/// Story 5.6 (R9 / AD-5): verifies Tenants read-model state store configuration binding
/// (<c>EventStore:Projections:ReadModelStateStoreName</c>) across projections and queries.
/// </summary>
public sealed class TenantReadModelStorageOptionsTests
{
    [Theory]
    [InlineData(null, "statestore")]
    [InlineData("", "statestore")]
    [InlineData("tenants-statestore", "tenants-statestore")]
    [InlineData("  tenants-statestore  ", "tenants-statestore")]
    public void Resolve_ReturnsConfiguredStoreOrDefaultStatestore(string? configured, string expected)
        => TenantReadModelStorageOptions.Resolve(configured).ShouldBe(expected);

    [Theory]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Resolve_WhitespaceOnlyOverride_ThrowsArgumentException(string whitespace)
    {
        ArgumentException ex = Should.Throw<ArgumentException>(() => TenantReadModelStorageOptions.Resolve(whitespace));
        ex.Message.ShouldContain(TenantReadModelStorageOptions.ConfigurationKey);
    }

    [Fact]
    public async Task TenantProjectionHandler_WhenCustomStoreConfigured_UsesConfiguredStoreName()
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        _ = store.GetAsync<TenantIndexReadModel>("tenants-statestore", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<TenantIndexReadModel>(null, null));
        _ = store.GetAsync<TenantReadModel>("tenants-statestore", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<TenantReadModel>(null, null));
        _ = store.GetAsync<TenantAuditReadModel>("tenants-statestore", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<TenantAuditReadModel>(null, null));
        _ = store.TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<TenantReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _ = store.TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<TenantAuditReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _ = store.TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<TenantIndexReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);

        TenantProjectionHandler handler = new(
            store,
            NullLogger<TenantProjectionHandler>.Instance,
            TimeProvider.System,
            "tenants-statestore");

        ProjectionEventDto created = new(
            typeof(TenantCreated).FullName!,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new TenantCreated("tenant-a", "Tenant A", null, DateTimeOffset.UtcNow))),
            "json",
            1,
            DateTimeOffset.UtcNow,
            "corr-1",
            "01JTESTMESSAGEID0000000001",
            "admin-1");

        _ = await handler.ProjectAsync(new ProjectionRequest("system", "tenants", "tenant-a", [created]));

        _ = await store.Received().TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<TenantReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        _ = await store.DidNotReceive().TrySaveAsync("statestore", Arg.Any<string>(), Arg.Any<TenantReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GlobalAdministratorProjectionHandler_WhenCustomStoreConfigured_UsesConfiguredStoreName()
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        _ = store.GetAsync<GlobalAdministratorReadModel>("tenants-statestore", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<GlobalAdministratorReadModel>(null, null));
        _ = store.GetAsync<TenantAuditReadModel>("tenants-statestore", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<TenantAuditReadModel>(null, null));
        _ = store.TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<TenantAuditReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _ = store.TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<GlobalAdministratorReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);

        GlobalAdministratorProjectionHandler handler = new(store, TimeProvider.System, "tenants-statestore");

        ProjectionEventDto setAdmin = new(
            typeof(GlobalAdministratorSet).FullName!,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new GlobalAdministratorSet("system", "admin-1"))),
            "json",
            1,
            DateTimeOffset.UtcNow,
            "corr-1",
            "01JTESTMESSAGEID0000000002",
            "admin-1");

        _ = await handler.ProjectAsync(new ProjectionRequest(
            GlobalAdministratorProjectionHandler.SystemTenantId,
            "global-administrators",
            GlobalAdministratorProjectionHandler.GlobalAdministratorsAggregateId,
            [setAdmin]));

        _ = await store.Received().TrySaveAsync("tenants-statestore", Arg.Any<string>(), Arg.Any<GlobalAdministratorReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        _ = await store.DidNotReceive().TrySaveAsync("statestore", Arg.Any<string>(), Arg.Any<GlobalAdministratorReadModel>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetTenantQueryHandler_WhenCustomStoreConfigured_ReadsFromConfiguredStore()
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        _ = store.GetAsync<TenantReadModel>("tenants-statestore", "projection:tenants:tenant-a", Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<TenantReadModel>(new TenantReadModel { TenantId = "tenant-a", Name = "Tenant A" }, "etag-1"));

        ITenantsGlobalAdministratorAuthority authority = Substitute.For<ITenantsGlobalAdministratorAuthority>();
        _ = authority.IsCurrentGlobalAdministratorAsync("admin-1", Arg.Any<CancellationToken>()).Returns(true);
        IQueryCursorCodec cursorCodec = Substitute.For<IQueryCursorCodec>();

        using Hexalith.EventStore.DomainService.EventStoreDomainDiagnostics diagnostics = new("tenants");
        TenantTelemetry telemetry = new(diagnostics);

        GetTenantQueryHandler handler = new(
            store,
            authority,
            cursorCodec,
            telemetry,
            NullLogger<GetTenantQueryHandler>.Instance,
            storageOptions: Options.Create(new TenantReadModelStorageOptions { ReadModelStateStoreName = "tenants-statestore" }));

        QueryEnvelope envelope = new("system", "tenants", "tenant-a", GetTenantQuery.QueryType, [], "corr-1", "admin-1");
        QueryResult result = await handler.ExecuteAsync(envelope, CancellationToken.None);

        result.Success.ShouldBeTrue();
        _ = await store.Received(1).GetAsync<TenantReadModel>("tenants-statestore", "projection:tenants:tenant-a", Arg.Any<CancellationToken>());
        _ = await store.DidNotReceive().GetAsync<TenantReadModel>("statestore", Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
