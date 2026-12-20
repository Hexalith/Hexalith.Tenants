using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;

using Dapr.Actors;
using Dapr.Actors.Client;

using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Events;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.IntegrationTests.Fixtures;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using SubmitPipelineCommand = Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommand;

using NSubstitute;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

public partial class CommandApiRuntimeIntegrationTests
{
    /// <summary>Refuses forged internal authority before protected routing or persistence can run.</summary>
    [Theory]
    [InlineData("api-caller", HttpStatusCode.Unauthorized)]
    [InlineData("read-assertion", HttpStatusCode.Forbidden)]
    [InlineData("wrong-verb", HttpStatusCode.Forbidden)]
    [InlineData("tampered-command", HttpStatusCode.Forbidden)]
    [InlineData("proof", HttpStatusCode.Forbidden)]
    [InlineData("tampered-principal", HttpStatusCode.Forbidden)]
    [InlineData("missing-proof", HttpStatusCode.Forbidden)]
    [InlineData("caller", HttpStatusCode.Unauthorized)]
    [InlineData("untrusted-caller", HttpStatusCode.Unauthorized)]
    [InlineData("domain", HttpStatusCode.Forbidden)]
    [InlineData("missing-channel", HttpStatusCode.Unauthorized)]
    [InlineData("wrong-channel", HttpStatusCode.Unauthorized)]
    [InlineData("missing-assertion", HttpStatusCode.Unauthorized)]
    public async Task BoundBootstrapRefusesForgedAuthorityBeforeEffects(string scenario, HttpStatusCode expectedStatus)
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        ICommandStatusStore status = Substitute.For<ICommandStatusStore>();
        ICommandArchiveStore archive = Substitute.For<ICommandArchiveStore>();
        using var authority = new TenantGatewayBoundWorkloadAuthority(scenario switch
        {
            "api-caller" => "tenants-api",
            "untrusted-caller" => "forged",
            _ => "tenants",
        });
        await using var host = new TenantGatewayTestHost(router, status, archive, boundAuthority: authority);
        using HttpClient client = host.CreateClient();
        SubmitCommandRequest command = CreateBootstrapRequest(TenantPlatformScopes.GlobalAdministrators) with
        {
            Domain = scenario == "domain" ? "tenants" : "global-administrators",
        };
        using HttpRequestMessage request = await authority.CreateRequestAsync(host.Services, CreateJwt("admin-1", claims:
        [
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            new Claim("eventstore:permission", "global-administrators:bootstrap"),
        ]), command, scenario == "read-assertion"
            ? EventStoreWorkloadOperations.GatewayStreamRead : EventStoreWorkloadOperations.GatewayCommandSubmit);
        if (scenario == "wrong-verb") request.Method = HttpMethod.Put;
        if (scenario == "tampered-command")
        {
            request.Content?.Dispose();
            request.Content = JsonContent.Create(new BoundWorkloadCommandRequest(
                command with { AggregateId = "different" }, "admin-1"));
        }

        string? header = scenario switch
        {
            "proof" or "missing-proof" => BoundWorkloadCommandProof.HeaderName,
            "caller" => EventStoreWorkloadAuthenticationDefaults.DaprCallerHeaderName,
            "missing-channel" or "wrong-channel" => DaprAppChannelToken.HeaderName,
            "missing-assertion" => EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName,
            _ => null,
        };
        if (header is not null)
        {
            request.Headers.Remove(header);
            if (scenario is "proof" or "caller" or "wrong-channel") request.Headers.Add(header, "forged");
        }

