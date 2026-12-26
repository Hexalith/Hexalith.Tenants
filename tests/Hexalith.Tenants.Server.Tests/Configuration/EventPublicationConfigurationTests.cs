using Hexalith.Tenants.Authorization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Hexalith.EventStore.Client.Discovery;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.DomainService;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Queries.Handlers;
using Hexalith.Tenants.Server.Aggregates;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.Telemetry;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

using YamlDotNet.RepresentationModel;

namespace Hexalith.Tenants.Server.Tests.Configuration;

public class EventPublicationConfigurationTests {
    private const string EventTopic = "tenants.events";
    private const string DeadLetterTopic = "deadletter.tenants.events";

    [Fact]
    public void Appsettings_ConfiguresSharedTenantEventTopicForGlobalAdministratorsDomain() {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        configuration["EventStore:Publisher:PubSubName"].ShouldBe("pubsub");
        configuration["EventStore:Publisher:TopicOverrides:global-administrators"].ShouldBe(EventTopic);
    }

    [Fact]
    public void Appsettings_ConfiguresTenantDomainServicesToUseTenantsProcessMethod() {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        configuration["EventStore:DomainServices:Registrations:system|tenants|v1:AppId"].ShouldBe("tenants");
        configuration["EventStore:DomainServices:Registrations:system|tenants|v1:MethodName"].ShouldBe("process");
        configuration["EventStore:DomainServices:Registrations:system|global-administrators|v1:AppId"].ShouldBe("tenants");
        configuration["EventStore:DomainServices:Registrations:system|global-administrators|v1:MethodName"].ShouldBe("process");
    }

    [Fact]
    public void AppHost_DaprTopology_UsesPlatformDomainModuleExtensionAndStableResourceNames() {
        // The AppHost composes the platform Aspire helpers instead of hand-rolling per-domain wiring:
        // AddHexalithEventStorePlatformProjects + AddHexalithEventStore wire the shared EventStore topology;
        // AddHexalithTenantsServer (Hexalith.Tenants.Aspire) adds the Tenants service runtime (server + sidecar);
        // and AddHexalithMemoriesSearchIndexServer (Hexalith.Memories.Aspire) embeds the search-index server.
        // Gateway-side domain-service registrations stay in the AppHost (composition).
        string program = File.ReadAllText(RepositoryPath("src", "Hexalith.Tenants.AppHost", "Program.cs"));
        string normalizedProgram = program.Replace("\r\n", "\n", StringComparison.Ordinal);

        // Reusable platform/topology wiring comes from the platform Aspire extensions, not hand-rolled code.
        program.ShouldContain("AddHexalithEventStorePlatformProjects(");
        program.ShouldContain("AddHexalithEventStore(");
        program.ShouldContain("AddHexalithEventStoreSecurity(");
        program.ShouldContain("builder.AddHexalithTenantsServer(");
        program.ShouldContain("builder.AddHexalithMemoriesSearchIndexServer(");
        program.ShouldNotContain("AddKeycloak(\"keycloak\"");

        // The Tenants service runtime (server project + DAPR sidecar) is provided by the reusable helper.
        string tenantsAspire = File.ReadAllText(RepositoryPath("src", "Hexalith.Tenants.Aspire", "HexalithTenantsServerExtensions.cs"));
        tenantsAspire.ShouldContain("AddProject<TenantsServerProjectMetadata>(appId)");
        tenantsAspire.ShouldContain(".AddEventStoreDomainModule(");

        // The optional sample subscriber stays composed inline for ordinary AppHost runs.
        program.ShouldContain("IResourceBuilder<ProjectResource>? sample = null;");
        program.ShouldContain("sample = builder.AddProject<HexalithTenantsSample>(\"sample\")");
        program.ShouldContain(".AddEventStoreDomainModule(eventStoreResources, \"sample\"");
        normalizedProgram.ShouldContain("if (sample is not null) _ = sample.WithJwtBearerSecurity(security).WithSecurityDependency(security);");
        normalizedProgram.ShouldContain("    _ = eventStore.WithJwtBearerSecurity(security);");
        normalizedProgram.ShouldContain(".WithOpenIdConnectSecurity(");

        // The generated external Tenants API is a separate AppHost resource.
        program.ShouldContain("IResourceBuilder<ProjectResource> tenantsApi = builder.AddProject<HexalithTenantsApi>(\"tenants-api\")");
        program.ShouldContain("AppId = \"tenants-api\"");
        normalizedProgram.ShouldContain("    _ = tenantsApi.WithEventStoreClientCredentials(security);");

        // The approved read transport uses the UI's Dapr endpoint and the API receiver's GET-only
        // policy. A direct Tenants base address is no longer the AppHost transport binding.
        // Require the sidecar, receiver config and dependency on the UI resource itself.
        int tenantsUiStart = normalizedProgram.IndexOf(
            "IResourceBuilder<ProjectResource> tenantsUI = builder.AddProject<HexalithTenantsUI>(\"tenants-ui\")",
            StringComparison.Ordinal);
        tenantsUiStart.ShouldBeGreaterThan(-1, "the tenants-ui resource declaration must be present");
        int tenantsUiEnd = normalizedProgram.IndexOf("\n\n", tenantsUiStart, StringComparison.Ordinal);
        string tenantsUiBlock = tenantsUiEnd < 0
            ? normalizedProgram[tenantsUiStart..]
            : normalizedProgram[tenantsUiStart..tenantsUiEnd];
        tenantsUiBlock.ShouldContain(".WithReference(tenantsApi)");
        tenantsUiBlock.ShouldContain(".WithDaprSidecar(");
        tenantsUiBlock.ShouldContain("AppId = \"tenants-ui\"");
        tenantsUiBlock.ShouldContain("AppProtocol = \"https\"");
        tenantsUiBlock.ShouldContain("Config = tenantsUiAccessControlConfigPath");
        tenantsUiBlock.ShouldNotContain("Tenants__BaseAddress");

        string uiComposition = File.ReadAllText(RepositoryPath(
            "src", "Hexalith.Tenants.UI", "Extensions", "TenantsUiServiceCollectionExtensions.cs"));
        uiComposition.ShouldContain("configuration[\"DAPR_HTTP_ENDPOINT\"]");
        uiComposition.ShouldContain("AddEventStoreDaprServiceInvocation(\"tenants-api\", configuration[\"DAPR_API_TOKEN\"])");

        // .WaitFor was the one wiring line still asserted against the whole file, which defeats the stated
        // purpose above: moving it to `sample` left the UI starting before the API was ready on every cold
        // boot, with this test green.
        tenantsUiBlock.ShouldContain(".WaitFor(tenantsApi)");

        // Gateway-side domain-service registrations + the global-administrators topic override remain explicit
        // AppHost composition (the helper adds only the service runtime).
        program.ShouldContain("EventStore__DomainServices__Registrations__system|tenants|v1__AppId");
        program.ShouldContain("EventStore__DomainServices__Registrations__system|global-administrators|v1__AppId");
        program.ShouldContain("EventStore__Publisher__TopicOverrides__global-administrators");

        program.ShouldContain("ResolveDaprConfigPath");
        program.ShouldContain("accesscontrol.yaml");
        program.ShouldContain("accesscontrol.eventstore-admin.yaml");
    }

