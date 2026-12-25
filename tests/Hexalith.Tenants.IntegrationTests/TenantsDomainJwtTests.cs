using System.Security.Cryptography;

using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Tenants.Configuration;
using Hexalith.Tenants.Tests;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests;

public sealed class TenantsDomainJwtTests : JwtHostTests<TenantBootstrapOptions>
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DedicatedWorkloadKeyRequiresItsOwnAllowlist(bool configured)
    {
        const string dedicated = EventStoreWorkloadAuthenticationDefaults.DedicatedJwtContractSection;
        using var application = new WebApplicationFactory<TenantBootstrapOptions>();
        using var host = application.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("APP_API_TOKEN", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            builder.UseSetting("EventStore:DomainService:AppId", "tenants");
            builder.UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", "HS256");
            builder.UseSetting($"{dedicated}:Issuer", "workload-issuer");
            builder.UseSetting($"{dedicated}:Audience", "tenants");
            builder.UseSetting($"{dedicated}:SigningKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            if (configured)
            {
                builder.UseSetting($"{dedicated}:AllowedAlgorithms:0", "HS256");
            }
        });

#if HEXALITH_TENANTS_EVENTSTORE_76
        if (!configured)
        {
            var failure = StartupFailure(host).ShouldBeOfType<OptionsValidationException>();
            failure.Message.ShouldContain($"{dedicated}:AllowedAlgorithms");
            return;
        }
#endif
        JwtBearerOptions receiver = host.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(EventStoreWorkloadAuthenticationDefaults.WorkloadScheme);
        ConfigureWorkloadJwtBearerOptions.IsConfigured(receiver).ShouldBe(configured);
        if (configured)
        {
            receiver.TokenValidationParameters.ValidIssuer.ShouldBe("workload-issuer");
        }
    }
}
