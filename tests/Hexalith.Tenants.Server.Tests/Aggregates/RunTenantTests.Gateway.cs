#if HEXALITH_RUN_TENANT_ADMISSION
using System.Security.Claims;
using System.Text.Json;

using Dapr.Actors;
using Dapr.Actors.Client;
using Dapr.Actors.Runtime;

using Hexalith.EventStore.Authorization;
using Hexalith.EventStore.Client.Routing;
using Hexalith.EventStore.Configuration;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Rest;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Routing;
using Hexalith.EventStore.Controllers;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Extensions;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Configuration;
using Hexalith.EventStore.Server.Events;
using Hexalith.EventStore.Server.Pipeline.Commands;
using Hexalith.EventStore.Server.Pipeline.Queries;
using Hexalith.EventStore.Server.Queries;
using Hexalith.EventStore.Server.Routing;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.ServiceDefaults.Routing;
using Hexalith.EventStore.Validation;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Contracts.Routing;
using Hexalith.Tenants.Server.Routing;

#if TENANTS_EVENTSTORE_REQUEST_PIPELINE
using Hexalith.EventStore.Server.Pipeline;
#else
using MediatR;
#endif

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

using Xunit;

namespace Hexalith.Tenants.Server.Tests.Aggregates;

public sealed partial class RunTenantTests
{
    private const string Issuer = "https://example.test/realms/hexalith-staging";
    private const string Group = "hexalith-synthetic-admission";

    // Source-only component test. Actor storage, delivery and the authenticated realm feed are in memory.
    [Fact]
    public async Task GatewayAndOwnerAgreeOnDirectFlowAndRevocation()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var actors = Substitute.For<IActorProxyFactory>();
        var aggregate = Substitute.For<IAggregateActor>();
        actors.CreateActorProxy<IAggregateActor>(Arg.Is<ActorId>(id => id.GetId() == "system:tenants:" + Target),
            "AggregateActor", Arg.Any<ActorProxyOptions?>()).Returns(aggregate);
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Staging");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EventStore:RealmAdmission:Issuer"] = Issuer,
            ["EventStore:RealmAdmission:syntheticTenantId"] = "fixed",
            ["EventStore:RealmAdmission:MaximumAgeSeconds"] = "60",
            ["EventStore:RealmAdmission:platform.realmContractVersion"] = "hexalith.realm-contract.v1",
            ["EventStore:RealmAdmission:platform.stagingTenantLifecycle"] = "true",
            ["EventStore:RealmAdmission:Flow"] = "tenant-run-lifecycle",
            ["EventStore:RealmAdmission:Surface"] = "tenant-api",
            ["EventStore:RealmAdmission:RunId"] = "check1",
            ["EventStore:RealmAdmission:Operations"] = "create-run-tenant,get-tenant,disable-run-tenant",
        }).Build();
        using var services = new ServiceCollection().AddEventStore()
            .AddSingleton<IConfiguration>(config).AddSingleton(environment).AddSingleton(actors).BuildServiceProvider();
        var grants = services.GetRequiredService<RealmAdmissionProjection>();
        grants.Rebuild(1, DateTimeOffset.UtcNow, [(Actor, Group), ("other", Group)]);
        var catalog = await CatalogAsync(token);
