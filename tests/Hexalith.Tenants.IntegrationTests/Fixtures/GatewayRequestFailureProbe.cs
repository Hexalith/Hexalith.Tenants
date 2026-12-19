using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Hexalith.Tenants.IntegrationTests.Fixtures;

/// <summary>Observes request failures before the Gateway redacts diagnostics in the isolated test host.</summary>
internal sealed class GatewayRequestFailureProbe : IExceptionHandler
{
    /// <summary>Gets only the throwing type and method, without retaining the exception or request.</summary>
    internal string? Operation { get; private set; }

    /// <inheritdoc/>
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is NullReferenceException && exception.TargetSite is { DeclaringType: { } component } method)
        {
            Operation ??= component.DeclaringType is { } owner
                ? $"{owner.Name}.{component.Name}.{method.Name}"
                : $"{component.Name}.{method.Name}";
        }

        // Always leave the response and logging to the published handlers.
        return ValueTask.FromResult(false);
    }
}
