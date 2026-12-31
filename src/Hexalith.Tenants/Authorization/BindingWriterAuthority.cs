using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.Queries.Handlers;

namespace Hexalith.Tenants.Authorization;

/// <summary>Uncached owner and global operator observations for a protected writer. The caller
/// must compare both proofs under the commit or release fence, including the source incarnation.</summary>
public sealed class BindingWriterAuthority(IAuthoritativeEventStreamReader reader,
    INativeSourceMetadataReader metadata, TimeProvider clock)
{
    /// <summary>Observe both private sources within this request. Operation permissions are additional.</summary>
    public async Task<(NativeSourceObservation Tenant, NativeSourceObservation Administrators)?> ObserveAsync(
        string tenant, string writer, string subject, DateTimeOffset started, DateTimeOffset expires,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(writer) || string.IsNullOrWhiteSpace(subject) || writer == subject
            || tenant == "system" || started.Offset != TimeSpan.Zero || expires.Offset != TimeSpan.Zero
            || started > clock.GetUtcNow() || clock.GetUtcNow() >= expires) return null;
        try
        {
            AggregateIdentity target = TenantIdentity.ForTenant(tenant);
            AggregateIdentity global = TenantIdentity.ForGlobalAdministrators();
            var membership = await ReadAsync(target).ConfigureAwait(false);
            if (membership is null || !TenantOwnerAuthorityQueryHandler.TryFold(membership, tenant, out var state)
                || state is not { Status: TenantStatus.Active, HasMembershipHistory: true }
                || !state.Users.TryGetValue(writer, out var role) || role != TenantRole.TenantOwner) return null;

            var administrators = await ReadAsync(global).ConfigureAwait(false);
            if (administrators is null || !TenantsGlobalAdministratorAuthority.Fold(administrators, cancellationToken)
                .Contains(subject)) return null;

            var first = await metadata.ReadAsync(target, cancellationToken).ConfigureAwait(false);
            var second = await metadata.ReadAsync(global, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            DateTimeOffset now = clock.GetUtcNow();
            if (now >= expires || first is null || second is null || first.Proof != membership.NativeProof
                || second.Proof != administrators.NativeProof || first.ObservedAt < membership.ObservedAt
                || second.ObservedAt < administrators.ObservedAt || first.ObservedAt > now || second.ObservedAt > now
                || first.ObservedAt.Offset != TimeSpan.Zero || second.ObservedAt.Offset != TimeSpan.Zero) return null;
            return (first, second);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch { return null; }

        async Task<AuthoritativeEventStream?> ReadAsync(AggregateIdentity identity)
        {
            var result = await reader.ReadAsync(identity, cancellationToken).ConfigureAwait(false);
            if (!result.IsAuthoritative || result.Stream is not { NativeProof: { Erased: false } proof } source
                || source.Identity != identity || source.Head is <= 0 or > 10000 || source.Head != source.Events.Count
                || string.IsNullOrWhiteSpace(source.ObservationId) || source.ObservedAt.Offset != TimeSpan.Zero
                || source.ObservedAt < started || source.ObservedAt > clock.GetUtcNow()
                || !NativeSourceProofCodec.IsValid(proof, identity, source.Head, 1)) return null;
            foreach (var item in source.Events)
            {
                if (item.MetadataVersion != 1 || item.PayloadVersion is < 1 or > 1) return null;
                using var document = System.Text.Json.JsonDocument.Parse(item.Payload);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (document.RootElement.EnumerateObject().Any(property => !names.Add(property.Name))) return null;
            }
            return source;
        }
    }
}
