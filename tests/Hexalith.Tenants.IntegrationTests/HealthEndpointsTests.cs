using System.Net;

using Hexalith.Tenants.Configuration;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

/// <summary>
/// Story 7.5 AC1 — deterministic readiness/liveness coverage for the Tenants host.
/// </summary>
/// <remarks>
/// <para>
/// Infrastructure-free: the host boots in-memory through <see cref="WebApplicationFactory{T}"/>
/// and the DAPR state-store readiness check is replaced with a deterministic stub. This proves the
/// endpoint contract — <c>/ready</c> reflects dependency readiness, <c>/alive</c> reflects process
/// liveness — without requiring a live DAPR sidecar.
/// </para>
/// <para>
/// Required readiness dependency list for Tenants: the DAPR sidecar/state store
/// (<c>dapr-statestore-tenants</c>, tag <c>ready</c>) that backs runtime actor and projection state.
/// EventStore service-invocation readiness is intentionally NOT probed by <c>/ready</c> — it is a
/// downstream service whose availability is proven by the DAPR end-to-end command/query tests and
/// the deployment smoke lane (Story 7.6C), so readiness stays a bounded local-dependency check that
/// never calls command-processing endpoints.
/// </para>
/// </remarks>
public class HealthEndpointsTests {
    private const string TenantsStateStoreHealthCheckName = "dapr-statestore-tenants";

