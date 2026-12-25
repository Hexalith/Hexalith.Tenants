using Hexalith.EventStore.ServiceDefaults.Authentication;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Hexalith.Tenants.Compatibility;

/// <summary>Bind the published 7.6 SDK without claiming support for the later host inventory.</summary>
internal static class EventStore76Authentication
{
    internal static void AddHumanBearer(this WebApplicationBuilder builder, bool setDefault = true)
    {
        IServiceCollection services = builder.Services;
        services.AddOptions<JwtBearerAuthenticationOptions>()
            .BindConfiguration(EventStoreWorkloadAuthenticationDefaults.JwtContractSection)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtBearerAuthenticationOptions>, ValidateJwtBearerAuthenticationOptions>();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearerAuthenticationOptions>();
        (setDefault ? services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme) : services.AddAuthentication())
            .AddJwtBearer();
        builder.RequireExplicitBearerSettings();
    }

    internal static void RequireExplicitBearerSettings(this WebApplicationBuilder builder, string? alternateSection = null)
    {
        IConfiguration configuration = builder.Configuration;
        const string primary = EventStoreWorkloadAuthenticationDefaults.JwtContractSection;
        const string dedicated = EventStoreWorkloadAuthenticationDefaults.DedicatedJwtContractSection;

        // Select the same section as the API when the final configuration providers are available.
        bool HasAlgorithms(string path, string? fallback = null)
        {
            IConfigurationSection section = configuration.GetSection(path);
            if (fallback is not null && !section.Exists())
            {
                section = configuration.GetSection(fallback);
            }

            return section.GetSection("AllowedAlgorithms").Get<string[]>() is { Length: > 0 };
        }

        // 7.6 otherwise infers HS256 when the algorithm list is absent. Its public contract
        // still owns key posture, algorithm membership, issuer, audience and lifetime.
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .PostConfigure(options => options.Events.OnTokenValidated = HumanClaimsNormalization.OnHumanTokenValidatedAsync)
            .Validate(_ => HasAlgorithms(primary, alternateSection),
                "Bearer AllowedAlgorithms requires an explicit allowlist.")
            .Validate(_ => string.IsNullOrWhiteSpace(configuration[$"{dedicated}:SigningKey"]) || HasAlgorithms(dedicated),
                $"{dedicated}:AllowedAlgorithms requires an explicit allowlist.")
            .Validate(_ => !configuration.GetSection("Authentication:JwtInventory").Exists(),
                "The installed EventStore SDK cannot verify JWT inventory pins.")
            .ValidateOnStart();

        builder.Services.PostConfigureAll<JwtBearerOptions>(options =>
        {
            TokenValidationParameters parameters = options.TokenValidationParameters;
            if (parameters.ValidIssuer is { Length: > 0 } issuer)
            {
                parameters.IssuerValidator = (value, _, _) => value == issuer ? value : throw new SecurityTokenInvalidIssuerException();
                parameters.IgnoreTrailingSlashWhenValidatingAudience = false;
            }
        });
    }

    internal static void UseUiBearer(this WebApplication app)
    {
        app.UseAuthentication();
        app.Use(async (http, next) =>
        {
            IHeaderDictionary headers = http.Request.Headers;
            if (headers.ContainsKey(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName)
                || (headers.ContainsKey("Authorization") && (headers.Authorization.Count != 1
                    || (await http.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme).ConfigureAwait(false)).Principal is not { } principal
                    || !EventStoreHttpHostSecurityExtensions.IsHuman(principal))))
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await next(http).ConfigureAwait(false);
        });
    }
}