#if TENANTS_EVENTSTORE_REQUEST_PIPELINE
        var mediator = Substitute.For<IRequestDispatcher>();
        SubmitCommand? dispatched = null;
        mediator.SendAsync(Arg.Any<SubmitCommand>(), token).Returns(call =>
        {
            dispatched = call.Arg<SubmitCommand>();
            return new SubmitCommandResult(dispatched.CorrelationId);
        });
        mediator.SendAsync(Arg.Any<SubmitQuery>(), token).Returns(async call =>
#else
        var mediator = Substitute.For<IMediator>();
        SubmitCommand? dispatched = null;
        mediator.Send(Arg.Any<SubmitCommand>(), token).Returns(call =>
        {
            dispatched = call.Arg<SubmitCommand>();
            return new SubmitCommandResult(dispatched.CorrelationId);
        });
        mediator.Send(Arg.Any<SubmitQuery>(), token).Returns(async call =>
#endif
        {
            var query = call.Arg<SubmitQuery>();
            query.IsGlobalAdmin.ShouldBeFalse();
            var result = await ReadAsync(query.UserId);
            result.Success.ShouldBeTrue();
            return new SubmitQueryResult(query.CorrelationId, JsonSerializer.Deserialize<JsonElement>(result.PayloadBytes!));
        });
        async Task<ControllerContext> ContextAsync(string actor)
        {
            var identity = new ClaimsIdentity([
                new Claim("sub", actor), new Claim("iss", Issuer), new Claim("aud", "hexalith-eventstore"),
                new Claim("azp", "synthetic-service"), new Claim("eventstore:surface", "service"),
                new Claim("eventstore:synthetic", "true"), new Claim("eventstore:tenant", "fixed"),
                new Claim("eventstore:permission", "tenants:create-run"), new Claim("eventstore:permission", "get-tenant"),
                new Claim("eventstore:permission", "tenants:cleanup-run")], "Bearer");
            var http = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(identity) };
            var context = new TokenValidatedContext(http, new AuthenticationScheme("Bearer", "Bearer", typeof(JwtBearerHandler)), new JwtBearerOptions())
            {
                Principal = http.User,
                SecurityToken = new JsonWebToken(new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor { Subject = identity })),
            };
            await HumanClaimsNormalization.OnHumanTokenValidatedAsync(context);
            context.Result?.Failure.ShouldBeNull();
            return new ControllerContext { HttpContext = http };
        }
        var commands = new CommandsController(mediator, new ExtensionMetadataSanitizer(Options.Create(new ExtensionMetadataOptions())),
            NullLogger<CommandsController>.Instance, catalogAuthority: catalog) { ControllerContext = await ContextAsync(Actor) };
        var queries = new QueriesController(catalog, mediator, Substitute.For<IETagService>(), new ClaimsTenantValidator(),
            new ClaimsRbacValidator(), NullLogger<QueriesController>.Instance) { ControllerContext = await ContextAsync(Actor) };
        var create = new SubmitCommandRequest("01ARZ3NDEKTSV4RRFFQ69G5FAV", "platform:tenants", "tenants", Target,
            CreateRunTenant.CommandType, JsonSerializer.SerializeToElement(new CreateRunTenant(Target, true), JsonSerializerOptions.Web));
        var read = new SubmitQueryRequest(Target, "tenants", Target, "get-tenant", EntityId: Target);
        var close = create with { MessageId = "01ARZ3NDEKTSV4RRFFQ69G5FAW", CommandType = DisableRunTenant.CommandType,
            Payload = JsonSerializer.SerializeToElement(new DisableRunTenant(Target), JsonSerializerOptions.Web) };

        await VerifyGeneratedHostAsync((await ContextAsync(Actor)).HttpContext, catalog);
        var incomplete = new CommandsController(mediator, new ExtensionMetadataSanitizer(Options.Create(new ExtensionMetadataOptions())),
            NullLogger<CommandsController>.Instance, catalogAuthority: await CatalogAsync(token, includeCleanup: false))
        { ControllerContext = await ContextAsync(Actor) };
        (await incomplete.Submit(create, token)).ShouldBeOfType<ForbidResult>();
        dispatched.ShouldBeNull();
        (await commands.Submit(create, token)).ShouldBeOfType<AcceptedResult>();
        DomainServiceRequest Admitted(IReadOnlyList<DomainServiceWireEvent> events)
        {
            var sent = dispatched.ShouldNotBeNull();
            sent.IsGlobalAdmin.ShouldBeFalse();
            var envelope = sent.ToCommandEnvelope();
            services.GetRequiredService<IRunTenantAdmission>().IsCurrent(envelope).ShouldBeTrue();
            return Request(events) with { Command = envelope };
        }
        var creation = Admitted([]);
        var created = await ProcessAsync(creation);
        created.IsRejection.ShouldBeFalse();
        await ProjectAsync(created.Events);
        var state = Substitute.For<IActorStateManager>();
        AggregateMetadata? metadata = null;
        state.SetStateAsync(creation.Command.AggregateIdentity.MetadataKey, Arg.Do<AggregateMetadata>(v => metadata = v), token)
            .Returns(Task.CompletedTask);
        var persister = new EventPersister(state, NullLogger<EventPersister>.Instance, new NoOpEventPayloadProtectionService());
        var persisted = await persister.PersistEventsAsync(creation.Command.AggregateIdentity, "Tenant", creation.Command,
            DomainResult.Success([JsonSerializer.Deserialize<TenantCreated>(created.Events[0].Payload, JsonSerializerOptions.Web)!,
                JsonSerializer.Deserialize<UserAddedToTenant>(created.Events[1].Payload, JsonSerializerOptions.Web)!]), "v1", token);
        var batch = new SourceNativeReadBatch(new(SourceProofInspectionStatus.Available, true, 2, false,
            metadata.ShouldNotBeNull().SourceProof.ShouldNotBeNull()), null, new([.. persisted.PersistedEnvelopes], 2048));
        aggregate.ReadNativeSourceBatchAsync(1, 2, 2, 262144, false).Returns(batch);
        (await queries.Submit(read, null, token)).ShouldBeOfType<OkObjectResult>();
        queries.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        queries.ControllerContext = await ContextAsync("other");
        commands.ControllerContext = await ContextAsync("other");
        dispatched = null;
        (await queries.Submit(read, null, token)).ShouldBeOfType<ForbidResult>();
        (await commands.Submit(close, token)).ShouldBeOfType<ForbidResult>();
        dispatched.ShouldBeNull();
        (await ReadAsync(Actor)).Success.ShouldBeTrue();

        commands.ControllerContext = await ContextAsync(Actor);
        (await commands.Submit(close, token)).ShouldBeOfType<AcceptedResult>();
        var pending = Admitted(created.Events);
        grants.Apply(2, DateTimeOffset.UtcNow, Actor, Group, false);
        services.GetRequiredService<IRunTenantAdmission>().IsCurrent(pending.Command).ShouldBeFalse();
        (await commands.Submit(close, token)).ShouldBeOfType<ForbidResult>();
        grants.Apply(3, DateTimeOffset.UtcNow, Actor, Group, true);
        services.GetRequiredService<IRunTenantAdmission>().IsCurrent(pending.Command).ShouldBeFalse();
        (await commands.Submit(close, token)).ShouldBeOfType<AcceptedResult>();
        var disabled = await ProcessAsync(Admitted(created.Events));
        disabled.IsRejection.ShouldBeFalse();
        await ProjectAsync([.. created.Events, .. disabled.Events]);
        (await ReadAsync(Actor)).Success.ShouldBeFalse();
    }

    private static async Task VerifyGeneratedHostAsync(HttpContext http, IRouteCatalogAuthority catalog)
    {
        var filter = new GeneratedRouteCatalogFilter(catalog);
        var route = new RouteData();
        route.Values["tenantId"] = Target;
        ActionExecutingContext Action(Type type, string kind, RestTenantSource source) =>
            new(new ActionContext(http, route, new ActionDescriptor
            {
                EndpointMetadata = [new RouteCatalogEndpointAttribute(type, kind) { TenantSource = source }],
            }), [], new Dictionary<string, object?>(), new object());

        var read = Action(typeof(GetTenantQuery), "query", RestTenantSource.Route);
        bool forwarded = false;
        await filter.OnActionExecutionAsync(read, () =>
        {
            http.Items[RouteCatalogGeneratedAction.RunReadTargetKey].ShouldBe(Target);
            forwarded = RouteCatalogGeneratedAction.ValidateTenant(http.Items, typeof(GetTenantQuery), "query", Target);
            return Task.FromResult(new ActionExecutedContext(read, [], read.Controller));
        });
        forwarded.ShouldBeTrue();
        http.Items.ContainsKey(RouteCatalogGeneratedAction.RunReadTargetKey).ShouldBeFalse();
        var roster = Action(typeof(GetTenantUsersQuery), "query", RestTenantSource.Route);
        await filter.OnActionExecutionAsync(roster, () => throw new InvalidOperationException("Unexpected roster dispatch."));
        roster.Result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(403);

        http.Request.Headers["X-Hexalith-Scope"] = "platform:tenants";
        http.Request.ContentType = "application/json";
        using var body = new MemoryStream("""{"tenantId":"run-check1","isSynthetic":false,"IsSynthetic":true}"""u8.ToArray());
        http.Request.Body = body;
        var create = Action(typeof(CreateRunTenant), "command", RestTenantSource.Platform);
        await filter.OnActionExecutionAsync(create, () => throw new InvalidOperationException("Unexpected create dispatch."));
        create.Result.ShouldBeOfType<BadRequestObjectResult>().StatusCode.ShouldBe(400);
    }

    private static async Task<IRouteCatalogAuthority> CatalogAsync(CancellationToken token, bool includeCleanup = true)
    {
        var services = new ServiceCollection();
        foreach (var adapter in TenantIntentAdapters.Create()) services.AddSingleton<IIdempotencyIntentAdapter>(adapter);
        services.AddSingleton(Options.Create(new IdempotencyAdmissionOptions
        {
            Enabled = true, ActiveDigestKeyVersion = "development-v1", DigestKeySource = IdempotencyDigestKeySource.Configuration,
            DigestKeySecretStoreName = "secretstore", DigestKeySecretName = "test-ring", DigestKeySecretGeneration = "development-v1",
            DigestKeys = new(StringComparer.Ordinal) { ["development-v1"] = Convert.ToBase64String(new byte[32]) },
        }));
        services.AddSingleton<IIdempotencyDigestKeyProvider, ConfigurationIdempotencyDigestKeyProvider>();
        using var provider = services.BuildServiceProvider();
        var entries = await RouteCatalogAdmissionObservation.CaptureAsync(provider, "eventstore", token);
        bool Include(string routeId) => includeCleanup || routeId != "tenants-disable-run-tenant";
        var routes = TenantCatalogDeclarations.Routes.Where(r => Include(r.RouteId)).ToArray();
        var operations = TenantCatalogDeclarations.Operations.Where(o => Include(o.RouteId)).ToArray();
        entries = entries.Where(e => Include(e.RouteId)).ToArray();
        foreach (var operation in operations.Where(o => o.RouteId is "tenants-create-run-tenant" or "tenants-disable-run-tenant"))
            operation.Eligibility.ShouldBe("service-only");
        var catalog = VersionedRouteCatalogBuilder.Build(new(1, "Staging", routes, operations,
            routes.Select(route => new RouteCompositionBinding(route.RouteId, "tenants", TenantCatalogDeclarations.ReceiverMethods[route.RouteId],
                route.ContractVersion, false, "*")).ToArray(), entries));
        var snapshot = new CommittedRouteCatalogSnapshot(RouteCatalogCodec.Encode(catalog), RouteCatalogCodec.ComputeRootDigest(catalog), 1);
        var authority = Substitute.For<IRouteCatalogAuthority>();
        authority.AcquireAsync(Arg.Any<CancellationToken>()).Returns(_ => new RouteCatalogDispatchLease(snapshot, () => Task.CompletedTask));
        return authority;
    }
}
#endif
