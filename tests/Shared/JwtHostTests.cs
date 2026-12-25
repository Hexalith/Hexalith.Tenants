using System.Security.Cryptography;
using System.Text;

using Hexalith.EventStore.ServiceDefaults.Authentication;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Tokens;

using Shouldly;

namespace Hexalith.Tenants.Tests;

/// <summary>Exercise each host's real receiver in all supported signing modes with disposable keys.</summary>
public abstract class JwtHostTests<THost> where THost : class
{
    private const string Authority = "https://identity.example.test";
    private const string Audience = "tenants-test";

    protected virtual string Section => "Authentication:JwtBearer";

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Staging", false)]
    [InlineData("Development", true)]
    [InlineData("Staging", true)]
    [InlineData("Production", true)]
    public async Task EveryModeRejectsInvalidCredentials(string environment, bool authority)
    {
        using RSA rsa = RSA.Create(2048);
        using RSA other = RSA.Create(2048);
        string secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        SecurityKey key = authority ? new RsaSecurityKey(rsa) : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        SecurityKey wrong = authority ? new RsaSecurityKey(other) : new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
        Dictionary<string, string?> settings = CreateSettings();
        if (!authority)
        {
            settings[$"{Section}:Authority"] = null;
            settings[$"{Section}:SigningKey"] = secret;
            settings[$"{Section}:AllowedAlgorithms:0"] = "HS256";
            settings[$"{Section}:AllowInsecureSymmetricKey"] = (environment == "Staging").ToString();
        }

        using var host = CreateHost(settings, environment);
#if HEXALITH_TENANTS_EVENTSTORE_76
        // This SDK exposes the validator but has no versioned host inventory.
        JwtBearerOptions bearer = host.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get("Bearer");
        bearer.Events.OnTokenValidated.ShouldBe(HumanClaimsNormalization.OnHumanTokenValidatedAsync);
        bearer.TokenValidationParameters.IgnoreTrailingSlashWhenValidatingAudience.ShouldBeFalse();
#else
        host.Services.GetRequiredService<JwtHostInventory>().Report.ShouldContainKey("Bearer/human-bearer");
#endif
        if (authority)
        {
            var metadata = new OpenIdConnectConfiguration { Issuer = Authority };
            metadata.SigningKeys.Add(key);
            host.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get("Bearer").ConfigurationManager =
                new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
        }

        foreach (string scenario in new[] { "valid", "algorithm", "issuer", "audience", "trailing-slash", "signature", "expired", "role", "tenant" })
        {
            DateTime now = DateTime.UtcNow;
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = scenario == "issuer" ? Authority + "/other" : Authority,
                Audience = scenario switch { "audience" => "other", "trailing-slash" => Audience + "/", _ => Audience },
                IssuedAt = now.AddMinutes(-5), NotBefore = now.AddMinutes(-5),
                Expires = scenario == "expired" ? now.AddMinutes(-2) : now.AddMinutes(2),
                SigningCredentials = new(scenario == "signature" ? wrong : key, authority
                    ? scenario == "algorithm" ? "RS384" : "RS256"
                    : scenario == "algorithm" ? "HS512" : "HS256"),
                Claims = new Dictionary<string, object>
                {
                    ["sub"] = "subject",
                    ["role"] = scenario == "role" ? true : "Reader",
                    ["eventstore:tenant"] = scenario == "tenant" ? "*" : "tenant-one",
                },
            };
            using IServiceScope scope = host.Services.CreateScope();
            var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            http.Request.Headers.Authorization = "Bearer " + new JsonWebTokenHandler().CreateToken(descriptor);
            AuthenticateResult result = await http.AuthenticateAsync("Bearer");
            result.Succeeded.ShouldBe(scenario == "valid", scenario);
        }
    }

    [Fact]
    public void SymmetricModeRequiresTheExplicitAllowlist()
    {
        Dictionary<string, string?> settings = CreateSettings();
        settings[$"{Section}:Authority"] = null;
        settings[$"{Section}:SigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        settings[$"{Section}:AllowInsecureSymmetricKey"] = "true";
        settings.Remove($"{Section}:AllowedAlgorithms:0");
        using var host = CreateHost(settings, "Staging");
        Exception failure = StartupFailure(host);
        failure.ToString().ShouldContain("AllowedAlgorithms");
    }

    [Fact]
    public void UnverifiableInventoryPinsPreventStartup()
    {
        Dictionary<string, string?> settings = CreateSettings();
        settings["Authentication:JwtInventory:Contract"] = "unrecognized-contract";
        using var host = CreateHost(settings, "Production");
        Exception failure = StartupFailure(host);
        failure.ToString().ShouldContain("inventory");
    }

    [Theory]
    [InlineData("Staging", false)]
    [InlineData("Production", true)]
    [InlineData("Production", false)]
    public void SymmetricSigningPostureIsEnforcedBeforeServing(string environment, bool allow)
    {
        string secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Dictionary<string, string?> settings = CreateSettings();
        settings[$"{Section}:Authority"] = null;
        settings[$"{Section}:SigningKey"] = secret;
        settings[$"{Section}:AllowedAlgorithms:0"] = "HS256";
        settings[$"{Section}:AllowInsecureSymmetricKey"] = allow.ToString();
        using var host = CreateHost(settings, environment);
        Exception failure = StartupFailure(host);
        failure.ToString().ShouldContain(environment == "Production" ? "forbidden in Production" : "Development-only");
        failure.ToString().ShouldNotContain(secret);
    }

    internal static Exception StartupFailure(WebApplicationFactory<THost> host)
    {
        // The entry point can dispose its provider before WebApplicationFactory observes the
        // startup exception. In that case recover the original error from this host only.
        using var errors = new StartupErrors();
        using var observed = host.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(errors)));
        Exception failure = Record.Exception(() => { _ = observed.Services; }).ShouldNotBeNull();
        return failure is ObjectDisposedException ? errors.Failure ?? failure : failure;
    }

    private sealed class StartupErrors : ILoggerProvider, ILogger
    {
        public Exception? Failure { get; private set; }

        public ILogger CreateLogger(string categoryName)
            => categoryName == "Microsoft.Extensions.Hosting.Internal.Host" ? this : NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;
        public void Dispose() { }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Failure ??= exception;
            }
        }
    }

    private Dictionary<string, string?> CreateSettings() => new()
    {
        [$"{Section}:Authority"] = Authority,
        [$"{Section}:Issuer"] = Authority,
        [$"{Section}:Audience"] = Audience,
        [$"{Section}:SigningKey"] = null,
        [$"{Section}:AllowedAlgorithms:0"] = SecurityAlgorithms.RsaSha256,
        [$"{Section}:RequireHttpsMetadata"] = "true",
        ["APP_API_TOKEN"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
        ["EventStore:DomainService:AppId"] = "tenants",
        ["EventStore:DataProtection:PersistToStateStore"] = "false",
        ["Authentication:RouteCatalogWorkload:Audience"] = "tenants",
        ["Authentication:RouteCatalogWorkload:AllowedCallers:0"] = "eventstore",
    };

    private static WebApplicationFactory<THost> CreateHost(Dictionary<string, string?> settings, string environment)
        => new WebApplicationFactory<THost>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            foreach ((string name, string? value) in settings)
            {
                builder.UseSetting(name, value ?? string.Empty);
            }
        });
}
