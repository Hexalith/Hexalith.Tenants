using System.Diagnostics.CodeAnalysis;

using Hexalith.EventStore.Client.Aggregates;
using Hexalith.EventStore.Client.Attributes;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.DomainService;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;

namespace Hexalith.Tenants.Server.Aggregates;

// The naming convention derives "tenant" (singular) from the type name, but the canonical domain
// is "tenants" — matching TenantIdentity.Domain, the query contracts, the TenantProjection
// [EventStoreDomain], and the production domain-service registration. Without this override the
// keyed IDomainProcessor lookup in DomainServiceRequestRouter (/process) fails for "tenants".
[EventStoreDomain("tenants")]
public class TenantAggregate : EventStoreAggregate<TenantState>, IAggregateReplay, IAsyncAggregateReplay {
    // FR23: Configuration limits — 1KB value limit interpreted as 1024 characters (not bytes).
    // Using string.Length for simplicity. For Latin text chars ≈ bytes; for multi-byte this is more lenient.
    // Do NOT change to Encoding.UTF8.GetByteCount without updating tests and validator.
    internal const int MaxConfigurationKeys = 100;
    internal const int MaxKeyLength = 256;
    internal const int MaxValueLength = 1024;

    private const string GlobalAdminExtensionKey = "actor:globalAdmin";
    private readonly FoldedSnapshotCaptureProfile<TenantState> _foldedSnapshotCapture;

    public TenantAggregate()
        : this(TenantFoldedSnapshotQualification.DefaultProfile) {
    }

    internal TenantAggregate(FoldedSnapshotCaptureProfile<TenantState> foldedSnapshotCapture) {
        ArgumentNullException.ThrowIfNull(foldedSnapshotCapture);
        _foldedSnapshotCapture = foldedSnapshotCapture;
    }

    /// <inheritdoc/>
    protected override FoldedSnapshotCaptureProfile<TenantState> FoldedSnapshotCapture => _foldedSnapshotCapture;

    /// <inheritdoc/>
    public new bool CanReplayAggregateType(string aggregateType)
        => base.CanReplayAggregateType(aggregateType)
           || string.Equals(aggregateType, TenantFoldedSnapshotQualification.AggregateType, StringComparison.OrdinalIgnoreCase);

    public static DomainResult Handle(CreateTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return !IsGlobalAdmin(envelope)
            ? InsufficientPermissions(tenantId, envelope, state, nameof(CreateTenant))
            : state is not null
                ? DomainResult.Rejection([new TenantAlreadyExistsRejection(tenantId)])
                : DomainResult.Success([new TenantCreated(tenantId, command.Name, command.Description, DateTimeOffset.UtcNow)]);
    }

    /// <summary>Creates a synthetic tenant after checking the verified actor and the addressed tenant stream.</summary>
    /// <param name="command">The synthetic tenant creation command.</param>
    /// <param name="state">The current aggregate state.</param>
    /// <param name="envelope">The authoritative tenant address and acting identity.</param>
    /// <returns>The creation, no-op, or rejection result.</returns>
    public static DomainResult Handle(CreateSyntheticTenant command, TenantState? state, CommandEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        if (!IsGlobalAdmin(envelope))
        {
            return InsufficientPermissions(tenantId, envelope, state, nameof(CreateSyntheticTenant));
        }

        if (!TenantCanonicalizer.TryCanonicalize(tenantId, out string canonicalId) || canonicalId != tenantId)
        {
            return DomainResult.Rejection([new SyntheticTenantIdInvalidRejection(tenantId)]);
        }

        return state switch
        {
            { IsSynthetic: true } => DomainResult.NoOp(),
            { TenantId.Length: > 0 } => DomainResult.Rejection([new TenantAlreadyExistsRejection(tenantId)]),
            // A replay of rejection events alone has no created tenant.
            _ => DomainResult.Success([new TenantCreated(tenantId, tenantId, null, DateTimeOffset.UtcNow, IsSynthetic: true)]),
        };
    }