    [Fact]
    public void Readiness_registers_dapr_statestore_dependency_check_as_unhealthy_on_failure() {
        using var factory = new WebApplicationFactory<TenantBootstrapOptions>();

        HealthCheckServiceOptions options = factory.Services
            .GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;

        HealthCheckRegistration registration = options.Registrations
            .Where(r => r.Name == TenantsStateStoreHealthCheckName)
            .ShouldHaveSingleItem();
        registration.Tags.ShouldContain("ready");
        // Readiness failure must classify as Unhealthy (→ HTTP 503), never Degraded (→ HTTP 200).
        registration.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task Ready_returns_503_when_readiness_dependency_is_unhealthy() {
        await using var factory = new HealthWebApplicationFactory(HealthStatus.Unhealthy);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/ready").ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Ready_returns_200_when_readiness_dependency_is_healthy() {
        await using var factory = new HealthWebApplicationFactory(HealthStatus.Healthy);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/ready").ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Alive_stays_200_while_ready_fails_so_liveness_is_distinct_from_readiness() {
        await using var factory = new HealthWebApplicationFactory(HealthStatus.Unhealthy);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage aliveResponse = await client.GetAsync("/alive").ConfigureAwait(true);
        using HttpResponseMessage readyResponse = await client.GetAsync("/ready").ConfigureAwait(true);

        // Liveness must not depend on DAPR/EventStore — the process is up even when a dependency is down,
        // so an orchestrator restarts on liveness failure but only withholds traffic on readiness failure.
        aliveResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        readyResponse.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    /// <summary>Verifies that development liveness omits downstream readiness diagnostics.</summary>
    [Fact]
    public async Task AliveInDevelopmentReturnsOnlyTheProcessHealthStatusAsync()
    {
        await using var factory = new HealthWebApplicationFactory(
            HealthStatus.Unhealthy,
            environment: "Development",
            description: "Synthetic readiness failure");
        using HttpClient client = factory.CreateClient();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        using HttpResponseMessage response = await client.GetAsync("/alive", cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(cancellationToken)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Ready_development_json_response_is_support_safe_and_hides_exception_internals() {
        // A failing dependency's health data can carry raw adapter internals or stack traces.
        // The development JSON response (exposed by MapDefaultEndpoints) must surface the dependency
        // category — status and a bounded reason — but never the raw diagnostic internals.
        const string rawExceptionMarker = "RAW-EXCEPTION-MARKER-12345";
        const string compactJwtShape = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ1c2VyIn0.signature";
        const string bearerTokenShape = "Bearer token-material-placeholder";
        const string connectionStringMarker = "AccountKey=";
        const string redisConnectionMarker = "redis://";
        const string privateAddressShape = "10.1.2.3";
        const string issuerUrlShape = "https://identity.example.test/realms/hexalith";
        const string tenantIdentifierShape = "tenant-prod-001";
        const string userIdentifierShape = "user@example.test";
        string unsafeDiagnostic = string.Join(
            ' ',
            compactJwtShape,
            bearerTokenShape,
            connectionStringMarker + "secret-value",
            redisConnectionMarker + "cache.internal:6379",
            privateAddressShape,
            issuerUrlShape,
            tenantIdentifierShape,
            userIdentifierShape);
        IReadOnlyDictionary<string, object> unsafeData = new Dictionary<string, object>(StringComparer.Ordinal) {
            ["rawException"] = rawExceptionMarker,
            ["dependencyDetail"] = unsafeDiagnostic,
            ["token"] = compactJwtShape,
            ["connection"] = connectionStringMarker + "secret-value",
            ["tenant"] = tenantIdentifierShape,
        };
        await using var factory = new HealthWebApplicationFactory(
            HealthStatus.Unhealthy,
            environment: "Development",
            description: "DAPR state store is unreachable",
            exception: new InvalidOperationException("Synthetic readiness failure"),
            data: unsafeData);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/ready").ConfigureAwait(true);
        string body = await response.Content.ReadAsStringAsync().ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
        body.ShouldContain("Unhealthy");
        body.ShouldNotContain("DAPR state store is unreachable");
        body.ShouldContain("unavailable");
        body.ShouldNotContain("description");
        // Never leak the failing dependency's exception message or stack trace.
        body.ShouldNotContain(rawExceptionMarker);
        body.ShouldNotContain("StackTrace", Case.Insensitive);
        body.ShouldNotContain("InvalidOperationException");
        body.ShouldNotContain("Synthetic readiness failure");
        body.ShouldNotContain(compactJwtShape);
        body.ShouldNotContain(bearerTokenShape);
        body.ShouldNotContain(connectionStringMarker);
        body.ShouldNotContain(redisConnectionMarker);
        body.ShouldNotContain(privateAddressShape);
        body.ShouldNotContain(issuerUrlShape);
        body.ShouldNotContain(tenantIdentifierShape);
        body.ShouldNotContain(userIdentifierShape);
        body.ShouldNotContain("rawException");
        body.ShouldNotContain("dependencyDetail");
        body.ShouldNotContain("token");
        body.ShouldNotContain("connection");
    }

    /// <summary>
    /// Boots the real Tenants host but swaps every readiness-tagged ("ready") health check for a
    /// deterministic stub reporting <paramref name="readinessStatus"/> (optionally with a
    /// <paramref name="description"/> and failing <paramref name="exception"/>), leaving the liveness
    /// ("live") self check untouched. <paramref name="environment"/> selects the host environment so
    /// tests can exercise the development JSON response writer.
    /// </summary>
    private sealed class HealthWebApplicationFactory(
        HealthStatus readinessStatus,
        string? environment = null,
        string? description = null,
        Exception? exception = null,
        IReadOnlyDictionary<string, object>? data = null)
        : WebApplicationFactory<TenantBootstrapOptions> {
        protected override void ConfigureWebHost(IWebHostBuilder builder) {
            if (environment is not null) {
                _ = builder.UseEnvironment(environment);
            }

            _ = builder.ConfigureServices(services
                => services.Configure<HealthCheckServiceOptions>(options => {
                    List<HealthCheckRegistration> readyChecks = options.Registrations
                        .Where(r => r.Tags.Contains("ready"))
                        .ToList();
                    foreach (HealthCheckRegistration check in readyChecks) {
                        _ = options.Registrations.Remove(check);
                    }

                    options.Registrations.Add(new HealthCheckRegistration(
                        TenantsStateStoreHealthCheckName,
                        _ => new StubReadinessCheck(readinessStatus, description, exception, data),
                        HealthStatus.Unhealthy,
                        ["ready"]));
                }));
        }
    }

    private sealed class StubReadinessCheck(
        HealthStatus status,
        string? description = null,
        Exception? exception = null,
        IReadOnlyDictionary<string, object>? data = null) : IHealthCheck {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context, CancellationToken cancellationToken = default)
            => Task.FromResult(new HealthCheckResult(status, description, exception, data));
    }
}
