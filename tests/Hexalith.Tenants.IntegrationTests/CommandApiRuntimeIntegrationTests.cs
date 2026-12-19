using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Contracts.Routing;
using Hexalith.EventStore.ServiceDefaults.Routing;
#pragma warning disable CA2007

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Authentication;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.ErrorHandling;
using Hexalith.EventStore.Contracts.Problems;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Middleware;
using Hexalith.EventStore.Models;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;
using Hexalith.Tenants.Configuration;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.IntegrationTests.Fixtures;
using Hexalith.Tenants.Server.Aggregates;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.UI.Services.Gateways;
using Hexalith.Tenants.UI.State.TenantCommands;

using CommandApiResponse = Hexalith.EventStore.Contracts.Commands.SubmitCommandResponse;
using SubmitPipelineCommand = Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using NSubstitute;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

public partial class CommandApiRuntimeIntegrationTests {
    private const string JwtAudience = TenantGatewayTestHost.Audience;
    private const string JwtIssuer = TenantGatewayTestHost.Issuer;
    private const string JwtSigningKey = TenantGatewayTestHost.SigningKey;
    private const string GlobalAdminExtensionKey = "actor:globalAdmin";
    private const string DomainRejectionProblemTypeBase = "https://hexalith.io/problems/domain-rejections";
    private static readonly JsonSerializerOptions ProblemDetailsJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Rejects every legacy-incompatible evolution family through the authenticated production route.</summary>
    [Theory]
    [InlineData("effective-events")]
    [InlineData("evolution-proof")]
    [InlineData("metadata-zero")]
    [InlineData("metadata-version")]
    [InlineData("stored-contract")]
    [InlineData("stored-version-zero")]
    [InlineData("stored-version-high")]
    [InlineData("stored-format")]
    [InlineData("stored-type")]
    [InlineData("stored-digest")]
    [InlineData("registry")]
    [InlineData("adapted")]
    [InlineData("effective-contract")]
    [InlineData("effective-version")]
    [InlineData("effective-format")]
    [InlineData("effective-payload")]
    public async Task ProjectContractRejectsEvolutionHintsBeforeAnyStoreAccess(string family)
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        await using var factory = new CommandApiWebApplicationFactory(projectionStore: store);
        using HttpClient client = factory.CreateClient();
        // Ignore host startup traffic: admission must make no business-store calls during intake.
        store.ClearReceivedCalls();
        foreach (string domain in new[] { "tenants", "global-administrators" })
        {
            object payload = domain == "tenants"
                ? new TenantCreated("tenant-intake", "Intake", null, DateTimeOffset.UnixEpoch)
                : new GlobalAdministratorSet("system", "admin-intake");
            var item = new ProjectionEventDto(payload.GetType().FullName!, JsonSerializer.SerializeToUtf8Bytes(payload),
                "json", 1, DateTimeOffset.UnixEpoch, "intake", "intake-event", "actor");
            item = family switch
            {
                "metadata-zero" => item with { MetadataVersion = 0 },
                "metadata-version" => item with { MetadataVersion = 2 },
                "stored-contract" => item with { StoredEventContractType = "tenant-created" },
                "stored-version-zero" => item with { StoredPayloadVersion = 0 },
                "stored-version-high" => item with { StoredPayloadVersion = 1025 },
                "stored-format" => item with { StoredSerializationFormat = "json" },
                "stored-type" => item with { StoredEventTypeName = item.EventTypeName },
                "stored-digest" => item with { StoredDigest = [] },
                "registry" => item with { RegistryFingerprint = "registry" },
                "adapted" => item with { IsAdapted = false },
                "effective-contract" => item with { EffectiveEventContractType = "tenant-created" },
                "effective-version" => item with { EffectivePayloadVersion = 1 },
                "effective-format" => item with { EffectiveSerializationFormat = "json" },
                "effective-payload" => item with { EffectivePayload = [] },
                _ => item,
            };
            var request = new ProjectionRequest("system", domain,
                domain == "tenants" ? "tenant-intake" : "global-administrators", [item]);
            request = family switch
            {
                "effective-events" => request with { VerifiedEffectiveEvents = [] },
                "evolution-proof" => request with { EventEvolutionProof = [] },
                _ => request,
            };

            using HttpResponseMessage response = await client.PostAsJsonAsync("/project", request);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            store.ReceivedCalls().ShouldBeEmpty();
            factory.ReadModelStore.Count.ShouldBe(1);
        }
    }

    /// <summary>Preserves ordinary legacy metadata and persists all tenant projection keys.</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 1)]
    [InlineData(1, 1024)]
    public async Task ProjectContractAcceptsLegacyMetadataAndPersistsState(int? metadataVersion, int? payloadVersion)
    {
        await using var factory = new CommandApiWebApplicationFactory();
        using HttpClient client = factory.CreateClient();
        const string tenantId = "tenant-legacy-intake";
        var payload = new TenantCreated(tenantId, "Legacy", null, DateTimeOffset.UnixEpoch);
        var item = new ProjectionEventDto(typeof(TenantCreated).FullName!, JsonSerializer.SerializeToUtf8Bytes(payload),
            "json", 1, DateTimeOffset.UnixEpoch, "legacy", "legacy-event", "actor")
            { MetadataVersion = metadataVersion, StoredPayloadVersion = payloadVersion };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/project", new ProjectionRequest("system", "tenants", tenantId, [item]));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await factory.ReadModelStore.GetAsync<TenantReadModel>("statestore", "projection:tenants:" + tenantId))
            .Value.ShouldNotBeNull().Name.ShouldBe("Legacy");
        TenantIndexReadModel index = (await factory.ReadModelStore.GetAsync<TenantIndexReadModel>("statestore", "projection:tenant-index:singleton"))
            .Value.ShouldNotBeNull();
        index.Tenants[tenantId].Name.ShouldBe("Legacy");
        index.AggregateSequences[tenantId].ShouldBe(1);
        (await factory.ReadModelStore.GetAsync<TenantAuditReadModel>("statestore", TenantAuditStreams.GetTenantKey(tenantId)))
            .Value.ShouldNotBeNull().Entries.Single().EventId.ShouldBe("legacy-event");
    }

    /// <summary>Persists canonical global authority and audit through the protected legacy intake.</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 1)]
    [InlineData(1, 1024)]
    public async Task ProjectContractAcceptsGlobalLegacyMetadataAndReturnsPersistedAuthority(int? metadataVersion, int? payloadVersion)
    {
        var store = new InMemoryReadModelStore();
        await using var factory = new CommandApiWebApplicationFactory(projectionStore: store);
        using HttpClient client = factory.CreateClient();
        ProjectionEventDto[] events = [.. new[] { "admin-first", "admin-second" }.Select((userId, index) =>
            new ProjectionEventDto(typeof(GlobalAdministratorSet).FullName!,
                JsonSerializer.SerializeToUtf8Bytes(new GlobalAdministratorSet("system", userId)),
                "json", index + 1, DateTimeOffset.UnixEpoch, "global-legacy", "global-legacy-" + index, "actor")
            { MetadataVersion = metadataVersion, StoredPayloadVersion = payloadVersion })];

        using HttpResponseMessage response = await client.PostAsJsonAsync("/project",
            new ProjectionRequest("system", "global-administrators", "global-administrators", events));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ProjectionResponse wire = (await response.Content.ReadFromJsonAsync<ProjectionResponse>()).ShouldNotBeNull();
        GlobalAdministratorReadModel authority = (await store.GetAsync<GlobalAdministratorReadModel>("statestore",
            "projection:global-administrators:singleton")).Value.ShouldNotBeNull();
        authority.Administrators.ShouldBe(["admin-first", "admin-second"], ignoreOrder: true);
        authority.ProjectionVersion.ShouldBe("tenant-sequence:2");
        GlobalAdministratorReadModel returned = wire.State.Deserialize<GlobalAdministratorReadModel>().ShouldNotBeNull();
        returned.Administrators.ShouldBe(authority.Administrators, ignoreOrder: true);
        returned.ProjectionVersion.ShouldBe(authority.ProjectionVersion);
        TenantAuditReadModel audit = (await store.GetAsync<TenantAuditReadModel>("statestore",
            TenantAuditStreams.GlobalAdministratorsKey)).Value.ShouldNotBeNull();
        audit.Entries.Count.ShouldBe(2);
        audit.Entries.Select(row => row.EventId).ShouldBe(["global-legacy-0", "global-legacy-1"], ignoreOrder: true);
        audit.ProjectionVersion.ShouldBe("tenant-sequence:2");
        (await store.GetAsync<TenantAuditReadModel>("statestore", TenantAuditStreams.SystemTenantKey)).Value.ShouldBeNull();
        (await store.GetAsync<TenantIndexReadModel>("statestore", "projection:tenant-index:singleton")).Value.ShouldBeNull();
        store.Count.ShouldBe(2);
    }

    /// <summary>Refuses unknown legacy authority without changing any persisted authority or audit evidence.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("legacy")]
    public async Task ProjectContractRefusesPopulatedUnknownVersionGlobalAuthority(string? version)
    {
        var store = new InMemoryReadModelStore();
        const string authorityKey = "projection:global-administrators:singleton";
        store.SeedRaw("statestore", authorityKey,
            new GlobalAdministratorReadModel { Administrators = ["current"], ProjectionVersion = version });
        store.SeedRaw("statestore", TenantAuditStreams.GlobalAdministratorsKey, new TenantAuditReadModel());
        ReadModelEntry<GlobalAdministratorReadModel> before = await store.GetAsync<GlobalAdministratorReadModel>("statestore", authorityKey);
        ReadModelEntry<TenantAuditReadModel> auditBefore = await store.GetAsync<TenantAuditReadModel>("statestore", TenantAuditStreams.GlobalAdministratorsKey);
        await using var factory = new CommandApiWebApplicationFactory(projectionStore: store);
        using HttpClient client = factory.CreateClient();
        var item = new ProjectionEventDto(typeof(GlobalAdministratorSet).FullName!,
            JsonSerializer.SerializeToUtf8Bytes(new GlobalAdministratorSet("system", "older")),
            "json", 1, DateTimeOffset.UnixEpoch, "unknown-authority", "unknown-authority-event", "actor");

        using HttpResponseMessage response = await client.PostAsJsonAsync("/project",
            new ProjectionRequest("system", "global-administrators", "global-administrators", [item]));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        ReadModelEntry<GlobalAdministratorReadModel> after = await store.GetAsync<GlobalAdministratorReadModel>("statestore", authorityKey);
        after.ETag.ShouldBe(before.ETag);
        JsonSerializer.Serialize(after.Value).ShouldBe(JsonSerializer.Serialize(before.Value));
        ReadModelEntry<TenantAuditReadModel> auditAfter = await store.GetAsync<TenantAuditReadModel>("statestore", TenantAuditStreams.GlobalAdministratorsKey);
        auditAfter.ETag.ShouldBe(auditBefore.ETag);
        JsonSerializer.Serialize(auditAfter.Value).ShouldBe(JsonSerializer.Serialize(auditBefore.Value));
        store.Count.ShouldBe(2);
    }

#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
    /// <summary>Retains real generation admission before projection business-store access.</summary>
    [Theory]
    [InlineData("missing-root")]
    [InlineData("wrong-root")]
    [InlineData("wrong-epoch")]
    public async Task ProjectContractRejectsUncommittedGenerationBeforeStoreAccess(string scenario)
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        await using var factory = new CommandApiWebApplicationFactory(projectionStore: store);
        using HttpClient client = factory.CreateClient();
        if (scenario is "missing-root" or "wrong-root")
        {
            client.DefaultRequestHeaders.Remove(RouteCatalogInvocationHandler.RootHeader);
            if (scenario == "wrong-root") client.DefaultRequestHeaders.Add(RouteCatalogInvocationHandler.RootHeader, new string('0', 64));
        }
        else
        {
            client.DefaultRequestHeaders.Remove(RouteCatalogInvocationHandler.EpochHeader);
            client.DefaultRequestHeaders.Add(RouteCatalogInvocationHandler.EpochHeader, "2");
        }
        store.ClearReceivedCalls();
        using HttpResponseMessage response = await client.PostAsJsonAsync("/project", new ProjectionRequest("system", "tenants", "uncommitted", []));
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        store.ReceivedCalls().ShouldBeEmpty();
    }
