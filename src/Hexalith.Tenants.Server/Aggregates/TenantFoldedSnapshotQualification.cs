using System.Globalization;

using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Contracts.Snapshots;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Tenants.Server.Aggregates;

/// <summary>
/// Single immutable folded-snapshot qualification declaration shared by the Tenants domain host,
/// <see cref="TenantAggregate"/>, the AppHost composition, and integration harnesses.
/// </summary>
/// <remarks>
/// <para>
/// Every resource bound below is derived from actual <see cref="TenantState"/> and EventStore V1 wire invariants:
/// </para>
/// <list type="bullet">
/// <item>
/// FR23 permits up to 100 configuration keys of 256 UTF-16 characters and 1024-character values
/// (<c>100 * (256 + 1024) = 128,000</c> characters). Worst-case <c>\uXXXX</c> JSON escaping requires up to
/// 768,000 bytes for configuration alone, leaving headroom within the 1 MiB (<c>1,048,576</c>-byte) state JSON cap
/// for scalar fields and tenant members.
/// </item>
/// <item>
/// The detached copier charges <c>1,024</c> base bytes, <c>4</c> bytes per scalar character, <c>256 + 4*len</c>
/// per user entry, and <c>256 + 4*keyLen + 4*valLen</c> per configuration entry before allocating maps. At maximum
/// FR23 configuration (<c>537,600</c> bytes), the 1 MiB (<c>1,048,576</c>-byte) graph cap accommodates maximum
/// configuration plus over 1,000 members while refusing unbounded graphs before allocation.
/// </item>
/// <item>
/// <c>MaximumEventBytes</c> (<c>262,144</c>) matches <c>ProjectionSnapshotLimits.Default.MaxSerializedBytes</c>
/// for <c>TenantAccessRefreshed</c>; <c>MaximumEventCount</c> (<c>4</c>) bounds per-command output (current handlers
/// emit 0 or 1 event).
/// </item>
/// <item>
/// <c>MaximumSerializerScratchBytes</c> (<c>33,554,432</c>, 32 MiB) satisfies the SDK's 30x working-graph and
/// actor-envelope scratch reservation (<c>1,048,576 + 30 * 1,048,576 + 12,288 = 32,518,144</c> on the domain host
/// and <c>1,064,960 + 30 * (1,048,576 + 4,096) + 12,288 = 32,657,408</c> on the actor host).
/// </item>
/// <item>
/// <c>MaximumCaptureWorkspaceBytes</c>, <c>MaximumActorWorkspaceBytes</c>, and
/// <c>MaximumSimultaneousLiveBytes</c> (<c>67,108,864</c>, 64 MiB) exceed both simultaneous reservations
/// (<c>62,654,466</c> bytes domain; <c>59,801,600</c> bytes actor).
/// </item>
/// </list>
/// </remarks>
public static class TenantFoldedSnapshotQualification {
    /// <summary>The canonical EventStore domain served by <see cref="TenantAggregate"/>.</summary>
    public const string Domain = TenantIdentity.Domain;

    /// <summary>The canonical aggregate type name enrolled for folded snapshots (matching <c>AdminOperationalIndexMetadata</c>).</summary>
    public static string AggregateType { get; } = typeof(TenantAggregate).FullName!;

    /// <summary>The immutable folded-snapshot capture profile identifier.</summary>
    public const string ProfileId = "hexalith-tenants-tenant-fold-v1";

    /// <summary>The reviewed parity evidence identifier backing this qualification.</summary>
    public const string ParityEvidenceId = "hexalith-tenants-tenant-parity-v1";