    /// <summary>Creates a run tenant with a single reader through the authenticated EventStore boundary.</summary>
    public static DomainResult Handle(CreateRunTenant command, TenantState? state, CommandEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        return CreateRun(command, state, envelope, CompleteCommandSourceContext.Current);
    }

    /// <summary>Evaluates the command using only the verified complete source supplied by the SDK.</summary>
    internal static DomainResult CreateRun(CreateRunTenant command, TenantState? state, CommandEnvelope envelope, CompleteCommandSource? source)
    {
        if (!command.IsSynthetic || state is { TenantId.Length: > 0 }
            || !AdmittedRun(command.TenantId, envelope, source) || source!.Events.Count != 0)
            return InsufficientPermissions(envelope.AggregateId, envelope, state, nameof(CreateRunTenant));

        return DomainResult.Success([
            new TenantCreated(command.TenantId, command.TenantId, null, DateTimeOffset.UtcNow, IsSynthetic: true)
            {
                RunActorId = envelope.UserId,
            },
            new UserAddedToTenant(command.TenantId, envelope.UserId, TenantRole.TenantReader),
        ]);
    }

    /// <summary>Removes the original reader and closes the run in a single event batch.</summary>
    public static DomainResult Handle(DisableRunTenant command, TenantState? state, CommandEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        return CleanupRun(command, state, envelope, CompleteCommandSourceContext.Current);
    }

    /// <summary>Checks the persisted creator against the actor of both authenticated source events.</summary>
    internal static DomainResult CleanupRun(DisableRunTenant command, TenantState? state, CommandEnvelope envelope, CompleteCommandSource? source)
    {
        if (state is null || !AdmittedRun(command.TenantId, envelope, source)
            || state is not { IsSynthetic: true, Status: TenantStatus.Active, Users.Count: 1 }
            || state.TenantId != command.TenantId || state.RunActorId != envelope.UserId
            || state.Users.GetValueOrDefault(envelope.UserId) != TenantRole.TenantReader
            || source!.Events is not [var created, var granted]
            || created.EventTypeName != typeof(TenantCreated).FullName || granted.EventTypeName != typeof(UserAddedToTenant).FullName
            || created.UserId != envelope.UserId || granted.UserId != envelope.UserId || created.CausationId != granted.CausationId)
            return InsufficientPermissions(envelope.AggregateId, envelope, state, nameof(DisableRunTenant));

        return DomainResult.Success([
            new UserRemovedFromTenant(command.TenantId, envelope.UserId),
            new TenantDisabled(command.TenantId, DateTimeOffset.UtcNow),
        ]);
    }

    private static bool AdmittedRun(string tenantId, CommandEnvelope envelope, CompleteCommandSource? source)
        => source is not null && source.Identity == envelope.AggregateIdentity
            && envelope.TenantId == TenantCanonicalizer.ReservedStorageTenant && envelope.Domain == CreateRunTenant.Domain
            && tenantId == envelope.AggregateId && tenantId.StartsWith("run-", StringComparison.Ordinal)
            && TenantCanonicalizer.TryCanonicalize(tenantId, out string canonical) && canonical == tenantId
            && !IsGlobalAdmin(envelope)
            && envelope.Extensions?.GetValueOrDefault("eventstore:run-tenant-origin") == "synthetic-service"
            && !string.IsNullOrWhiteSpace(envelope.Extensions.GetValueOrDefault("eventstore:run-tenant-grant"));