#endif

    /// <summary>Checks workload and channel admission while preserving the persisted read-model contents.</summary>
    /// <param name="scenario">The credential boundary to exercise.</param>
    /// <param name="authorized">Whether the projection request should be admitted.</param>
    [Theory]
    [InlineData("valid", true)]
    [InlineData("missing-channel", false)]
    [InlineData("wrong-channel", false)]
    [InlineData("missing-assertion", false)]
    [InlineData("bearer-only", false)]
    [InlineData("wrong-audience", false)]
    [InlineData("wrong-operation", false)]
    [InlineData("forged-signature", false)]
    [InlineData("expired-token", false)]
    [InlineData("wrong-issuer", false)]
    [InlineData("wrong-caller", false)]
    public async Task ProjectContractRequiresWorkloadScopeAndChannelWithoutPersistingEmptyProjection(string scenario, bool authorized)
    {
        await using var factory = new CommandApiWebApplicationFactory(presentWorkloadAssertion: false);
        using HttpClient client = factory.CreateClient();
        int initialStoredKeys = factory.ReadModelStore.Count;
        const string administratorKey = "projection:global-administrators:singleton";
        ReadModelEntry<GlobalAdministratorReadModel> sentinelBefore = await factory.ReadModelStore
            .GetAsync<GlobalAdministratorReadModel>("statestore", administratorKey);
        sentinelBefore.Value.ShouldNotBeNull();
        var request = new ProjectionRequest("system", "tenants", UniqueIdHelper.GenerateSortableUniqueStringId(), []);
        if (scenario != "missing-channel")
        {
            client.DefaultRequestHeaders.Add(DaprAppChannelToken.HeaderName,
                scenario == "wrong-channel" ? "wrong-app-channel" : WorkloadChannelToken);
        }
        string assertion = CreateWorkloadAssertion(
            audience: scenario == "wrong-audience" ? "sample" : WorkloadAudience,
            operations: scenario == "wrong-operation" ? [EventStoreWorkloadOperations.DomainServiceQuery] : null,
            issuer: scenario == "wrong-issuer" ? "untrusted-runtime-contract-issuer" : JwtIssuer,
            caller: scenario == "wrong-caller" ? "sample" : "eventstore",
            signingKey: scenario == "forged-signature" ? "forged-runtime-contract-signing-key-at-least-32-bytes" : JwtSigningKey,
            issuedAt: scenario == "expired-token" ? DateTime.UtcNow.AddMinutes(-20) : null);
        if (scenario == "bearer-only")
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", assertion);
        }
        else if (scenario != "missing-assertion")
        {
            client.DefaultRequestHeaders.Add(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, assertion);
        }

        using HttpResponseMessage response = await client.PostAsJsonAsync("/project", request);
        if (authorized)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            ProjectionResponse projection = (await response.Content.ReadFromJsonAsync<ProjectionResponse>()).ShouldNotBeNull();
            projection.ProjectionType.ShouldBe("tenants");
        }
        else
        {
            response.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
        }
        factory.ReadModelStore.Count.ShouldBe(initialStoredKeys, "empty tenant projections and rejected requests must not store business state");
        ReadModelEntry<GlobalAdministratorReadModel> sentinelAfter = await factory.ReadModelStore
            .GetAsync<GlobalAdministratorReadModel>("statestore", administratorKey);
        JsonSerializer.Serialize(sentinelAfter.Value).ShouldBe(JsonSerializer.Serialize(sentinelBefore.Value));
        sentinelAfter.ETag.ShouldBe(sentinelBefore.ETag);
        (await factory.ReadModelStore.GetAsync<TenantReadModel>("statestore", "projection:tenants:" + request.AggregateId))
            .Value.ShouldBeNull();
        (await factory.ReadModelStore.GetAsync<TenantIndexReadModel>("statestore", "projection:tenant-index:singleton"))
            .Value.ShouldBeNull();
        (await factory.ReadModelStore.GetAsync<TenantAuditReadModel>("statestore", TenantAuditStreams.GetTenantKey(request.AggregateId)))
            .Value.ShouldBeNull();
    }

    /// <summary>Checks that the production status response supplies the exact proof consumed by the UI gateway.</summary>
    /// <param name="domain">The aggregate domain owning the command.</param>
    /// <param name="aggregateId">The aggregate whose committed sequence is being proved.</param>
    [Theory]
    [InlineData("tenants", "tenant.contract")]
    [InlineData("global-administrators", "global-administrators")]
    public async Task CommandStatusContractPreservesProofFromRealProducerToUiGateway(string domain, string aggregateId)
    {
        string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
        string correlationId = UniqueIdHelper.GenerateSortableUniqueStringId();
        var record = new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow,
            aggregateId, 2, null, null, null, messageId, correlationId)
        {
            Domain = domain,
            CommittedEventSequence = 17,
        };
        ICommandStatusStore store = Substitute.For<ICommandStatusStore>();
        _ = store.ReadStatusAsync("system", messageId, Arg.Any<CancellationToken>()).Returns(record);
        await using var factory = new TenantGatewayTestHost(statusStore: store, useLegacyStatusAdapter: false);
        string scope = domain == "global-administrators"
            ? TenantPlatformScopes.GlobalAdministrators : TenantPlatformScopes.Tenants;
        string permission = domain == "global-administrators"
            ? "global-administrators:read" : "tenants:read";
        using HttpClient client = CreateClientWithBearer(factory, CreateJwt("status-reader",
            claims: [new Claim("eventstore:permission", permission)]));
        using var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/commands/status/{messageId}");
        statusRequest.Headers.Add("X-Hexalith-Scope", scope);
        using HttpResponseMessage response = await client.SendAsync(statusRequest);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        CommandStatusResponse wire = (await response.Content.ReadFromJsonAsync<CommandStatusResponse>()).ShouldNotBeNull();
        wire.MessageId.ShouldBe(messageId);
        wire.CorrelationId.ShouldBe(correlationId);
        wire.TenantId.ShouldBe("system");
        wire.Domain.ShouldBe(domain);
        wire.AggregateId.ShouldBe(aggregateId);
        wire.EventCount.ShouldBe(2);
        wire.CommittedEventSequence.ShouldBe(17);
        wire.Status.ShouldBe(nameof(CommandStatus.Completed));
        wire.StatusCode.ShouldBe((int)CommandStatus.Completed);

        var gateway = new TenantCommandGateway(Substitute.For<Hexalith.EventStore.Client.Gateway.IEventStoreGatewayClient>(), new UlidFactory(), client);
        var handle = new TenantCommandTrackingHandle(messageId, correlationId, aggregateId)
        {
            ExpectedDomain = domain,
        };
        TenantCommandStatusResult result = await gateway.GetStatusAsync(handle);
        result.Status.ShouldBe(CommandStatus.Completed);
        result.HasVerifiedCommandIdentity.ShouldBeTrue();
        result.EventCount.ShouldBe(wire.EventCount);
        result.CommittedEventSequence.ShouldBe(wire.CommittedEventSequence);
    }

    /// <summary>Checks that incomplete or mismatched status fields withhold committed-sequence proof.</summary>
    /// <param name="invalidProof">The persisted proof field to omit or contradict.</param>
    [Theory]
    [InlineData("missing-message")]
    [InlineData("wrong-message")]
    [InlineData("missing-correlation")]
    [InlineData("wrong-correlation")]
    [InlineData("missing-domain")]
    [InlineData("wrong-domain")]
    [InlineData("missing-aggregate")]
    [InlineData("wrong-aggregate")]
    [InlineData("missing-count")]
    [InlineData("zero-count")]
    [InlineData("negative-count")]
    [InlineData("missing-sequence")]
    [InlineData("zero-sequence")]
    [InlineData("negative-sequence")]
    [InlineData("count-exceeds-sequence")]
    [InlineData("wrong-tenant")]
    public async Task CommandStatusContractInvalidProducerProofWithholdsCommittedSequence(string invalidProof)
    {
        string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
        string correlationId = UniqueIdHelper.GenerateSortableUniqueStringId();
        var valid = new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow,
            "tenant.contract", 2, null, null, null, messageId, correlationId)
        {
            Domain = "tenants",
            CommittedEventSequence = 17,
        };
        CommandStatusRecord record = invalidProof switch
        {
            "missing-message" => valid with
            {
                MessageId = null,
            },
            "wrong-message" => valid with
            {
                MessageId = UniqueIdHelper.GenerateSortableUniqueStringId(),
            },
            "missing-correlation" => valid with
            {
                CorrelationId = null,
            },
            "wrong-correlation" => valid with
            {
                CorrelationId = UniqueIdHelper.GenerateSortableUniqueStringId(),
            },
            "missing-domain" => valid with
            {
                Domain = null,
            },
            "wrong-domain" => valid with
            {
                Domain = "global-administrators",
            },
            "missing-aggregate" => valid with
            {
                AggregateId = null,
            },
            "wrong-aggregate" => valid with
            {
                AggregateId = "another-tenant",
            },
            "missing-count" => valid with
            {
                EventCount = null,
            },
            "zero-count" => valid with
            {
                EventCount = 0,
            },
            "negative-count" => valid with
            {
                EventCount = -1,
            },
            "missing-sequence" => valid with
            {
                CommittedEventSequence = null,
            },
            "zero-sequence" => valid with
            {
                CommittedEventSequence = 0,
            },
            "negative-sequence" => valid with
            {
                CommittedEventSequence = -1,
            },
            "count-exceeds-sequence" => valid with
            {
                EventCount = 18,
            },
            "wrong-tenant" => valid,
            _ => throw new ArgumentOutOfRangeException(nameof(invalidProof)),
        };
        string authorizedTenant = invalidProof == "wrong-tenant" ? "other-system" : "system";
        ICommandStatusStore store = Substitute.For<ICommandStatusStore>();
        _ = store.ReadStatusAsync(authorizedTenant, messageId, Arg.Any<CancellationToken>()).Returns(record);
        await using var factory = new TenantGatewayTestHost(statusStore: store, useLegacyStatusAdapter: false);
        using HttpClient client = CreateClientWithBearer(factory, CreateJwt("status-reader",
            claims: [new Claim("eventstore:permission", "tenants:read")]));
        using var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/commands/status/{messageId}");
        statusRequest.Headers.Add("X-Hexalith-Scope", TenantPlatformScopes.Tenants);
        using HttpResponseMessage response = await client.SendAsync(statusRequest);
        bool hasInvalidMessageId = invalidProof is "missing-message" or "wrong-message";
        bool shouldRejectStatus = invalidProof is "missing-domain" or "wrong-domain" or "wrong-tenant";
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE_REFERENCE
        // The pinned source requires an exact message ID.
        shouldRejectStatus |= hasInvalidMessageId;
#else
        // EventStore 6.0.0+ removed the legacy direct-record fallback and also requires an exact message ID.
        if (typeof(Hexalith.EventStore.Controllers.CommandStatusController).Assembly.GetName().Version is { Major: >= 6 })
        {
            shouldRejectStatus |= hasInvalidMessageId;
        }
