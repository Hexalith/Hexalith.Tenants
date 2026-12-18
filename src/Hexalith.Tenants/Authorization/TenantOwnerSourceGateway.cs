using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Tenants.Authorization;

/// <summary>Reads only Tenants' own source streams through the bound EventStore workload route.</summary>
internal sealed class TenantOwnerSourceGateway(
    HttpClient http, IWorkloadAssertionIssuer issuer, IConfiguration configuration, TimeProvider clock) : IEventStoreGatewayClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<StreamReadPage> ReadStreamAsync(StreamReadRequest request, CancellationToken cancellationToken = default)
    {
        if ((request.Domain != "tenants" && (request.Domain != "global-administrators" || request.AggregateId != "global-administrators")) || request.Tenant != "system" ||
            string.IsNullOrWhiteSpace(request.AggregateId) ||
            configuration["Authentication:BoundStreamRead:PrivateKey"] is not { Length: > 0 } key)
        {
            throw new InvalidOperationException("Tenant owner source scope is unavailable.");
        }

        string platformScope = request.Domain == TenantIdentity.Domain
            ? TenantPlatformScopes.Tenants : TenantPlatformScopes.GlobalAdministrators;
        StreamReadRequest outbound = request with { Tenant = platformScope };

        string caller = configuration["Authentication:WorkloadIssuer:Workload"] ?? "tenants";
        if (string.IsNullOrWhiteSpace(caller)) throw new InvalidOperationException("Tenant source caller is unavailable.");
        string proof;
        try
        {
            proof = BoundStreamReadProof.Issue(outbound, caller, key, clock.GetUtcNow());
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or CryptographicException)
        {
            throw new InvalidOperationException("Tenant source key is unavailable.", exception);
        }

        string? assertion = await issuer.IssueAsync(new WorkloadAssertionRequest("eventstore", "eventstore:stream-read"),
            cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(assertion)) { throw new InvalidOperationException("Tenant source assertion is unavailable."); }
        using HttpRequestMessage message = new(HttpMethod.Post, "api/v1/streams/read/workload")
        {
            Content = JsonContent.Create(outbound, options: JsonOptions),
        };
        message.Headers.Add("X-Hexalith-Scope", platformScope);
        message.Headers.TryAddWithoutValidation(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, assertion);
        message.Headers.TryAddWithoutValidation(BoundStreamReadProof.HeaderName, proof);
        using HttpResponseMessage response = await http.SendAsync(message, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        StreamReadPage? page = await response.Content.ReadFromJsonAsync<StreamReadPage>(JsonOptions, cancellationToken).ConfigureAwait(false);
        if (page is null || page.Tenant != request.Tenant || page.Domain != request.Domain || page.AggregateId != request.AggregateId)
        {
            throw new InvalidOperationException("Tenant source page is mismatched.");
        }

        return page;
    }

    public Task<SubmitCommandResponse> SubmitCommandAsync(SubmitCommandRequest request, CancellationToken cancellationToken = default)
        => Task.FromException<SubmitCommandResponse>(new NotSupportedException());

    public Task<CommandStatusQueryResponse?> GetCommandStatusAsync(string messageId, CancellationToken cancellationToken = default)
        => Task.FromException<CommandStatusQueryResponse?>(new NotSupportedException());

    public Task<EventStoreQueryResult> SubmitQueryAsync(SubmitQueryRequest request, string? ifNoneMatch = null, CancellationToken cancellationToken = default)
        => Task.FromException<EventStoreQueryResult>(new NotSupportedException());

    public Task<EventStoreQueryResult<T>> SubmitQueryAsync<T>(SubmitQueryRequest request, string? ifNoneMatch = null, CancellationToken cancellationToken = default)
        => Task.FromException<EventStoreQueryResult<T>>(new NotSupportedException());
}
