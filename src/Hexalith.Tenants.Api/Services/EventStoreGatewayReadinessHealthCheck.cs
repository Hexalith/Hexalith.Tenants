using System.Net;
using System.Text.Json;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hexalith.Tenants.Api.Services;

/// <summary>Checks the EventStore gateway readiness through the configured health endpoint or this API's Dapr sidecar.</summary>
public sealed class EventStoreGatewayReadinessHealthCheck(IHttpClientFactory clients) : IHealthCheck
{
    /// <summary>The named Dapr invocation client used for the readiness request.</summary>
    public const string ClientName = "eventstore-gateway-readiness";

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpClient client = clients.CreateClient(ClientName);
            using HttpResponseMessage response = await client.GetAsync("/ready", cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                return HealthCheckResult.Unhealthy();
            }

            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return response.Content.Headers.ContentType?.MediaType switch
            {
                "text/plain" when body == "Healthy" => HealthCheckResult.Healthy(),
                "text/plain" when body == "Degraded" => HealthCheckResult.Degraded(),
                "application/json" => ReadDevelopmentReport(body),
                _ => HealthCheckResult.Unhealthy(),
            };
        }
        catch (Exception)
        {
            // Do not pass provider text or exceptions to the framework health logger.
            return HealthCheckResult.Unhealthy("EventStore gateway /ready is unavailable.");
        }
    }

    private static HealthCheckResult ReadDevelopmentReport(string body)
    {
        using var report = JsonDocument.Parse(body, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var results = report.RootElement.GetProperty("results").EnumerateObject();
        HealthStatus aggregate = HealthStatus.Healthy;
        int count = 0;
        foreach (var check in results)
        {
            if (++count > 64) return HealthCheckResult.Unhealthy();
            switch (check.Value.GetProperty("status").GetString())
            {
                case "Healthy": break;
                case "Degraded": aggregate = HealthStatus.Degraded; break;
                default: return HealthCheckResult.Unhealthy();
            }
        }
        return count > 0 && report.RootElement.GetProperty("status").GetString() == aggregate.ToString()
            ? new HealthCheckResult(aggregate)
            : HealthCheckResult.Unhealthy();
    }
}
