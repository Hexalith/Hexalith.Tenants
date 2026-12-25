using System.Text.Json.Serialization;

using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;

namespace Hexalith.Tenants.Server.Aggregates;

public sealed class TenantState {
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TenantStatus Status { get; set; }
    public Dictionary<string, TenantRole> Users { get; set; } = [];
    public bool HasMembershipHistory { get; set; }
    public Dictionary<string, string> Configuration { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets the creation-time marker for synthetic tenants.</summary>
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsSynthetic { get; private set; }

    /// <summary>Gets the immutable run creator, if any, from the first creation.</summary>
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RunActorId { get; private set; }

    public void Apply(TenantCreated e) {
        ArgumentNullException.ThrowIfNull(e);
        if (string.IsNullOrEmpty(TenantId)) {
            IsSynthetic = e.IsSynthetic;
            RunActorId = e.RunActorId;
        }

        TenantId = e.TenantId;
        Name = e.Name;
        Description = e.Description;
        Status = TenantStatus.Active;
        CreatedAt = e.CreatedAt;
    }

    public void Apply(TenantUpdated e) {
        ArgumentNullException.ThrowIfNull(e);
        Name = e.Name;
        Description = e.Description;
    }

    public void Apply(TenantDisabled e) {
        ArgumentNullException.ThrowIfNull(e);
        Status = TenantStatus.Disabled;
    }

    public void Apply(TenantEnabled e) {
        ArgumentNullException.ThrowIfNull(e);
        Status = TenantStatus.Active;
    }

    public void Apply(UserAddedToTenant e) {
        ArgumentNullException.ThrowIfNull(e);
        Users[e.UserId] = e.Role;
        HasMembershipHistory = true;
    }

    public void Apply(UserRemovedFromTenant e) {
        ArgumentNullException.ThrowIfNull(e);
        _ = Users.Remove(e.UserId);
    }

    public void Apply(UserRoleChanged e) {
        ArgumentNullException.ThrowIfNull(e);
        Users[e.UserId] = e.NewRole;
    }

    public void Apply(TenantConfigurationSet e) {
        ArgumentNullException.ThrowIfNull(e);
        Configuration[e.Key] = e.Value;
    }

    public void Apply(TenantConfigurationRemoved e) {
        ArgumentNullException.ThrowIfNull(e);
        _ = Configuration.Remove(e.Key);
    }

    public void Apply(ConfigurationLimitExceededRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    /// <summary>Replays a rejected configuration write without changing state.</summary>
    /// <param name="e">The empty configuration key rejection.</param>
    public void Apply(ConfigurationKeyRequiredRejection e)
    {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(ConfigurationKeyNotFoundRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(InsufficientPermissionsRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(RoleEscalationRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(TenantAlreadyExistsRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    /// <summary>Replays a rejected create attempt without changing state.</summary>
    /// <param name="e">The invalid tenant identifier rejection.</param>
    public void Apply(SyntheticTenantIdInvalidRejection e)
    {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(TenantDisabledRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(TenantLifecycleStateAlreadySetRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(TenantNotFoundRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(UserAlreadyInTenantRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    public void Apply(UserNotInTenantRejection e) {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    /// <summary>Recovery evidence never changes the authoritative tenant state during replay.</summary>
    public void Apply(TenantAccessRefreshed e)
    {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    /// <summary>A bounded recovery rejection changes no tenant state.</summary>
    public void Apply(TenantAccessSnapshotLimitExceededRejection e)
    {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    /// <summary>A malformed-state recovery rejection changes no tenant state.</summary>
    /// <param name="e">The malformed-state recovery rejection.</param>
    public void Apply(TenantAccessStateMalformedRejection e)
    {
        ArgumentNullException.ThrowIfNull(e);
        MarkReplayOnlyEventHandled();
    }

    internal TenantState CreateDetachedCopy(
        Dictionary<string, TenantRole> users,
        Dictionary<string, string> configuration)
        => new() {
            TenantId = TenantId,
            Name = Name,
            Description = Description,
            Status = Status,
            Users = users,
            HasMembershipHistory = HasMembershipHistory,
            Configuration = configuration,
            CreatedAt = CreatedAt,
            IsSynthetic = IsSynthetic,
            RunActorId = RunActorId,
        };

    private void MarkReplayOnlyEventHandled() => _ = TenantId;
}
