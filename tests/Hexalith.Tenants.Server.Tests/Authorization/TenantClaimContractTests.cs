using System.Security.Claims;
using System.Text.Json;

using Hexalith.EventStore.Authentication;
using Hexalith.EventStore.Authorization;
using Hexalith.EventStore.Contracts.Authorization;
using Hexalith.Tenants.Authorization;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Authorization;

public class TenantClaimContractTests {
    private const string TenantClaimType = "eventstore:tenant";

    private readonly EventStoreClaimsTransformation _transformation =
        new(NullLogger<EventStoreClaimsTransformation>.Instance);

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims)
        => new(new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme));

    private static string[] TenantClaims(ClaimsPrincipal principal)
        => principal.FindAll(TenantClaimType).Select(c => c.Value).ToArray();

    [Fact]
    public void ConfigureJwtBearerOptionsPreservesOriginalJwtClaimNames() {
        var options = new JwtBearerOptions();
        var authOptions = Options.Create(new EventStoreAuthenticationOptions {
            Issuer = "hexalith-dev",
            Audience = "hexalith-tenants",
            SigningKey = "this-is-a-development-signing-key-minimum-32-chars",
            AllowedAlgorithms = ["HS256"],
        });
        var configurer = new ConfigureJwtBearerOptions(authOptions, NullLoggerFactory.Instance);

        configurer.Configure(JwtBearerDefaults.AuthenticationScheme, options);

        options.MapInboundClaims.ShouldBeFalse();
    }

    [Fact]
    public async Task TenantsJsonArraySourceClaimNormalizesToEventStoreTenantClaims() {
        string tenants = JsonSerializer.Serialize(new[] { "tenant-0", "tenant-a" });
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenants", tenants));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0", "tenant-a"]);
        result.FindFirst(ClaimTypes.NameIdentifier)?.Value.ShouldBe("user-1");
    }

    [Fact]
    public async Task TenantsSpaceDelimitedSourceClaimNormalizesToEventStoreTenantClaims() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenants", "tenant-0 tenant-a"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0", "tenant-a"]);
    }

    [Theory]
    [InlineData("tenant_id")]
    [InlineData("tid")]
    public async Task SingularSourceClaimNormalizesToEventStoreTenantClaim(string claimType) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim(claimType, "tenant-0"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0"]);
    }

    [Fact]
    public async Task TenantIdAndTidBothContributeCanonicalGrants() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenant_id", "tenant-0"),
            new Claim("tid", "tenant-a"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0", "tenant-a"]);
    }

    [Fact]
    public async Task MultipleSourceClaimTypesProduceExplicitEffectiveTenantSet() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenants", "tenant-0"),
            new Claim("tenant_id", "tenant-a"),
            new Claim("tid", "tenant-b"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0", "tenant-a", "tenant-b"]);
    }

    [Theory]
    [InlineData("tenant-a", "tenant-a")]
    [InlineData("TENANT-A", "tenant-a")]
    [InlineData("tenant-a", "TENANT-A")]
    [InlineData("TENANT-A", "TENANT-A")]
    public async Task MatchingCanonicalTenantGrantAuthorizesAndForwardsLowercaseTenant(string requestTenant, string grant) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim(TenantClaimType, grant));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, requestTenant, CancellationToken.None);

        TenantClaims(result).ShouldBe(["tenant-a"]);
        validation.IsAuthorized.ShouldBeTrue();
        validation.CanonicalTenantId.ShouldBe("tenant-a");
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.None);
    }

    [Theory]
    [InlineData("tenant-a")]
    [InlineData("TENANT-A")]
    public async Task DuplicateSourceAliasesProduceOneCanonicalGrant(string duplicate) {
        string tenants = JsonSerializer.Serialize(new[] { "tenant-a", duplicate });
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenants", tenants));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        TenantClaims(result).ShouldBe(["tenant-a"]);
        validation.IsAuthorized.ShouldBeTrue();
        validation.CanonicalTenantId.ShouldBe("tenant-a");
        TenantValidationResult unrelated = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-b", CancellationToken.None);
        unrelated.IsAuthorized.ShouldBeFalse();
        unrelated.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantMismatch);
    }

    [Theory]
    [InlineData("tenant-a")]
    [InlineData("TENANT-A")]
    public async Task DuplicateDirectGrantsFailClosed(string duplicate) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim(TenantClaimType, "tenant-a"),
            new Claim(TenantClaimType, duplicate));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        TenantClaims(result).ShouldBeEmpty();
        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantAmbiguous);
    }

    [Fact]
    public async Task WhitespaceOnlyTenantSourceClaimFailsClosedForCanonicalTenant() {
        string tenants = JsonSerializer.Serialize(new[] { " " });
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("tenants", tenants));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantAmbiguous);
    }

    [Fact]
    public async Task DirectAndSourceClaimsProduceCanonicalUnion() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim(TenantClaimType, "tenant-0"),
            new Claim("tenants", "tenant-a"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);

        TenantClaims(result).ShouldBe(["tenant-0", "tenant-a"]);
        result.FindFirst(ClaimTypes.NameIdentifier).ShouldNotBeNull().Value.ShouldBe("user-1");
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData("system")]
    [InlineData("SYSTEM")]
    public async Task InvalidDirectEventStoreTenantClaimIsNotRepairedBySourceClaims(string directValue) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim(TenantClaimType, directValue),
            new Claim("tenants", "tenant-a"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        TenantClaims(result).ShouldBeEmpty();
        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantAmbiguous);
    }

    // Administrator identity hints never bypass canonical tenant membership. The retained
    // system-tenant wrapper also continues to deny principals without tenant grants.
    [Theory]
    [InlineData("global_admin", "true")]
    [InlineData("global_admin", "True")]
    [InlineData("global_admin", "TRUE")]
    [InlineData("is_global_admin", "true")]
    [InlineData("role", "GlobalAdministrator")]
    [InlineData("role", "global-administrator")]
    [InlineData("role", "global-admin")]
    [InlineData("roles", "[\"GlobalAdministrator\"]")]
    [InlineData("roles", "GlobalAdministrator other-role")]
    [InlineData("roles", "user,GlobalAdministrator")]
    public async Task GlobalAdministratorMissingTenantClaimFailsClosed(string claimType, string claimValue) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "admin-user"),
            new Claim(claimType, claimValue));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult sharedValidation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);
        TenantValidationResult tenantsValidation = await new TenantsSystemTenantValidator(new ClaimsTenantValidator())
            .ValidateAsync(result, "system", CancellationToken.None);

        TenantClaims(result).ShouldBeEmpty();
        GlobalAdministratorHelper.IsGlobalAdministrator(result).ShouldBeFalse();
        sharedValidation.IsAuthorized.ShouldBeFalse();
        sharedValidation.ReasonCode.ShouldBe(claimValue == "user,GlobalAdministrator"
            ? AuthorizationFailureReason.TenantAmbiguous
            : AuthorizationFailureReason.PrincipalNotMember);
        tenantsValidation.IsAuthorized.ShouldBeFalse();
        tenantsValidation.ReasonCode.ShouldBe(AuthorizationFailureReason.PrincipalNotMember);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("global_admin", "false")]
    [InlineData("global_admin", "")]
    [InlineData("global_admin", "yes")]
    [InlineData("global_admin", "1")]
    [InlineData("is_global_admin", "false")]
    public async Task NonGlobalAdministratorMissingTenantClaimFailsClosedForCanonicalTenant(string? claimType, string? claimValue) {
        // Companion to GlobalAdministratorMissingTenantClaim... — proves that the same missing-
        // tenant principal without truthy global-admin evidence is denied. Spec Tasks line 47
        // requires non-global-admin and global-admin missing-tenant cases be kept distinct.
        ClaimsPrincipal principal = claimType is null
            ? CreatePrincipal(new Claim("sub", "regular-user"))
            : CreatePrincipal(new Claim("sub", "regular-user"), new Claim(claimType, claimValue ?? string.Empty));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        TenantClaims(result).ShouldBeEmpty();
        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.PrincipalNotMember);
    }

    [Fact]
    public async Task TenantsGlobalAdministratorSystemTenantClaimDoesNotAuthorizeNonSystemRequestTenant() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "admin-user"),
            new Claim("global_admin", "true"),
            new Claim(TenantClaimType, "system"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new TenantsSystemTenantValidator(new ClaimsTenantValidator())
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantMismatch);
    }

    [Theory]
    [InlineData("system", false)]
    [InlineData("system", true)]
    [InlineData("System", false)]
    [InlineData("System", true)]
    [InlineData("SYSTEM", false)]
    [InlineData("SYSTEM", true)]
    public async Task ReservedSystemRequestTenantFailsClosedEvenWithMatchingGrant(string tenant, bool administrator) {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("sub", "user-1"),
            new Claim("global_admin", administrator.ToString()),
            new Claim(TenantClaimType, tenant));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, tenant, CancellationToken.None);

        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.TenantMismatch);
    }

    // Pins docs/production-auth-claim-contract.md — "Do not use `name` as the trusted subject."
    // A token carrying only `name` (no `sub`) must NOT be promoted to NameIdentifier and must
    // NOT authorize without an eventstore:tenant claim. Sourced from 11-2 review deferred-work
    // (see _bmad-output/implementation-artifacts/deferred-work.md).
    [Fact]
    public async Task NameOnlyClaimWithoutSubDoesNotEstablishTrustedSubject() {
        ClaimsPrincipal principal = CreatePrincipal(
            new Claim("name", "display-only-user"));

        ClaimsPrincipal result = await _transformation.TransformAsync(principal);
        TenantValidationResult validation = await new ClaimsTenantValidator()
            .ValidateAsync(result, "tenant-a", CancellationToken.None);

        // NOTE: assert on the Claim itself, not `?.Value`. The conditional access on a missing
        // claim short-circuits the whole expression to null and `.ShouldBeNull()` is never
        // called — silently no-op. Existing tests use `?.Value.ShouldBe("expected")` for
        // positive checks, which is correct because they expect the claim to be present.
        result.FindFirst("sub").ShouldBeNull();
        result.FindFirst(ClaimTypes.NameIdentifier).ShouldBeNull();
        TenantClaims(result).ShouldBeEmpty();
        validation.IsAuthorized.ShouldBeFalse();
        validation.ReasonCode.ShouldBe(AuthorizationFailureReason.PrincipalNotMember);
    }
}
