using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hexalith.Tenants.Compatibility;

/// <summary>Limits the older SDK's development response to bounded, public fields.</summary>
internal static class EventStore76Health
{
    /// <summary>Writes aggregate and dependency states without provider-controlled text.</summary>
    internal static Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        int number = 0;
        var results = report.Entries.OrderBy(static pair => pair.Value.Status).Take(64).ToDictionary(
            _ => $"dependency-{++number}",
            entry => new
            {
                status = entry.Value.Status.ToString(),
                duration = entry.Value.Duration,
                reason = entry.Value.Status switch
                {
                    HealthStatus.Healthy => "ok",
                    HealthStatus.Degraded => "degraded",
                    _ => "unavailable",
                },
            });
        return context.Response.WriteAsJsonAsync(new { status = report.Status.ToString(), results }, context.RequestAborted);
    }
}
