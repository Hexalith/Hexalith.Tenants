extern alias TenantsApi;

using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

/// <summary>HTTP readiness coverage for the public API's EventStore gateway dependency.</summary>
public sealed class TenantsApiReadinessTests
{
    /// <summary>Ensures the public host bounds its gateway readiness check to three seconds.</summary>
    [Fact]
    public void ReadyRegistersThreeSecondGatewayTimeout()
    {
        using WebApplicationFactory<TenantsApi::Program> factory = new WebApplicationFactory<TenantsApi::Program>()
            .WithWebHostBuilder(builder =>
            {
                _ = builder.UseSetting("EventStore:Authentication:SigningKey", "readiness-test-signing-key-at-least-32-bytes");
                _ = builder.UseSetting("DAPR_HTTP_ENDPOINT", "http://localhost:4367");
            });

        HealthCheckServiceOptions options = factory.Services
            .GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;
        HealthCheckRegistration registration = options.Registrations.Single(check => check.Name == "eventstore-gateway");

        registration.Timeout.ShouldBe(TimeSpan.FromSeconds(3));
        registration.Tags.ShouldContain("ready");
        registration.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.NoContent, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable)]
    public async Task Ready_FollowsGatewayThroughConfiguredDaprEndpoint_AliveRemainsIndependent(
        HttpStatusCode gatewayStatus,
        HttpStatusCode expectedReady)
    {
        var handler = new CaptureHandler(gatewayStatus);
        using WebApplicationFactory<TenantsApi::Program> factory = new WebApplicationFactory<TenantsApi::Program>()
            .WithWebHostBuilder(builder =>
            {
                _ = builder.UseSetting("EventStore:Authentication:SigningKey", "readiness-test-signing-key-at-least-32-bytes");
                _ = builder.UseSetting("DAPR_HTTP_ENDPOINT", "http://localhost:4367");
                _ = builder.UseSetting("DAPR_API_TOKEN", "readiness-sidecar-token");
                builder.ConfigureServices(services =>
                    services.AddHttpClient(TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck.ClientName)
                        .ConfigurePrimaryHttpMessageHandler(() => handler));
            });
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage ready = await client.GetAsync("/ready", TestContext.Current.CancellationToken);
        using HttpResponseMessage alive = await client.GetAsync("/alive", TestContext.Current.CancellationToken);

        ready.StatusCode.ShouldBe(expectedReady);
        alive.StatusCode.ShouldBe(HttpStatusCode.OK);
        handler.Attempts.ShouldBe(1);
        handler.RequestUri.ShouldBe(new Uri("http://localhost:4367/ready"));
        handler.DaprAppId.ShouldBe("eventstore");
        handler.DaprApiToken.ShouldBe("readiness-sidecar-token");
    }

    [Theory]
    [InlineData("/alive")]
    [InlineData("/ready")]
    [InlineData("/health")]
    public async Task HttpProbes_DoNotRedirectToHttps(string path)
    {
        var handler = new CaptureHandler(HttpStatusCode.OK);
        using WebApplicationFactory<TenantsApi::Program> factory = new WebApplicationFactory<TenantsApi::Program>()
            .WithWebHostBuilder(builder =>
            {
                _ = builder.UseSetting("EventStore:Authentication:SigningKey", "readiness-test-signing-key-at-least-32-bytes");
                _ = builder.UseSetting("DAPR_HTTP_ENDPOINT", "http://localhost:4367");
                _ = builder.UseSetting("HTTPS_PORT", "8443");
                builder.ConfigureServices(services =>
                    services.AddHttpClient(TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck.ClientName)
                        .ConfigurePrimaryHttpMessageHandler(() => handler));
            });
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false,
        });

        using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_WhenGatewayCallThrows_ReturnsServiceUnavailable_AliveRemainsIndependent()
    {
        var handler = new CaptureHandler(HttpStatusCode.OK, throwOnSend: true);
        using WebApplicationFactory<TenantsApi::Program> factory = new WebApplicationFactory<TenantsApi::Program>()
            .WithWebHostBuilder(builder =>
            {
                _ = builder.UseSetting("EventStore:Authentication:SigningKey", "readiness-test-signing-key-at-least-32-bytes");
                _ = builder.UseSetting("DAPR_HTTP_ENDPOINT", "http://localhost:4367");
                builder.ConfigureServices(services =>
                    services.AddHttpClient(TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck.ClientName)
                        .ConfigurePrimaryHttpMessageHandler(() => handler));
            });
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage ready = await client.GetAsync("/ready", TestContext.Current.CancellationToken);
        using HttpResponseMessage alive = await client.GetAsync("/alive", TestContext.Current.CancellationToken);

        ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        alive.StatusCode.ShouldBe(HttpStatusCode.OK);
        handler.RequestUri.ShouldBe(new Uri("http://localhost:4367/ready"));
        var check = new TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck(
            factory.Services.GetRequiredService<IHttpClientFactory>());
        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        result.Status.ShouldBe(HealthStatus.Unhealthy);
        result.Description.ShouldBe("EventStore gateway /ready is unavailable.");
        result.Exception.ShouldBeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.NoContent, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable)]
    public async Task Ready_WithExplicitGatewayHealthEndpoint_FollowsGatewayWithoutInvocationHeaders(
        HttpStatusCode gatewayStatus,
        HttpStatusCode expectedReady)
    {
        var handler = new CaptureHandler(gatewayStatus);
        using WebApplicationFactory<TenantsApi::Program> factory = new WebApplicationFactory<TenantsApi::Program>()
            .WithWebHostBuilder(builder =>
            {
                _ = builder.UseSetting("EventStore:Authentication:SigningKey", "readiness-test-signing-key-at-least-32-bytes");
                _ = builder.UseSetting("DAPR_HTTP_ENDPOINT", "http://localhost:4367");
                _ = builder.UseSetting("DAPR_API_TOKEN", "readiness-sidecar-token");
                _ = builder.UseSetting("EventStore:GatewayReadiness:BaseAddress", "http://localhost:4368");
                builder.ConfigureServices(services =>
                    services.AddHttpClient(TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck.ClientName)
                        .ConfigurePrimaryHttpMessageHandler(() => handler));
            });
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage ready = await client.GetAsync("/ready", TestContext.Current.CancellationToken);
        using HttpResponseMessage alive = await client.GetAsync("/alive", TestContext.Current.CancellationToken);

        ready.StatusCode.ShouldBe(expectedReady);
        alive.StatusCode.ShouldBe(HttpStatusCode.OK);
        handler.RequestUri.ShouldBe(new Uri("http://localhost:4368/ready"));
        handler.DaprAppId.ShouldBeNull();
        handler.DaprApiToken.ShouldBeNull();
    }

    [Theory]
    [InlineData("text/plain", "Healthy", HealthStatus.Healthy)]
    [InlineData("text/html", "Healthy", HealthStatus.Unhealthy)]
    [InlineData("text/plain", "", HealthStatus.Unhealthy)]
    [InlineData("application/json", "{", HealthStatus.Unhealthy)]
    [InlineData("application/json", """{"status":"Healthy","results":{}}""", HealthStatus.Unhealthy)]
    [InlineData("application/json", """{"status":"Healthy","results":{"x":{"status":"Degraded"}}}""", HealthStatus.Unhealthy)]
    [InlineData("application/json", """{"status":"Degraded","results":{"x":{"status":"Degraded"}}}""", HealthStatus.Degraded)]
    public async Task GatewayResponseMustBeAConsistentReport(string media, string body, HealthStatus expected)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck.ClientName,
            client => client.BaseAddress = new Uri("http://localhost:4367"))
            .ConfigurePrimaryHttpMessageHandler(() => new CaptureHandler(HttpStatusCode.OK, media: media, body: body));
        using var provider = services.BuildServiceProvider();
        var check = new TenantsApi::Hexalith.Tenants.Api.Services.EventStoreGatewayReadinessHealthCheck(
            provider.GetRequiredService<IHttpClientFactory>());
        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        result.Status.ShouldBe(expected);
        result.Exception.ShouldBeNull();
    }

    private sealed class CaptureHandler(HttpStatusCode status, bool throwOnSend = false, string media = "text/plain", string body = "Healthy") : HttpMessageHandler
    {
        public int Attempts { get; private set; }

        public Uri? RequestUri { get; private set; }

        public string? DaprAppId { get; private set; }

        public string? DaprApiToken { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Attempts++;
            RequestUri = request.RequestUri;
            DaprAppId = request.Headers.TryGetValues("dapr-app-id", out IEnumerable<string>? values)
                ? values.Single()
                : null;
            DaprApiToken = request.Headers.TryGetValues("dapr-api-token", out IEnumerable<string>? tokenValues)
                ? tokenValues.Single()
                : null;
            if (throwOnSend)
            {
                throw new InvalidOperationException("Gateway unavailable.");
            }

            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, media) });
        }
    }
}