        if (scenario == "tampered-principal")
        {
            request.Content?.Dispose();
            request.Content = JsonContent.Create(new BoundWorkloadCommandRequest(command, "forged-admin"));
        }

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(expectedStatus);
        router.ReceivedCalls().ShouldBeEmpty();
        status.ReceivedCalls().ShouldBeEmpty();
        archive.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>Exercises the actual signed source reader against the separately configured Gateway policy.</summary>
    [Theory]
    [InlineData("tenants")]
    [InlineData("global-administrators")]
    public async Task BoundBootstrapPreservesNativeOwnerReads(string domain)
    {
        var identity = domain == "tenants" ? TenantIdentity.ForTenant("fixture") : TenantIdentity.ForGlobalAdministrators();
        NativeSourceProof seed = NativeSourceProofCodec.CreateSeed(identity, "01ARZ3NDEKTSV4RRFFQ69G5FAV");
        var proof = new SourceProof(seed.CodecVersion, seed.TenantId, seed.Domain, seed.AggregateId, seed.SourceIncarnation,
            seed.HeadSequence, seed.HeadMessageId, seed.CumulativeDigest, seed.RetainedFloor, seed.Erased);
        IAggregateActor actor = Substitute.For<IAggregateActor>();
        actor.InspectSourceProofAsync().Returns(new SourceProofInspection(SourceProofInspectionStatus.Available, true, 0, false, proof));
        IActorProxyFactory proxies = Substitute.For<IActorProxyFactory>();
        proxies.CreateActorProxy<IAggregateActor>(new ActorId(identity.ActorId), "AggregateActor", Arg.Any<ActorProxyOptions?>())
            .Returns(actor);
        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var host = new TenantGatewayTestHost(boundAuthority: authority, actorProxyFactory: proxies);
        using HttpClient client = host.CreateClient();
        authority.SetChannelHeaders(client);
        using IServiceScope scope = host.Services.CreateScope();
        IConfiguration configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        configuration["Authentication:BoundCommand:AllowedDomains:tenants"].ShouldBe("global-administrators");
        configuration["Authentication:BoundStreamRead:AllowedDomains:tenants"].ShouldBe("tenants,global-administrators");
        var reader = new TenantOwnerSourceGateway(client, scope.ServiceProvider.GetRequiredService<IWorkloadAssertionIssuer>(),
            configuration, TimeProvider.System);

        StreamReadPage page = await reader.ReadStreamAsync(new StreamReadRequest("system", domain, identity.AggregateId,
            ToSequence: 0, PageSize: 1) { RequireNativeProof = true }, TestContext.Current.CancellationToken);

        page.Metadata.NativeProof.ShouldBe(seed);
        await actor.Received(2).InspectSourceProofAsync();
    }

    /// <summary>A valid stream proof for an unenrolled domain must stop before any actor access.</summary>
    [Fact]
    public async Task BoundBootstrapRefusesOtherSignedReadDomains()
    {
        IActorProxyFactory proxies = Substitute.For<IActorProxyFactory>();
        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var host = new TenantGatewayTestHost(boundAuthority: authority, actorProxyFactory: proxies);
        using HttpClient client = host.CreateClient();
        authority.SetChannelHeaders(client);
        using IServiceScope scope = host.Services.CreateScope();
        var read = new StreamReadRequest("fixture", "other", "example", ToSequence: 0, PageSize: 1) { RequireNativeProof = true };
        string assertion = (await scope.ServiceProvider.GetRequiredService<IWorkloadAssertionIssuer>()
            .IssueAsync(new WorkloadAssertionRequest("eventstore", EventStoreWorkloadOperations.GatewayStreamRead))).ShouldNotBeNull();
        string key = scope.ServiceProvider.GetRequiredService<IConfiguration>()["Authentication:BoundStreamRead:PrivateKey"]!;
        client.DefaultRequestHeaders.Add(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, assertion);
        client.DefaultRequestHeaders.Add(BoundStreamReadProof.HeaderName,
            BoundStreamReadProof.Issue(read, "tenants", key, DateTimeOffset.UtcNow));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/streams/read/workload", read);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        proxies.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>Invalid human signatures and name-only identities cannot produce represented-subject proofs.</summary>
    [Theory]
    [InlineData("signature")]
    [InlineData("name-only")]
    public async Task BoundBootstrapRequiresCryptographicallyValidatedHumanSubject(string scenario)
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var host = new TenantGatewayTestHost(router, boundAuthority: authority);
        using HttpClient client = host.CreateClient();
        string token = scenario == "signature"
            ? CreateJwt("admin-1", signingKey: "a-different-signing-key-minimum-32-characters")
            : CreateJwtWithoutSub([new Claim("name", "admin-1")]);

        await Should.ThrowAsync<InvalidOperationException>(() => authority.CreateRequestAsync(host.Services, token,
            CreateBootstrapRequest(TenantPlatformScopes.GlobalAdministrators) with { Domain = "global-administrators" }));

        router.ReceivedCalls().ShouldBeEmpty();
    }
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
    /// <summary>Refuses internal bootstrap through the public route even for an otherwise authorized human administrator.</summary>
    [Fact]
    public async Task BoundBootstrapPublicHumanCannotInvokeInternalOperation()
    {
        ICommandRouter router = Substitute.For<ICommandRouter>();
        ICommandStatusStore status = Substitute.For<ICommandStatusStore>();
        ICommandArchiveStore archive = Substitute.For<ICommandArchiveStore>();
        await using var host = new TenantGatewayTestHost(router, status, archive);
        string token = CreateJwt("admin-1", claims:
        [
            new Claim("eventstore:domain", "global-administrators"),
            new Claim("eventstore:permission", "global-administrators:bootstrap"),
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
        ]);
        using HttpClient client = CreateClientWithBearer(host, token);
        SubmitCommandRequest command = CreateBootstrapRequest(TenantPlatformScopes.GlobalAdministrators) with { Domain = "global-administrators" };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", command);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        router.ReceivedCalls().ShouldBeEmpty();
        status.ReceivedCalls().ShouldBeEmpty();
        archive.ReceivedCalls().ShouldBeEmpty();
    }
#endif

