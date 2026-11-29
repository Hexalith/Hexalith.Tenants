using System.Text.Json;

using Hexalith.Tenants.Client.Registration;

namespace Hexalith.Tenants.Sample;

/// <summary>Preserves the Dapr pub/sub component through CloudEvent unwrapping.</summary>
internal static class TenantEventCloudEvents
{
    /// <summary>Forwards the component name from the structured event before Dapr unwraps its payload.</summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <returns>A task that completes after the request is processed.</returns>
    internal static async Task ForwardPubSubNameAsync(HttpContext context, RequestDelegate next)
    {
        const string header = "Cloudevent.pubsubname";
        HttpRequest request = context.Request;
        if (HttpMethods.IsPost(request.Method)
            && request.Path == TenantServiceCollectionExtensions.SubscriptionRoute
            && request.ContentType?.StartsWith("application/cloudevents+json", StringComparison.OrdinalIgnoreCase) == true)
        {
            // Dapr excludes pubsubname from header forwarding. Use the structured event's value.
            _ = request.Headers.Remove(header);
            request.EnableBuffering();
            try
            {
                using JsonDocument document = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted)
                    .ConfigureAwait(false);
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("pubsubname", out JsonElement component)
                    && component.ValueKind == JsonValueKind.String)
                {
                    request.Headers[header] = component.GetString();
                }
            }
            catch (JsonException)
            {
                // Leave malformed events for the CloudEvents middleware to reject.
            }
            finally
            {
                request.Body.Position = 0;
            }
        }

        await next(context).ConfigureAwait(false);
    }
}