    /// <summary>Gets the single immutable finite limits declaration shared across both hosts.</summary>
    public static FoldedSnapshotCaptureLimits Limits { get; } = new(
        maximumCaptureWorkspaceBytes: 67_108_864,
        maximumPreCommandStateGraphBytes: 1_048_576,
        maximumWorkingStateGraphBytes: 1_048_576,
        maximumDetachedEventGraphBytes: 263_168,
        maximumEventCount: 4,
        maximumEventBytes: 262_144,
        maximumStateJsonBytes: 1_048_576,
        maximumDomainParsedStateGraphBytes: 17_825_792,
        maximumEscapedWireStateBytes: 6_291_458,
        maximumActorParsedStateBytes: 1_048_576,
        maximumActorParsedGraphBytes: 17_825_792,
        maximumCanonicalStateMeasurementBytes: 1_048_576,
        maximumCanonicalEnvelopeBytes: 1_064_960,
        maximumNodeCount: 16_384,
        maximumDepth: 8,
        maximumSerializerScratchBytes: 33_554_432,
        maximumSimultaneousLiveBytes: 67_108_864,
        maximumActorWorkspaceBytes: 67_108_864);

    /// <summary>Gets the default reviewed capture profile exposed by <see cref="TenantAggregate"/>.</summary>
    public static FoldedSnapshotCaptureProfile<TenantState> DefaultProfile { get; } = CreateProfile(Limits);

    /// <summary>
    /// Creates the exact <c>EventStore:Snapshots:ActorQualifications:{index}:*</c> configuration entries
    /// consumed by the upstream EventStore actor host's <c>AddEventStoreServer</c> registration.
    /// </summary>
    /// <param name="index">The zero-based consecutive array index in <c>ActorQualifications</c>.</param>
    /// <returns>An immutable configuration dictionary sharing the exact identities and all 18 limits.</returns>
    public static IReadOnlyDictionary<string, string> CreateActorQualificationConfigurationValues(int index = 0)
        => BuildActorQualificationEntries($"EventStore:Snapshots:ActorQualifications:{ValidateIndex(index)}:", ":");

    /// <summary>
    /// Creates the exact <c>EventStore__Snapshots__ActorQualifications__{index}__*</c> environment variables
    /// consumed by the pinned upstream EventStore actor host process.
    /// </summary>
    /// <param name="index">The zero-based consecutive array index in <c>ActorQualifications</c>.</param>
    /// <returns>An immutable environment-variable dictionary sharing the exact identities and all 18 limits.</returns>
    public static IReadOnlyDictionary<string, string> CreateActorQualificationEnvironmentVariables(int index = 0)
        => BuildActorQualificationEntries($"EventStore__Snapshots__ActorQualifications__{ValidateIndex(index)}__", "__");

    /// <summary>
    /// Creates a folded-snapshot capture profile bound to the supplied finite limits and detached copier.
    /// </summary>
    /// <param name="limits">The finite capture limits.</param>
    /// <param name="onCopy">Optional diagnostic callback invoked before each detached copy.</param>
    /// <returns>A complete immutable capture profile for <see cref="TenantState"/>.</returns>
    public static FoldedSnapshotCaptureProfile<TenantState> CreateProfile(
        FoldedSnapshotCaptureLimits limits,
        Action<CancellationToken>? onCopy = null) {
        ArgumentNullException.ThrowIfNull(limits);
        return new FoldedSnapshotCaptureProfile<TenantState>(
            ProfileId,
            ParityEvidenceId,
            new DetachedStateCapture<TenantState>(
                limits.MaximumPreCommandStateGraphBytes,
                (state, cancellationToken) => CopyState(state, limits.MaximumPreCommandStateGraphBytes, onCopy, cancellationToken)),
            limits);
    }