    /// <summary>Exercises the creator, Gateway, signed processing callback and real empty-state aggregate.</summary>
    [Fact]
    public async Task BoundBootstrapCreatorAndGatewayAcceptMatchingValidatedAdministrator()
    {
        const string actorUserId = "admin-1";
        await using var domain = new CommandApiWebApplicationFactory();
        using HttpClient callback = domain.CreateClient();
        SubmitPipelineCommand? dispatchedCommand = null;
        DomainServiceWireResult? domainResult = null;
        ICommandRouter router = Substitute.For<ICommandRouter>();
        router.RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                SubmitPipelineCommand submitted = call.ArgAt<SubmitPipelineCommand>(0);
                dispatchedCommand = submitted;
                var envelope = new CommandEnvelope(submitted.MessageId, submitted.Tenant, submitted.Domain,
                    submitted.AggregateId, submitted.CommandType, submitted.Payload, submitted.CorrelationId,
                    null, submitted.UserId, submitted.Extensions);
                domainResult = await PostProcessAsync(callback, new DomainServiceRequest(envelope, null));
                return new CommandProcessingResult(!domainResult.IsRejection, null, submitted.CorrelationId);
            });
        ICommandStatusStore status = Substitute.For<ICommandStatusStore>();
        status.ReadStatusAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CommandStatusRecord(CommandStatus.Completed, DateTimeOffset.UtcNow,
                "global-administrators", 1, null, null, null));
        using var authority = new TenantGatewayBoundWorkloadAuthority();
        await using var host = new TenantGatewayTestHost(router, status,
            Substitute.For<ICommandArchiveStore>(), boundAuthority: authority);
        using HttpClient client = host.CreateClient();
        string token = CreateJwt(actorUserId, claims:
        [
            new Claim("name", "untrusted-display-name"),
            new Claim("global_admin", "true", ClaimValueTypes.Boolean),
            new Claim("eventstore:permission", "global-administrators:bootstrap"),
        ]);
        SubmitCommandRequest command = CreateBootstrapRequest(TenantPlatformScopes.GlobalAdministrators) with { Domain = "global-administrators" };
        using HttpRequestMessage request = (await authority.CreateProductionBootstrapRequestAsync(host.Services,
            token, command, actorUserId, TestContext.Current.CancellationToken)).ShouldNotBeNull();

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        dispatchedCommand.ShouldNotBeNull().UserId.ShouldBe(actorUserId);
        dispatchedCommand.AuthenticatedSubject.ShouldBe(actorUserId);
        dispatchedCommand.IsGlobalAdmin.ShouldBeTrue();
        dispatchedCommand.Extensions.ShouldNotBeNull()[EventStoreGatewayVerifiedOrigin.ExtensionKey].ShouldBe("tenants");
        dispatchedCommand.Extensions[EventStoreGatewayVerifiedOrigin.ActorExtensionKey].ShouldBe(actorUserId);
        await router.Received(1).RouteCommandAsync(Arg.Any<SubmitPipelineCommand>(), Arg.Any<CancellationToken>());
        domainResult.ShouldNotBeNull().IsRejection.ShouldBeFalse();
        domainResult.Events.ShouldHaveSingleItem().EventTypeName.ShouldEndWith(nameof(GlobalAdministratorSet));
        GlobalAdministratorSet created = DeserializeEvent<GlobalAdministratorSet>(domainResult);
        created.TenantId.ShouldBe("system");
        created.UserId.ShouldBe(actorUserId);
        created.ActorUserId.ShouldBe(actorUserId);
    }

}