    [Fact]
    public async Task TenantsDomainServiceSdkRegistration_ReportsHandlerServedQueryTypesAndDispatchesQuery() {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.AddEventStoreDomainService(typeof(TenantAggregate).Assembly, typeof(GetTenantQueryHandler).Assembly);
        builder.Services.AddSingleton<IReadModelStore, EmptyReadModelStore>();
        builder.Services.AddSingleton(Substitute.For<ITenantsGlobalAdministratorAuthority>());
        builder.Services.AddSingleton<IQueryCursorCodec, EmptyQueryCursorCodec>();
        // Match the host's domain-owned dependencies for the discovered owner-authority handler.
        IAuthoritativeEventStreamReader reader = Substitute.For<IAuthoritativeEventStreamReader>();
        builder.Services.AddScoped(_ => reader);
        builder.Services.AddKeyedScoped<IAuthoritativeEventStreamReader>("native-tenant-source", (_, _) => reader);
        builder.Services.AddSingleton(Substitute.For<INativeSourceMetadataReader>());
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<TenantTelemetry>(serviceProvider => new TenantTelemetry(
            serviceProvider.GetRequiredKeyedService<EventStoreDomainDiagnostics>("tenants")));
        builder.Services.AddLogging();

        using ServiceProvider provider = builder.Services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        IDomainQueryHandler[] handlers = [.. scope.ServiceProvider.GetServices<IDomainQueryHandler>()];
        handlers.Select(handler => handler.QueryType).ShouldBe(
            [
                GetGlobalAdministratorAuditQuery.QueryType,
                GetGlobalAdministratorsQuery.QueryType,
                GetTenantAuditQuery.QueryType,
                GetTenantQuery.QueryType,
                GetTenantUsersQuery.QueryType,
                GetUserTenantsQuery.QueryType,
                ListTenantsQuery.QueryType,
                ResolveTenantOwnerAuthority.QueryType,
                ResolveTenantReadAuthority.QueryType,
            ],
            ignoreOrder: true);

        DiscoveryResult discovery = provider.GetRequiredService<DiscoveryResult>();
        AdminOperationalIndexMetadata.Response metadata = AdminOperationalIndexMetadata.Create(
            discovery,
            [GetTenantQuery.Domain, GetGlobalAdministratorsQuery.Domain],
            handlers);

        AdminOperationalIndexMetadata.DomainMetadata tenants = metadata.Domains
            .Single(domain => domain.Domain == GetTenantQuery.Domain);
        tenants.QueryTypes.ShouldBe(
            [
                GetGlobalAdministratorAuditQuery.QueryType,
                GetTenantAuditQuery.QueryType,
                GetTenantQuery.QueryType,
                GetTenantUsersQuery.QueryType,
                GetUserTenantsQuery.QueryType,
                ListTenantsQuery.QueryType,
                ResolveTenantOwnerAuthority.QueryType,
                ResolveTenantReadAuthority.QueryType,
            ],
            ignoreOrder: true);

        AdminOperationalIndexMetadata.DomainMetadata globalAdministrators = metadata.Domains
            .Single(domain => domain.Domain == GetGlobalAdministratorsQuery.Domain);
        globalAdministrators.QueryTypes.ShouldBe([GetGlobalAdministratorsQuery.QueryType]);

        QueryEnvelope query = new(
            tenantId: "system",
            domain: ListTenantsQuery.Domain,
            aggregateId: "tenant-index",
            queryType: ListTenantsQuery.QueryType,
            payload: [],
            correlationId: "corr-sdk-query-dispatch",
            userId: "user-1");
        QueryResult result = await DomainQueryDispatcher
            .ExecuteAsync(scope.ServiceProvider, query)
            .ConfigureAwait(true);

        result.Success.ShouldBeTrue();
        result.ProjectionType.ShouldBe("tenant-index");

        var identity = new AggregateIdentity("system", "tenants", "tenant-1");
        DateTimeOffset observedAt = DateTimeOffset.UtcNow;
        var created = new TenantCreated(identity.AggregateId, "Tenant 1", null, observedAt);
        StreamReadEvent[] events =
        [
            new(1, typeof(TenantCreated).FullName!, JsonSerializer.SerializeToUtf8Bytes(created),
                "json", 1, "owner-query-created", null, null, observedAt, "creator"),
        ];
        reader.ReadAsync(identity, Arg.Any<CancellationToken>()).Returns(Task.FromResult(
            new AuthoritativeStreamReadResult(new AuthoritativeEventStream(identity, 1, observedAt, events, "owner-query-observation"), null)));
        var ownerRequest = new ResolveTenantOwnerAuthority(identity.AggregateId, "user-1", "GrantChatBotAuthority", "human", "Http");
        QueryEnvelope ownerQuery = new(
            tenantId: identity.TenantId,
            domain: identity.Domain,
            aggregateId: identity.AggregateId,
            queryType: ResolveTenantOwnerAuthority.QueryType,
            payload: JsonSerializer.SerializeToUtf8Bytes(ownerRequest, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            correlationId: "corr-sdk-owner-query-dispatch",
            userId: ownerRequest.PrincipalId)
        {
            AuthenticatedWorkloadId = "chatbot",
            IsDelegated = true,
            OriginalActorId = ownerRequest.PrincipalId,
        };

        QueryResult ownerResult = await DomainQueryDispatcher.ExecuteAsync(scope.ServiceProvider, ownerQuery);

        ownerResult.Success.ShouldBeTrue();
        ownerResult.ProjectionType.ShouldBeNull();
        ownerResult.Metadata.ShouldNotBeNull().Provenance.ShouldBe(QueryResponseProvenance.HandlerComputed);
        JsonElement ownerPayload = ownerResult.GetPayload();
        ownerPayload.GetProperty("tenantId").GetString().ShouldBe(identity.AggregateId);
        ownerPayload.GetProperty("principalId").GetString().ShouldBe(ownerRequest.PrincipalId);
        ownerPayload.GetProperty("allowed").GetBoolean().ShouldBeFalse();
        ownerPayload.GetProperty("sourceVersion").GetInt64().ShouldBe(1);
        ownerPayload.GetProperty("observationId").GetString().ShouldBe("owner-query-observation");
        await reader.Received(1).ReadAsync(identity, Arg.Any<CancellationToken>());

        reader.ReadAsync(identity, Arg.Any<CancellationToken>()).Returns(Task.FromResult(
            new AuthoritativeStreamReadResult(null, "source-unavailable")));

        QueryResult unavailableOwnerResult = await DomainQueryDispatcher.ExecuteAsync(scope.ServiceProvider, ownerQuery);

        unavailableOwnerResult.Success.ShouldBeFalse();
        unavailableOwnerResult.ErrorMessage.ShouldBe(QueryAdapterFailureReason.Forbidden);
        unavailableOwnerResult.PayloadBytes.ShouldBeNull();
        await reader.Received(2).ReadAsync(identity, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void EventStoreHostAppsettings_ConfiguresSharedTenantEventTopicForGlobalAdministratorsDomain() {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddJsonFile(RepositoryPath("references", "Hexalith.EventStore", "src", "Hexalith.EventStore", "appsettings.json"), optional: false)
            .Build();

        configuration["EventStore:Publisher:PubSubName"].ShouldBe("pubsub");
        configuration["EventStore:Publisher:TopicOverrides:global-administrators"].ShouldBe(EventTopic);
    }

    [Fact]
    public void AppHostPubSub_UsesApplicationLevelDeadLetterModelAndCurrentAppIds() {
        string path = RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "pubsub.yaml");

        YamlMappingNode root = LoadYaml(path);
        Scalar(root, "metadata", "name").ShouldBe("pubsub");
        Scalar(root, "spec", "type").ShouldBe("pubsub.redis");
        MetadataKeyExists(root, "enableDeadLetter").ShouldBeFalse();
        MetadataKeyExists(root, "deadLetterTopic").ShouldBeFalse();
        MetadataValue(root, "publishingScopes").ShouldBeNull();
        MetadataValue(root, "subscriptionScopes").ShouldBeNull();
        // The local AppHost additionally scopes the Memories search-index demo subscriber
        // (memories), which subscribes to tenants.events to maintain the search index.
        // Production (deploy/dapr/pubsub.yaml) keeps only eventstore + sample.
        Scopes(root).ShouldBe(["eventstore", "sample", "memories"], ignoreOrder: true);
    }

    [Fact]
    public void AppHostStateStore_ConfiguresCurrentAppIds() {
        string path = RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "statestore.yaml");

        YamlMappingNode root = LoadYaml(path);
        Scalar(root, "metadata", "name").ShouldBe("statestore");
        Scalar(root, "spec", "type").ShouldBe("state.redis");
        MetadataValue(root, "actorStateStore").ShouldBe("true");
        Scopes(root).ShouldBe(["eventstore", "eventstore-admin", "memories", "tenants"], ignoreOrder: true);
    }

    [Fact]
    public void ProductionDaprTemplates_ExistForRequiredTenantsContracts() {
        string deployDapr = RepositoryPath("deploy", "dapr");

        string[] expectedFiles =
        [
            "statestore.yaml",
            "pubsub.yaml",
            "resiliency.yaml",
            "accesscontrol.tenants.yaml",
            "accesscontrol.eventstore.yaml",
            "accesscontrol.eventstore-admin.yaml",
            "README.md",
        ];

        foreach (string file in expectedFiles) {
            File.Exists(Path.Combine(deployDapr, file)).ShouldBeTrue($"{file} must exist in deploy/dapr.");
        }
    }

    [Fact]
    public void ProductionStateStore_UsesStableNameActorMetadataPlaceholdersAndScopes() {
        YamlMappingNode root = LoadYaml(RepositoryPath("deploy", "dapr", "statestore.yaml"));

        Scalar(root, "metadata", "name").ShouldBe("statestore");
        Scalar(root, "spec", "type").ShouldBe("state.redis");
        Scalar(root, "spec", "version").ShouldBe("v1");
        MetadataValue(root, "actorStateStore").ShouldBe("true");
        MetadataValue(root, "redisHost").ShouldNotBeNullOrWhiteSpace();
        MetadataValue(root, "redisPassword").ShouldNotBeNull().ShouldContain("{secretKeyRef:");
        Scopes(root).ShouldBe(["eventstore", "eventstore-admin", "tenants"], ignoreOrder: true);
    }

    [Fact]
    public void ProductionPubSub_UsesStableNamePlaceholdersApplicationDeadLetterModelAndTopicScopes() {
        YamlMappingNode root = LoadYaml(RepositoryPath("deploy", "dapr", "pubsub.yaml"));

        Scalar(root, "metadata", "name").ShouldBe("pubsub");
        Scalar(root, "spec", "type").ShouldBe("pubsub.redis");
        Scalar(root, "spec", "version").ShouldBe("v1");
        MetadataKeyExists(root, "enableDeadLetter").ShouldBeFalse();
        MetadataKeyExists(root, "deadLetterTopic").ShouldBeFalse();
        MetadataValue(root, "redisHost").ShouldNotBeNullOrWhiteSpace();
        MetadataValue(root, "redisPassword").ShouldNotBeNull().ShouldContain("{secretKeyRef:");

        // eventstore is intentionally NOT listed in publishingScopes: unlisted means
        // unrestricted publishing, which EventStore requires for dynamic per-tenant topic
        // provisioning (NFR20). Subscribers are denied publishing with an empty topic list.
        MetadataValue(root, "publishingScopes").ShouldBe("sample=");
        MetadataValue(root, "subscriptionScopes").ShouldBe("sample=tenants.events");
        Scopes(root).ShouldBe(["eventstore", "sample"], ignoreOrder: true);
    }

    [Fact]
    public void LocalAndProductionResiliency_TargetPubSubInboundAndOutboundRecoveryPolicies() {
        YamlMappingNode local = LoadYaml(RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "resiliency.yaml"));
        YamlMappingNode production = LoadYaml(RepositoryPath("deploy", "dapr", "resiliency.yaml"));

        foreach (YamlMappingNode resiliency in new[] { local, production }) {
            Scalar(resiliency, "metadata", "name").ShouldBe("resiliency");
            Scalar(resiliency, "spec", "policies", "retries", "pubsubRetryOutbound", "policy").ShouldBe("exponential");
            Scalar(resiliency, "spec", "policies", "retries", "pubsubRetryOutbound", "maxRetries").ShouldBe("3");
            Scalar(resiliency, "spec", "policies", "retries", "pubsubRetryInbound", "policy").ShouldBe("exponential");
            Scalar(resiliency, "spec", "policies", "retries", "pubsubRetryInbound", "maxRetries").ShouldBe("10");
            Scalar(resiliency, "spec", "policies", "timeouts", "pubsubTimeout").ShouldBe("10s");
            Scalar(resiliency, "spec", "policies", "timeouts", "subscriberTimeout").ShouldBe("30s");
            Scalar(resiliency, "spec", "policies", "circuitBreakers", "pubsubBreaker", "trip").ShouldBe("consecutiveFailures > 5");
            Scalar(resiliency, "spec", "targets", "components", "pubsub", "outbound", "retry").ShouldBe("pubsubRetryOutbound");
            Scalar(resiliency, "spec", "targets", "components", "pubsub", "outbound", "timeout").ShouldBe("pubsubTimeout");
            Scalar(resiliency, "spec", "targets", "components", "pubsub", "outbound", "circuitBreaker").ShouldBe("pubsubBreaker");
            Scalar(resiliency, "spec", "targets", "components", "pubsub", "inbound", "retry").ShouldBe("pubsubRetryInbound");
            Scalar(resiliency, "spec", "targets", "components", "pubsub", "inbound", "timeout").ShouldBe("subscriberTimeout");
        }
    }