#endif
        response.StatusCode.ShouldBe(shouldRejectStatus ? HttpStatusCode.NotFound : HttpStatusCode.OK);
        if (hasInvalidMessageId)
        {
            _ = await store.Received().ReadStatusAsync(authorizedTenant, messageId, Arg.Any<CancellationToken>());
        }

        var gateway = new TenantCommandGateway(Substitute.For<Hexalith.EventStore.Client.Gateway.IEventStoreGatewayClient>(), new UlidFactory(), client);
        TenantCommandStatusResult result = await gateway.GetStatusAsync(
            new TenantCommandTrackingHandle(messageId, correlationId, "tenant.contract"));
        if (shouldRejectStatus)
        {
            result.IsPending.ShouldBeTrue();
            result.HasVerifiedCommandIdentity.ShouldBeFalse();
        }

        result.CommittedEventSequence.ShouldBeNull("invalid producer fields must withhold committed-sequence proof");
    }

    public static IEnumerable<object[]> TenantRejectionProblemDetailsExpectations() {
        yield return [typeof(TenantNotFoundRejection), HttpStatusCode.NotFound, "tenant-not-found-rejection"];
        yield return [typeof(GlobalAdministratorNotFoundRejection), HttpStatusCode.NotFound, "global-administrator-not-found-rejection"];
        yield return [typeof(TenantAlreadyExistsRejection), HttpStatusCode.Conflict, "tenant-already-exists-rejection"];
        yield return [typeof(TenantLifecycleStateAlreadySetRejection), HttpStatusCode.Conflict, "tenant-lifecycle-state-already-set-rejection"];
        yield return [typeof(UserAlreadyInTenantRejection), HttpStatusCode.Conflict, "user-already-in-tenant-rejection"];
        yield return [typeof(GlobalAdminAlreadyBootstrappedRejection), HttpStatusCode.Conflict, "global-admin-already-bootstrapped-rejection"];
        yield return [typeof(GlobalAdministratorAlreadyExistsRejection), HttpStatusCode.Conflict, "global-administrator-already-exists-rejection"];
        yield return [typeof(TenantDisabledRejection), HttpStatusCode.UnprocessableEntity, "tenant-disabled-rejection"];
        yield return [typeof(InsufficientPermissionsRejection), HttpStatusCode.UnprocessableEntity, "insufficient-permissions-rejection"];
        yield return [typeof(RoleEscalationRejection), HttpStatusCode.UnprocessableEntity, "role-escalation-rejection"];
        yield return [typeof(ConfigurationLimitExceededRejection), HttpStatusCode.UnprocessableEntity, "configuration-limit-exceeded-rejection"];
        yield return [typeof(ConfigurationKeyRequiredRejection), HttpStatusCode.UnprocessableEntity, "configuration-key-required-rejection"];
        yield return [typeof(TenantAccessSnapshotLimitExceededRejection), HttpStatusCode.UnprocessableEntity, "tenant-access-snapshot-limit-exceeded-rejection"];
        yield return [typeof(TenantAccessStateMalformedRejection), HttpStatusCode.UnprocessableEntity, "tenant-access-state-malformed-rejection"];
        yield return [typeof(ConfigurationKeyNotFoundRejection), HttpStatusCode.NotFound, "configuration-key-not-found-rejection"];
        yield return [typeof(UserNotInTenantRejection), HttpStatusCode.UnprocessableEntity, "user-not-in-tenant-rejection"];
        yield return [typeof(LastGlobalAdministratorRejection), HttpStatusCode.UnprocessableEntity, "last-global-administrator-rejection"];
        yield return [typeof(SyntheticTenantIdInvalidRejection), HttpStatusCode.UnprocessableEntity, "synthetic-tenant-id-invalid-rejection"];
    }

    public static IEnumerable<object[]> ReaderRejectedTenantStateChangingCommands() {
        yield return [
            nameof(UpdateTenant),
            JsonSerializer.SerializeToUtf8Bytes(new UpdateTenant("acme", "Acme Updated", "Reader attempt")),
            nameof(TenantUpdated),
        ];
        yield return [
            nameof(AddUserToTenant),
            JsonSerializer.SerializeToUtf8Bytes(new AddUserToTenant("acme", "new-user", TenantRole.TenantReader)),
            nameof(UserAddedToTenant),
        ];
        yield return [
            nameof(RemoveUserFromTenant),
            JsonSerializer.SerializeToUtf8Bytes(new RemoveUserFromTenant("acme", "contributor-user")),
            nameof(UserRemovedFromTenant),
        ];
        yield return [
            nameof(ChangeUserRole),
            JsonSerializer.SerializeToUtf8Bytes(new ChangeUserRole("acme", "contributor-user", TenantRole.TenantOwner)),
            nameof(UserRoleChanged),
        ];
        yield return [
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.reader", "denied")),
            nameof(TenantConfigurationSet),
        ];
        yield return [
            nameof(RemoveTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new RemoveTenantConfiguration("acme", "feature.enabled")),
            nameof(TenantConfigurationRemoved),
        ];
    }

    [Fact]
    public async Task Process_endpoint_dispatches_create_tenant_command() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();

        var request = new DomainServiceRequest(
            new CommandEnvelope(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "system",
                "tenants",
                "acme",
                nameof(CreateTenant),
                JsonSerializer.SerializeToUtf8Bytes(new CreateTenant("acme", "Acme Corp", "Tenant from /process")),
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                null,
                "test-user",
                GlobalAdminExtensions()),
            null);

        HttpResponseMessage response = await PostCommandAsync(client, request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DomainServiceWireResult? result = await response.Content.ReadFromJsonAsync<DomainServiceWireResult>();
        _ = result.ShouldNotBeNull();
        result.IsRejection.ShouldBeFalse();
        result.Events.Count.ShouldBe(1);
        result.Events[0].EventTypeName.ShouldEndWith("TenantCreated");
    }

    [Fact]
    public async Task Process_endpoint_dispatches_RemoveUserFromTenant_with_current_state() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Tenant from /process", DateTimeOffset.UtcNow));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));

        var request = new DomainServiceRequest(
            new CommandEnvelope(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "system",
                "tenants",
                "acme",
                nameof(RemoveUserFromTenant),
                JsonSerializer.SerializeToUtf8Bytes(new RemoveUserFromTenant("acme", "reader-user")),
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                null,
                "owner-user",
                null),
            state);

        HttpResponseMessage response = await client.PostAsJsonAsync("/process", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DomainServiceWireResult? result = await response.Content.ReadFromJsonAsync<DomainServiceWireResult>();
        _ = result.ShouldNotBeNull();
        result.IsRejection.ShouldBeFalse();
        result.Events.Count.ShouldBe(1);
        result.Events[0].EventTypeName.ShouldEndWith(nameof(UserRemovedFromTenant));
        UserRemovedFromTenant? payload = JsonSerializer.Deserialize<UserRemovedFromTenant>(result.Events[0].Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("reader-user");
    }

    [Fact]
    public async Task Process_endpoint_dispatches_ChangeUserRole_with_current_state() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Tenant from /process", DateTimeOffset.UtcNow));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));

        var request = new DomainServiceRequest(
            new CommandEnvelope(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "system",
                "tenants",
                "acme",
                nameof(ChangeUserRole),
                JsonSerializer.SerializeToUtf8Bytes(new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor)),
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                null,
                "owner-user",
                null),
            state);

        HttpResponseMessage response = await client.PostAsJsonAsync("/process", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DomainServiceWireResult? result = await response.Content.ReadFromJsonAsync<DomainServiceWireResult>();
        _ = result.ShouldNotBeNull();
        result.IsRejection.ShouldBeFalse();
        result.Events.Count.ShouldBe(1);
        result.Events[0].EventTypeName.ShouldEndWith(nameof(UserRoleChanged));
        UserRoleChanged? payload = JsonSerializer.Deserialize<UserRoleChanged>(result.Events[0].Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("reader-user");
        payload.OldRole.ShouldBe(TenantRole.TenantReader);
        payload.NewRole.ShouldBe(TenantRole.TenantContributor);
    }

    [Theory]
    [MemberData(nameof(ReaderRejectedTenantStateChangingCommands))]
    public async Task Process_endpoint_rejects_reader_for_tenant_state_changing_commands(
        string commandType,
        byte[] payload,
        string successEventTypeName) {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        TenantState state = CreateRoleBehaviorState();
        DomainServiceRequest request = CreateProcessRequest(commandType, payload, state, "reader-user");

        HttpResponseMessage response = await client.PostAsJsonAsync("/process", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DomainServiceWireResult result = await ReadDomainResultAsync(response);
        result.IsRejection.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        result.Events[0].EventTypeName.ShouldEndWith(nameof(InsufficientPermissionsRejection));
        result.Events.ShouldNotContain(e => e.EventTypeName.EndsWith(successEventTypeName, StringComparison.Ordinal));
        InsufficientPermissionsRejection rejection = DeserializeEvent<InsufficientPermissionsRejection>(result);
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(commandType);
    }

    [Fact]
    public async Task Process_endpoint_requires_verified_global_administrator_for_first_membership() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        var created = new TenantCreated("acme", "Acme Corp", null, DateTimeOffset.UtcNow);
        var state = new TenantState();
        state.Apply(created);
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new AddUserToTenant("acme", "new-owner", TenantRole.TenantOwner));

        DomainServiceWireResult denied = await PostProcessAsync(
            client,
            CreateProcessRequest(nameof(AddUserToTenant), payload, state, "ordinary-user"));

        denied.IsRejection.ShouldBeTrue();
        denied.Events.ShouldHaveSingleItem().EventTypeName.ShouldEndWith(nameof(InsufficientPermissionsRejection));
        InsufficientPermissionsRejection rejection = DeserializeEvent<InsufficientPermissionsRejection>(denied);
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("ordinary-user");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(AddUserToTenant));
        state.Apply(rejection);
        state.Users.ShouldBeEmpty();
        state.HasMembershipHistory.ShouldBeFalse();
        var creation = new ProjectionEventDto(typeof(TenantCreated).FullName!, JsonSerializer.SerializeToUtf8Bytes(created),
            "json", 1, created.CreatedAt, "created", "created-event", "external-global-admin");
        var refusal = new ProjectionEventDto(denied.Events[0].EventTypeName, denied.Events[0].Payload,
            "json", 2, created.CreatedAt, "denied", "denied-event", "ordinary-user");
        (await ProjectMembershipAsync([creation, refusal])).Members.ShouldBeEmpty();

        DomainServiceWireResult accepted = await PostProcessAsync(
            client,
            CreateProcessRequest(nameof(AddUserToTenant), payload, state, "external-global-admin", extensions: GlobalAdminExtensions()));

        accepted.IsRejection.ShouldBeFalse();
        accepted.Events.ShouldHaveSingleItem().EventTypeName.ShouldEndWith(nameof(UserAddedToTenant));
        UserAddedToTenant added = DeserializeEvent<UserAddedToTenant>(accepted);
        added.TenantId.ShouldBe("acme");
        state.Apply(added);
        var addition = new ProjectionEventDto(accepted.Events[0].EventTypeName, accepted.Events[0].Payload,
            "json", 3, created.CreatedAt, "accepted", "accepted-event", "external-global-admin");
        (await ProjectMembershipAsync([creation, refusal, addition])).Members
            .ShouldHaveSingleItem().ShouldBe(new KeyValuePair<string, TenantRole>("new-owner", TenantRole.TenantOwner));

        async Task<TenantReadModel> ProjectMembershipAsync(ProjectionEventDto[] events) {
            using HttpResponseMessage response = await client.PostAsJsonAsync("/project",
                new ProjectionRequest("system", "tenants", "acme", events));
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            return (await factory.ReadModelStore.GetAsync<TenantReadModel>("statestore", "projection:tenants:acme"))
                .Value.ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task Process_endpoint_applies_contributor_and_owner_role_boundaries() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();

        DomainServiceWireResult contributorUpdate = await PostProcessAsync(
            client,
            CreateProcessRequest(
                nameof(UpdateTenant),
                JsonSerializer.SerializeToUtf8Bytes(new UpdateTenant("acme", "Acme Contributor Update", null)),
                CreateRoleBehaviorState(),
                "contributor-user"));
        contributorUpdate.IsRejection.ShouldBeFalse();
        contributorUpdate.Events[0].EventTypeName.ShouldEndWith(nameof(TenantUpdated));

        DomainServiceWireResult contributorMembership = await PostProcessAsync(
            client,
            CreateProcessRequest(
                nameof(AddUserToTenant),
                JsonSerializer.SerializeToUtf8Bytes(new AddUserToTenant("acme", "contributor-added-user", TenantRole.TenantReader)),
                CreateRoleBehaviorState(),
                "contributor-user"));
        contributorMembership.IsRejection.ShouldBeTrue();
        DeserializeEvent<InsufficientPermissionsRejection>(contributorMembership).ActorRole.ShouldBe(TenantRole.TenantContributor);

        DomainServiceWireResult contributorConfiguration = await PostProcessAsync(
            client,
            CreateProcessRequest(
                nameof(SetTenantConfiguration),
                JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.contributor", "denied")),
                CreateRoleBehaviorState(),
                "contributor-user"));
        contributorConfiguration.IsRejection.ShouldBeTrue();
        DeserializeEvent<InsufficientPermissionsRejection>(contributorConfiguration).ActorRole.ShouldBe(TenantRole.TenantContributor);

        DomainServiceWireResult ownerMembership = await PostProcessAsync(
            client,
            CreateProcessRequest(
                nameof(AddUserToTenant),
                JsonSerializer.SerializeToUtf8Bytes(new AddUserToTenant("acme", "owner-added-user", TenantRole.TenantReader)),
                CreateRoleBehaviorState(),
                "owner-user"));
        ownerMembership.IsRejection.ShouldBeFalse();
        DeserializeEvent<UserAddedToTenant>(ownerMembership).UserId.ShouldBe("owner-added-user");

        DomainServiceWireResult ownerConfiguration = await PostProcessAsync(
            client,
            CreateProcessRequest(
                nameof(SetTenantConfiguration),
                JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.owner", "allowed")),
                CreateRoleBehaviorState(),
                "owner-user"));
        ownerConfiguration.IsRejection.ShouldBeFalse();
        DeserializeEvent<TenantConfigurationSet>(ownerConfiguration).Key.ShouldBe("feature.owner");
    }

    [Fact]
    public async Task Process_endpoint_keeps_owner_authority_scoped_to_envelope_aggregate_tenant() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        TenantState targetTenantState = CreateRoleBehaviorState();
        DomainServiceRequest request = CreateProcessRequest(
            nameof(AddUserToTenant),
            JsonSerializer.SerializeToUtf8Bytes(new AddUserToTenant("body-tenant", "scoped-user", TenantRole.TenantReader)),
            targetTenantState,
            "owner-user",
            aggregateId: "acme");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeFalse();
        UserAddedToTenant payload = DeserializeEvent<UserAddedToTenant>(result);
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("scoped-user");
        targetTenantState.Users.ShouldNotContainKey("scoped-user");
    }

    [Fact]
    public async Task Process_endpoint_allows_trusted_global_admin_envelope_bypass_without_tenant_membership() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        DomainServiceRequest request = CreateProcessRequest(
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.global-admin", "allowed")),
            CreateRoleBehaviorState(),
            "external-global-admin",
            extensions: GlobalAdminExtensions());

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeFalse();
        TenantConfigurationSet payload = DeserializeEvent<TenantConfigurationSet>(result);
        payload.TenantId.ShouldBe("acme");
        payload.Key.ShouldBe("feature.global-admin");
    }

    [Fact]
    public async Task Process_endpoint_ignores_unverified_global_admin_envelope_flag() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        DomainServiceRequest request = CreateProcessRequest(
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.forged-admin", "denied")),
            CreateRoleBehaviorState(),
            "forged-global-admin",
            extensions: GlobalAdminExtensions());

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldHaveSingleItem().EventTypeName.ShouldEndWith(nameof(InsufficientPermissionsRejection));
    }

    [Fact]
    public async Task Process_endpoint_rejects_101st_configuration_key_with_structured_limit_payload() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        TenantState state = CreateRoleBehaviorStateWithConfigurationCount(100);
        DomainServiceRequest request = CreateProcessRequest(
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.101", "denied")),
            state,
            "owner-user");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldNotContain(e => e.EventTypeName.EndsWith(nameof(TenantConfigurationSet), StringComparison.Ordinal));
        ConfigurationLimitExceededRejection rejection = DeserializeEvent<ConfigurationLimitExceededRejection>(result);
        rejection.TenantId.ShouldBe("acme");
        rejection.LimitType.ShouldBe("KeyCount");
        rejection.CurrentCount.ShouldBe(100);
        rejection.MaxAllowed.ShouldBe(100);
        state.Configuration.Count.ShouldBe(100);
    }

    [Fact]
    public async Task Process_endpoint_rejects_oversized_configuration_key_with_structured_limit_payload() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        string longKey = new('k', 257);
        DomainServiceRequest request = CreateProcessRequest(
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", longKey, "value")),
            CreateRoleBehaviorState(),
            "owner-user");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldNotContain(e => e.EventTypeName.EndsWith(nameof(TenantConfigurationSet), StringComparison.Ordinal));
        ConfigurationLimitExceededRejection rejection = DeserializeEvent<ConfigurationLimitExceededRejection>(result);
        rejection.TenantId.ShouldBe("acme");
        rejection.LimitType.ShouldBe("KeyLength");
        rejection.CurrentCount.ShouldBe(257);
        rejection.MaxAllowed.ShouldBe(256);
    }

    [Fact]
    public async Task Process_endpoint_rejects_oversized_configuration_value_without_storing_value() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        string longValue = new('v', 1025);
        DomainServiceRequest request = CreateProcessRequest(
            nameof(SetTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new SetTenantConfiguration("acme", "feature.large", longValue)),
            CreateRoleBehaviorState(),
            "owner-user");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldNotContain(e => e.EventTypeName.EndsWith(nameof(TenantConfigurationSet), StringComparison.Ordinal));
        ConfigurationLimitExceededRejection rejection = DeserializeEvent<ConfigurationLimitExceededRejection>(result);
        rejection.TenantId.ShouldBe("acme");
        rejection.LimitType.ShouldBe("ValueSize");
        rejection.CurrentCount.ShouldBe(1025);
        rejection.MaxAllowed.ShouldBe(1024);
        Encoding.UTF8.GetString(result.Events[0].Payload).ShouldNotContain(longValue);
    }

    [Fact]
    public async Task Process_endpoint_removes_existing_tenant_configuration_for_owner() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        DomainServiceRequest request = CreateProcessRequest(
            nameof(RemoveTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new RemoveTenantConfiguration("acme", "feature.enabled")),
            CreateRoleBehaviorState(),
            "owner-user");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeFalse();
        TenantConfigurationRemoved payload = DeserializeEvent<TenantConfigurationRemoved>(result);
        payload.TenantId.ShouldBe("acme");
        payload.Key.ShouldBe("feature.enabled");
    }

    [Fact]
    public async Task Process_endpoint_rejects_missing_tenant_configuration_key_for_owner() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: true);
        using HttpClient client = factory.CreateClient();
        DomainServiceRequest request = CreateProcessRequest(
            nameof(RemoveTenantConfiguration),
            JsonSerializer.SerializeToUtf8Bytes(new RemoveTenantConfiguration("acme", "feature.missing")),
            CreateRoleBehaviorState(),
            "owner-user");

        DomainServiceWireResult result = await PostProcessAsync(client, request);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldNotContain(e => e.EventTypeName.EndsWith(nameof(TenantConfigurationRemoved), StringComparison.Ordinal));
        ConfigurationKeyNotFoundRejection rejection = DeserializeEvent<ConfigurationKeyNotFoundRejection>(result);
        rejection.TenantId.ShouldBe("acme");
        rejection.Key.ShouldBe("feature.missing");
    }

    [Fact]
    public async Task Commands_endpoint_returns_problem_details_for_domain_rejection() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: GlobalAdminAlreadyBootstrappedRejection", "test-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "global-administrators",
                1,
                "Hexalith.Tenants.Contracts.Events.Rejections.GlobalAdminAlreadyBootstrappedRejection",
                null,
                null));

        ICommandArchiveStore archiveStore = Substitute.For<ICommandArchiveStore>();

        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var factory = new TenantGatewayTestHost(router, statusStore, archiveStore, boundAuthority: authority);
        using HttpClient client = factory.CreateClient();

        JsonElement payload = JsonSerializer.SerializeToElement(new BootstrapGlobalAdmin("test-user"));
        var request = new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.GlobalAdministrators,
            "global-administrators",
            "global-administrators",
            nameof(BootstrapGlobalAdmin),
            payload);

        string token = CreateJwt("test-user", claims:
        [
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            new Claim("eventstore:permission", "global-administrators:bootstrap"),
        ]);
        using HttpRequestMessage boundRequest = await authority.CreateRequestAsync(factory.Services, token, request);
        HttpResponseMessage response = await client.SendAsync(boundRequest);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Global Admin Already Bootstrapped Rejection");
        details.Status.ShouldBe(409);
        details.Detail.ShouldNotBeNullOrWhiteSpace();
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/global-admin-already-bootstrapped-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("global-admin-already-bootstrapped-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe("Hexalith.Tenants.Contracts.Events.Rejections.GlobalAdminAlreadyBootstrappedRejection");
    }

    [Fact]
    public async Task Commands_endpoint_returns_sanitized_problem_details_for_concurrency_conflict() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "ConcurrencyConflict", "conflict-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                EventCount: null,
                RejectionEventType: null,
                FailureReason: "ConcurrencyConflict",
                TimeoutDuration: null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);
        string problemJson = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Headers.RetryAfter?.Delta.ShouldBe(TimeSpan.FromSeconds(1));
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>(problemJson, ProblemDetailsJsonOptions);
        _ = details.ShouldNotBeNull();
        details.Type.ShouldBe("https://hexalith.io/problems/concurrency-conflict");
        details.Title.ShouldBe("Conflict");
        details.Status.ShouldBe(409);
        details.Detail.ShouldBe("A concurrency conflict occurred. Please retry the command.");
        details.Instance.ShouldBe("/api/v1/commands");
        GetProblemExtension(details, GatewayProblemDetailsExtensions.CorrelationId).ShouldNotBeNullOrWhiteSpace();

        foreach (string forbiddenValue in SensitiveProblemDetailsLeakMarkers().Concat(["acme", "StateStore", "ETag"])) {
            problemJson.Contains(forbiddenValue, StringComparison.OrdinalIgnoreCase)
                .ShouldBeFalse($"Concurrency ProblemDetails leaked '{forbiddenValue}'");
        }
    }

    [Fact]
    public async Task Commands_endpoint_returns_202_when_jwt_has_eventstore_tenant_claim() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<SubmitPipelineCommand>(c => c != null && c.Tenant == "system"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Commands_endpoint_accepts_CreateTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "create-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:create"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateCreateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        response.Headers.Location.ShouldNotBeNull();
        response.Headers.RetryAfter?.Delta.ShouldBe(TimeSpan.FromSeconds(1));
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(CreateTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        CreateTenant? payload = JsonSerializer.Deserialize<CreateTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.Name.ShouldBe("Acme Corp");
        payload.Description.ShouldBe("Tenant from command API");
    }

    [Fact]
    public async Task Commands_endpoint_accepts_SetGlobalAdministrator_and_routes_fixed_platform_scope_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "global-admin-grant-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "global-administrators", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "platform-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "global-administrators:set"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateSetGlobalAdministratorRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("global-administrators");
        capturedCommand.AggregateId.ShouldBe("global-administrators");
        capturedCommand.CommandType.ShouldBe(nameof(SetGlobalAdministrator));
        capturedCommand.UserId.ShouldBe("platform-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        SetGlobalAdministrator? payload = JsonSerializer.Deserialize<SetGlobalAdministrator>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.UserId.ShouldBe("target-user.literal-01");
        string rawPayload = Encoding.UTF8.GetString(capturedCommand.Payload);
        rawPayload.ShouldNotContain("TenantId", Case.Insensitive);
        rawPayload.ShouldNotContain("Role", Case.Insensitive);
    }

    [Fact]
    public async Task Commands_endpoint_accepts_RemoveGlobalAdministrator_and_routes_fixed_platform_scope_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "global-admin-remove-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "global-administrators", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "platform-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "global-administrators:remove"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateRemoveGlobalAdministratorRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("global-administrators");
        capturedCommand.AggregateId.ShouldBe("global-administrators");
        capturedCommand.CommandType.ShouldBe(nameof(RemoveGlobalAdministrator));
        capturedCommand.UserId.ShouldBe("platform-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        RemoveGlobalAdministrator? payload = JsonSerializer.Deserialize<RemoveGlobalAdministrator>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.UserId.ShouldBe("target-user.literal-01");
        string rawPayload = Encoding.UTF8.GetString(capturedCommand.Payload);
        rawPayload.ShouldNotContain("TenantId", Case.Insensitive);
        rawPayload.ShouldNotContain("Role", Case.Insensitive);
    }

    [Fact]
    public async Task Commands_endpoint_accepts_AddUserToTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "add-user-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:add-user"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateAddUserToTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(AddUserToTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        AddUserToTenant? payload = JsonSerializer.Deserialize<AddUserToTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("alice");
        payload.Role.ShouldBe(TenantRole.TenantContributor);
    }

    [Fact]
    public async Task Commands_endpoint_accepts_RemoveUserFromTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "remove-user-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:remove-user"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateRemoveUserFromTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(RemoveUserFromTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        RemoveUserFromTenant? payload = JsonSerializer.Deserialize<RemoveUserFromTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("alice");
    }

    [Fact]
    public async Task Commands_endpoint_accepts_ChangeUserRole_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "change-role-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:change-user-role"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateChangeUserRoleRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(ChangeUserRole));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        ChangeUserRole? payload = JsonSerializer.Deserialize<ChangeUserRole>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.UserId.ShouldBe("alice");
        payload.NewRole.ShouldBe(TenantRole.TenantOwner);
    }

    [Fact]
    public async Task Commands_endpoint_accepts_SetTenantConfiguration_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "set-config-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:set-configuration"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateSetTenantConfigurationRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(SetTenantConfiguration));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        SetTenantConfiguration? payload = JsonSerializer.Deserialize<SetTenantConfiguration>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.Key.ShouldBe("billing.plan");
        payload.Value.ShouldBe("enterprise");
    }

    [Theory]
    [InlineData("", "value", "payload.Key")]
    [InlineData("feature.large", "vvvvvvvvvv", "payload.Value")]
    public async Task Commands_endpoint_rejects_invalid_SetTenantConfiguration_payload_before_routing(
        string key,
        string valueSeed,
        string expectedErrorKey) {
        ArgumentNullException.ThrowIfNull(valueSeed);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedErrorKey);

        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:set-configuration"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        string value = expectedErrorKey == "payload.Value" ? new string(valueSeed[0], 1025) : valueSeed;
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request =
            CreateSetTenantConfigurationRequest(JsonSerializer.SerializeToElement(new SetTenantConfiguration("acme", key, value)));

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);
        string problemJson = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        problemJson.ShouldContain(expectedErrorKey);
        ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>(problemJson, ProblemDetailsJsonOptions);
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Command Validation Failed");
        details.Status.ShouldBe(400);
        details.Type.ShouldBe("https://hexalith.io/problems/validation-error");
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Fact]
    public async Task Commands_endpoint_returns_422_problem_details_for_AddUserToTenant_role_escalation() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: RoleEscalationRejection", "add-user-role-escalation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(RoleEscalationRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:add-user");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateAddUserToTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Role Escalation Rejection");
        details.Status.ShouldBe(422);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/role-escalation-rejection");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("role-escalation-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(RoleEscalationRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_returns_422_problem_details_for_ChangeUserRole_role_escalation() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: RoleEscalationRejection", "change-role-escalation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(RoleEscalationRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:change-user-role");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateChangeUserRoleRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Role Escalation Rejection");
        details.Status.ShouldBe(422);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/role-escalation-rejection");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("role-escalation-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(RoleEscalationRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_accepts_UpdateTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "update-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:update"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(UpdateTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        UpdateTenant? payload = JsonSerializer.Deserialize<UpdateTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
        payload.Name.ShouldBe("Acme Updated");
        payload.Description.ShouldBe("Updated tenant metadata");
    }

    [Fact]
    public async Task Commands_endpoint_accepts_DisableTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "disable-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:disable"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateDisableTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(DisableTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        DisableTenant? payload = JsonSerializer.Deserialize<DisableTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
    }

    [Fact]
    public async Task Commands_endpoint_accepts_EnableTenant_and_routes_story_payload() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "enable-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:enable"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateEnableTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        CommandApiResponse? body = await response.Content.ReadFromJsonAsync<CommandApiResponse>();
        _ = body.ShouldNotBeNull();
        body.CorrelationId.ShouldBe(request.MessageId);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.Tenant.ShouldBe("system");
        capturedCommand.Domain.ShouldBe("tenants");
        capturedCommand.AggregateId.ShouldBe("acme");
        capturedCommand.CommandType.ShouldBe(nameof(EnableTenant));
        capturedCommand.UserId.ShouldBe("global-admin");
        capturedCommand.IsGlobalAdmin.ShouldBeTrue();
        EnableTenant? payload = JsonSerializer.Deserialize<EnableTenant>(capturedCommand.Payload);
        _ = payload.ShouldNotBeNull();
        payload.TenantId.ShouldBe("acme");
    }

    [Fact]
    public async Task Commands_endpoint_returns_409_problem_details_for_duplicate_CreateTenant() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: TenantAlreadyExistsRejection", "create-duplicate"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(TenantAlreadyExistsRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:create");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateCreateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Tenant Already Exists Rejection");
        details.Status.ShouldBe(409);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/tenant-already-exists-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("tenant-already-exists-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(TenantAlreadyExistsRejection).FullName);
    }

    /// <summary>Read authority alone cannot route a grant or look up its status.</summary>
    [Fact]
    public async Task AdministratorReadPermissionCannotDispatchSetGlobalAdministrator()
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        await using var factory = new TenantGatewayTestHost(router, statusStore);
        using HttpClient client = CreateClientWithBearer(factory, CreateJwt("platform-reader", claims:
        [
            new Claim("eventstore:tenant", "tenant-a"),
            new Claim("eventstore:permission", "global-administrators:read"),
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
        ]));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", CreateSetGlobalAdministratorRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
        await statusStore.DidNotReceiveWithAnyArgs().ReadStatusAsync(default!, default!, default);
    }

    /// <summary>A duplicate grant returns a correlated conflict without disclosing the target or diagnostics.</summary>
    [Fact]
    public async Task Commands_endpoint_returns_409_problem_details_for_duplicate_SetGlobalAdministrator_without_success_copy()
    {
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateSetGlobalAdministratorRequest();
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(
                false,
                "Domain rejection: GlobalAdministratorAlreadyExistsRejection target-user.literal-01 Bearer secret-token-123 System.InvalidOperationException stack trace",
                request.MessageId));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync("system", request.MessageId, Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "global-administrators",
                1,
                typeof(GlobalAdministratorAlreadyExistsRejection).FullName,
                null,
                null,
                MessageId: request.MessageId,
                CorrelationId: request.MessageId) { Domain = request.Domain });

        var failureProbe = new GatewayRequestFailureProbe();
        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>(),
            useLegacyStatusAdapter: false,
            failureProbe: failureProbe);
        string token = CreateJwt(
            "platform-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "global-administrators:set"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);
        string problemJson = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict, failureProbe.Operation);
        await router.Received(1).RouteCommandAsync(
            Arg.Is<SubmitPipelineCommand>(command => command.MessageId == request.MessageId), Arg.Any<CancellationToken>());
        await statusStore.Received().ReadStatusAsync("system", request.MessageId, Arg.Any<CancellationToken>());
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        JsonElement body = JsonSerializer.Deserialize<JsonElement>(problemJson);
        ProblemDetails? details = body.Deserialize<ProblemDetails>(ProblemDetailsJsonOptions);
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Global Administrator Already Exists Rejection");
        details.Status.ShouldBe(409);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/global-administrator-already-exists-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        string? correlationId = GetProblemExtension(details, GatewayProblemDetailsExtensions.CorrelationId);
        correlationId.ShouldNotBeNullOrWhiteSpace();
        correlationId.ShouldBe(response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("global-administrator-already-exists-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(GlobalAdministratorAlreadyExistsRejection).FullName);
        // Normalize JSON escapes in every field, including nested extensions, before checking for leaks.
        string normalizedJson = JsonSerializer.Serialize(body);
        foreach (string marker in SensitiveProblemDetailsLeakMarkers().Concat(
            ["AlreadyApplied", "success", "target-user.literal-01", "stack trace", "stackTrace", "NullReferenceException"]))
        {
            normalizedJson.Contains(marker, StringComparison.OrdinalIgnoreCase).ShouldBeFalse($"Unexpected marker '{marker}' in duplicate grant conflict");
        }
    }

    [Theory]
    [InlineData(typeof(LastGlobalAdministratorRejection), HttpStatusCode.UnprocessableEntity, "last-global-administrator-rejection", "Last Global Administrator Rejection")]
    [InlineData(typeof(GlobalAdministratorNotFoundRejection), HttpStatusCode.NotFound, "global-administrator-not-found-rejection", "Global Administrator Not Found Rejection")]
    public async Task Commands_endpoint_returns_safe_problem_details_for_RemoveGlobalAdministrator_rejections(
        Type rejectionType,
        HttpStatusCode expectedStatusCode,
        string expectedReasonCode,
        string expectedTitle) {
        ArgumentNullException.ThrowIfNull(rejectionType);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedReasonCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedTitle);

        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(
                false,
                $"Domain rejection: {rejectionType.Name} raw payload target-user.literal-01 bearer token stack trace",
                "global-admin-remove-rejection"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "global-administrators",
                1,
                rejectionType.FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "platform-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "global-administrators:remove"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateRemoveGlobalAdministratorRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);
        string problemJson = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(expectedStatusCode);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>(problemJson, ProblemDetailsJsonOptions);
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe(expectedTitle);
        details.Status.ShouldBe((int)expectedStatusCode);
        details.Type.ShouldBe($"{DomainRejectionProblemTypeBase}/{expectedReasonCode}");
        GetProblemExtension(details, GatewayProblemDetailsExtensions.ReasonCode).ShouldBe(expectedReasonCode);
        GetProblemExtension(details, GatewayProblemDetailsExtensions.RejectionType).ShouldBe(rejectionType.FullName);
        problemJson.ShouldNotContain("Success", Case.Insensitive);
        problemJson.ShouldNotContain("remove member", Case.Insensitive);
        problemJson.ShouldNotContain("target-user.literal-01", Case.Insensitive);
        problemJson.ShouldNotContain("bearer", Case.Insensitive);
        problemJson.ShouldNotContain("stack trace", Case.Insensitive);
    }

    [Fact]
    public async Task Commands_endpoint_returns_409_problem_details_for_duplicate_AddUserToTenant() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: UserAlreadyInTenantRejection", "add-user-duplicate"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(UserAlreadyInTenantRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:add-user");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateAddUserToTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("User Already In Tenant Rejection");
        details.Status.ShouldBe(409);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/user-already-in-tenant-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("user-already-in-tenant-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(UserAlreadyInTenantRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_returns_422_problem_details_for_RemoveUserFromTenant_when_user_is_not_in_tenant() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: UserNotInTenantRejection", "remove-user-not-member"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(UserNotInTenantRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:remove-user");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateRemoveUserFromTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("User Not In Tenant Rejection");
        details.Status.ShouldBe(422);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/user-not-in-tenant-rejection");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("user-not-in-tenant-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(UserNotInTenantRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_returns_409_problem_details_for_duplicate_lifecycle_state() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: TenantLifecycleStateAlreadySetRejection", "disable-duplicate"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(TenantLifecycleStateAlreadySetRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:disable");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateDisableTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Tenant Lifecycle State Already Set Rejection");
        details.Status.ShouldBe(409);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/tenant-lifecycle-state-already-set-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("tenant-lifecycle-state-already-set-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(TenantLifecycleStateAlreadySetRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_returns_404_problem_details_for_missing_UpdateTenant() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: TenantNotFoundRejection", "update-missing"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(TenantNotFoundRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:update");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Tenant Not Found Rejection");
        details.Status.ShouldBe(404);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/tenant-not-found-rejection");
        details.Extensions.ShouldContainKey("correlationId");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("tenant-not-found-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(TenantNotFoundRejection).FullName);
    }

    [Fact]
    public async Task Commands_endpoint_returns_422_problem_details_for_disabled_tenant_command() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, "Domain rejection: TenantDisabledRejection", "update-disabled"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                typeof(TenantDisabledRejection).FullName,
                null,
                null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        using HttpClient client = CreateJwtClient(factory, "tenants:update");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        _ = details.ShouldNotBeNull();
        details.Title.ShouldBe("Tenant Disabled Rejection");
        details.Status.ShouldBe(422);
        details.Type.ShouldBe("https://hexalith.io/problems/domain-rejections/tenant-disabled-rejection");
        details.Extensions.ShouldContainKey("reasonCode");
        details.Extensions["reasonCode"]?.ToString().ShouldBe("tenant-disabled-rejection");
        details.Extensions.ShouldContainKey("rejectionType");
        details.Extensions["rejectionType"]?.ToString().ShouldBe(typeof(TenantDisabledRejection).FullName);
    }

    [Fact]
    public void All_tenant_rejection_types_have_explicit_problem_details_expectation() {
        Type[] expectedRejectionTypes = TenantRejectionProblemDetailsExpectations()
            .Select(static expectation => (Type)expectation[0])
            .OrderBy(static type => type.FullName, StringComparer.Ordinal)
            .ToArray();
        Type[] actualRejectionTypes = typeof(TenantNotFoundRejection).Assembly
            .GetTypes()
            .Where(static type =>
                type.IsClass
                && !type.IsAbstract
                && type.Namespace == "Hexalith.Tenants.Contracts.Events.Rejections"
                && typeof(Hexalith.EventStore.Contracts.Events.IRejectionEvent).IsAssignableFrom(type))
            .OrderBy(static type => type.FullName, StringComparer.Ordinal)
            .ToArray();

        expectedRejectionTypes.ShouldBe(actualRejectionTypes);
    }

    [Theory]
    [MemberData(nameof(TenantRejectionProblemDetailsExpectations))]
    public async Task Commands_endpoint_returns_deterministic_problem_details_for_every_tenant_rejection(
        Type rejectionType,
        HttpStatusCode expectedStatusCode,
        string expectedReasonCode) {
        ArgumentNullException.ThrowIfNull(rejectionType);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedReasonCode);

        const string leakedDetail = "Domain rejection leaked payload {\"tenantId\":\"sensitive-tenant-999\",\"userId\":\"sensitive-user-999\"}; Authorization: Bearer secret-token-123; System.InvalidOperationException at /home/administrator/secret/path";
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(false, leakedDetail, "rejection-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                "acme",
                1,
                rejectionType.FullName,
                null,
                null));

        var failureProbe = new GatewayRequestFailureProbe();
        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>(),
            failureProbe: failureProbe);
        using HttpClient client = CreateJwtClient(factory, "tenants:update");
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);
        string problemJson = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(expectedStatusCode, failureProbe.Operation);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        ProblemDetails? details = JsonSerializer.Deserialize<ProblemDetails>(problemJson, ProblemDetailsJsonOptions);
        _ = details.ShouldNotBeNull();
        details.Type.ShouldBe($"{DomainRejectionProblemTypeBase}/{expectedReasonCode}");
        details.Title.ShouldNotBeNullOrWhiteSpace();
        details.Status.ShouldBe((int)expectedStatusCode);
        details.Instance.ShouldBe("/api/v1/commands");
        GetProblemExtension(details, GatewayProblemDetailsExtensions.CorrelationId).ShouldNotBeNullOrWhiteSpace();
        GetProblemExtension(details, GatewayProblemDetailsExtensions.TenantId).ShouldBe("system");
        GetProblemExtension(details, GatewayProblemDetailsExtensions.ReasonCode).ShouldBe(expectedReasonCode);
        GetProblemExtension(details, GatewayProblemDetailsExtensions.RejectionType).ShouldBe(rejectionType.FullName);
        GetProblemExtension(details, GatewayProblemDetailsExtensions.CorrectiveAction).ShouldNotBeNullOrWhiteSpace();

        foreach (string forbiddenValue in SensitiveProblemDetailsLeakMarkers()) {
            problemJson.Contains(forbiddenValue, StringComparison.OrdinalIgnoreCase)
                .ShouldBeFalse($"ProblemDetails leaked '{forbiddenValue}' for {rejectionType.Name}");
        }
    }

    [Fact]
    public async Task CommandsEndpointIgnoresClientSuppliedGlobalAdminExtensionMetadata() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        SubmitPipelineCommand? capturedCommand = null;
        _ = router.RouteCommandAsync(Arg.Do<SubmitPipelineCommand>(c => capturedCommand = c), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "tenant-operator",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:create"),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateCreateTenantRequest(
            extensions: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                [GlobalAdminExtensionKey] = "true",
                ["client-correlation"] = "safe-metadata",
            });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        _ = capturedCommand.ShouldNotBeNull();
        capturedCommand.IsGlobalAdmin.ShouldBeFalse();
        _ = capturedCommand.Extensions.ShouldNotBeNull();
        capturedCommand.Extensions.ContainsKey(GlobalAdminExtensionKey).ShouldBeFalse();
        capturedCommand.Extensions["client-correlation"].ShouldBe("safe-metadata");
    }

    [Fact]
    public async Task Commands_endpoint_marks_submit_command_global_admin_when_jwt_has_global_admin_claim() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "global-admin",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:create"),
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateCreateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<SubmitPipelineCommand>(c =>
                c != null
                && c.IsGlobalAdmin
                && c.UserId == "global-admin"
                && c.AggregateId == "acme"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Commands_endpoint_returns_202_when_jwt_uses_tenants_source_claim() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        IHttpContextAccessor contextAccessor = factory.Services.GetRequiredService<IHttpContextAccessor>();
        string[]? transformedTenants = null;
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                ClaimsPrincipal principal = contextAccessor.HttpContext.ShouldNotBeNull().User;
                principal.Identity.ShouldNotBeNull().IsAuthenticated.ShouldBeTrue();
                transformedTenants = principal.FindAll("eventstore:tenant").Select(claim => claim.Value).ToArray();
                return new CommandProcessingResult(true, null, "test-correlation");
            });
        string token = CreateJwt("admin-user", claims: [new Claim("tenants", JsonSerializer.Serialize(new[] { "tenant-a" })), new Claim("permissions", "tenants:update")]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        transformedTenants.ShouldNotBeNull().ShouldBe(["tenant-a"], ignoreOrder: true);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<SubmitPipelineCommand>(c => c != null && c.Tenant == "system"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Commands_endpoint_returns_403_when_exact_permission_is_missing() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt("admin-user", claims: Array.Empty<Claim>());
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Fact]
    public async Task Commands_endpoint_returns_403_when_global_admin_exact_permission_is_missing() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt("admin-user", claims: [new Claim("global_admin", "true", ClaimValueTypes.Boolean)]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Fact]
    public async Task Commands_endpoint_returns_401_when_direct_eventstore_tenant_claim_is_blank_even_with_source_alias() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "admin-user",
            claims:
            [
                new Claim("eventstore:tenant", " "),
                new Claim("eventstore:permission", "tenants:update"),
                new Claim("tenants", JsonSerializer.Serialize(new[] { "tenant-a" })),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        await AssertInvalidAuthorityAsync(response);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    // Public management requests use the declared platform scope and validate every tenant grant.
    // Reserved grants and request scopes outside the declared owner cannot authorize the operation.
    [Theory]
    [InlineData("tenant-a", "system")]
    [InlineData("system", "tenant-a")]
    [InlineData("System", "system")]
    [InlineData("tenant-a", "tenant-a")]
    [InlineData("tenant-a", TenantPlatformScopes.GlobalAdministrators)]
    public async Task Commands_endpoint_rejects_noncanonical_grants_or_request_scopes(string claimTenant, string requestTenant) {
        ArgumentNullException.ThrowIfNull(claimTenant);
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt("admin-user", claims: [new Claim("eventstore:tenant", claimTenant), new Claim("eventstore:permission", "tenants:update")]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest() with { Tenant = requestTenant };

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        if (claimTenant.Equals("system", StringComparison.OrdinalIgnoreCase))
        {
            await AssertInvalidAuthorityAsync(response);
        }
        else if (requestTenant == "tenant-a")
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            // Valid ordinary tenant admission still reaches the Tenants management-scope guard.
            ProblemDetails details = (await response.Content.ReadFromJsonAsync<ProblemDetails>()).ShouldNotBeNull();
            GetProblemExtension(details, "reasonCode").ShouldBe("tenant_mismatch");
        }
        else
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        }
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Fact]
    public async Task Commands_endpoint_returns_401_when_global_admin_uses_reserved_grant_with_ordinary_request_scope() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "admin-user",
            claims:
            [
                new Claim("global_admin", "true", ClaimValueTypes.Boolean),
                new Claim("eventstore:tenant", "system"),
                new Claim("eventstore:permission", "tenants:update"),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest() with { Tenant = "tenant-a" };

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        await AssertInvalidAuthorityAsync(response);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Fact]
    public async Task Commands_endpoint_returns_202_when_jwt_has_canonical_grant_and_exact_permission() {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt("admin-user", claims: [new Claim("eventstore:tenant", "tenant-a"), new Claim("eventstore:permission", "tenants:update")]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(c => c != null && c.Tenant == "system"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tenants_host_registers_eventstore_claims_transformation_as_transient() {
        // P8: lifetime check is part of the contract — ASP.NET Core invokes IClaimsTransformation
        // once per authenticated request, and a Singleton/Scoped registration would silently break
        // re-invocation semantics.
        // P7: in addition to the descriptor check (catches direct `services.Add*` lifetime drift),
        // also exercise the runtime contract directly — resolve the service twice from the built
        // provider and assert different instances. This catches a later `services.Replace(...)`
        // decorator that wraps the transformation as Singleton/Scoped, which the descriptor capture
        // inside ConfigureServices would miss.
        ServiceDescriptor? descriptor = null;
        await using var factory = new CommandApiWebApplicationFactory()
            .WithWebHostBuilder(b => b.ConfigureServices(services => {
                descriptor = services.FirstOrDefault(d =>
                    d.ServiceType == typeof(IClaimsTransformation)
                    && d.ImplementationType == typeof(EventStoreClaimsTransformation));
            }));
        _ = factory.CreateClient();

        IEnumerable<IClaimsTransformation> transformations = factory.Services.GetServices<IClaimsTransformation>();
        transformations.OfType<EventStoreClaimsTransformation>().ShouldNotBeEmpty();

        _ = descriptor.ShouldNotBeNull();
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Transient);

        EventStoreClaimsTransformation? firstInstance = factory.Services
            .GetServices<IClaimsTransformation>()
            .OfType<EventStoreClaimsTransformation>()
            .FirstOrDefault();
        EventStoreClaimsTransformation? secondInstance = factory.Services
            .GetServices<IClaimsTransformation>()
            .OfType<EventStoreClaimsTransformation>()
            .FirstOrDefault();
        _ = firstInstance.ShouldNotBeNull();
        _ = secondInstance.ShouldNotBeNull();
        firstInstance.ShouldNotBeSameAs(secondInstance);
    }

    [Fact]
    public void Tenants_host_keeps_jwt_bearer_map_inbound_claims_false() {
        // P9: spec Task line 33 requires verifying MapInboundClaims=false on the host-effective
        // JwtBearerOptions, not on a freshly constructed instance.
        using var factory = new CommandApiWebApplicationFactory();
        _ = factory.CreateClient();

        JwtBearerOptions options = factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        options.MapInboundClaims.ShouldBeFalse();
    }

    [Fact]
    public async Task Gateway_keeps_raw_sub_claim_under_real_jwt_pipeline() {
        // The domain host keeps MapInboundClaims=false; this gateway contract exercises the
        // live JWT bearer middleware at the current public command boundary via an
        // HTTP request. CommandsController.cs:67 reads UserId via `User.FindFirst("sub")?.Value`.
        // With MapInboundClaims=true (regression), JWT bearer would consume the `sub` claim and
        // remap it to ClaimTypes.NameIdentifier, leaving `User.FindFirst("sub")` returning null and
        // the controller short-circuiting with an unauthorized response. The JWT also carries a
        // `name` claim with a different value to prove the controller does not fall back to `name`.
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "admin-user",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", "tenants:update"),
                new Claim("name", "different-display-name"),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(c =>
                c != null && c.UserId == "admin-user"),
            Arg.Any<CancellationToken>());
    }

    // AUTH-INT-001 — EventStore Story 5.5 (FR28) supersedes the former anonymous DAPR callback contract:
    // AggregateActor still invokes /process via DAPR service-to-service, but the EventStore outbound handler now
    // attaches a short-lived workload assertion and the sidecar presents the app-channel token. An anonymous or
    // forged-header request is denied before any domain processing.
    [Fact]
    public async Task Process_endpoint_denies_anonymous_and_forged_dapr_callbacks() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: false, presentWorkloadAssertion: false);
        using HttpClient client = factory.CreateClient();
        DomainServiceRequest forgedRequest = CreateProcessRequest(
            nameof(CreateTenant),
            JsonSerializer.SerializeToUtf8Bytes(new CreateTenant("acme-forged", "Acme Forged", "Forged DAPR callback")),
            null,
            "dapr-callback",
            aggregateId: "acme-forged",
            extensions: GlobalAdminExtensions());

        HttpResponseMessage anonymous = await client.PostAsJsonAsync("/process", forgedRequest);
        using var forged = new HttpRequestMessage(HttpMethod.Post, "/process") {
            Content = JsonContent.Create(forgedRequest),
        };
        forged.Headers.Add(DaprAppChannelToken.HeaderName, WorkloadChannelToken);
        forged.Headers.Add(EventStoreWorkloadAuthenticationDefaults.DaprCallerHeaderName, "eventstore");
        HttpResponseMessage forgedResponse = await client.SendAsync(forged);

        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.Content.ReadAsStringAsync()).ShouldBeEmpty();
        forgedResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await forgedResponse.Content.ReadAsStringAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Process_endpoint_accepts_eventstore_workload_callback() {
        await using var factory = new CommandApiWebApplicationFactory(useTestAuthentication: false);
        using HttpClient client = factory.CreateClient();

        var request = new DomainServiceRequest(
            new CommandEnvelope(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "system",
                "tenants",
                "acme-anon",
                nameof(CreateTenant),
                JsonSerializer.SerializeToUtf8Bytes(new CreateTenant("acme-anon", "Acme Anonymous", "Anonymous DAPR callback path")),
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                null,
                "test-user",
                GlobalAdminExtensions()),
            null);

        HttpResponseMessage response = await PostCommandAsync(client, request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DomainServiceWireResult? result = await response.Content.ReadFromJsonAsync<DomainServiceWireResult>();
        _ = result.ShouldNotBeNull();
        result.IsRejection.ShouldBeFalse();
        result.Events.Count.ShouldBe(1);
        result.Events[0].EventTypeName.ShouldEndWith("TenantCreated");
    }

    // AUTH-INT-002 — Pins docs/production-auth-claim-contract.md:13 ("Do not use `name` as the
    // trusted subject") at live JwtBearer pipeline tier. First-run finding (2026-05-20): a token
    // carrying only `name` (no `sub`) is rejected at authentication with 401, not at authorization
    // with 403. This is a STRONGER contract than the original test design — without a trusted
    // subject, the request never establishes an authenticated identity for the command pipeline.
    // AUTH-T2-001 covers the transformation/validator unit shape; this test exercises the live
    // JwtBearer middleware. Source: 11-2 review deferred-work.
    [Fact]
    public async Task Commands_endpoint_returns_401_when_jwt_carries_only_name_claim_without_sub() {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwtWithoutSub(claims: [new Claim("name", "display-only-user"), new Claim("eventstore:permission", "tenants:update")]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    // AUTH-INT-003 — Pins the source-claim shapes documented at
    // docs/production-auth-claim-contract.md (space-delimited tenants, tenant_id direct, tid
    // and their canonical union) through the live JwtBearer + EventStoreClaimsTransformation
    // pipeline. The JSON-array tenants shape is already covered by
    // Commands_endpoint_returns_202_when_jwt_uses_tenants_source_claim above.
    // TenantClaimContractTests.cs covers all shapes at unit tier; this Theory pins the live
    // middleware behavior. Source: 11-2 review deferred-work.
    [Theory]
    [InlineData("tenants", "tenant-a tenant-b", null, null, "tenant-a tenant-b")]
    [InlineData("tenant_id", "tenant-a", null, null, "tenant-a")]
    [InlineData("tid", "tenant-a", null, null, "tenant-a")]
    [InlineData("tenant_id", "tenant-a", "tid", "tenant-b", "tenant-a tenant-b")]
    [InlineData("tenants", "tenant-a TENANT-A", null, null, "tenant-a")]
    public async Task Commands_endpoint_returns_202_when_jwt_uses_supported_source_claim_shape(
        string claim1Type, string claim1Value, string? claim2Type, string? claim2Value, string expectedTenants) {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedTenants);
        ICommandRouter router = Substitute.For<ICommandRouter>();
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        IHttpContextAccessor contextAccessor = factory.Services.GetRequiredService<IHttpContextAccessor>();
        string[]? transformedTenants = null;
        _ = router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                ClaimsPrincipal principal = contextAccessor.HttpContext.ShouldNotBeNull().User;
                principal.Identity.ShouldNotBeNull().IsAuthenticated.ShouldBeTrue();
                transformedTenants = principal.FindAll("eventstore:tenant").Select(claim => claim.Value).ToArray();
                return new CommandProcessingResult(true, null, "test-correlation");
            });
        var claims = new List<Claim> { new(claim1Type, claim1Value), new("permissions", "tenants:update") };
        if (claim2Type is not null) {
            claims.Add(new Claim(claim2Type, claim2Value!));
        }

        string token = CreateJwt("admin-user", claims: claims);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        transformedTenants.ShouldNotBeNull().ShouldBe(expectedTenants.Split(' '), ignoreOrder: true);
        _ = await router.Received(1).RouteCommandAsync(
            Arg.Is<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(c => c != null && c.Tenant == "system"),
            Arg.Any<CancellationToken>());
    }

    // The catalog requires the exact operation permission, including casing and whitespace.
    [Theory]
    [InlineData("commands:*")]
    [InlineData("command:submit")]
    [InlineData(nameof(UpdateTenant))]
    [InlineData("Tenants:Update")]
    [InlineData(" tenants:update")]
    [InlineData("tenants:update ")]
    public async Task Commands_endpoint_rejects_legacy_or_malformed_permission_claim(string permission) {
        ArgumentNullException.ThrowIfNull(permission);
        ICommandRouter router = Substitute.For<ICommandRouter>();
        _ = router.RouteCommandAsync(Arg.Any<Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "test-correlation"));
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        _ = statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));

        await using var factory = new TenantGatewayTestHost(
            router,
            statusStore,
            Substitute.For<ICommandArchiveStore>());
        string token = CreateJwt(
            "admin-user",
            claims:
            [
                new Claim("eventstore:tenant", "tenant-a"),
                new Claim("eventstore:permission", permission),
            ]);
        using HttpClient client = CreateClientWithBearer(factory, token);
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        if (permission != permission.Trim())
        {
            await AssertInvalidAuthorityAsync(response);
        }
        else
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        }
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    // Unrelated exact permissions remain insufficient even when repeated.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Commands_endpoint_returns_403_when_jwt_carries_only_unrelated_permission_claims(bool duplicate) {
        ICommandRouter router = Substitute.For<ICommandRouter>();

        await using var factory = new TenantGatewayTestHost(
            router,
            Substitute.For<ICommandStatusStore>(),
            Substitute.For<ICommandArchiveStore>());
        var claims = new List<Claim> {
            new("eventstore:tenant", "tenant-a"),
            new("eventstore:permission", "tenants:create"),
        };
        if (duplicate) {
            claims.Add(new Claim("eventstore:permission", "tenants:create"));
        }

        string token = CreateJwt("admin-user", claims: claims);
        using HttpClient client = CreateClientWithBearer(factory, token);
        // An unrelated exact permission cannot authorize an update.
        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Theory]
    [InlineData(2, " tenants:update")]
    [InlineData(65, "tenants:update")]
    public async Task InvalidPermissionSetsFailBeforeDispatchEvenWithAnExactGrant(int count, string last)
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        await using var host = new TenantGatewayTestHost(router);
        IEnumerable<Claim> claims = Enumerable.Range(1, count)
            .Select(index => new Claim("eventstore:permission", index == count ? last : "tenants:update"));
        using HttpClient client = CreateClientWithBearer(host, CreateJwt("admin-user", claims: claims));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", CreateUpdateTenantRequest());

        await AssertInvalidAuthorityAsync(response);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    /// <summary>Repeated exact permissions normalize to one grant and dispatch only once.</summary>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task CommandsEndpointNormalizesExactPermissionsWithValidOrEmptyGrants(bool hasGrant, bool duplicatePermission, bool additionalClaims)
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(new CommandProcessingResult(true, null, "exact-permission"));
        ICommandStatusStore status = Substitute.For<ICommandStatusStore>();
        status.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow, "acme", 1, null, null, null));
        await using var host = new TenantGatewayTestHost(router, status);
        var claims = new List<Claim> { new("eventstore:permission", "tenants:update") };
        if (hasGrant)
        {
            claims.Add(new Claim("eventstore:tenant", "tenant-a"));
        }
        if (duplicatePermission)
        {
            claims.Add(new Claim("eventstore:permission", "tenants:update"));
        }
        if (additionalClaims)
        {
            claims.Add(new Claim("eventstore:tenant", "TENANT-B"));
            claims.Add(new Claim("eventstore:permission", "tenants:create"));
        }
        using HttpClient client = CreateClientWithBearer(host, CreateJwt("admin-user", claims: claims));

        Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest request = CreateUpdateTenantRequest();
        request.Tenant.ShouldBe(TenantPlatformScopes.Tenants);
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await router.Received(1).RouteCommandAsync(Arg.Is<SubmitPipelineCommand>(command => command.Tenant == "system"), Arg.Any<CancellationToken>());
    }

    /// <summary>One reserved, duplicate or malformed grant invalidates the whole collection before dispatch.</summary>
    [Theory]
    [InlineData("system")]
    [InlineData("System")]
    [InlineData("tenant-a")]
    [InlineData("TENANT-A")]
    [InlineData(" tenant-b")]
    [InlineData("tenant_b")]
    public async Task CommandsEndpointRefusesInvalidGrantCollectionsDespiteExactPermission(string invalidGrant)
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        await using var host = new TenantGatewayTestHost(router);
        using HttpClient client = CreateClientWithBearer(host, CreateJwt("admin-user", claims:
        [
            new Claim("eventstore:tenant", "tenant-a"),
            new Claim("eventstore:tenant", invalidGrant),
            new Claim("eventstore:permission", "tenants:update"),
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
        ]));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", CreateUpdateTenantRequest());

        await AssertInvalidAuthorityAsync(response);
        await router.DidNotReceiveWithAnyArgs().RouteCommandAsync(default!, default);
    }

    [Theory]
    [InlineData("different-admin")]
    [InlineData("Authenticated-admin")]
    public async Task AuthenticatedBootstrapCannotAssignDifferentTarget(string targetUserId)
    {
        const string actorUserId = "authenticated-admin";
        var aggregate = new GlobalAdministratorsAggregate();
        SubmitPipelineCommand? dispatchedCommand = null;
        CommandEnvelope? dispatchedEnvelope = null;
        DomainResult? domainResult = null;
        ICommandRouter router = Substitute.For<ICommandRouter>();
        router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                SubmitPipelineCommand submitted = call.ArgAt<SubmitPipelineCommand>(0);
                dispatchedCommand = submitted;
                dispatchedEnvelope = new CommandEnvelope(
                    submitted.MessageId, submitted.Tenant, submitted.Domain, submitted.AggregateId,
                    submitted.CommandType, submitted.Payload, submitted.CorrelationId, null,
                    submitted.UserId, submitted.Extensions);
                domainResult = await aggregate.ProcessAsync(dispatchedEnvelope, currentState: null);
                return new CommandProcessingResult(
                    domainResult.IsSuccess,
                    domainResult.IsRejection ? "Domain rejection: InsufficientPermissionsRejection" : null,
                    submitted.CorrelationId);
            });
        ICommandStatusStore statusStore = Substitute.For<ICommandStatusStore>();
        statusStore.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(
                CommandStatus.Rejected, DateTimeOffset.UtcNow, "global-administrators", 1,
                typeof(InsufficientPermissionsRejection).FullName, null, null));
        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var factory = new TenantGatewayTestHost(
            router, statusStore, Substitute.For<ICommandArchiveStore>(), boundAuthority: authority);
        string token = CreateJwt(actorUserId, claims:
        [
            new Claim("name", targetUserId),
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            new Claim("eventstore:domain", "global-administrators"),
            new Claim("eventstore:permission", "global-administrators:bootstrap"),
        ]);
        using HttpClient client = factory.CreateClient();
        var request = new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(), TenantPlatformScopes.GlobalAdministrators, "global-administrators", "global-administrators",
            nameof(BootstrapGlobalAdmin), JsonSerializer.SerializeToElement(new BootstrapGlobalAdmin(targetUserId)));

        using HttpRequestMessage boundRequest = await authority.CreateRequestAsync(factory.Services, token, request);
        using HttpResponseMessage response = await client.SendAsync(boundRequest);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        dispatchedEnvelope.ShouldNotBeNull().UserId.ShouldBe(actorUserId);
        dispatchedCommand.ShouldNotBeNull().AuthenticatedSubject.ShouldBe(actorUserId);
        dispatchedCommand.Extensions.ShouldNotBeNull()[EventStoreGatewayVerifiedOrigin.ExtensionKey].ShouldBe("tenants");
        dispatchedCommand.Extensions[EventStoreGatewayVerifiedOrigin.ActorExtensionKey].ShouldBe(actorUserId);
        string assertion = boundRequest.Headers.GetValues(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName).Single();
        assertion.ShouldNotBe(token);
        JwtSecurityToken workload = new JwtSecurityTokenHandler().ReadJwtToken(assertion);
        workload.Claims.Single(claim => claim.Type == "azp").Value.ShouldBe("tenants");
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
        workload.Claims.Single(claim => claim.Type == "eventstore:surface").Value.ShouldBe("service");
