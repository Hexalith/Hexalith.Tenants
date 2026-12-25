using System.Net;
using System.Text;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Subscriptions;
using Hexalith.Tenants.Client.Projections;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.Tenants.Sample.Tests.Registration;

public sealed class SampleSubscriptionHostTests
{
    [Theory]
    [InlineData("pubsub", HttpStatusCode.OK, true)]
    [InlineData("other-component", HttpStatusCode.ServiceUnavailable, false)]
    public async Task SubscriptionUsesTheComponentFromTheAuthenticatedCloudEvent(
        string component,
        HttpStatusCode expected,
        bool memberAdded)
    {
        const string channelToken = "sample-test-channel-token";
        const string tenantId = "sample-tenant";
        const string memberId = "reader";

        await using var factory = JwtFactory()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development")
                .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?> { ["APP_API_TOKEN"] = channelToken })));
        using HttpClient client = factory.CreateClient();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ITenantProjectionStore store = factory.Services.GetRequiredService<ITenantProjectionStore>();
        await store.SaveAsync(new TenantLocalState { TenantId = tenantId, Status = TenantStatus.Active }, cancellationToken);

        var payload = new UserAddedToTenant(tenantId, memberId, TenantRole.TenantReader);
        string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
        var envelope = new EventStoreDomainEventEnvelope(
            messageId, tenantId, "system", typeof(UserAddedToTenant).FullName!, 1,
            DateTimeOffset.UtcNow, messageId, "json", JsonSerializer.SerializeToUtf8Bytes(payload))
        {
            Domain = "tenants",
        };
        var cloudEvent = new
        {
            id = messageId,
            source = "hexalith-eventstore/system/tenants",
            topic = "tenants.events",
            pubsubname = component,
            type = envelope.EventTypeName,
            specversion = "1.0",
            datacontenttype = "application/json",
            data = envelope,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/tenants/events")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(cloudEvent, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                Encoding.UTF8,
                "application/cloudevents+json"),
        };
        request.Headers.TryAddWithoutValidation("dapr-api-token", channelToken).ShouldBeTrue();
        request.Headers.TryAddWithoutValidation("cloudevent.pubsubname", "pubsub").ShouldBeTrue();

        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(expected);
        TenantLocalState projection = (await store.GetAsync(tenantId, cancellationToken)).ShouldNotBeNull();
        projection.Members.ContainsKey(memberId).ShouldBe(memberAdded);
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Staging", HttpStatusCode.NotFound)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task TeachingRoutesExposeSeededProjectionOnlyInDevelopment(string environment, HttpStatusCode expected)
    {
        await using var factory = JwtFactory()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using HttpClient client = factory.CreateClient();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await factory.Services.GetRequiredService<ITenantProjectionStore>().SaveAsync(new TenantLocalState
        {
            TenantId = "sample-tenant",
            Status = TenantStatus.Active,
            Members = { ["reader"] = TenantRole.TenantReader },
            Configuration = { ["sample.theme"] = "blue", ["other.plan"] = "hidden" },
        }, cancellationToken);

        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        if (environment == "Development")
        {
            using var refused = await client.GetAsync("/access/sample-tenant/reader", cancellationToken);
            refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            var options = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>>().Get("Bearer");

            var key = new Microsoft.IdentityModel.Tokens.RsaSecurityKey(rsa);
            var metadata = new Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration { Issuer = "https://issuer.example.test" };
            metadata.SigningKeys.Add(key);
            options.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration>(metadata);
            string jwt = new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().CreateToken(new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
            {
                Issuer = metadata.Issuer, Audience = "sample", Expires = DateTime.UtcNow.AddMinutes(2),
                SigningCredentials = new(key, "RS256"),
                Claims = new Dictionary<string, object> { ["sub"] = "reader", ["eventstore:tenant"] = "sample-tenant" },
            });
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);
        }

        using HttpResponseMessage access = await client.GetAsync("/access/sample-tenant/reader", cancellationToken);
        using HttpResponseMessage configuration = await client.GetAsync("/configuration/sample-tenant/sample", cancellationToken);
        access.StatusCode.ShouldBe(expected);
        configuration.StatusCode.ShouldBe(expected);
        if (expected == HttpStatusCode.OK)
        {
            using JsonDocument decision = JsonDocument.Parse(await access.Content.ReadAsStringAsync(cancellationToken));
            decision.RootElement.GetProperty("access").GetString().ShouldBe("granted");
            using JsonDocument settings = JsonDocument.Parse(await configuration.Content.ReadAsStringAsync(cancellationToken));
            settings.RootElement.GetProperty("configuration").EnumerateObject().Single().Value.GetString().ShouldBe("blue");
        }

        using HttpResponseMessage health = await client.GetAsync("/alive", cancellationToken);
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SubscriptionDiscoveryRequiresTheConfiguredSidecarChannelToken()
    {
        const string channelToken = "sample-test-channel-token";
        await using var factory = JwtFactory()
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["APP_API_TOKEN"] = channelToken,
                })));
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage missing = await client.GetAsync("/dapr/subscribe", TestContext.Current.CancellationToken);
        missing.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var wrongRequest = new HttpRequestMessage(HttpMethod.Get, "/dapr/subscribe");
        wrongRequest.Headers.TryAddWithoutValidation("dapr-api-token", "wrong-token").ShouldBeTrue();
        using HttpResponseMessage wrong = await client.SendAsync(wrongRequest, TestContext.Current.CancellationToken);
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var validRequest = new HttpRequestMessage(HttpMethod.Get, "/dapr/subscribe");
        validRequest.Headers.TryAddWithoutValidation("dapr-api-token", channelToken).ShouldBeTrue();
        using HttpResponseMessage valid = await client.SendAsync(validRequest, TestContext.Current.CancellationToken);
        valid.StatusCode.ShouldBe(HttpStatusCode.OK);
        using JsonDocument subscriptions = JsonDocument.Parse(
            await valid.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        subscriptions.RootElement.ValueKind.ShouldBe(JsonValueKind.Array);
        subscriptions.RootElement.EnumerateArray().Any(subscription =>
            subscription.GetProperty("pubsubName").GetString() == "pubsub"
            && subscription.GetProperty("topic").GetString() == "tenants.events"
            && subscription.GetProperty("route").GetString()?.TrimStart('/') == "tenants/events").ShouldBeTrue();

        using var eventRequest = new HttpRequestMessage(HttpMethod.Post, "/tenants/events")
        {
            Content = new StringContent(
                "{\"specversion\":\"1.0\",\"type\":\"hexalith.test\",\"source\":\"test\",\"id\":\"test-event\",\"data\":{}}",
                System.Text.Encoding.UTF8,
                "application/cloudevents+json"),
        };
        using HttpResponseMessage eventWithoutChannel = await client.SendAsync(
            eventRequest,
            TestContext.Current.CancellationToken);
        eventWithoutChannel.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static WebApplicationFactory<global::Program> JwtFactory() =>
        new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder => builder
            .UseSetting("Authentication:JwtBearer:Authority", "https://issuer.example.test")
            .UseSetting("Authentication:JwtBearer:Issuer", "https://issuer.example.test")
            .UseSetting("Authentication:JwtBearer:Audience", "sample")
            .UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", "RS256"));
}

public sealed class TenantsSampleJwtTests : Hexalith.Tenants.Tests.JwtHostTests<Hexalith.Tenants.Sample.Handlers.SampleLoggingEventHandler>;