    /// <summary>Only the selected caller's destination drops retries during isolated bootstrap.</summary>
    [Theory]
    [InlineData("tenants", "eventstore")]
    [InlineData("eventstore", "tenants")]
    public void BootstrapResiliencyChangesOnlyOneAppRetry(string caller, string destination) {
        YamlMappingNode ordinary = LoadYaml(RepositoryPath("deploy", "dapr", "resiliency.yaml"));
        YamlMappingNode isolated = LoadYaml(RepositoryPath("deploy", "bootstrap", caller, "resiliency.yaml"));
        Scalar(isolated, "spec", "targets", "apps", destination, "retry").ShouldBe("noReadRetry");
        Scalar(isolated, "spec", "policies", "retries", "noReadRetry", "maxRetries").ShouldBe("0");
        var retry = (YamlScalarNode)Node(ordinary, "spec", "targets", "apps", destination, "retry");
        retry.Value.ShouldBe("defaultRetry");
        retry.Value = "noReadRetry";
        isolated.Equals(ordinary).ShouldBeTrue("the complete resource must otherwise match the ordinary policy");
    }

    /// <summary>Bounds EventStore invocation while preserving independent read, state and retry policies.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommandInvocationBudgetPreservesReadStateAndRetryPolicies(bool production) {
        YamlMappingNode resiliency = LoadYaml(production
            ? RepositoryPath("deploy", "dapr", "resiliency.yaml")
            : RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "resiliency.yaml"));
        string commandTimeout = Scalar(resiliency, "spec", "targets", "apps", "eventstore", "timeout").ShouldNotBeNull();
        Scalar(resiliency, "spec", "policies", "timeouts", commandTimeout).ShouldBe("55s");
        Scalar(resiliency, "spec", "targets", "apps", "eventstore", "retry").ShouldBe("defaultRetry");
        Scalar(resiliency, "spec", "targets", "apps", "eventstore", "circuitBreaker").ShouldBe("defaultBreaker");
        foreach (var app in ((YamlMappingNode)Node(resiliency, "spec", "targets", "apps")).Children) {
            string name = ((YamlScalarNode)app.Key).Value.ShouldNotBeNull();
            if (name == "eventstore" || name == "tenants-api" || (production && name == "tenants")) continue;
            Scalar(resiliency, "spec", "targets", "apps", name, "timeout").ShouldBe("daprSidecar");
        }
        Scalar(resiliency, "spec", "policies", "timeouts", "daprSidecar").ShouldBe("5s");
        string readTimeout = Scalar(resiliency, "spec", "targets", "apps", "tenants-api", "timeout").ShouldNotBeNull();
        Scalar(resiliency, "spec", "policies", "timeouts", readTimeout).ShouldBe("60s");
        Scalar(resiliency, "spec", "targets", "apps", "tenants-api", "retry").ShouldBe("noReadRetry");
        Scalar(resiliency, "spec", "policies", "retries", "noReadRetry", "policy").ShouldBe("constant");
        Scalar(resiliency, "spec", "policies", "retries", "noReadRetry", "duration").ShouldBe("1ms");
        Scalar(resiliency, "spec", "policies", "retries", "noReadRetry", "maxRetries").ShouldBe("0");
        Scalar(resiliency, "spec", "policies", "retries", "defaultRetry", "policy").ShouldBe("constant");
        Scalar(resiliency, "spec", "policies", "retries", "defaultRetry", "duration").ShouldBe("1s");
        Scalar(resiliency, "spec", "policies", "retries", "defaultRetry", "maxRetries").ShouldBe("3");
        Scalar(resiliency, "spec", "targets", "components", "statestore", "timeout").ShouldBe("daprSidecar");
        Scalar(resiliency, "spec", "targets", "components", "statestore", "retry").ShouldBe("defaultRetry");
        Scalar(resiliency, "spec", "targets", "components", "statestore", "circuitBreaker").ShouldBe("defaultBreaker");
        Scalar(resiliency, "spec", "policies", "circuitBreakers", "defaultBreaker", "maxRequests").ShouldBe("1");
        Scalar(resiliency, "spec", "policies", "circuitBreakers", "defaultBreaker", "interval").ShouldBe("10s");
        Scalar(resiliency, "spec", "policies", "circuitBreakers", "defaultBreaker", "timeout").ShouldBe("30s");
        Scalar(resiliency, "spec", "policies", "circuitBreakers", "defaultBreaker", "trip").ShouldBe("consecutiveFailures > 3");
        if (production) {
            string tenantsTimeout = Scalar(resiliency, "spec", "targets", "apps", "tenants", "timeout").ShouldNotBeNull();
            tenantsTimeout.ShouldBe("tenantsInvocation");
            string tenantsDuration = Scalar(resiliency, "spec", "policies", "timeouts", tenantsTimeout).ShouldNotBeNull();
            tenantsDuration.ShouldBe("50s");
            int.Parse(tenantsDuration[..^1], System.Globalization.CultureInfo.InvariantCulture).ShouldBeGreaterThan(30 + 8,
                "the active deployed Tenants target must enclose native verification and its final observation");
            Scalar(resiliency, "spec", "targets", "apps", "tenants", "retry").ShouldBe("defaultRetry");
            Scalar(resiliency, "spec", "targets", "apps", "tenants", "circuitBreaker").ShouldBe("defaultBreaker");
        }
        else {
            ((YamlMappingNode)Node(resiliency, "spec", "targets", "apps")).Children
                .ContainsKey(new YamlScalarNode("tenants")).ShouldBeFalse();
        }
    }

    [Fact]
    public void PubSubRecoveryDocumentation_RecordsDurabilityCatchUpBoundariesAndSupportSafeEvidence() {
        string eventContract = File.ReadAllText(RepositoryPath("docs", "event-contract-reference.md"));
        string timing = File.ReadAllText(RepositoryPath("docs", "cross-aggregate-timing.md"));
        string idempotency = File.ReadAllText(RepositoryPath("docs", "idempotent-event-processing.md"));
        string deployment = File.ReadAllText(RepositoryPath("deploy", "dapr", "README.md"));
        string combined = string.Join(Environment.NewLine, eventContract, timing, idempotency, deployment);

        string[] requiredRecoveryTerms =
        [
            "durable EventStore stream is the source of truth",
            "PublishFailed",
            "drain recovery",
            "tenants.events",
            "deadletter.tenants.events",
            "at-least-once",
            "redeliver",
            "MessageId",
            "SequenceNumber",
            "support-safe",
        ];

        foreach (string requiredRecoveryTerm in requiredRecoveryTerms) {
            combined.ShouldContain(requiredRecoveryTerm);
        }

        deployment.ShouldContain("EventStore remains the source of truth");
        deployment.ShouldContain("PublishFailed");
        deployment.ShouldContain("drain recovery");
        deployment.ShouldContain("subscriber redelivery");
        deployment.ShouldContain("support-safe evidence");
        idempotency.ShouldContain("EventStoreDomainEventProcessor");
        idempotency.ShouldContain("TenantProjectionEventHandler");
        idempotency.ShouldContain("TenantLocalState.LastEvent");
        timing.ShouldContain("do not record raw bearer tokens");
        eventContract.ShouldContain("Do not depend on exactly-once publication");
    }

    [Fact]
    public void DaprComponentSets_DefineExactlyOneActorStateStore() {
        string[][] componentSets =
        [
            [
                RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "statestore.yaml"),
                RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "pubsub.yaml"),
            ],
            [
                RepositoryPath("deploy", "dapr", "statestore.yaml"),
                RepositoryPath("deploy", "dapr", "pubsub.yaml"),
            ],
        ];

        foreach (string[] componentSet in componentSets) {
            string[] actorStateStores = componentSet
                .Select(LoadYaml)
                .Where(root => MetadataValue(root, "actorStateStore") == "true")
                .Select(root => Scalar(root, "metadata", "name"))
                .OfType<string>()
                .ToArray();

            actorStateStores.ShouldBe(["statestore"]);
        }
    }

    [Fact]
    public void ProductionTenantsAccessControl_AllowsEventStoreOnlyForInternalRoutes() {
        YamlMappingNode root = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.tenants.yaml"));

        Scalar(root, "metadata", "name").ShouldBe("accesscontrol-tenants");
        Scalar(root, "spec", "accessControl", "defaultAction").ShouldBe("deny");
        Policies(root).Select(policy => Scalar(policy, "appId")).ShouldBe(["eventstore"]);

        YamlMappingNode policy = SinglePolicy(root, "eventstore");
        Scalar(policy, "defaultAction").ShouldBe("deny");

        YamlMappingNode[] operations = Sequence(policy, "operations").OfType<YamlMappingNode>().ToArray();
        operations.Length.ShouldBe(5);
        operations.Select(operation => Scalar(operation, "name")).ShouldBe(
            ["/process", "/project", "/query", "/replay-state", "/admin/operational-index-metadata"],
            ignoreOrder: true);
        foreach (YamlMappingNode operation in operations) {
            ScalarValues(operation, "httpVerb").ShouldBe(["POST"]);
            Scalar(operation, "action").ShouldBe("allow");
        }
    }

    [Fact]
    public void DaprSmokeContracts_NameDeploymentInputsAndDenyUnexpectedServiceInvocation() {
        YamlMappingNode localStateStore = LoadYaml(RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "statestore.yaml"));
        YamlMappingNode localPubSub = LoadYaml(RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "pubsub.yaml"));
        YamlMappingNode productionStateStore = LoadYaml(RepositoryPath("deploy", "dapr", "statestore.yaml"));
        YamlMappingNode productionPubSub = LoadYaml(RepositoryPath("deploy", "dapr", "pubsub.yaml"));
        YamlMappingNode tenantsAccessControl = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.tenants.yaml"));
        string docs = File.ReadAllText(RepositoryPath("deploy", "dapr", "README.md"))
            + Environment.NewLine
            + File.ReadAllText(RepositoryPath("docs", "quickstart.md"));

        foreach (YamlMappingNode stateStore in new[] { localStateStore, productionStateStore }) {
            Scalar(stateStore, "metadata", "name").ShouldBe("statestore");
            MetadataValue(stateStore, "actorStateStore").ShouldBe("true");
            Scopes(stateStore).ShouldContain("eventstore");
            Scopes(stateStore).ShouldContain("tenants");
            Scopes(stateStore).ShouldContain("eventstore-admin");
        }

        foreach (YamlMappingNode pubSub in new[] { localPubSub, productionPubSub }) {
            Scalar(pubSub, "metadata", "name").ShouldBe("pubsub");
            MetadataKeyExists(pubSub, "enableDeadLetter").ShouldBeFalse();
            MetadataKeyExists(pubSub, "deadLetterTopic").ShouldBeFalse();
            Scopes(pubSub).ShouldContain("eventstore");
        }

        MetadataValue(localPubSub, "publishingScopes").ShouldBeNull();
        MetadataValue(localPubSub, "subscriptionScopes").ShouldBeNull();
        MetadataValue(productionPubSub, "publishingScopes").ShouldBe("sample=");
        MetadataValue(productionPubSub, "subscriptionScopes").ShouldBe("sample=tenants.events");

        string[] diagnosticTerms =
        [
            "missing state store",
            "missing pub/sub",
            "missing placement",
            "missing scheduler",
            "wrong AppId",
            "wrong component name",
            "wrong component scope",
            "denied service invocation",
            "statestore",
            "pubsub",
            "localhost:6379",
            OperatingSystem.IsWindows() ? "6050" : "50005",
            OperatingSystem.IsWindows() ? "6060" : "50006",
        ];

        foreach (string diagnosticTerm in diagnosticTerms) {
            docs.ShouldContain(diagnosticTerm);
        }

        Scalar(tenantsAccessControl, "spec", "accessControl", "defaultAction").ShouldBe("deny");
        Policies(tenantsAccessControl).Select(policy => Scalar(policy, "appId")).ShouldBe(["eventstore"]);
        YamlMappingNode eventStorePolicy = SinglePolicy(tenantsAccessControl, "eventstore");
        Scalar(eventStorePolicy, "defaultAction").ShouldBe("deny");
        Sequence(eventStorePolicy, "operations")
            .OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe(
                [
                    "allow POST /process",
                    "allow POST /project",
                    "allow POST /query",
                    "allow POST /replay-state",
                    "allow POST /admin/operational-index-metadata",
                ],
                ignoreOrder: true);
    }

    [Fact]
    public void ProductionReceiverAccessControl_IsDenyByDefaultAndDoesNotGrantBroadTenantsAccess() {
        YamlMappingNode eventStore = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.eventstore.yaml"));
        YamlMappingNode admin = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.eventstore-admin.yaml"));

        Scalar(eventStore, "spec", "accessControl", "defaultAction").ShouldBe("deny");
        Scalar(admin, "spec", "accessControl", "defaultAction").ShouldBe("deny");

        Scalar(eventStore, "spec", "accessControl", "trustDomain").ShouldBe("{env:DAPR_TRUST_DOMAIN|hexalith.io}");
        Policies(eventStore).Select(policy => Scalar(policy, "appId"))
            .ShouldBe(["eventstore-admin", "tenants-api", "tenants"], ignoreOrder: true);
        foreach (YamlMappingNode policy in Policies(eventStore)) {
            Scalar(policy, "defaultAction").ShouldBe("deny");
            Scalar(policy, "trustDomain").ShouldBe("{env:DAPR_TRUST_DOMAIN|hexalith.io}");
            Scalar(policy, "namespace").ShouldBe("{env:DAPR_NAMESPACE|hexalith}");
        }

        Sequence(SinglePolicy(eventStore, "eventstore-admin"), "operations")
            .OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe([
                "deny GET,POST,PUT /api/v1/commands/bound/workload",
                "allow GET,POST,PUT /api/v1/commands/bound/**",
                "allow GET,POST,PUT /api/v1/commands/**",
                "allow GET,POST,PUT /api/v1/**",
                "allow GET,POST,PUT /api/**",
                "allow GET,POST,PUT /**",
            ]);
        Sequence(SinglePolicy(eventStore, "tenants-api"), "operations")
            .OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe(
                ["allow GET /ready", "allow POST /api/v1/queries", "allow POST /api/v1/commands/*"],
                ignoreOrder: true);
        Sequence(SinglePolicy(eventStore, "tenants"), "operations")
            .OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe(["allow POST /api/v1/commands/bound/workload", "allow POST /api/v1/commands/*", "allow POST /api/v1/streams/read/workload"]);
        Policies(admin).ShouldBeEmpty();
    }

    [Fact]
    public void LocalAccessControl_IsClearlyLocalOnlyAndProductionUsesReceiverSpecificFiles() {
        string localPath = RepositoryPath("src", "Hexalith.Tenants.AppHost", "DaprComponents", "accesscontrol.yaml");
        string localContent = File.ReadAllText(localPath);
        YamlMappingNode local = LoadYaml(localPath);

        localContent.ShouldContain("Local development only");
        localContent.ShouldContain("Production MUST use receiver-specific deny-by-default configs");
        Scalar(local, "spec", "accessControl", "defaultAction").ShouldBe("allow");
        Policies(local).Select(policy => Scalar(policy, "appId")).ShouldBe(["eventstore", "tenants-api"], ignoreOrder: true);

        YamlMappingNode tenantsApiPolicy = SinglePolicy(local, "tenants-api");
        Scalar(tenantsApiPolicy, "defaultAction").ShouldBe("deny");
        Sequence(tenantsApiPolicy, "operations")
            .OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe(
                [
                    "allow POST /api/v1/commands",
                    "allow POST /api/v1/queries",
                ],
                ignoreOrder: true);

        string[] productionAccessControlFiles = Directory
            .GetFiles(RepositoryPath("deploy", "dapr"), "accesscontrol.*.yaml", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToArray();

        productionAccessControlFiles.ShouldBe(
            [
                "accesscontrol.eventstore-admin.yaml",
                "accesscontrol.eventstore.yaml",
                "accesscontrol.tenants-api.yaml",
                "accesscontrol.tenants-ui.yaml",
                "accesscontrol.tenants.yaml",
            ]);

        YamlMappingNode api = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.tenants-api.yaml"));
        Scalar(api, "spec", "accessControl", "defaultAction").ShouldBe("deny");
        Scalar(api, "spec", "accessControl", "trustDomain").ShouldBe("{env:DAPR_TRUST_DOMAIN|hexalith.io}");
        Policies(api).Select(policy => Scalar(policy, "appId")).ShouldBe(["tenants-ui"]);
        YamlMappingNode uiCaller = SinglePolicy(api, "tenants-ui");
        Scalar(uiCaller, "defaultAction").ShouldBe("deny");
        Scalar(uiCaller, "trustDomain").ShouldBe("{env:DAPR_TRUST_DOMAIN|hexalith.io}");
        Scalar(uiCaller, "namespace").ShouldBe("{env:DAPR_NAMESPACE|hexalith}");
        Sequence(uiCaller, "operations").OfType<YamlMappingNode>()
            .Select(operation => $"{Scalar(operation, "action")} {string.Join(',', ScalarValues(operation, "httpVerb"))} {Scalar(operation, "name")}")
            .ShouldBe([
                "allow GET /api/tenants",
                "allow GET /api/tenants/*",
                "allow GET /api/tenants/**/users",
                "allow GET /api/tenants/**/audit",
                "allow GET /api/users/**/tenants",
                "allow GET /api/global-administrators",
            ], ignoreOrder: true);

        YamlMappingNode ui = LoadYaml(RepositoryPath("deploy", "dapr", "accesscontrol.tenants-ui.yaml"));
        Scalar(ui, "spec", "accessControl", "defaultAction").ShouldBe("deny");
        Scalar(ui, "spec", "accessControl", "trustDomain").ShouldBe("{env:DAPR_TRUST_DOMAIN|hexalith.io}");
        if (((YamlMappingNode)Node(ui, "spec", "accessControl")).Children.TryGetValue(new YamlScalarNode("policies"), out YamlNode? uiPolicies))
        {
            uiPolicies.ShouldBeOfType<YamlSequenceNode>().ShouldBeEmpty();
        }
    }

    [Fact]
    public void ProductionTemplates_DoNotContainConcreteSecretsOrPrivateHosts() {
        string deployDapr = RepositoryPath("deploy", "dapr");
        string[] files = Directory.GetFiles(deployDapr, "*.yaml", SearchOption.TopDirectoryOnly);

        foreach (string file in files) {
            string content = File.ReadAllText(file);
            content.ShouldNotContain("password=");
            content.ShouldNotContain("AccountKey=");
            content.ShouldNotContain("SharedAccessKey=");
            content.ShouldNotContain("localhost");
            content.ShouldNotContain("127.0.0.1");
            if (content.Contains("redis", StringComparison.OrdinalIgnoreCase)
                || content.Contains("trustDomain", StringComparison.OrdinalIgnoreCase)) {
                content.ShouldContain("{");
                content.ShouldContain("}");
            }
        }
    }

    [Fact]
    public void DaprSmokeEvidenceDocs_DoNotContainConcreteSecretsTokensOrPrivateConnectionDetails() {
        string[] redactedEvidenceFiles =
        [
            RepositoryPath("deploy", "dapr", "README.md"),
            .. Directory.GetFiles(RepositoryPath("deploy", "dapr"), "*.yaml", SearchOption.TopDirectoryOnly),
        ];
        string quickstart = File.ReadAllText(RepositoryPath("docs", "quickstart.md"));

        Regex compactJwt = new(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+", RegexOptions.Compiled);
        Regex bearerToken = new(@"Bearer\s+[A-Za-z0-9._~+/=-]{20,}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        Regex privateConnectionString = new(
            @"(AccountKey=|SharedAccessKey=|Password=[^{}\s]|redis://|amqp://|Endpoint=sb://)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        Regex rawPrivateAddress = new(
            @"(?<!localhost:)(?<!127\.0\.0\.1:)\b(10\.\d{1,3}\.\d{1,3}\.\d{1,3}|172\.(1[6-9]|2\d|3[01])\.\d{1,3}\.\d{1,3}|192\.168\.\d{1,3}\.\d{1,3})\b",
            RegexOptions.Compiled);

        foreach (string file in redactedEvidenceFiles) {
            string content = File.ReadAllText(file);
            compactJwt.IsMatch(content).ShouldBeFalse($"{file} must not include compact JWTs.");
            bearerToken.IsMatch(content).ShouldBeFalse($"{file} must not include bearer tokens.");
            privateConnectionString.IsMatch(content).ShouldBeFalse($"{file} must not include concrete connection strings or passwords.");
            rawPrivateAddress.IsMatch(content).ShouldBeFalse($"{file} must not include private network addresses.");
        }

        compactJwt.IsMatch(quickstart).ShouldBeFalse("quickstart must not include compact JWTs.");
        bearerToken.IsMatch(quickstart).ShouldBeFalse("quickstart must not include bearer tokens.");
        rawPrivateAddress.IsMatch(quickstart).ShouldBeFalse("quickstart must not include private network addresses.");
    }

    [Fact]
    public void DaprDocumentation_RecordsLocalSlimProductionPrerequisitesAndFailureTriage() {
        string quickstart = File.ReadAllText(RepositoryPath("docs", "quickstart.md"));
        string deployment = File.ReadAllText(RepositoryPath("deploy", "dapr", "README.md"));
        string combined = quickstart + Environment.NewLine + deployment;

        combined.ShouldContain("dapr init");
        combined.ShouldContain("dapr init --slim");
        combined.ShouldContain("localhost:6379");
        combined.ShouldContain("50005");
        combined.ShouldContain("6050");
        combined.ShouldContain("50006");
        combined.ShouldContain("6060");
        combined.ShouldContain("missing state store");
        combined.ShouldContain("missing pub/sub");
        combined.ShouldContain("missing placement");
        combined.ShouldContain("missing scheduler");
        combined.ShouldContain("wrong AppId");
        combined.ShouldContain("wrong component name");
        combined.ShouldContain("wrong component scope");
        combined.ShouldContain("denied service invocation");
    }

    [Fact]
    public void LocalKeycloakRealm_AdminUserAuthorizesQuickstartCommandDomains() {
        string realmPath = RepositoryPath("src", "Hexalith.Tenants.AppHost", "KeycloakRealms", "hexalith-realm.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(realmPath));

        JsonElement adminUser = document.RootElement
            .GetProperty("users")
            .EnumerateArray()
            .Single(user => user.GetProperty("username").GetString()
                == "${HEXALITH_EVENTSTORE_CLIENT_USERNAME}");
        adminUser.GetProperty("credentials")[0].GetProperty("value").GetString().ShouldBe(
            "${HEXALITH_EVENTSTORE_CLIENT_PASSWORD}");

        JsonElement attributes = adminUser.GetProperty("attributes");
        attributes.GetProperty("tenants").EnumerateArray().Select(value => value.GetString()).OfType<string>().ShouldContain("system");
        attributes.GetProperty("domains").EnumerateArray().Select(value => value.GetString()).OfType<string>().ShouldBe(
            ["global-administrators", "tenants", "orders", "inventory", "counter"],
            ignoreOrder: true);
        attributes.GetProperty("permissions").EnumerateArray().Select(value => value.GetString()).OfType<string>().ShouldContain("command:submit");
    }

    [Fact]
    public void LocalKeycloakRealm_StampsOnlyTheActualBrowserClientsAccessTokenAsUi()
    {
        string realmPath = RepositoryPath("src", "Hexalith.Tenants.AppHost", "KeycloakRealms", "hexalith-realm.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(realmPath));
        JsonElement[] clients = [.. document.RootElement.GetProperty("clients").EnumerateArray()];
        JsonElement browser = clients.Single(client => client.GetProperty("clientId").GetString() == "hexalith-tenants-ui");
        browser.GetProperty("standardFlowEnabled").GetBoolean().ShouldBeTrue();
        browser.GetProperty("serviceAccountsEnabled").GetBoolean().ShouldBeFalse();
        browser.GetProperty("directAccessGrantsEnabled").GetBoolean().ShouldBeFalse();
        JsonElement SurfaceMapper(JsonElement client) => client.GetProperty("protocolMappers").EnumerateArray()
            .Single(mapper => mapper.GetProperty("config").TryGetProperty("claim.name", out var claim) && claim.GetString() == "eventstore:surface");
        JsonElement mapper = SurfaceMapper(browser);
        mapper.GetProperty("protocolMapper").GetString().ShouldBe("oidc-hardcoded-claim-mapper");
        JsonElement config = mapper.GetProperty("config");
        config.GetProperty("claim.value").GetString().ShouldBe("ui");
        config.GetProperty("access.token.claim").GetString().ShouldBe("true");
        config.GetProperty("id.token.claim").GetString().ShouldBe("false");
        config.GetProperty("userinfo.token.claim").GetString().ShouldBe("false");
        foreach (JsonElement client in clients.Where(client => client.GetProperty("clientId").GetString() != "hexalith-tenants-ui"))
        {
            if (client.TryGetProperty("protocolMappers", out var mappers))
                mappers.EnumerateArray().Any(candidate => candidate.GetProperty("config").TryGetProperty("claim.name", out var name) && name.GetString() == "eventstore:surface").ShouldBeFalse();
        }
        foreach (JsonElement scope in document.RootElement.GetProperty("clientScopes").EnumerateArray())
        {
            if (scope.TryGetProperty("protocolMappers", out var mappers))
                mappers.EnumerateArray().Any(candidate => candidate.GetProperty("config").TryGetProperty("claim.name", out var name) && name.GetString() == "eventstore:surface").ShouldBeFalse();
        }
    }

    [Fact]
    public void LocalKeycloakRealm_DeclaresScopedEventStoreWorkloadClientAndDefaultHumanScopes()
    {
        string realmPath = RepositoryPath("src", "Hexalith.Tenants.AppHost", "KeycloakRealms", "hexalith-realm.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(realmPath));
        JsonElement realm = document.RootElement;
        realm.GetProperty("attributes").GetProperty("CreateDefaultClientScopes").GetString().ShouldBe("true");

        JsonElement client = realm.GetProperty("clients").EnumerateArray()
            .Single(static candidate => candidate.GetProperty("clientId").GetString() == "eventstore");
        client.GetProperty("publicClient").GetBoolean().ShouldBeFalse();
        client.GetProperty("serviceAccountsEnabled").GetBoolean().ShouldBeTrue();
        client.GetProperty("directAccessGrantsEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("standardFlowEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("implicitFlowEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("fullScopeAllowed").GetBoolean().ShouldBeFalse();
        client.GetProperty("secret").GetString().ShouldBe("${HEXALITH_EVENTSTORE_WORKLOAD_CLIENT_SECRET}");
        client.GetProperty("defaultClientScopes").GetArrayLength().ShouldBe(0);
        client.TryGetProperty("protocolMappers", out _).ShouldBeFalse();
        int.Parse(client.GetProperty("attributes").GetProperty("access.token.lifespan").GetString()!,
            System.Globalization.CultureInfo.InvariantCulture).ShouldBeLessThanOrEqualTo(300);

        var issuer = new Hexalith.EventStore.ServiceDefaults.Authentication.WorkloadAssertionIssuerOptions();
        string[] audiences = ["sample", "tenants"];
        string[] operations =
        [
            "domain-service:process",
            "domain-service:replay-state",
            "domain-service:query",
            "domain-service:project",
            "domain-service:metadata",
        ];
        string[] expectedScopes = audiences.Select(issuer.GetAudienceScope)
            .Concat(operations.Select(issuer.GetOperationScope)).ToArray();
        string[] actualScopes = client.GetProperty("optionalClientScopes").EnumerateArray()
            .Select(static scope => scope.GetString()!).ToArray();
        actualScopes.Order(StringComparer.Ordinal).ShouldBe(expectedScopes.Order(StringComparer.Ordinal));

        JsonElement[] scopes = [.. realm.GetProperty("clientScopes").EnumerateArray()];
        foreach (string scopeName in expectedScopes)
        {
            JsonElement scope = scopes.Single(candidate => candidate.GetProperty("name").GetString() == scopeName);
            JsonElement mapper = scope.GetProperty("protocolMappers").EnumerateArray().ShouldHaveSingleItem();
            JsonElement config = mapper.GetProperty("config");
            if (scopeName.StartsWith("eventstore-audience.", StringComparison.Ordinal))
            {
                mapper.GetProperty("protocolMapper").GetString().ShouldBe("oidc-audience-mapper");
                config.GetProperty("included.custom.audience").GetString().ShouldBe(
                    scopeName["eventstore-audience.".Length..]);
            }
            else
            {
                mapper.GetProperty("protocolMapper").GetString().ShouldBe("oidc-hardcoded-claim-mapper");
                config.GetProperty("claim.name").GetString().ShouldBe("eventstore:operation");
                issuer.GetOperationScope(config.GetProperty("claim.value").GetString()!).ShouldBe(scopeName);
            }

            config.GetProperty("access.token.claim").GetString().ShouldBe("true");
            config.GetProperty("id.token.claim").GetString().ShouldBe("false");
        }
    }

    [Fact]
    public void TenantsDomainPackages_DoNotReferenceProviderSpecificInfrastructurePackages() {
        string[] projectFiles =
        [
            RepositoryPath("src", "Hexalith.Tenants.Contracts", "Hexalith.Tenants.Contracts.csproj"),
            RepositoryPath("src", "Hexalith.Tenants.Client", "Hexalith.Tenants.Client.csproj"),
            RepositoryPath("src", "Hexalith.Tenants.Server", "Hexalith.Tenants.Server.csproj"),
            RepositoryPath("src", "Hexalith.Tenants.Testing", "Hexalith.Tenants.Testing.csproj"),
            RepositoryPath("src", "Hexalith.Tenants", "Hexalith.Tenants.csproj"),
        ];

        string[] forbiddenPackagePrefixes =
        [
            "AWSSDK",
            "Azure.Messaging",
            "Azure.Data",
            "Azure.Storage",
            "Confluent.Kafka",
            "Microsoft.Data.SqlClient",
            "MongoDB.Driver",
            "MySqlConnector",
            "Npgsql",
            "RabbitMQ.Client",
            "StackExchange.Redis",
            "System.Data.SqlClient",
        ];

        foreach (string projectFile in projectFiles) {
            XDocument project = XDocument.Load(projectFile);
            string[] packageReferences = project
                .Descendants("PackageReference")
                .Select(reference => reference.Attribute("Include")?.Value)
                .OfType<string>()
                .ToArray();

            foreach (string packageReference in packageReferences) {
                forbiddenPackagePrefixes.Any(
                    forbidden => packageReference.StartsWith(forbidden, StringComparison.OrdinalIgnoreCase)).ShouldBeFalse(
                    $"{Path.GetFileName(projectFile)} must keep provider-specific infrastructure behind DAPR component YAML.");
            }
        }
    }

    private static YamlMappingNode LoadYaml(string path) {
        using var reader = new StreamReader(path);
        var yaml = new YamlStream();
        yaml.Load(reader);
        return (YamlMappingNode)yaml.Documents[0].RootNode;
    }

    private static string? MetadataValue(YamlMappingNode root, string name) {
        var metadata = (YamlSequenceNode)Node(root, "spec", "metadata");
        return metadata
            .OfType<YamlMappingNode>()
            .Where(node => Scalar(node, "name") == name)
            .Select(node => Scalar(node, "value"))
            .SingleOrDefault();
    }

    // Returns true when a metadata entry with the given name exists, regardless of its value.
    // Use this (not MetadataValue(...).ShouldBeNull()) to assert a key is ABSENT: MetadataValue
    // returns null both when the key is missing AND when a key is present with no value: line,
    // so a reintroduced bare `- name: enableDeadLetter` would slip past a null-value check.
    private static bool MetadataKeyExists(YamlMappingNode root, string name) {
        var metadata = (YamlSequenceNode)Node(root, "spec", "metadata");
        return metadata
            .OfType<YamlMappingNode>()
            .Any(node => Scalar(node, "name") == name);
    }

    private static YamlMappingNode SinglePolicy(YamlMappingNode root, string appId)
        => Policies(root).Single(policy => Scalar(policy, "appId") == appId);

    private static YamlMappingNode[] Policies(YamlMappingNode root)
        => Sequence(root, "spec", "accessControl", "policies").OfType<YamlMappingNode>().ToArray();

    private static string[] Scopes(YamlMappingNode root)
        => ScalarValues(root, "scopes");

    private static string[] ScalarValues(YamlMappingNode root, params string[] path)
        => Sequence(root, path)
            .OfType<YamlScalarNode>()
            .Select(node => node.Value)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static YamlSequenceNode Sequence(YamlMappingNode root, params string[] path)
        => (YamlSequenceNode)Node(root, path);

    private static string? Scalar(YamlMappingNode root, params string[] path)
        => ((YamlScalarNode)Node(root, path)).Value;

    private static YamlNode Node(YamlMappingNode root, params string[] path) {
        YamlNode current = root;
        foreach (string segment in path) {
            current = ((YamlMappingNode)current).Children[new YamlScalarNode(segment)];
        }

        return current;
    }

    private static string RepositoryPath(params string[] segments) {
        string repoRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string direct = Path.GetFullPath(Path.Combine(
            new[] { repoRoot }.Concat(segments).ToArray()));
        if (File.Exists(direct) || Directory.Exists(direct)) {
            return direct;
        }

        if (segments is ["references", "Hexalith.EventStore", ..]) {
            string parentEventStore = Path.GetFullPath(Path.Combine(
                new[] { repoRoot, "..", ".." }.Concat(segments.Skip(2)).ToArray()));
            if (File.Exists(parentEventStore) || Directory.Exists(parentEventStore)) {
                return parentEventStore;
            }
        }

        // A dependent module (e.g. Hexalith.EventStore) is a nested submodule of this repository
        // that may be left uninitialized when this repository is itself a submodule of a parent
        // that checks the dependency out as a sibling checkout. Fall back to that sibling.
        if (segments is ["references", not null, ..] && segments[1].StartsWith("Hexalith.", StringComparison.Ordinal)) {
            string siblingReference = Path.GetFullPath(Path.Combine(
                new[] { repoRoot, ".." }.Concat(segments.Skip(1)).ToArray()));
            if (File.Exists(siblingReference) || Directory.Exists(siblingReference)) {
                return siblingReference;
            }
        }

        if (segments.Length > 0 && segments[0].StartsWith("Hexalith.", StringComparison.Ordinal)) {
            string sibling = Path.GetFullPath(Path.Combine(
                new[] { repoRoot, ".." }.Concat(segments).ToArray()));
            if (File.Exists(sibling) || Directory.Exists(sibling)) {
                return sibling;
            }
        }

        return direct;
    }
}