    public static DomainResult Handle(UpdateTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantContributor)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId,
                    envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(UpdateTenant))]),
            _ => DomainResult.Success([new TenantUpdated(tenantId, command.Name, command.Description, DateTimeOffset.UtcNow)]),
        };
    }

    public static DomainResult Handle(DisableTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return !IsGlobalAdmin(envelope)
            ? InsufficientPermissions(tenantId, envelope, state, nameof(DisableTenant))
            : state switch {
                null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
                { Status: TenantStatus.Disabled } => DomainResult.Rejection([
                    new TenantLifecycleStateAlreadySetRejection(
                        tenantId,
                        TenantStatus.Disabled,
                        TenantStatus.Disabled,
                        nameof(DisableTenant)),
                ]),
                _ => DomainResult.Success([new TenantDisabled(tenantId, DateTimeOffset.UtcNow)]),
            };
    }

    public static DomainResult Handle(EnableTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return !IsGlobalAdmin(envelope)
            ? InsufficientPermissions(tenantId, envelope, state, nameof(EnableTenant))
            : state switch {
                null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
                { RunActorId: not null } => InsufficientPermissions(tenantId, envelope, state, nameof(EnableTenant)),
                { Status: TenantStatus.Active } => DomainResult.Rejection([
                    new TenantLifecycleStateAlreadySetRejection(
                        tenantId,
                        TenantStatus.Active,
                        TenantStatus.Active,
                        nameof(EnableTenant)),
                ]),
                _ => DomainResult.Success([new TenantEnabled(tenantId, DateTimeOffset.UtcNow)]),
            };
    }

    public static DomainResult Handle(AddUserToTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            // A tenant without an owner can only receive members from a verified global administrator.
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId, envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(AddUserToTenant))]),
            _ when !IsAssignableRole(command.Role)
                => DomainResult.Rejection([new RoleEscalationRejection(tenantId, command.UserId, command.Role)]),
            _ when state.Users.TryGetValue(command.UserId, out TenantRole existingRole)
                => DomainResult.Rejection([new UserAlreadyInTenantRejection(tenantId, command.UserId, existingRole)]),
            _ => DomainResult.Success([new UserAddedToTenant(tenantId, command.UserId, command.Role)]),
        };
    }

    public static DomainResult Handle(RemoveUserFromTenant command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            // RBAC: Owner only (skip if GlobalAdmin)
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId, envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(RemoveUserFromTenant))]),
            _ when !state.Users.ContainsKey(command.UserId)
                => DomainResult.Rejection([new UserNotInTenantRejection(tenantId, command.UserId)]),
            _ => DomainResult.Success([new UserRemovedFromTenant(tenantId, command.UserId)]),
        };
    }

    public static DomainResult Handle(SetTenantConfiguration command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(command.Key);
        ArgumentNullException.ThrowIfNull(command.Value);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            // RBAC: TenantOwner only (skip if GlobalAdmin)
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId, envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(SetTenantConfiguration))]),
            // Limit: key length (FR23)
            _ when command.Key.Length == 0
                => DomainResult.Rejection([new ConfigurationKeyRequiredRejection(tenantId)]),
            _ when command.Key.Length > MaxKeyLength
                => DomainResult.Rejection([new ConfigurationLimitExceededRejection(
                    tenantId, "KeyLength", command.Key.Length, MaxKeyLength)]),
            // Limit: value length (FR23)
            _ when command.Value.Length > MaxValueLength
                => DomainResult.Rejection([new ConfigurationLimitExceededRejection(
                    tenantId, "ValueSize", command.Value.Length, MaxValueLength)]),
            // Limit: key count — only when adding a NEW key (FR23)
            _ when !state.Configuration.ContainsKey(command.Key)
                && state.Configuration.Count >= MaxConfigurationKeys
                => DomainResult.Rejection([new ConfigurationLimitExceededRejection(
                    tenantId, "KeyCount", state.Configuration.Count, MaxConfigurationKeys)]),
            // Idempotent: same key, same value → NoOp
            _ when state.Configuration.TryGetValue(command.Key, out string? existing)
                && existing == command.Value
                => DomainResult.NoOp(),
            _ => DomainResult.Success([new TenantConfigurationSet(tenantId, command.Key, command.Value)]),
        };
    }

    public static DomainResult Handle(RemoveTenantConfiguration command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(command.Key);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            // RBAC: TenantOwner only (skip if GlobalAdmin)
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId, envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(RemoveTenantConfiguration))]),
            // Missing key is a business rejection; consumers may rely on this as corrective feedback.
            _ when !state.Configuration.ContainsKey(command.Key)
                => DomainResult.Rejection([new ConfigurationKeyNotFoundRejection(tenantId, command.Key)]),
            _ => DomainResult.Success([new TenantConfigurationRemoved(tenantId, command.Key)]),
        };
    }

    public static DomainResult Handle(ChangeUserRole command, TenantState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        return state switch {
            null => DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]),
            { Status: not TenantStatus.Active } => DomainResult.Rejection([new TenantDisabledRejection(tenantId)]),
            // RBAC: Owner only (skip if GlobalAdmin) — must precede domain checks so unauthorized users get rejection, not NoOp
            _ when !IsGlobalAdmin(envelope)
                && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner)
                => DomainResult.Rejection([new InsufficientPermissionsRejection(
                    tenantId, envelope.UserId,
                    GetActorRole(state, envelope.UserId),
                    nameof(ChangeUserRole))]),
            _ when !IsAssignableRole(command.NewRole)
                => DomainResult.Rejection([new RoleEscalationRejection(tenantId, command.UserId, command.NewRole)]),
            _ when !state.Users.ContainsKey(command.UserId)
                => DomainResult.Rejection([new UserNotInTenantRejection(tenantId, command.UserId)]),
            _ when state.Users[command.UserId] == command.NewRole
                => DomainResult.NoOp(),
            _ => DomainResult.Success([new UserRoleChanged(tenantId, command.UserId, state.Users[command.UserId], command.NewRole)]),
        };
    }

    /// <summary>Publishes a fresh complete access snapshot from the authoritative actor state.</summary>
    public static DomainResult Handle(RefreshTenantAccess command, TenantState? state, CommandEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(envelope);
        string tenantId = envelope.AggregateId;
        if (!string.Equals(command.TenantId, tenantId, StringComparison.Ordinal)
            || state is not null && !string.IsNullOrEmpty(state.TenantId)
                && !string.Equals(state.TenantId, tenantId, StringComparison.Ordinal))
        {
            return InsufficientPermissions(tenantId, envelope, state, nameof(RefreshTenantAccess));
        }

        if (state is null || string.IsNullOrEmpty(state.TenantId))
        {
            return DomainResult.Rejection([new TenantNotFoundRejection(tenantId)]);
        }

        if (!IsGlobalAdmin(envelope) && !IsAuthorized(state, envelope.UserId, TenantRole.TenantOwner))
        {
            return InsufficientPermissions(tenantId, envelope, state, nameof(RefreshTenantAccess));
        }

        if (state.Status is not (TenantStatus.Active or TenantStatus.Disabled))
        {
            return DomainResult.Rejection([new TenantAccessStateMalformedRejection(tenantId, "status")]);
        }

        if (state.Users is null)
        {
            return DomainResult.Rejection([new TenantAccessStateMalformedRejection(tenantId, "members")]);
        }

        if (state.Configuration is null)
        {
            return DomainResult.Rejection([new TenantAccessStateMalformedRejection(tenantId, "configurationKeys")]);
        }

        long entries = (long)state.Users.Count + state.Configuration.Count;
        // Check the count before copying large collections. A disabled tenant is deliberately
        // allowed through this command: the emitted status must still deny consumer access.
        if (entries > ProjectionSnapshotLimits.Default.MaxEntries)
        {
            return DomainResult.Rejection([new TenantAccessSnapshotLimitExceededRejection(
                tenantId, "entries", entries, ProjectionSnapshotLimits.Default.MaxEntries)]);
        }

        if (state.Users.Any(IsMalformedMember))
        {
            return DomainResult.Rejection([new TenantAccessStateMalformedRejection(tenantId, "members")]);
        }

        if (state.Configuration.Keys.Any(string.IsNullOrWhiteSpace))
        {
            return DomainResult.Rejection([new TenantAccessStateMalformedRejection(tenantId, "configurationKeys")]);
        }

        // Validate the bounded view before sorting keys: oversized historical identifiers
        // must not force expensive comparisons before the byte budget rejects them.
        TenantAccessRefreshed snapshot = new(tenantId, state.Status, state.Users, state.Configuration.Keys.ToArray());
        try
        {
            ProjectionSnapshotLimits.Default.Validate(snapshot, entries);
        }
        catch (ProjectionSnapshotLimitExceededException exception)
        {
            return DomainResult.Rejection([new TenantAccessSnapshotLimitExceededRejection(
                tenantId, exception.Limit, exception.Actual, exception.Maximum)]);
        }

        return DomainResult.Success([snapshot with
        {
            Members = state.Users.OrderBy(member => member.Key, StringComparer.Ordinal)
                .ToDictionary(member => member.Key, member => member.Value, StringComparer.Ordinal),
            ConfigurationKeys = snapshot.ConfigurationKeys.Order(StringComparer.Ordinal).ToArray(),
        }]);
    }

    // Only the three real roles are assignable; the Unknown sentinel (ordinal 0) and out-of-range
    // values are rejected. Replaces a bare Enum.IsDefined check, which now accepts Unknown (TEN-1).
    private static bool IsAssignableRole(TenantRole role)
        => role is TenantRole.TenantOwner or TenantRole.TenantContributor or TenantRole.TenantReader;

    private static bool IsMalformedMember(KeyValuePair<string, TenantRole> member)
        => string.IsNullOrWhiteSpace(member.Key) || !IsAssignableRole(member.Value);

    private static bool IsAuthorized(TenantState state, string actorUserId, TenantRole minimumRole)
        => state.Users is not null && state.Users.TryGetValue(actorUserId, out TenantRole actorRole) && MeetsMinimumRole(actorRole, minimumRole);

    private static DomainResult InsufficientPermissions(
        string tenantId,
        CommandEnvelope envelope,
        TenantState? state,
        string commandName)
        => DomainResult.Rejection([new InsufficientPermissionsRejection(
            tenantId,
            envelope.UserId,
            GetActorRole(state, envelope.UserId),
            commandName)]);

    private static TenantRole? GetActorRole(TenantState? state, string actorUserId)
        => state?.Users is not null && state.Users.TryGetValue(actorUserId, out TenantRole role) ? role : null;

    /// <summary>
    /// Checks if the actor's role meets or exceeds the minimum required role.
    /// Uses explicit hierarchy to avoid fragile enum ordinal dependency.
    /// Default deny: unknown roles are rejected. Update this method when adding new TenantRole values.
    /// </summary>
    /// <remarks>
    /// Excluded from coverage: callers (<see cref="IsAuthorized"/>) only ever pass a
    /// <see cref="TenantRole.TenantContributor"/> or <see cref="TenantRole.TenantOwner"/> minimum, and
    /// <paramref name="minimumRole"/> is always a defined enum value. The <see cref="TenantRole.TenantReader"/>
    /// arm and the default-deny arm are therefore unreachable defensive/extensibility branches that exist to
    /// keep the hierarchy explicit when new roles are added. The reachable Contributor/Owner authorization
    /// behavior is asserted by the RBAC scenarios in TenantAggregateTests.
    /// </remarks>
    [ExcludeFromCodeCoverage(Justification = "Reader-minimum and default-deny arms are unreachable via the public command API; reachable RBAC behavior is covered by handler-level tests.")]
    private static bool MeetsMinimumRole(TenantRole actorRole, TenantRole minimumRole)
        => minimumRole switch {
            TenantRole.TenantReader => true,
            TenantRole.TenantContributor => actorRole is TenantRole.TenantContributor or TenantRole.TenantOwner,
            TenantRole.TenantOwner => actorRole is TenantRole.TenantOwner,
            _ => false,
        };

    // SECURITY (EventStore Story 5.5, FR28): "actor:globalAdmin" is an untrusted wire hint, never authority on its own.
    // The EventStore domain-service SDK removes it at the /process boundary unless TenantsGlobalAdministratorVerifier
    // confirms the acting user's current authority from the native global-administrators source. An envelope processed
    // outside that boundary must apply the same verification.
    private static bool IsGlobalAdmin(CommandEnvelope envelope)
        => envelope.Extensions?.TryGetValue(GlobalAdminExtensionKey, out string? value) == true
           && string.Equals(value, "true", StringComparison.Ordinal);
}
