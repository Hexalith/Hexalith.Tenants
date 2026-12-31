using System.Text.Json;

using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Queries.Handlers;

namespace Hexalith.Tenants.Authorization;

/// <summary>Uncached membership for an independently authenticated identity reader.
/// The consumer must also require purpose and target permission and fence this exact proof.</summary>
public sealed class BindingReaderAuthority(IAuthoritativeEventStreamReader reader,
    INativeSourceMetadataReader metadata, TimeProvider clock)
{
    /// <summary>Observe a current member at a complete native tenant head within the request budget.</summary>
    public async Task<TenantReadAuthorityResult?> ObserveAsync(string tenant, string principal, DateTimeOffset started,
        DateTimeOffset expires, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            if (tenant == "system" || string.IsNullOrWhiteSpace(principal) || started.Offset != TimeSpan.Zero
                || expires.Offset != TimeSpan.Zero || started > clock.GetUtcNow() || clock.GetUtcNow() >= expires) return null;
            var target = TenantIdentity.ForTenant(tenant);
            var result = await reader.ReadAsync(target, token).ConfigureAwait(false);
            var sampled = clock.GetUtcNow();
            if (!result.IsAuthoritative || result.Stream is not { NativeProof: { Erased: false } proof } source
                || source.Head is <= 0 or > 10000 || !NativeSourceProofCodec.IsValid(proof, target, source.Head, 1)
                || source.ObservedAt.Offset != TimeSpan.Zero || source.ObservedAt < started || source.ObservedAt > sampled
                || sampled >= expires) return null;
            foreach (var item in source.Events)
            {
                if (item.MetadataVersion != 1 || item.PayloadVersion is < 1 or > 1) return null;
                using var body = JsonDocument.Parse(item.Payload);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (body.RootElement.EnumerateObject().Any(field => !names.Add(field.Name))) return null;
            }
            if (!TenantOwnerAuthorityQueryHandler.TryFold(source, tenant, out var state)
                || state is not { Status: TenantStatus.Active, HasMembershipHistory: true }
                || !state.Users.TryGetValue(principal, out var role)
                || role is not (TenantRole.TenantReader or TenantRole.TenantContributor or TenantRole.TenantOwner)) return null;
            var final = await metadata.ReadAsync(target, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            var now = clock.GetUtcNow();
            if (final?.Proof != proof || final.ObservedAt.Offset != TimeSpan.Zero || final.ObservedAt < source.ObservedAt
                || final.ObservedAt > now || now < sampled || now >= expires) return null;
            return new(tenant, principal, true, proof, final.ObservedAt);
        }
        catch (Exception)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
    }
}
