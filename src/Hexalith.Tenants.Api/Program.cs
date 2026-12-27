using Hexalith.EventStore.Client.Registration;
using Hexalith.EventStore.ServiceDefaults;
using Hexalith.EventStore.ServiceDefaults.Authentication;
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
using Hexalith.EventStore.ServiceDefaults.Routing;
#endif
using Hexalith.Tenants.Api.Services;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// This host is the external-facing Tenants REST surface. Controllers are generated from the
// [RestRoute]-annotated Hexalith.Tenants.Contracts contracts and delegate to EventStore through the
// gateway client; the interactive UI uses EventStore client libraries directly.
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
#if HEXALITH_DEVELOPMENT_CATALOG_COHORT
builder.Services.AddEventStoreDevelopmentGeneratedRestCatalog(builder.Configuration, "tenants-api",
    typeof(Hexalith.Tenants.Contracts.Routing.TenantCatalogDeclarations).Assembly);
#elif HEXALITH_DEVELOPMENT_CATALOG_SOURCE
builder.Services.AddEventStoreRouteCatalog(builder.Configuration);
string? catalogAppId = builder.Configuration["EventStore:DomainService:AppId"];
if (!string.IsNullOrEmpty(builder.Configuration["EventStore:RouteCatalog:DevelopmentBootstrap:Directory"])
    && string.IsNullOrWhiteSpace(catalogAppId))
{
    throw new InvalidOperationException("Private catalog bootstrap requires EventStore:DomainService:AppId for the actual host identity.");
}
builder.Services.AddEventStoreDevelopmentRouteCatalogBootstrap(builder.Configuration, async (_, token) =>
{
    var actual = await DevelopmentRouteCatalogInputs.CaptureAsync(builder.Configuration, catalogAppId!,
        CompiledRouteCatalogDeclarations.Read([typeof(Hexalith.Tenants.Contracts.Routing.TenantCatalogDeclarations).Assembly]),
        [], [], [], [], token).ConfigureAwait(false);
    return actual with { Operations = CompiledRouteCatalogDeclarations.ReadOperations([typeof(Hexalith.Tenants.Contracts.Routing.TenantCatalogDeclarations).Assembly]) };
});
#endif

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => ApiAuthentication.Configure(options, builder.Configuration, builder.Environment));
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).ValidateOnStart();
#if HEXALITH_TENANTS_EVENTSTORE_76
builder.RequireExplicitBearerSettings("EventStore:Authentication");
#else
builder.Services.AddEventStoreJwtInventory();
#endif
#if HEXALITH_TENANTS_LEGACY_HEALTH_WRITER
builder.Services.Configure<EventStoreServiceDefaultsOptions>(
    options => options.DevelopmentHealthResponseWriter = EventStore76Health.WriteResponseAsync);
#endif
builder.Services.AddAuthorization();
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
builder.Services.AddEventStoreHttpHostSecurity();
#else
// The published runtime predates the shared human policy. Keep public generated
// routes bound to human bearer credentials using its published credential kinds.
builder.Services.AddAuthorizationBuilder().SetDefaultPolicy(
    new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .RequireAssertion(context => !context.User.HasClaim(claim =>
            claim.Type is EventStoreWorkloadAuthenticationDefaults.WorkloadClaimType
                or EventStoreWorkloadAuthenticationDefaults.ChannelClaimType
                or EventStoreWorkloadAuthenticationDefaults.OperationClaimType)
            && (context.Resource is not HttpContext http
                || !http.Request.Headers.ContainsKey(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName)
                    && http.Request.Headers.Authorization.Count <= 1))
        .Build());
#endif

string daprHttpEndpoint = DaprHttpEndpointResolver.Resolve(builder.Configuration);
string? daprApiToken = builder.Configuration["DAPR_API_TOKEN"];

builder.Services.AddTransient<InboundBearerForwardingHandler>();
IHttpClientBuilder gatewayClient = builder.Services.AddEventStoreGatewayClient(
    options => options.BaseAddress = new Uri(daprHttpEndpoint));
// Enclose the 45-second domain query invocation, including its bounded 30-second
// native read and separate 8-second final observation, on this client only.
// Earlier transient failures can retry within that total; an attempt timeout consumes it.
gatewayClient.ConfigureAdditionalHttpMessageHandlers(RemoveDefaultRetries);
static void RemoveDefaultRetries(IList<DelegatingHandler> handlers, IServiceProvider _)
{
    for (int index = handlers.Count - 1; index >= 0; index--)
    {
        if (handlers[index] is ResilienceHandler) handlers.RemoveAt(index);
    }
}
gatewayClient.AddStandardResilienceHandler(static options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(50);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(50);
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(100);
});
gatewayClient.ConfigureAdditionalHttpMessageHandlers(static (handlers, _) =>
{
    ResilienceHandler resilience = handlers.OfType<ResilienceHandler>().Single();
    handlers.Remove(resilience);
    handlers.Insert(0, resilience);
});
gatewayClient
    .AddHttpMessageHandler<InboundBearerForwardingHandler>()
    .AddEventStoreDaprServiceInvocation("eventstore", daprApiToken);
string? gatewayReadinessEndpoint = builder.Configuration["EventStore:GatewayReadiness:BaseAddress"];
IHttpClientBuilder gatewayReadinessClient = builder.Services.AddHttpClient(
    EventStoreGatewayReadinessHealthCheck.ClientName,
    client =>
    {
        client.BaseAddress = new Uri(string.IsNullOrWhiteSpace(gatewayReadinessEndpoint) ? daprHttpEndpoint : gatewayReadinessEndpoint);
        client.MaxResponseContentBufferSize = 16384;
    })
    .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
    })
    .RemoveAllLoggers()
    .ConfigureAdditionalHttpMessageHandlers(RemoveDefaultRetries);
if (string.IsNullOrWhiteSpace(gatewayReadinessEndpoint))
{
    _ = gatewayReadinessClient.AddEventStoreDaprServiceInvocation("eventstore", daprApiToken);
}
builder.Services.AddHealthChecks().AddCheck<EventStoreGatewayReadinessHealthCheck>(
    "eventstore-gateway",
    failureStatus: HealthStatus.Unhealthy,
    tags: ["ready"],
    timeout: TimeSpan.FromSeconds(3));

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    _ = app.UseHsts();
}

app.UseWhen(
    static context => context.Request.Path.Value is not ("/alive" or "/ready" or "/health"),
    static branch => branch.UseHttpsRedirection());
app.UseRouting();
#if HEXALITH_DEVELOPMENT_CATALOG_COHORT
app.UseEventStoreDevelopmentGeneratedRestCatalogReceiver();
#endif
#if HEXALITH_DEVELOPMENT_CATALOG_SOURCE
app.UseEventStoreHttpHostSecurity();
#endif
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();

public partial class Program;