#else
        // The frozen 3.128.4 issuer predates catalog surfaces; its actual assertion must
        // retain that legacy shape rather than acquire a fabricated service claim.
        workload.Claims.ShouldNotContain(claim => claim.Type == "eventstore:surface");
#endif
        workload.Claims.Single(claim => claim.Type == EventStoreWorkloadAuthenticationDefaults.OperationClaimType)
            .Value.ShouldBe(EventStoreWorkloadOperations.GatewayCommandSubmit);
        (workload.ValidTo - workload.IssuedAt).ShouldBe(TimeSpan.FromSeconds(WorkloadAssertionIssuerOptions.DefaultLifetimeSeconds));
        ProblemDetails details = (await response.Content.ReadFromJsonAsync<ProblemDetails>()).ShouldNotBeNull();
        GetProblemExtension(details, "reasonCode").ShouldBe("insufficient-permissions-rejection");
        domainResult.ShouldNotBeNull().IsRejection.ShouldBeTrue();
        domainResult.Events.Count.ShouldBe(1);
        domainResult.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>().ActorUserId.ShouldBe(actorUserId);
        domainResult.Events.ShouldNotContain(static e => e.GetType() == typeof(GlobalAdministratorSet));
    }

    private static HttpClient CreateJwtClient(TenantGatewayTestHost factory, string permission = "tenants:update")
        => CreateClientWithBearer(factory, CreateJwt("admin-user", claims:
        [
            new Claim("eventstore:tenant", "tenant-a"),
            new Claim("eventstore:permission", permission),
        ]));

    private static TenantState CreateRoleBehaviorState() {
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Tenant from /process", DateTimeOffset.UtcNow));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "contributor-user", TenantRole.TenantContributor));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));
        state.Apply(new TenantConfigurationSet("acme", "feature.enabled", "true"));
        return state;
    }

    private static TenantState CreateRoleBehaviorStateWithConfigurationCount(int keyCount) {
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Tenant from /process", DateTimeOffset.UtcNow));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "contributor-user", TenantRole.TenantContributor));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));

        for (int i = 0; i < keyCount; i++) {
            state.Apply(new TenantConfigurationSet("acme", $"feature.{i:D3}", $"value-{i}"));
        }

        return state;
    }

    private static DomainServiceRequest CreateProcessRequest(
        string commandType,
        byte[] payload,
        TenantState? state,
        string userId,
        string aggregateId = "acme",
        Dictionary<string, string>? extensions = null)
        => new(
            new CommandEnvelope(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "system",
                "tenants",
                aggregateId,
                commandType,
                payload,
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                null,
                userId,
                extensions),
            state);

    private static async Task AssertInvalidAuthorityAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        ProblemDetails details = (await response.Content.ReadFromJsonAsync<ProblemDetails>()).ShouldNotBeNull();
        details.Status.ShouldBe(401);
        details.Type.ShouldBe(ProblemTypeUris.AuthenticationRequired);
        GetProblemExtension(details, GatewayProblemDetailsExtensions.ReasonCode).ShouldBe("authentication_required");
    }

    private static async Task<HttpResponseMessage> PostCommandAsync(HttpClient client, DomainServiceRequest request)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/process") { Content = JsonContent.Create(request) };
        if (CommandActorAuthorityBinding.HasGlobalAdminAssertion(request.Command))
        {
            message.Headers.Add(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName,
                CreateWorkloadAssertion(command: request.Command));
        }
        return await client.SendAsync(message);
    }

    private static async Task<DomainServiceWireResult> PostProcessAsync(HttpClient client, DomainServiceRequest request) {
        HttpResponseMessage response = await PostCommandAsync(client, request);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadDomainResultAsync(response);
    }

    private static async Task<DomainServiceWireResult> ReadDomainResultAsync(HttpResponseMessage response) {
        DomainServiceWireResult? result = await response.Content.ReadFromJsonAsync<DomainServiceWireResult>();
        return result.ShouldNotBeNull();
    }

    private static TEvent DeserializeEvent<TEvent>(DomainServiceWireResult result)
        where TEvent : class {
        result.Events.Count.ShouldBe(1);
        TEvent? payload = JsonSerializer.Deserialize<TEvent>(result.Events[0].Payload);
        return payload.ShouldNotBeNull();
    }

    private static IEnumerable<string> SensitiveProblemDetailsLeakMarkers() {
        yield return "sensitive-tenant-999";
        yield return "sensitive-user-999";
        yield return "secret-token-123";
        yield return "Bearer";
        yield return "System.InvalidOperationException";
        yield return "/home/administrator";
        yield return "Acme Corp";
        yield return "Updated tenant metadata";
    }

    private static string? GetProblemExtension(ProblemDetails details, string key)
        => details.Extensions.TryGetValue(key, out object? value) ? value?.ToString() : null;

    private static HttpClient CreateClientWithBearer(TenantGatewayTestHost factory, string token) {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static string CreateJwt(
        string userId,
        string? issuer = null,
        string? audience = null,
        string? signingKey = null,
        DateTime? expires = null,
        IEnumerable<Claim>? claims = null) {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey ?? JwtSigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var tokenClaims = new List<Claim> { new("sub", userId), new("eventstore:surface", "ui") };
        if (claims is null) {
            tokenClaims.Add(new Claim("eventstore:tenant", "tenant-a"));
            tokenClaims.Add(new Claim("eventstore:permission", "tenants:update"));
        }
        else {
            tokenClaims.AddRange(claims);
        }

        var token = new JwtSecurityToken(
            issuer: issuer ?? JwtIssuer,
            audience: audience ?? JwtAudience,
            claims: tokenClaims,
            expires: expires ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Companion to CreateJwt — produces a token WITHOUT a `sub` claim so tests can pin the
    // contract "name is not promoted to trusted subject in the absence of sub". Kept separate
    // from CreateJwt so the default `sub`-included path stays single-purpose.
    private static string CreateJwtWithoutSub(IEnumerable<Claim>? claims = null) {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var tokenClaims = new List<Claim> { new("eventstore:surface", "ui") };
        if (claims is not null) {
            tokenClaims.AddRange(claims);
        }

        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: tokenClaims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateBootstrapRequest(string tenant = TenantPlatformScopes.GlobalAdministrators) {
        JsonElement payload = JsonSerializer.SerializeToElement(new BootstrapGlobalAdmin("admin-1"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            tenant,
            "global-administrators",
            "global-administrators",
            nameof(BootstrapGlobalAdmin),
            payload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateCreateTenantRequest(
        Dictionary<string, string>? extensions = null) {
        JsonElement payload = JsonSerializer.SerializeToElement(new CreateTenant("acme", "Acme Corp", "Tenant from command API"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(CreateTenant),
            payload,
            Extensions: extensions);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateAddUserToTenantRequest(
        JsonElement? payload = null) {
        JsonElement commandPayload = payload
            ?? JsonSerializer.SerializeToElement(new AddUserToTenant("acme", "alice", TenantRole.TenantContributor));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(AddUserToTenant),
            commandPayload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateSetGlobalAdministratorRequest(
        JsonElement? payload = null) {
        JsonElement commandPayload = payload
            ?? JsonSerializer.SerializeToElement(new SetGlobalAdministrator("target-user.literal-01"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.GlobalAdministrators,
            "global-administrators",
            "global-administrators",
            nameof(SetGlobalAdministrator),
            commandPayload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateRemoveGlobalAdministratorRequest(
        JsonElement? payload = null) {
        JsonElement commandPayload = payload
            ?? JsonSerializer.SerializeToElement(new RemoveGlobalAdministrator("target-user.literal-01"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.GlobalAdministrators,
            "global-administrators",
            "global-administrators",
            nameof(RemoveGlobalAdministrator),
            commandPayload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateRemoveUserFromTenantRequest() {
        JsonElement payload = JsonSerializer.SerializeToElement(new RemoveUserFromTenant("acme", "alice"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(RemoveUserFromTenant),
            payload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateChangeUserRoleRequest() {
        JsonElement payload = JsonSerializer.SerializeToElement(new ChangeUserRole("acme", "alice", TenantRole.TenantOwner));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(ChangeUserRole),
            payload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateSetTenantConfigurationRequest(
        JsonElement? payload = null) {
        JsonElement commandPayload = payload
            ?? JsonSerializer.SerializeToElement(new SetTenantConfiguration("acme", "billing.plan", "enterprise"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(SetTenantConfiguration),
            commandPayload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateUpdateTenantRequest(
        Dictionary<string, string>? extensions = null) {
        JsonElement payload = JsonSerializer.SerializeToElement(new UpdateTenant("acme", "Acme Updated", "Updated tenant metadata"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(UpdateTenant),
            payload,
            Extensions: extensions);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateDisableTenantRequest() {
        JsonElement payload = JsonSerializer.SerializeToElement(new DisableTenant("acme"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(DisableTenant),
            payload);
    }

    private static Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest CreateEnableTenantRequest() {
        JsonElement payload = JsonSerializer.SerializeToElement(new EnableTenant("acme"));
        return new Hexalith.EventStore.Contracts.Commands.SubmitCommandRequest(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            TenantPlatformScopes.Tenants,
            "tenants",
            "acme",
            nameof(EnableTenant),
            payload);
    }

    private const string WorkloadAudience = "tenants";
    private const string WorkloadChannelToken = "tenants-command-api-channel";
    private static readonly string[] VerifiedGlobalAdministrators = ["test-user", "external-global-admin"];

    private static string CreateWorkloadAssertion(
        string audience = WorkloadAudience,
        string[]? operations = null,
        string issuer = JwtIssuer,
        string caller = "eventstore",
        string signingKey = JwtSigningKey,
        DateTime? issuedAt = null,
        CommandEnvelope? command = null)
    {
        DateTime now = issuedAt ?? DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(4),
            Claims = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["eventstore:surface"] = "service",
                [EventStoreWorkloadAuthenticationDefaults.CallerClaimType] = caller,
                [EventStoreWorkloadAuthenticationDefaults.OperationClaimType] = operations ?? new[]
                {
                    EventStoreWorkloadOperations.DomainServiceProcess,
                    EventStoreWorkloadOperations.DomainServiceReplayState,
                    EventStoreWorkloadOperations.DomainServiceQuery,
                    EventStoreWorkloadOperations.DomainServiceProject,
                    EventStoreWorkloadOperations.DomainServiceMetadata,
                },
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256),
        };
        if (command is not null)
        {
            foreach (var binding in CommandActorAuthorityBinding.Bind(command))
            {
                descriptor.Claims.Add(binding.Key, binding.Value);
            }
        }
        return new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().CreateToken(descriptor);
    }

    private static Dictionary<string, string> GlobalAdminExtensions()
        => new(StringComparer.OrdinalIgnoreCase) { [GlobalAdminExtensionKey] = "true" };

    // P15: default is `false` so any new tenant-claim-sensitive test that omits the flag exercises
    // the real JwtBearer + EventStoreClaimsTransformation pipeline. Existing tests that depend on
    // the hard-coded `eventstore:tenant=system` TestAuthHandler principal must pass
    // `useTestAuthentication: true` explicitly.
    private sealed class CommandApiWebApplicationFactory(
        ICommandRouter? router = null,
        ICommandStatusStore? statusStore = null,
        ICommandArchiveStore? archiveStore = null,
        bool useTestAuthentication = false,
        bool presentWorkloadAssertion = true,
        bool useLegacyStatusAdapter = true,
        IReadModelStore? projectionStore = null,
        MutableGlobalAdministratorSource? administratorSource = null) : WebApplicationFactory<TenantBootstrapOptions> {
        private readonly CommittedRouteCatalogSnapshot _catalog = TenantOwnerCatalogTestAuthority.CreateSnapshot(WorkloadAudience);
        /// <summary>Gets the isolated store so read-only projection contracts can verify its persisted end state.</summary>
        public InMemoryReadModelStore ReadModelStore { get; } = new();

        /// <summary>
        /// EventStore Story 5.5: the domain-service routes accept only EventStore's app-channel token plus a
        /// short-lived workload assertion. The test client presents both, as the EventStore outbound handler does.
        /// </summary>
        protected override void ConfigureClient(HttpClient client) {
            ArgumentNullException.ThrowIfNull(client);
            base.ConfigureClient(client);
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
            client.DefaultRequestHeaders.Add(RouteCatalogInvocationHandler.RootHeader, _catalog.RootDigest);
            client.DefaultRequestHeaders.Add(RouteCatalogInvocationHandler.EpochHeader, _catalog.Epoch.ToString(System.Globalization.CultureInfo.InvariantCulture));
#endif
            if (presentWorkloadAssertion) {
                client.DefaultRequestHeaders.Add(DaprAppChannelToken.HeaderName, WorkloadChannelToken);
                client.DefaultRequestHeaders.Add(
                    EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName,
                    CreateWorkloadAssertion());
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
            .UseSetting("EventStore:DomainService:AppId", WorkloadAudience)
            .UseSetting(DaprAppChannelToken.ConfigurationKey, WorkloadChannelToken)
            .ConfigureServices(services => {
            services.RemoveAll<IRouteCatalogAuthority>();
            services.AddSingleton(TenantOwnerCatalogTestAuthority.Create(_catalog));
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
            // This isolated receiver has the same explicit target as the compiled owner bindings.
            // Activation and attestation are supplied by the isolated SDK authority above.
            services.Configure<RouteCatalogHostOptions>(options => options.Identity = new RouteCatalogHostIdentity(
                WorkloadAudience, WorkloadAudience, _catalog.RootDigest, _catalog.RootDigest, _catalog.RootDigest));
#endif
            // Projection membership is independently seeded from the native source used by administrator verification.
            InMemoryReadModelStore store = ReadModelStore;
            store.SeedRaw(
                "statestore",
                "projection:global-administrators:singleton",
                new GlobalAdministratorReadModel {
                    Administrators = new HashSet<string>(VerifiedGlobalAdministrators, StringComparer.Ordinal),
                });
            _ = services.RemoveAll<IReadModelStore>();
            _ = services.AddSingleton<IReadModelStore>(projectionStore ?? store);
            var source = administratorSource ?? new MutableGlobalAdministratorSource(VerifiedGlobalAdministrators);
            services.RemoveAllKeyed<IAuthoritativeEventStreamReader>("native-tenant-source");
            services.AddKeyedSingleton<IAuthoritativeEventStreamReader>("native-tenant-source", source);
            services.RemoveAll<INativeSourceMetadataReader>();
            services.AddSingleton<INativeSourceMetadataReader>(source);


            if (useTestAuthentication) {
                _ = services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            }

            if (router is not null) {
                _ = services.RemoveAll<ICommandRouter>();
                _ = services.AddSingleton(router);
            }

            if (statusStore is not null) {
                _ = services.RemoveAll<ICommandStatusStore>();
                _ = services.AddSingleton<ICommandStatusStore>(
                    useLegacyStatusAdapter ? new MessageIdentifyingCommandStatusStore(statusStore) : statusStore);
            }

            if (archiveStore is not null) {
                _ = services.RemoveAll<ICommandArchiveStore>();
                _ = services.AddSingleton(archiveStore);
            }
        });
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder) {
        public const string SchemeName = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() {
            var identity = new ClaimsIdentity(
            [
                new Claim("sub", "test-user"),
                new Claim("eventstore:surface", "ui"),
                new Claim("eventstore:tenant", "system"),
            ],
            SchemeName);

            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