    /// <summary>
    /// Creates a detached deep copy of <see cref="TenantState"/> after admitting its full graph size
    /// against <paramref name="maximumGraphBytes"/> before allocating mutable collections.
    /// </summary>
    public static TenantState CopyState(
        TenantState state,
        long maximumGraphBytes,
        Action<CancellationToken>? onCopy,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(state);
        cancellationToken.ThrowIfCancellationRequested();
        onCopy?.Invoke(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (state.TenantId is null
            || state.Name is null
            || state.Users is null
            || state.Configuration is null) {
            throw new InvalidOperationException("SnapshotStateInvalid");
        }

        long charge = checked(
            1024L
            + 4L * state.TenantId.Length
            + 4L * state.Name.Length
            + 4L * (state.RunActorId?.Length ?? 0)
            + 4L * (state.Description?.Length ?? 0));
        if (charge > maximumGraphBytes) {
            throw new InvalidOperationException("SnapshotCaptureLimitExceeded");
        }

        foreach (KeyValuePair<string, TenantRole> entry in state.Users) {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Key is null) {
                throw new InvalidOperationException("SnapshotStateInvalid");
            }

            charge = checked(charge + 256L + 4L * entry.Key.Length);
            if (charge > maximumGraphBytes) {
                throw new InvalidOperationException("SnapshotCaptureLimitExceeded");
            }
        }

        foreach (KeyValuePair<string, string> entry in state.Configuration) {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Key is null || entry.Value is null) {
                throw new InvalidOperationException("SnapshotStateInvalid");
            }

            charge = checked(charge + 256L + 4L * entry.Key.Length + 4L * entry.Value.Length);
            if (charge > maximumGraphBytes) {
                throw new InvalidOperationException("SnapshotCaptureLimitExceeded");
            }
        }

        Dictionary<string, TenantRole> users = new(state.Users.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, TenantRole> entry in state.Users) {
            cancellationToken.ThrowIfCancellationRequested();
            users[entry.Key] = entry.Value;
        }

        Dictionary<string, string> configuration = new(state.Configuration.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> entry in state.Configuration) {
            cancellationToken.ThrowIfCancellationRequested();
            configuration[entry.Key] = entry.Value;
        }

        return state.CreateDetachedCopy(users, configuration);
    }

    private static int ValidateIndex(int index) {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return index;
    }

    private static Dictionary<string, string> BuildActorQualificationEntries(string prefix, string separator) {
        static string Format(long value) => value.ToString(CultureInfo.InvariantCulture);

        string limitsPrefix = prefix + "Limits" + separator;
        return new Dictionary<string, string>(22, StringComparer.Ordinal) {
            [prefix + "Domain"] = Domain,
            [prefix + "AggregateType"] = AggregateType,
            [prefix + "ProfileId"] = ProfileId,
            [prefix + "ParityEvidenceId"] = ParityEvidenceId,
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumCaptureWorkspaceBytes)] = Format(Limits.MaximumCaptureWorkspaceBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumPreCommandStateGraphBytes)] = Format(Limits.MaximumPreCommandStateGraphBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumWorkingStateGraphBytes)] = Format(Limits.MaximumWorkingStateGraphBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumDetachedEventGraphBytes)] = Format(Limits.MaximumDetachedEventGraphBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumEventCount)] = Format(Limits.MaximumEventCount),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumEventBytes)] = Format(Limits.MaximumEventBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumStateJsonBytes)] = Format(Limits.MaximumStateJsonBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumDomainParsedStateGraphBytes)] = Format(Limits.MaximumDomainParsedStateGraphBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumEscapedWireStateBytes)] = Format(Limits.MaximumEscapedWireStateBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumActorParsedStateBytes)] = Format(Limits.MaximumActorParsedStateBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumActorParsedGraphBytes)] = Format(Limits.MaximumActorParsedGraphBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumCanonicalStateMeasurementBytes)] = Format(Limits.MaximumCanonicalStateMeasurementBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumCanonicalEnvelopeBytes)] = Format(Limits.MaximumCanonicalEnvelopeBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumNodeCount)] = Format(Limits.MaximumNodeCount),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumDepth)] = Format(Limits.MaximumDepth),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumSerializerScratchBytes)] = Format(Limits.MaximumSerializerScratchBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumSimultaneousLiveBytes)] = Format(Limits.MaximumSimultaneousLiveBytes),
            [limitsPrefix + nameof(FoldedSnapshotCaptureLimits.MaximumActorWorkspaceBytes)] = Format(Limits.MaximumActorWorkspaceBytes),
        };
    }
}
