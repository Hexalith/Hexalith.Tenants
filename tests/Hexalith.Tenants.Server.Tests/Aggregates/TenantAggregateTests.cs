using System.Reflection;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;
using Hexalith.Tenants.Server.Aggregates;

using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Aggregates;

public class TenantAggregateTests {
    private static CommandEnvelope CreateCommand<T>(
        T command,
        string actorUserId = "test-user",
        bool isGlobalAdmin = false,
        string? aggregateId = null,
        string? globalAdminExtensionValue = null)
        where T : notnull {
        string commandTenantId = ((dynamic)command).TenantId;
        return new(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            "system",
            "tenants",
            aggregateId ?? commandTenantId,
            typeof(T).Name,
            JsonSerializer.SerializeToUtf8Bytes(command),
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            null,
            actorUserId,
            isGlobalAdmin || globalAdminExtensionValue is not null
                ? new Dictionary<string, string> { ["actor:globalAdmin"] = globalAdminExtensionValue ?? "true" }
                : null);
    }

    private static TenantState CreateStateWithRoles() {
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "contributor-user", TenantRole.TenantContributor));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));
        return state;
    }

    // ===== Story 2.3: Tenant Lifecycle Handle Method Tests =====

    // Test 1: CreateTenant with no prior state → Success (AC #1)
    [Fact]
    public async Task CreateTenant_with_no_prior_state_produces_TenantCreated() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new CreateTenant("acme", "Acme Corp", "Test tenant"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<TenantCreated>();
        ((TenantCreated)evt).TenantId.ShouldBe("acme");
        ((TenantCreated)evt).Name.ShouldBe("Acme Corp");
        ((TenantCreated)evt).Description.ShouldBe("Test tenant");
        ((TenantCreated)evt).IsSynthetic.ShouldBeNull();
        ((TenantCreated)evt).CreatedAt.ShouldBeInRange(
            DateTimeOffset.UtcNow.AddSeconds(-5),
            DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task CreateSyntheticTenant_creates_an_active_synthetic_tenant() {
        var command = new CreateSyntheticTenant("local-ci-1");
        CommandEnvelope envelope = CreateCommand(command, isGlobalAdmin: true) with { CommandType = CreateSyntheticTenant.CommandType };
        DomainResult result = await new TenantAggregate().ProcessAsync(envelope, currentState: null);

        result.IsSuccess.ShouldBeTrue();
        TenantCreated created = result.Events.Single().ShouldBeOfType<TenantCreated>();
        created.TenantId.ShouldBe(command.TenantId);
        created.IsSynthetic.ShouldBe(true);

        var state = new TenantState();
        state.Apply(created);
        state.Status.ShouldBe(TenantStatus.Active);
        state.IsSynthetic.ShouldBe(true);
    }

    [Fact]
    public async Task CreateSyntheticTenant_replays_as_no_op_and_CreateTenant_rejects_the_same_id() {
        var command = new CreateSyntheticTenant("local-ci-1");
        var aggregate = new TenantAggregate();
        CommandEnvelope envelope = CreateCommand(command, isGlobalAdmin: true);
        DomainResult created = await aggregate.ProcessAsync(envelope, currentState: null);

        DomainResult rerun = await aggregate.ProcessAsync(envelope, currentState: created.Events);
        rerun.IsNoOp.ShouldBeTrue();
        rerun.Events.ShouldBeEmpty();

        var state = new TenantState();
        TenantCreated creation = created.Events.Single().ShouldBeOfType<TenantCreated>();
        state.Apply(creation);
        state.Apply(creation with { IsSynthetic = null });
        state.Apply(new TenantDisabled(command.TenantId, DateTimeOffset.UtcNow));
        JsonElement snapshot = JsonSerializer.SerializeToElement(state);
        (await aggregate.ProcessAsync(envelope, snapshot)).IsNoOp.ShouldBeTrue();

        DomainResult normalCreate = await aggregate.ProcessAsync(
            CreateCommand(new CreateTenant(command.TenantId, "Tenant", null), isGlobalAdmin: true),
            currentState: created.Events);
        normalCreate.IsRejection.ShouldBeTrue();
        normalCreate.Events.Single().ShouldBeOfType<TenantAlreadyExistsRejection>();
    }

    [Fact]
    public async Task CreateSyntheticTenant_rejects_collision_with_a_real_tenant() {
        var command = new CreateSyntheticTenant("acme");
        DomainResult result = await new TenantAggregate().ProcessAsync(
            CreateCommand(command, isGlobalAdmin: true), CreateStateWithRoles());

        result.IsRejection.ShouldBeTrue();
        result.Events.Single().ShouldBeOfType<TenantAlreadyExistsRejection>().TenantId.ShouldBe(command.TenantId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("TRUE")]
    public async Task CreateSyntheticTenant_requires_verified_global_admin_before_checking_the_id(string? hint) {
        var command = new CreateSyntheticTenant("system");
        DomainResult result = await new TenantAggregate().ProcessAsync(
            CreateCommand(command, globalAdminExtensionValue: hint), currentState: null);

        result.IsRejection.ShouldBeTrue();
        result.Events.Single().ShouldBeOfType<InsufficientPermissionsRejection>().CommandName.ShouldBe(nameof(CreateSyntheticTenant));
    }

    [Theory]
    [InlineData("system")]
    [InlineData("Tenant")]
    [InlineData("bad_id")]
    [InlineData("test.tenant")]
    public async Task CreateSyntheticTenant_rejects_an_invalid_aggregate_id_before_checking_state(string invalidId) {
        var command = new CreateSyntheticTenant("valid-id");
        DomainResult result = await new TenantAggregate().ProcessAsync(
            CreateCommand(command, isGlobalAdmin: true, aggregateId: invalidId), CreateStateWithRoles());

        result.IsRejection.ShouldBeTrue();
        result.Events.Single().ShouldBeOfType<SyntheticTenantIdInvalidRejection>().TenantId.ShouldBe(invalidId);
    }

    [Fact]
    public async Task CreateSyntheticTenant_can_follow_a_rejected_attempt() {
        var command = new CreateSyntheticTenant("local-ci-1");
        var aggregate = new TenantAggregate();
        DomainResult denied = await aggregate.ProcessAsync(CreateCommand(command), currentState: null);
        DomainResult admitted = await aggregate.ProcessAsync(
            CreateCommand(command, isGlobalAdmin: true), currentState: denied.Events);

        admitted.IsSuccess.ShouldBeTrue();
        admitted.Events.Single().ShouldBeOfType<TenantCreated>().IsSynthetic.ShouldBe(true);
    }

    // Test 2: CreateTenant when tenant already exists → Rejection (AC #2)
    [Fact]
    public async Task CreateTenant_when_tenant_exists_produces_rejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new CreateTenant("acme", "Acme Corp", "Test"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantAlreadyExistsRejection>();
    }

    [Fact]
    public async Task CreateTenant_without_globalAdmin_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new CreateTenant("acme", "Acme Corp", "Test tenant"),
            actorUserId: "tenant-owner");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("tenant-owner");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(CreateTenant));
        result.Events.ShouldNotContain(e => e is TenantCreated);
    }

    [Fact]
    public async Task CreateTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new CreateTenant("body-tenant", "Acme Corp", "Test tenant"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsSuccess.ShouldBeTrue();
        TenantCreated evt = result.Events[0].ShouldBeOfType<TenantCreated>();
        evt.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 3: UpdateTenant on active tenant → Success (AC #3)
    [Fact]
    public async Task UpdateTenant_on_active_tenant_produces_TenantUpdated() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantContributor));

        CommandEnvelope cmd = CreateCommand(new UpdateTenant("acme", "New Name", "New Desc"));

        DateTimeOffset before = DateTimeOffset.UtcNow;
        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);
        DateTimeOffset after = DateTimeOffset.UtcNow;

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<TenantUpdated>();
        ((TenantUpdated)evt).TenantId.ShouldBe("acme");
        ((TenantUpdated)evt).Name.ShouldBe("New Name");
        ((TenantUpdated)evt).Description.ShouldBe("New Desc");
        ((TenantUpdated)evt).UpdatedAt.ShouldBeInRange(before, after);
    }

    [Fact]
    public async Task UpdateTenant_with_identical_name_and_description_still_produces_TenantUpdated() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Same Desc", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantContributor));

        CommandEnvelope cmd = CreateCommand(new UpdateTenant("acme", "Acme Corp", "Same Desc"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        TenantUpdated evt = result.Events[0].ShouldBeOfType<TenantUpdated>();
        evt.Name.ShouldBe("Acme Corp");
        evt.Description.ShouldBe("Same Desc");
        result.IsNoOp.ShouldBeFalse();
    }

    // Test 4: UpdateTenant on non-existent tenant → Rejection (AC #7)
    [Fact]
    public async Task UpdateTenant_on_nonexistent_tenant_produces_rejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new UpdateTenant("acme", "Name", "Desc"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task UpdateTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("body-tenant", "New Name", "New Desc"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantUpdated evt = result.Events[0].ShouldBeOfType<TenantUpdated>();
        evt.TenantId.ShouldBe("envelope-tenant");
    }

    [Fact]
    public async Task UpdateTenant_not_found_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("body-tenant", "Name", "Desc"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        TenantNotFoundRejection rejection = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 5: UpdateTenant on disabled tenant → Rejection (AC #5)
    [Fact]
    public async Task UpdateTenant_on_disabled_tenant_produces_rejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new UpdateTenant("acme", "New Name", "New Desc"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // Test 6: DisableTenant on active tenant → Success (AC #4)
    [Fact]
    public async Task DisableTenant_on_active_tenant_produces_TenantDisabled() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new DisableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<TenantDisabled>();
        ((TenantDisabled)evt).TenantId.ShouldBe("acme");
        ((TenantDisabled)evt).DisabledAt.ShouldBeInRange(
            DateTimeOffset.UtcNow.AddSeconds(-5),
            DateTimeOffset.UtcNow.AddSeconds(1));
    }

    // Test 7: DisableTenant on non-existent tenant → Rejection (AC #7)
    [Fact]
    public async Task DisableTenant_on_nonexistent_tenant_produces_rejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new DisableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task DisableTenant_not_found_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new DisableTenant("body-tenant"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        TenantNotFoundRejection rejection = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 8: DisableTenant on already disabled tenant -> structured duplicate-state rejection
    [Fact]
    public async Task DisableTenant_on_already_disabled_tenant_produces_TenantLifecycleStateAlreadySetRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new DisableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        TenantLifecycleStateAlreadySetRejection rejection = result.Events[0].ShouldBeOfType<TenantLifecycleStateAlreadySetRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.CurrentStatus.ShouldBe(TenantStatus.Disabled);
        rejection.RequestedStatus.ShouldBe(TenantStatus.Disabled);
        rejection.CommandName.ShouldBe(nameof(DisableTenant));
        result.Events.ShouldNotContain(e => e is TenantDisabled);
    }

    [Fact]
    public async Task DisableTenant_without_globalAdmin_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new DisableTenant("acme"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("owner-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantOwner);
        rejection.CommandName.ShouldBe(nameof(DisableTenant));
        result.Events.ShouldNotContain(e => e is TenantDisabled);
    }

    [Fact]
    public async Task DisableTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(
            new DisableTenant("body-tenant"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantDisabled evt = result.Events[0].ShouldBeOfType<TenantDisabled>();
        evt.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 9: EnableTenant on disabled tenant → Success (AC #6)
    [Fact]
    public async Task EnableTenant_on_disabled_tenant_produces_TenantEnabled() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new EnableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<TenantEnabled>();
        ((TenantEnabled)evt).TenantId.ShouldBe("acme");
        ((TenantEnabled)evt).EnabledAt.ShouldBeInRange(
            DateTimeOffset.UtcNow.AddSeconds(-5),
            DateTimeOffset.UtcNow.AddSeconds(1));
    }

    // Test 10: EnableTenant on non-existent tenant → Rejection (AC #7)
    [Fact]
    public async Task EnableTenant_on_nonexistent_tenant_produces_rejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new EnableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task EnableTenant_not_found_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new EnableTenant("body-tenant"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        TenantNotFoundRejection rejection = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 11: EnableTenant on already active tenant -> structured duplicate-state rejection
    [Fact]
    public async Task EnableTenant_on_already_active_tenant_produces_TenantLifecycleStateAlreadySetRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new EnableTenant("acme"), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        TenantLifecycleStateAlreadySetRejection rejection = result.Events[0].ShouldBeOfType<TenantLifecycleStateAlreadySetRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.CurrentStatus.ShouldBe(TenantStatus.Active);
        rejection.RequestedStatus.ShouldBe(TenantStatus.Active);
        rejection.CommandName.ShouldBe(nameof(EnableTenant));
        result.Events.ShouldNotContain(e => e is TenantEnabled);
    }

    [Fact]
    public async Task EnableTenant_without_globalAdmin_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(
            new EnableTenant("acme"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("owner-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantOwner);
        rejection.CommandName.ShouldBe(nameof(EnableTenant));
        result.Events.ShouldNotContain(e => e is TenantEnabled);
    }

    [Fact]
    public async Task EnableTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("envelope-tenant", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(
            new EnableTenant("body-tenant"),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantEnabled evt = result.Events[0].ShouldBeOfType<TenantEnabled>();
        evt.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 12: State replay — Create → Update → Disable → Enable (AC #8)
    [Fact]
    public async Task State_replay_tracks_tenant_lifecycle_correctly() {
        var aggregate = new TenantAggregate();

        // Step 1: Create tenant
        CommandEnvelope createCmd = CreateCommand(new CreateTenant("acme", "Acme Corp", "Test tenant"), isGlobalAdmin: true);
        DomainResult createResult = await aggregate.ProcessAsync(createCmd, currentState: null);
        createResult.IsSuccess.ShouldBeTrue();

        var state = new TenantState();
        state.Apply((TenantCreated)createResult.Events[0]);
        state.TenantId.ShouldBe("acme");
        state.Name.ShouldBe("Acme Corp");
        state.Description.ShouldBe("Test tenant");
        state.Status.ShouldBe(TenantStatus.Active);
        state.CreatedAt.ShouldNotBe(default);

        // Add test-user as Contributor so UpdateTenant RBAC passes
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantContributor));

        // Step 2: Update tenant
        CommandEnvelope updateCmd = CreateCommand(new UpdateTenant("acme", "Updated Name", "Updated Desc"));
        DomainResult updateResult = await aggregate.ProcessAsync(updateCmd, currentState: state);
        updateResult.IsSuccess.ShouldBeTrue();

        state.Apply((TenantUpdated)updateResult.Events[0]);
        state.Name.ShouldBe("Updated Name");
        state.Description.ShouldBe("Updated Desc");

        // Step 3: Disable tenant
        CommandEnvelope disableCmd = CreateCommand(new DisableTenant("acme"), isGlobalAdmin: true);
        DomainResult disableResult = await aggregate.ProcessAsync(disableCmd, currentState: state);
        disableResult.IsSuccess.ShouldBeTrue();

        state.Apply((TenantDisabled)disableResult.Events[0]);
        state.Status.ShouldBe(TenantStatus.Disabled);

        // Step 4: Enable tenant
        CommandEnvelope enableCmd = CreateCommand(new EnableTenant("acme"), isGlobalAdmin: true);
        DomainResult enableResult = await aggregate.ProcessAsync(enableCmd, currentState: state);
        enableResult.IsSuccess.ShouldBeTrue();

        state.Apply((TenantEnabled)enableResult.Events[0]);
        state.Status.ShouldBe(TenantStatus.Active);
    }

    [Fact]
    public void TenantState_apply_methods_update_users_and_configuration() {
        var state = new TenantState();

        state.Apply(new TenantCreated("acme", "Acme Corp", "Test tenant", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));
        state.Apply(new UserAddedToTenant("acme", "user-2", TenantRole.TenantOwner));
        state.HasMembershipHistory.ShouldBeTrue();
        state.Apply(new UserRoleChanged("acme", "user-1", TenantRole.TenantReader, TenantRole.TenantContributor));
        state.Apply(new TenantConfigurationSet("acme", "billing.plan", "pro"));

        state.Users["user-1"].ShouldBe(TenantRole.TenantContributor);
        state.Users["user-2"].ShouldBe(TenantRole.TenantOwner);
        state.Configuration["billing.plan"].ShouldBe("pro");

        state.Apply(new UserRemovedFromTenant("acme", "user-1"));
        state.Apply(new TenantConfigurationRemoved("acme", "billing.plan"));

        state.Users.ContainsKey("user-1").ShouldBeFalse();
        state.Users["user-2"].ShouldBe(TenantRole.TenantOwner);
        state.HasMembershipHistory.ShouldBeTrue();
        state.Configuration.ContainsKey("billing.plan").ShouldBeFalse();
    }

    // ===== Story 3.1: User-Role Management Handle Method Tests =====

    // A verified global administrator can bootstrap any assignable role.
    [Theory]
    [InlineData(TenantRole.TenantOwner)]
    [InlineData(TenantRole.TenantContributor)]
    [InlineData(TenantRole.TenantReader)]
    public async Task AddUserToTenant_by_global_administrator_bootstraps_first_member(TenantRole role) {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", role), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<UserAddedToTenant>();
        ((UserAddedToTenant)evt).TenantId.ShouldBe("acme");
        ((UserAddedToTenant)evt).UserId.ShouldBe("user-1");
        ((UserAddedToTenant)evt).Role.ShouldBe(role);
    }

    [Fact]
    public async Task AddUserToTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("body-tenant", "reader-user", TenantRole.TenantReader),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserAddedToTenant evt = result.Events[0].ShouldBeOfType<UserAddedToTenant>();
        evt.TenantId.ShouldBe("envelope-tenant");
        evt.UserId.ShouldBe("reader-user");
        evt.Role.ShouldBe(TenantRole.TenantReader);
    }

    // Test 14: AddUserToTenant on null state → TenantNotFoundRejection (AC #1)
    [Fact]
    public async Task AddUserToTenant_on_null_state_produces_TenantNotFoundRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.TenantReader));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task AddUserToTenant_rejections_use_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var activeState = new TenantState();
        activeState.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        activeState.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));
        activeState.Apply(new UserAddedToTenant("envelope-tenant", "existing-user", TenantRole.TenantReader));

        var disabledState = new TenantState();
        disabledState.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        disabledState.Apply(new TenantDisabled("envelope-tenant", DateTimeOffset.UtcNow));

        DomainResult[] results =
        [
            await aggregate.ProcessAsync(
                CreateCommand(
                    new AddUserToTenant("body-tenant", "new-user", TenantRole.TenantReader),
                    aggregateId: "envelope-tenant"),
                currentState: null),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new AddUserToTenant("body-tenant", "new-user", TenantRole.TenantReader),
                    isGlobalAdmin: true,
                    aggregateId: "envelope-tenant"),
                currentState: disabledState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new AddUserToTenant("body-tenant", "new-user", TenantRole.TenantReader),
                    actorUserId: "reader-user",
                    aggregateId: "envelope-tenant"),
                currentState: activeState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new AddUserToTenant("body-tenant", "new-user", TenantRole.Unknown),
                    actorUserId: "owner-user",
                    aggregateId: "envelope-tenant"),
                currentState: activeState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new AddUserToTenant("body-tenant", "existing-user", TenantRole.TenantOwner),
                    actorUserId: "owner-user",
                    aggregateId: "envelope-tenant"),
                currentState: activeState),
        ];

        foreach (DomainResult result in results) {
            result.IsRejection.ShouldBeTrue();
        }

        results[0].Events[0].ShouldBeOfType<TenantNotFoundRejection>().TenantId.ShouldBe("envelope-tenant");
        results[1].Events[0].ShouldBeOfType<TenantDisabledRejection>().TenantId.ShouldBe("envelope-tenant");
        results[2].Events[0].ShouldBeOfType<InsufficientPermissionsRejection>().TenantId.ShouldBe("envelope-tenant");
        results[3].Events[0].ShouldBeOfType<RoleEscalationRejection>().TenantId.ShouldBe("envelope-tenant");
        results[4].Events[0].ShouldBeOfType<UserAlreadyInTenantRejection>().TenantId.ShouldBe("envelope-tenant");
    }

    // Test 15: AddUserToTenant on disabled tenant → TenantDisabledRejection (AC #1)
    [Fact]
    public async Task AddUserToTenant_on_disabled_tenant_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.TenantReader));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // Test 16: AddUserToTenant when user already member → UserAlreadyInTenantRejection (AC #2)
    [Fact]
    public async Task AddUserToTenant_when_user_already_member_produces_UserAlreadyInTenantRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.TenantOwner));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        UserAlreadyInTenantRejection rejection = result.Events[0].ShouldBeOfType<UserAlreadyInTenantRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.UserId.ShouldBe("user-1");
        rejection.ExistingRole.ShouldBe(TenantRole.TenantReader);
    }

    // Test 17: An authorized add with undefined role produces RoleEscalationRejection (AC #6).
    [Fact]
    public async Task AddUserToTenant_with_undefined_role_produces_RoleEscalationRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", (TenantRole)99), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<RoleEscalationRejection>();
    }

    // Test 18: RemoveUserFromTenant when user is member → Success (AC #3)
    [Fact]
    public async Task RemoveUserFromTenant_when_user_is_member_produces_UserRemovedFromTenant() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new RemoveUserFromTenant("acme", "user-1"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        IEventPayload evt = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
        ((UserRemovedFromTenant)evt).TenantId.ShouldBe("acme");
        ((UserRemovedFromTenant)evt).UserId.ShouldBe("user-1");

        state.Apply((UserRemovedFromTenant)evt);
        state.Users.ShouldNotContainKey("user-1");
        state.Users["test-user"].ShouldBe(TenantRole.TenantOwner);
        state.HasMembershipHistory.ShouldBeTrue();
    }

    [Fact]
    public async Task RemoveUserFromTenant_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("envelope-tenant", "reader-user", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("body-tenant", "reader-user"),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRemovedFromTenant evt = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
        evt.TenantId.ShouldBe("envelope-tenant");
        evt.UserId.ShouldBe("reader-user");
    }

    // Test 19: RemoveUserFromTenant on null state → TenantNotFoundRejection (AC #3)
    [Fact]
    public async Task RemoveUserFromTenant_on_null_state_produces_TenantNotFoundRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new RemoveUserFromTenant("acme", "user-1"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task RemoveUserFromTenant_not_found_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("body-tenant", "user-1"),
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        TenantNotFoundRejection rejection = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 20: RemoveUserFromTenant on disabled tenant → TenantDisabledRejection (AC #3)
    [Fact]
    public async Task RemoveUserFromTenant_on_disabled_tenant_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new RemoveUserFromTenant("acme", "user-1"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // Test 21: RemoveUserFromTenant when user not member → UserNotInTenantRejection (AC #4)
    [Fact]
    public async Task RemoveUserFromTenant_when_user_not_member_produces_UserNotInTenantRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(new RemoveUserFromTenant("acme", "user-2"));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserNotInTenantRejection>();
    }

    [Fact]
    public async Task RemoveUserFromTenant_not_member_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("body-tenant", "missing-user"),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        UserNotInTenantRejection rejection = result.Events[0].ShouldBeOfType<UserNotInTenantRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
        rejection.UserId.ShouldBe("missing-user");
    }

    // Test 22: ChangeUserRole with valid new role → Success (AC #5)
    [Fact]
    public async Task ChangeUserRole_with_valid_new_role_produces_UserRoleChanged() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", TenantRole.TenantContributor));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        var roleEvt = (UserRoleChanged)result.Events[0];
        roleEvt.TenantId.ShouldBe("acme");
        roleEvt.UserId.ShouldBe("user-1");
        roleEvt.OldRole.ShouldBe(TenantRole.TenantReader);
        roleEvt.NewRole.ShouldBe(TenantRole.TenantContributor);
    }

    [Theory]
    [InlineData(TenantRole.TenantReader, TenantRole.TenantContributor)]
    [InlineData(TenantRole.TenantReader, TenantRole.TenantOwner)]
    [InlineData(TenantRole.TenantContributor, TenantRole.TenantReader)]
    [InlineData(TenantRole.TenantContributor, TenantRole.TenantOwner)]
    [InlineData(TenantRole.TenantOwner, TenantRole.TenantReader)]
    [InlineData(TenantRole.TenantOwner, TenantRole.TenantContributor)]
    public async Task ChangeUserRole_allows_all_assignable_role_transitions(TenantRole oldRole, TenantRole newRole) {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "target-user", oldRole));
        state.Apply(new UserAddedToTenant("acme", "bystander-user", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "target-user", newRole),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        UserRoleChanged evt = result.Events[0].ShouldBeOfType<UserRoleChanged>();
        evt.UserId.ShouldBe("target-user");
        evt.OldRole.ShouldBe(oldRole);
        evt.NewRole.ShouldBe(newRole);

        state.Apply(evt);
        state.Users["target-user"].ShouldBe(newRole);
        state.Users["owner-user"].ShouldBe(TenantRole.TenantOwner);
        state.Users["bystander-user"].ShouldBe(TenantRole.TenantReader);
    }

    [Fact]
    public async Task ChangeUserRole_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("envelope-tenant", "reader-user", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "reader-user", TenantRole.TenantContributor),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRoleChanged evt = result.Events[0].ShouldBeOfType<UserRoleChanged>();
        evt.TenantId.ShouldBe("envelope-tenant");
        evt.UserId.ShouldBe("reader-user");
        evt.OldRole.ShouldBe(TenantRole.TenantReader);
        evt.NewRole.ShouldBe(TenantRole.TenantContributor);
    }

    // Test 23: ChangeUserRole on null state → TenantNotFoundRejection (AC #5)
    [Fact]
    public async Task ChangeUserRole_on_null_state_produces_TenantNotFoundRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", TenantRole.TenantContributor));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task ChangeUserRole_not_found_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "user-1", TenantRole.TenantContributor),
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        TenantNotFoundRejection rejection = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    // Test 24: ChangeUserRole on disabled tenant → TenantDisabledRejection (AC #5)
    [Fact]
    public async Task ChangeUserRole_on_disabled_tenant_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", TenantRole.TenantContributor));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    [Fact]
    public async Task ChangeUserRole_disabled_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new TenantDisabled("envelope-tenant", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "reader-user", TenantRole.TenantContributor),
            isGlobalAdmin: true,
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        TenantDisabledRejection rejection = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
    }

    [Fact]
    public async Task ChangeUserRole_disabled_state_wins_over_RBAC_membership_same_role_and_role_validation() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "reader-user", TenantRole.TenantReader));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope unauthorizedInvalidRole = CreateCommand(
            new ChangeUserRole("acme", "missing-user", TenantRole.Unknown),
            actorUserId: "unknown-user");
        CommandEnvelope sameRole = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantReader),
            actorUserId: "reader-user");

        DomainResult unauthorizedInvalidRoleResult = await aggregate.ProcessAsync(unauthorizedInvalidRole, currentState: state);
        DomainResult sameRoleResult = await aggregate.ProcessAsync(sameRole, currentState: state);

        foreach (DomainResult result in new[] { unauthorizedInvalidRoleResult, sameRoleResult }) {
            result.IsRejection.ShouldBeTrue();
            TenantDisabledRejection rejection = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
            rejection.TenantId.ShouldBe("acme");
        }
    }

    // Test 25: ChangeUserRole when user not member → UserNotInTenantRejection (AC #5)
    [Fact]
    public async Task ChangeUserRole_when_user_not_member_produces_UserNotInTenantRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-2", TenantRole.TenantContributor));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserNotInTenantRejection>();
    }

    [Fact]
    public async Task ChangeUserRole_not_member_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "missing-user", TenantRole.TenantContributor),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        UserNotInTenantRejection rejection = result.Events[0].ShouldBeOfType<UserNotInTenantRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
        rejection.UserId.ShouldBe("missing-user");
    }

    // Test 26: ChangeUserRole with same role → NoOp (AC #5)
    [Fact]
    public async Task ChangeUserRole_with_same_role_produces_NoOp() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", TenantRole.TenantReader));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsNoOp.ShouldBeTrue();
        result.Events.Count.ShouldBe(0);
    }

    // Test 27: ChangeUserRole with undefined role → RoleEscalationRejection (AC #6)
    [Fact]
    public async Task ChangeUserRole_with_undefined_role_produces_RoleEscalationRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "test-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", (TenantRole)99));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<RoleEscalationRejection>();
    }

    [Fact]
    public async Task ChangeUserRole_role_escalation_rejection_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("envelope-tenant", "reader-user", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "reader-user", (TenantRole)99),
            actorUserId: "owner-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        RoleEscalationRejection rejection = result.Events[0].ShouldBeOfType<RoleEscalationRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
        rejection.UserId.ShouldBe("reader-user");
        rejection.AttemptedRole.ShouldBe((TenantRole)99);
    }

    // Test 28: AddUserToTenant on disabled tenant with existing member → TenantDisabledRejection (verifies switch arm ordering) (AC #1, #2)
    [Fact]
    public async Task AddUserToTenant_on_disabled_tenant_with_existing_member_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.TenantOwner));

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    [Fact]
    public async Task AddUserToTenant_on_disabled_tenant_with_unauthorized_actor_and_invalid_role_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "user-1", TenantRole.Unknown),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    [Fact]
    public async Task Tenant_scoped_commands_on_unknown_status_fail_closed_with_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        state.Status = TenantStatus.Unknown;

        DomainResult updateResult = await aggregate.ProcessAsync(
            CreateCommand(new UpdateTenant("acme", "New Name", "New Desc"), isGlobalAdmin: true),
            currentState: state);
        DomainResult addResult = await aggregate.ProcessAsync(
            CreateCommand(new AddUserToTenant("acme", "new-user", TenantRole.TenantReader), isGlobalAdmin: true),
            currentState: state);
        DomainResult removeResult = await aggregate.ProcessAsync(
            CreateCommand(new RemoveUserFromTenant("acme", "reader-user"), isGlobalAdmin: true),
            currentState: state);
        DomainResult changeRoleResult = await aggregate.ProcessAsync(
            CreateCommand(new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor), isGlobalAdmin: true),
            currentState: state);
        DomainResult setConfigResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "pro"), isGlobalAdmin: true),
            currentState: state);
        DomainResult removeConfigResult = await aggregate.ProcessAsync(
            CreateCommand(new RemoveTenantConfiguration("acme", "billing.plan"), isGlobalAdmin: true),
            currentState: state);

        DomainResult[] results =
        [
            updateResult,
            addResult,
            removeResult,
            changeRoleResult,
            setConfigResult,
            removeConfigResult,
        ];

        foreach (DomainResult result in results) {
            result.IsRejection.ShouldBeTrue();
            result.Events.Count.ShouldBe(1);
            TenantDisabledRejection rejection = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
            rejection.TenantId.ShouldBe("acme");
        }

        results.SelectMany(r => r.Events).Any(e =>
            e is TenantUpdated
                or UserAddedToTenant
                or UserRemovedFromTenant
                or UserRoleChanged
                or TenantConfigurationSet
                or TenantConfigurationRemoved)
            .ShouldBeFalse();
    }

    // ===== Story 3.2: Role Behavior Enforcement (RBAC) Tests =====

    // R1: AddUserToTenant by Reader → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task RBAC_AddUserToTenant_by_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(nameof(AddUserToTenant));
    }

    // R2: AddUserToTenant by Contributor → InsufficientPermissionsRejection (AC #2)
    [Fact]
    public async Task RBAC_AddUserToTenant_by_contributor_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorRole.ShouldBe(TenantRole.TenantContributor);
    }

    // R3: AddUserToTenant by Owner → Success (AC #3)
    [Fact]
    public async Task RBAC_AddUserToTenant_by_owner_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserAddedToTenant>();
    }

    // R4: AddUserToTenant by GlobalAdmin (not in Users) → Success (AC #6)
    [Fact]
    public async Task RBAC_AddUserToTenant_by_globalAdmin_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "global-admin",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserAddedToTenant>();
    }

    [Theory]
    [InlineData("TRUE")]
    [InlineData("True")]
    [InlineData(" true")]
    [InlineData("true ")]
    public async Task RBAC_globalAdmin_extension_requires_exact_true_value(string extensionValue) {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "external-admin",
            aggregateId: "acme",
            globalAdminExtensionValue: extensionValue);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("external-admin");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(AddUserToTenant));
    }

    // R5: AddUserToTenant by non-member → InsufficientPermissionsRejection (AC #5)
    [Fact]
    public async Task RBAC_AddUserToTenant_by_nonMember_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
    }

    // R6: RemoveUserFromTenant by Reader → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task RBAC_RemoveUserFromTenant_by_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "contributor-user"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(nameof(RemoveUserFromTenant));
    }

    // R7: RemoveUserFromTenant by Contributor → InsufficientPermissionsRejection (AC #2)
    [Fact]
    public async Task RBAC_RemoveUserFromTenant_by_contributor_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "reader-user"),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("contributor-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantContributor);
        rejection.CommandName.ShouldBe(nameof(RemoveUserFromTenant));
    }

    // R8: RemoveUserFromTenant by Owner → Success (AC #3)
    [Fact]
    public async Task RBAC_RemoveUserFromTenant_by_owner_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "reader-user"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRemovedFromTenant evt = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
        state.Apply(evt);
        state.Users.ShouldNotContainKey("reader-user");
        state.Users["owner-user"].ShouldBe(TenantRole.TenantOwner);
        state.Users["contributor-user"].ShouldBe(TenantRole.TenantContributor);
    }

    // R9: RemoveUserFromTenant by GlobalAdmin → Success (AC #6)
    [Fact]
    public async Task RBAC_RemoveUserFromTenant_by_globalAdmin_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "reader-user"),
            actorUserId: "global-admin",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
    }

    [Fact]
    public async Task RBAC_RemoveUserFromTenant_allows_globalAdmin_to_remove_last_owner() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "last-owner", TenantRole.TenantOwner));

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "last-owner"),
            actorUserId: "global-admin",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRemovedFromTenant evt = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
        state.Apply(evt);
        state.Users.ShouldBeEmpty();
        state.HasMembershipHistory.ShouldBeTrue();
    }

    [Fact]
    public async Task RBAC_removed_owner_has_no_residual_authority_for_owner_only_commands() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        state.Apply(new UserRemovedFromTenant("acme", "owner-user"));

        CommandEnvelope addCommand = CreateCommand(
            new AddUserToTenant("acme", "new-user", TenantRole.TenantReader),
            actorUserId: "owner-user");
        CommandEnvelope removeCommand = CreateCommand(
            new RemoveUserFromTenant("acme", "reader-user"),
            actorUserId: "owner-user");
        CommandEnvelope changeRoleCommand = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor),
            actorUserId: "owner-user");
        CommandEnvelope setConfigCommand = CreateCommand(
            new SetTenantConfiguration("acme", "billing.plan", "enterprise"),
            actorUserId: "owner-user");
        CommandEnvelope removeConfigCommand = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "owner-user");

        DomainResult[] results =
        [
            await aggregate.ProcessAsync(addCommand, currentState: state),
            await aggregate.ProcessAsync(removeCommand, currentState: state),
            await aggregate.ProcessAsync(changeRoleCommand, currentState: state),
            await aggregate.ProcessAsync(setConfigCommand, currentState: state),
            await aggregate.ProcessAsync(removeConfigCommand, currentState: state),
        ];

        foreach (DomainResult result in results) {
            result.IsRejection.ShouldBeTrue();
            InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
            rejection.ActorUserId.ShouldBe("owner-user");
            rejection.ActorRole.ShouldBeNull();
        }
    }

    // R10: ChangeUserRole by Reader → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task RBAC_ChangeUserRole_by_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "contributor-user", TenantRole.TenantOwner),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(nameof(ChangeUserRole));
    }

    // R11: ChangeUserRole by Contributor → InsufficientPermissionsRejection (AC #2)
    [Fact]
    public async Task RBAC_ChangeUserRole_by_contributor_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantOwner),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("contributor-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantContributor);
        rejection.CommandName.ShouldBe(nameof(ChangeUserRole));
    }

    [Fact]
    public async Task RBAC_ChangeUserRole_insufficient_permissions_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("envelope-tenant", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("envelope-tenant", "reader-user", TenantRole.TenantReader));
        state.Apply(new UserAddedToTenant("envelope-tenant", "target-user", TenantRole.TenantContributor));

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("body-tenant", "target-user", TenantRole.TenantOwner),
            actorUserId: "reader-user",
            aggregateId: "envelope-tenant");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("envelope-tenant");
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(nameof(ChangeUserRole));
    }

    // R12: ChangeUserRole by Owner → Success (AC #3)
    [Fact]
    public async Task RBAC_ChangeUserRole_by_owner_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRoleChanged evt = result.Events[0].ShouldBeOfType<UserRoleChanged>();
        evt.OldRole.ShouldBe(TenantRole.TenantReader);
        evt.NewRole.ShouldBe(TenantRole.TenantContributor);
    }

    // R13: ChangeUserRole by GlobalAdmin → Success (AC #6)
    [Fact]
    public async Task RBAC_ChangeUserRole_by_globalAdmin_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor),
            actorUserId: "global-admin",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserRoleChanged>();
    }

    // R14: UpdateTenant by Reader → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task RBAC_UpdateTenant_by_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("acme", "New Name", "New Desc"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.CommandName.ShouldBe(nameof(UpdateTenant));
    }

    // R15: UpdateTenant by Contributor → Success (AC #4)
    [Fact]
    public async Task RBAC_UpdateTenant_by_contributor_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("acme", "New Name", "New Desc"),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantUpdated>();
    }

    // R16: UpdateTenant by Owner → Success (AC #3)
    [Fact]
    public async Task RBAC_UpdateTenant_by_owner_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("acme", "New Name", "New Desc"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantUpdated>();
    }

    // R17: UpdateTenant by GlobalAdmin → Success (AC #6)
    [Fact]
    public async Task RBAC_UpdateTenant_by_globalAdmin_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("acme", "New Name", "New Desc"),
            actorUserId: "global-admin",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantUpdated>();
    }

    // R18: Owner self-removal → Success (AC #3)
    [Fact]
    public async Task RBAC_owner_self_removal_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "owner-user"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<UserRemovedFromTenant>();
    }

    // R19: Owner self-demotion → Success (AC #3)
    [Fact]
    public async Task RBAC_owner_self_demotion_succeeds() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "owner-user", TenantRole.TenantReader),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        UserRoleChanged evt = result.Events[0].ShouldBeOfType<UserRoleChanged>();
        evt.OldRole.ShouldBe(TenantRole.TenantOwner);
        evt.NewRole.ShouldBe(TenantRole.TenantReader);
    }

    [Theory]
    [InlineData(TenantRole.TenantOwner)]
    [InlineData(TenantRole.TenantContributor)]
    [InlineData(TenantRole.TenantReader)]
    public async Task AddUserToTenant_refuses_first_membership_without_global_administrator(TenantRole role) {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "new-user", role), actorUserId: "ordinary-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events.ShouldHaveSingleItem().ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.ActorUserId.ShouldBe("ordinary-user");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(AddUserToTenant));

        state.Apply(rejection);
        state.Users.ShouldBeEmpty();
        state.HasMembershipHistory.ShouldBeFalse();
    }

    // R20b: After bootstrap, non-owner is rejected
    [Fact]
    public async Task RBAC_after_bootstrap_non_owner_AddUser_is_rejected() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        // Bootstrap: first user becomes Reader (not Owner)
        state.Apply(new UserAddedToTenant("acme", "first-user", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "second-user", TenantRole.TenantReader),
            actorUserId: "first-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
    }

    [Fact]
    public async Task RBAC_previously_populated_tenant_cannot_reopen_bootstrap_after_becoming_empty() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "first-owner", TenantRole.TenantOwner));
        state.Apply(new UserRemovedFromTenant("acme", "first-owner"));

        CommandEnvelope cmd = CreateCommand(
            new AddUserToTenant("acme", "second-user", TenantRole.TenantOwner),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
    }

    // R21: RemoveUserFromTenant by non-member → InsufficientPermissionsRejection (AC #5)
    [Fact]
    public async Task RBAC_RemoveUserFromTenant_by_nonMember_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new RemoveUserFromTenant("acme", "reader-user"),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
    }

    // R22: ChangeUserRole by non-member → InsufficientPermissionsRejection (AC #5)
    [Fact]
    public async Task RBAC_ChangeUserRole_by_nonMember_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
    }

    // R23: UpdateTenant by non-member → InsufficientPermissionsRejection (AC #5)
    [Fact]
    public async Task RBAC_UpdateTenant_by_nonMember_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        CommandEnvelope cmd = CreateCommand(
            new UpdateTenant("acme", "New Name", "New Desc"),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(UpdateTenant));
    }

    // ===== Story 3.3: Tenant Configuration Management Tests =====

    private static TenantState CreateStateWithRolesAndConfig() {
        TenantState state = CreateStateWithRoles();
        state.Apply(new TenantConfigurationSet("acme", "billing.plan", "pro"));
        return state;
    }

    private static TenantState CreateStateWith100ConfigKeys() {
        TenantState state = CreateStateWithRolesAndConfig(); // already has billing.plan
        for (int i = 1; i < 100; i++) {
            state.Apply(new TenantConfigurationSet("acme", $"key.{i}", $"value-{i}"));
        }

        // state.Configuration.Count == 100 (billing.plan + key.1..key.99)
        return state;
    }

    private static TenantState CreateStateWith99ConfigKeys() {
        TenantState state = CreateStateWithRolesAndConfig(); // already has billing.plan
        for (int i = 1; i < 99; i++) {
            state.Apply(new TenantConfigurationSet("acme", $"key.{i}", $"value-{i}"));
        }

        // state.Configuration.Count == 99 (billing.plan + key.1..key.98)
        return state;
    }

    // C1: SetTenantConfiguration success — new key (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_new_key_produces_TenantConfigurationSet() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "theme.color", "blue"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.TenantId.ShouldBe("acme");
        evt.Key.ShouldBe("theme.color");
        evt.Value.ShouldBe("blue");
    }

    [Fact]
    public async Task SetTenantConfiguration_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("body-tenant", "theme.color", "blue"),
            actorUserId: "owner-user",
            aggregateId: "acme");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.TenantId.ShouldBe("acme");
        evt.Key.ShouldBe("theme.color");
        evt.Value.ShouldBe("blue");
    }

    // C2: SetTenantConfiguration overwrite existing key (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_overwrite_existing_key_produces_TenantConfigurationSet() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "billing.plan", "enterprise"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.Key.ShouldBe("billing.plan");
        evt.Value.ShouldBe("enterprise");
    }

    // C3: SetTenantConfiguration dot-delimited key (AC #3)
    [Fact]
    public async Task SetTenantConfiguration_dot_delimited_key_is_accepted() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "parties.maxContacts", "500"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.Key.ShouldBe("parties.maxContacts");
        evt.Value.ShouldBe("500");
    }

    [Fact]
    public async Task SetTenantConfiguration_whitespace_only_key_is_accepted_and_preserved() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        const string whitespaceKey = "   ";
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", whitespaceKey, "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.Key.ShouldBe(whitespaceKey);
        evt.Value.ShouldBe("value");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetTenantConfiguration_EmptyKeyRejectsWithoutMutationAndPreservesLegacyRemoval(bool hasLegacyKey)
    {
        var aggregate = new TenantAggregate();
        List<IEventPayload> history =
        [
            new TenantCreated("acme", "Acme", null, DateTimeOffset.UtcNow),
            new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner),
        ];
        if (hasLegacyKey)
        {
            history.Add(new TenantConfigurationSet("acme", string.Empty, "legacy"));
        }

        CommandEnvelope set = CreateCommand(
            new SetTenantConfiguration("acme", string.Empty, "legacy"), actorUserId: "owner-user")
            with { CommandType = SetTenantConfiguration.CommandType };

        DomainResult result = await aggregate.ProcessAsync(set, currentState: history);

        result.IsRejection.ShouldBeTrue();
        result.Events.Single().ShouldBeOfType<ConfigurationKeyRequiredRejection>().TenantId.ShouldBe("acme");
        // Verify native replay, not whether an HTTP route accepts an empty path segment.
        CommandEnvelope remove = CreateCommand(
            new RemoveTenantConfiguration("acme", string.Empty), actorUserId: "owner-user")
            with { CommandType = RemoveTenantConfiguration.CommandType };
        DomainResult recovery = await aggregate.ProcessAsync(remove, currentState: (IReadOnlyList<IEventPayload>)[.. history, .. result.Events]);
        if (hasLegacyKey)
        {
            recovery.IsSuccess.ShouldBeTrue();
            recovery.Events.Single().ShouldBeOfType<TenantConfigurationRemoved>().Key.ShouldBeEmpty();
        }
        else
        {
            recovery.IsRejection.ShouldBeTrue();
            recovery.Events.Single().ShouldBeOfType<ConfigurationKeyNotFoundRejection>().Key.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task SetTenantConfiguration_EmptyKeyDoesNotOverrideStateOrPermissionsChecks()
    {
        var aggregate = new TenantAggregate();
        var command = new SetTenantConfiguration("acme", string.Empty, "value");
        TenantState active = CreateStateWithRolesAndConfig();
        TenantState disabled = CreateStateWithRolesAndConfig();
        disabled.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));
        CommandEnvelope owner = CreateCommand(command, actorUserId: "owner-user")
            with { CommandType = SetTenantConfiguration.CommandType };
        CommandEnvelope reader = CreateCommand(command, actorUserId: "reader-user")
            with { CommandType = SetTenantConfiguration.CommandType };

        DomainResult absentResult = await aggregate.ProcessAsync(owner, currentState: null);
        DomainResult disabledResult = await aggregate.ProcessAsync(owner, currentState: disabled);
        DomainResult readerResult = await aggregate.ProcessAsync(reader, currentState: active);

        absentResult.Events.Single().ShouldBeOfType<TenantNotFoundRejection>();
        disabledResult.Events.Single().ShouldBeOfType<TenantDisabledRejection>();
        readerResult.Events.Single().ShouldBeOfType<InsufficientPermissionsRejection>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(256)]
    public async Task SetTenantConfiguration_InRangeKeyLengthAllowsEmptyValue(int keyLength)
    {
        string key = new('k', keyLength);
        CommandEnvelope command = CreateCommand(new SetTenantConfiguration("acme", key, string.Empty), actorUserId: "owner-user")
            with { CommandType = SetTenantConfiguration.CommandType };

        DomainResult result = await new TenantAggregate().ProcessAsync(command, currentState: CreateStateWithRoles());

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet written = result.Events.Single().ShouldBeOfType<TenantConfigurationSet>();
        written.Key.ShouldBe(key);
        written.Value.ShouldBeEmpty();
    }

    // C4: SetTenantConfiguration null state → TenantNotFoundRejection (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_null_state_produces_TenantNotFoundRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task SetTenantConfiguration_rejections_use_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        TenantState activeState = CreateStateWith100ConfigKeys();
        TenantState disabledState = CreateStateWithRolesAndConfig();
        disabledState.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        DomainResult[] results =
        [
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", "key", "value"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: null),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", "key", "value"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: disabledState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", "key", "value"),
                    actorUserId: "reader-user",
                    aggregateId: "acme"),
                currentState: activeState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", new string('k', 257), "value"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: activeState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", "key", new string('v', 1025)),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: activeState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new SetTenantConfiguration("body-tenant", "new.key", "value"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: activeState),
        ];

        foreach (DomainResult result in results) {
            result.IsRejection.ShouldBeTrue();
        }

        results[0].Events[0].ShouldBeOfType<TenantNotFoundRejection>().TenantId.ShouldBe("acme");
        results[1].Events[0].ShouldBeOfType<TenantDisabledRejection>().TenantId.ShouldBe("acme");
        results[2].Events[0].ShouldBeOfType<InsufficientPermissionsRejection>().TenantId.ShouldBe("acme");
        results[3].Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>().TenantId.ShouldBe("acme");
        results[4].Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>().TenantId.ShouldBe("acme");
        results[5].Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>().TenantId.ShouldBe("acme");
    }

    // C5: SetTenantConfiguration disabled tenant → TenantDisabledRejection (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_disabled_tenant_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // C6: SetTenantConfiguration reader → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantReader);
        rejection.CommandName.ShouldBe(nameof(SetTenantConfiguration));
    }

    // C7: SetTenantConfiguration contributor → InsufficientPermissionsRejection (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_contributor_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("contributor-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantContributor);
    }

    // C8: SetTenantConfiguration global admin bypasses RBAC (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_global_admin_bypasses_RBAC() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "theme.color", "red"),
            actorUserId: "admin-user",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
    }

    // C9: SetTenantConfiguration key exceeds 256 chars → ConfigurationLimitExceededRejection (AC #6)
    [Fact]
    public async Task SetTenantConfiguration_key_exceeding_max_length_produces_rejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        string longKey = new('k', 257);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", longKey, "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        ConfigurationLimitExceededRejection rejection = result.Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.LimitType.ShouldBe("KeyLength");
        rejection.CurrentCount.ShouldBe(257);
        rejection.MaxAllowed.ShouldBe(256);
    }

    // C10: SetTenantConfiguration value exceeds 1024 chars → ConfigurationLimitExceededRejection (AC #5)
    [Fact]
    public async Task SetTenantConfiguration_value_exceeding_max_length_produces_rejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        string longValue = new('v', 1025);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", longValue),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        ConfigurationLimitExceededRejection rejection = result.Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>();
        rejection.LimitType.ShouldBe("ValueSize");
        rejection.CurrentCount.ShouldBe(1025);
        rejection.MaxAllowed.ShouldBe(1024);
    }

    // C11: SetTenantConfiguration 101st key → ConfigurationLimitExceededRejection (AC #4)
    [Fact]
    public async Task SetTenantConfiguration_101st_key_produces_rejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWith100ConfigKeys();
        state.Configuration.Count.ShouldBe(100);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "new.key", "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        ConfigurationLimitExceededRejection rejection = result.Events[0].ShouldBeOfType<ConfigurationLimitExceededRejection>();
        rejection.LimitType.ShouldBe("KeyCount");
        rejection.CurrentCount.ShouldBe(100);
        rejection.MaxAllowed.ShouldBe(100);
    }

    [Fact]
    public async Task SetTenantConfiguration_100th_distinct_key_produces_success_and_state_stays_at_limit() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWith99ConfigKeys();
        state.Configuration.Count.ShouldBe(99);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key.99", "value-99"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.Key.ShouldBe("key.99");
        state.Apply(evt);
        state.Configuration.Count.ShouldBe(100);
        state.Configuration["key.99"].ShouldBe("value-99");
    }

    // C12: SetTenantConfiguration overwrite existing key when at 100 keys → Success (AC #4)
    [Fact]
    public async Task SetTenantConfiguration_overwrite_at_100_keys_produces_success() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWith100ConfigKeys();
        state.Configuration.Count.ShouldBe(100);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "billing.plan", "enterprise"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationSet evt = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
        evt.Value.ShouldBe("enterprise");
    }

    // C13: SetTenantConfiguration same value → NoOp (AC #1)
    [Fact]
    public async Task SetTenantConfiguration_same_value_produces_NoOp() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "billing.plan", "pro"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsNoOp.ShouldBeTrue();
        result.Events.Count.ShouldBe(0);
    }

    [Fact]
    public async Task SetTenantConfiguration_same_value_at_100_keys_produces_NoOp() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWith100ConfigKeys();
        state.Configuration.Count.ShouldBe(100);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "billing.plan", "pro"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsNoOp.ShouldBeTrue();
        result.Events.Count.ShouldBe(0);
        state.Configuration.Count.ShouldBe(100);
    }

    // C14: RemoveTenantConfiguration success (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_existing_key_produces_TenantConfigurationRemoved() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        TenantConfigurationRemoved evt = result.Events[0].ShouldBeOfType<TenantConfigurationRemoved>();
        evt.TenantId.ShouldBe("acme");
        evt.Key.ShouldBe("billing.plan");

        state.Apply(evt);
        state.Configuration.ContainsKey("billing.plan").ShouldBeFalse();
    }

    [Fact]
    public async Task RemoveTenantConfiguration_uses_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("body-tenant", "billing.plan"),
            actorUserId: "owner-user",
            aggregateId: "acme");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        TenantConfigurationRemoved evt = result.Events[0].ShouldBeOfType<TenantConfigurationRemoved>();
        evt.TenantId.ShouldBe("acme");
        evt.Key.ShouldBe("billing.plan");
    }

    // C15: RemoveTenantConfiguration null state (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_null_state_produces_TenantNotFoundRejection() {
        var aggregate = new TenantAggregate();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: null);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantNotFoundRejection>();
    }

    [Fact]
    public async Task RemoveTenantConfiguration_rejections_use_envelope_aggregate_id_when_command_tenantId_differs() {
        var aggregate = new TenantAggregate();
        TenantState activeState = CreateStateWithRolesAndConfig();
        TenantState disabledState = CreateStateWithRolesAndConfig();
        disabledState.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));

        DomainResult[] results =
        [
            await aggregate.ProcessAsync(
                CreateCommand(
                    new RemoveTenantConfiguration("body-tenant", "billing.plan"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: null),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new RemoveTenantConfiguration("body-tenant", "billing.plan"),
                    actorUserId: "owner-user",
                    aggregateId: "acme"),
                currentState: disabledState),
            await aggregate.ProcessAsync(
                CreateCommand(
                    new RemoveTenantConfiguration("body-tenant", "billing.plan"),
                    actorUserId: "reader-user",
                    aggregateId: "acme"),
                currentState: activeState),
        ];

        foreach (DomainResult result in results) {
            result.IsRejection.ShouldBeTrue();
        }

        results[0].Events[0].ShouldBeOfType<TenantNotFoundRejection>().TenantId.ShouldBe("acme");
        results[1].Events[0].ShouldBeOfType<TenantDisabledRejection>().TenantId.ShouldBe("acme");
        results[2].Events[0].ShouldBeOfType<InsufficientPermissionsRejection>().TenantId.ShouldBe("acme");
    }

    // C16: RemoveTenantConfiguration disabled tenant (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_disabled_tenant_produces_TenantDisabledRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    [Fact]
    public async Task RemoveTenantConfiguration_disabled_tenant_by_reader_produces_TenantDisabledRejection_not_RBAC() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // C17: RemoveTenantConfiguration reader → InsufficientPermissionsRejection (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_reader_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("reader-user");
        rejection.CommandName.ShouldBe(nameof(RemoveTenantConfiguration));
    }

    // C18: RemoveTenantConfiguration non-existent key → ConfigurationKeyNotFoundRejection (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_nonexistent_key_produces_ConfigurationKeyNotFoundRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "nonexistent"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        ConfigurationKeyNotFoundRejection rejection = result.Events[0].ShouldBeOfType<ConfigurationKeyNotFoundRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.Key.ShouldBe("nonexistent");
        result.Events.ShouldNotContain(e => e is TenantConfigurationRemoved);
    }

    [Fact]
    public async Task RemoveTenantConfiguration_missing_key_rejection_preserves_exact_key_and_uses_envelope_aggregate_id() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        const string exactKey = " billing.plan ";
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("body-tenant", exactKey),
            actorUserId: "owner-user",
            aggregateId: "acme");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        ConfigurationKeyNotFoundRejection rejection = result.Events[0].ShouldBeOfType<ConfigurationKeyNotFoundRejection>();
        rejection.TenantId.ShouldBe("acme");
        rejection.Key.ShouldBe(exactKey);
    }

    // C19: RemoveTenantConfiguration global admin bypasses RBAC (AC #2)
    [Fact]
    public async Task RemoveTenantConfiguration_global_admin_bypasses_RBAC() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "admin-user",
            isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantConfigurationRemoved>();
    }

    // C23: RemoveTenantConfiguration contributor → InsufficientPermissionsRejection (RBAC coverage)
    [Fact]
    public async Task RemoveTenantConfiguration_contributor_produces_InsufficientPermissionsRejection() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "contributor-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("contributor-user");
        rejection.ActorRole.ShouldBe(TenantRole.TenantContributor);
        rejection.CommandName.ShouldBe(nameof(RemoveTenantConfiguration));
    }

    // C24: SetTenantConfiguration non-member user → InsufficientPermissionsRejection with null role
    [Fact]
    public async Task SetTenantConfiguration_non_member_produces_InsufficientPermissionsRejection_with_null_role() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(SetTenantConfiguration));
    }

    [Theory]
    [InlineData("reader-user", TenantRole.TenantReader)]
    [InlineData("contributor-user", TenantRole.TenantContributor)]
    [InlineData("unknown-user", null)]
    public async Task SetTenantConfiguration_unauthorized_users_do_not_receive_limit_details(
        string actorUserId,
        TenantRole? expectedRole) {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWith100ConfigKeys();
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "new.key", new string('v', 1025)),
            actorUserId: actorUserId);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe(actorUserId);
        rejection.ActorRole.ShouldBe(expectedRole);
        rejection.CommandName.ShouldBe(nameof(SetTenantConfiguration));
        result.Events.ShouldNotContain(e => e is ConfigurationLimitExceededRejection);
    }

    // C25: RemoveTenantConfiguration non-member user → InsufficientPermissionsRejection with null role
    [Fact]
    public async Task RemoveTenantConfiguration_non_member_produces_InsufficientPermissionsRejection_with_null_role() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        CommandEnvelope cmd = CreateCommand(
            new RemoveTenantConfiguration("acme", "billing.plan"),
            actorUserId: "unknown-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        InsufficientPermissionsRejection rejection = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
        rejection.ActorUserId.ShouldBe("unknown-user");
        rejection.ActorRole.ShouldBeNull();
        rejection.CommandName.ShouldBe(nameof(RemoveTenantConfiguration));
    }

    // C20: SetTenantConfiguration disabled tenant by reader → TenantDisabledRejection (switch arm ordering)
    [Fact]
    public async Task SetTenantConfiguration_disabled_tenant_by_reader_produces_TenantDisabledRejection_not_RBAC() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        state.Apply(new TenantDisabled("acme", DateTimeOffset.UtcNow));
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", "value"),
            actorUserId: "reader-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantDisabledRejection>();
    }

    // C21: SetTenantConfiguration key exactly 256 chars → Success (boundary test, AC #6)
    [Fact]
    public async Task SetTenantConfiguration_key_exactly_at_max_length_produces_success() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        string maxKey = new('k', 256);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", maxKey, "value"),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
    }

    // C22: SetTenantConfiguration value exactly 1024 chars → Success (boundary test, AC #5)
    [Fact]
    public async Task SetTenantConfiguration_value_exactly_at_max_length_produces_success() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRolesAndConfig();
        string maxValue = new('v', 1024);
        CommandEnvelope cmd = CreateCommand(
            new SetTenantConfiguration("acme", "key", maxValue),
            actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsSuccess.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<TenantConfigurationSet>();
    }

    // TEN-1: An authorized add with the Unknown sentinel role produces RoleEscalationRejection.
    [Fact]
    public async Task AddUserToTenant_with_Unknown_role_produces_RoleEscalationRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.Unknown), isGlobalAdmin: true);

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<RoleEscalationRejection>();
    }

    // TEN-1: ChangeUserRole to the Unknown sentinel → RoleEscalationRejection.
    [Fact]
    public async Task ChangeUserRole_to_Unknown_role_produces_RoleEscalationRejection() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "owner-user", TenantRole.TenantOwner));
        state.Apply(new UserAddedToTenant("acme", "user-1", TenantRole.TenantReader));

        CommandEnvelope cmd = CreateCommand(new ChangeUserRole("acme", "user-1", TenantRole.Unknown), actorUserId: "owner-user");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<RoleEscalationRejection>();
    }

    // TEN-1: a member whose stored role is the Unknown sentinel (e.g. materialized from a malformed
    // event) fails owner-gated authorization — fail-closed, not fail-open to TenantOwner.
    [Fact]
    public async Task Member_with_Unknown_role_is_not_authorized_for_owner_operations() {
        var aggregate = new TenantAggregate();
        var state = new TenantState();
        state.Apply(new TenantCreated("acme", "Acme Corp", "Test", DateTimeOffset.Parse("2026-01-15T10:30:00+00:00")));
        state.Apply(new UserAddedToTenant("acme", "ghost", TenantRole.Unknown));

        CommandEnvelope cmd = CreateCommand(new AddUserToTenant("acme", "user-1", TenantRole.TenantReader), actorUserId: "ghost");

        DomainResult result = await aggregate.ProcessAsync(cmd, currentState: state);

        result.IsRejection.ShouldBeTrue();
        _ = result.Events[0].ShouldBeOfType<InsufficientPermissionsRejection>();
    }

    // TenantRole enum sentinel + hierarchy regression test (TEN-1 correction).
    // Authorization is name-based (MeetsMinimumRole), so ordinals are not the privilege source;
    // this guards the Unknown=0 sentinel and the role count.
    [Fact]
    public void TenantRole_reserves_Unknown_sentinel_at_zero() {
        ((int)TenantRole.Unknown).ShouldBe(0);
        ((int)TenantRole.TenantOwner).ShouldBeGreaterThan(0);
        // Relative order of the assignable roles is preserved (informational only).
        ((int)TenantRole.TenantOwner).ShouldBeLessThan((int)TenantRole.TenantContributor);
        ((int)TenantRole.TenantContributor).ShouldBeLessThan((int)TenantRole.TenantReader);
        Enum.GetValues<TenantRole>().Length.ShouldBe(4);
    }

    // Task 3.10: 3-param Handle method discovery guard
    [Fact]
    public void TenantAggregate_exposes_three_param_Handle_methods() {
        MethodInfo[] handleMethods = typeof(TenantAggregate)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => m.Name == "Handle" && m.GetParameters().Length == 3)
            .ToArray();

        handleMethods.Length.ShouldBeGreaterThanOrEqualTo(1,
            "TenantAggregate must have at least one 3-param Handle(Command, State?, CommandEnvelope) method for RBAC enforcement");
    }

    // Story 3.8: retry rehydration must observe membership already added by the winning command.
    [Fact]
    public async Task Concurrent_AddUserToTenant_retry_observes_existing_member_and_rejects_duplicate() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        var command = new AddUserToTenant("acme", "new-user", TenantRole.TenantReader);

        DomainResult winningResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);
        winningResult.IsSuccess.ShouldBeTrue();
        state.Apply(winningResult.Events[0].ShouldBeOfType<UserAddedToTenant>());

        DomainResult retryResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);

        retryResult.IsRejection.ShouldBeTrue();
        UserAlreadyInTenantRejection rejection = retryResult.Events[0].ShouldBeOfType<UserAlreadyInTenantRejection>();
        rejection.UserId.ShouldBe("new-user");
        rejection.ExistingRole.ShouldBe(TenantRole.TenantReader);
        state.Users["new-user"].ShouldBe(TenantRole.TenantReader);
    }

    // Story 3.8: retry rehydration must observe membership already removed by the winning command.
    [Fact]
    public async Task Concurrent_RemoveUserFromTenant_retry_observes_missing_member_and_rejects_duplicate() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        var command = new RemoveUserFromTenant("acme", "reader-user");

        DomainResult winningResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);
        winningResult.IsSuccess.ShouldBeTrue();
        state.Apply(winningResult.Events[0].ShouldBeOfType<UserRemovedFromTenant>());

        DomainResult retryResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);

        retryResult.IsRejection.ShouldBeTrue();
        UserNotInTenantRejection rejection = retryResult.Events[0].ShouldBeOfType<UserNotInTenantRejection>();
        rejection.UserId.ShouldBe("reader-user");
        state.Users.ContainsKey("reader-user").ShouldBeFalse();
    }

    // Story 3.8: a same-role retry converges to NoOp instead of producing duplicate role events.
    [Fact]
    public async Task Concurrent_ChangeUserRole_retry_observes_new_role_and_returns_NoOp() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        var command = new ChangeUserRole("acme", "reader-user", TenantRole.TenantContributor);

        DomainResult winningResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);
        winningResult.IsSuccess.ShouldBeTrue();
        state.Apply(winningResult.Events[0].ShouldBeOfType<UserRoleChanged>());

        DomainResult retryResult = await aggregate.ProcessAsync(
            CreateCommand(command, actorUserId: "owner-user"),
            currentState: state);

        retryResult.IsNoOp.ShouldBeTrue();
        retryResult.Events.ShouldBeEmpty();
        state.Users["reader-user"].ShouldBe(TenantRole.TenantContributor);
    }

    // Story 3.8: ordered same-key configuration writes produce an ordered final state.
    [Fact]
    public async Task Concurrent_SetTenantConfiguration_same_key_retry_preserves_ordered_final_state() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        DomainResult firstResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "pro"), actorUserId: "owner-user"),
            currentState: state);
        firstResult.IsSuccess.ShouldBeTrue();
        state.Apply(firstResult.Events[0].ShouldBeOfType<TenantConfigurationSet>());

        DomainResult secondResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "enterprise"), actorUserId: "owner-user"),
            currentState: state);
        secondResult.IsSuccess.ShouldBeTrue();
        state.Apply(secondResult.Events[0].ShouldBeOfType<TenantConfigurationSet>());

        state.Configuration["billing.plan"].ShouldBe("enterprise");
    }

    // Story 3.8: duplicate same-key/same-value configuration retry converges without a duplicate event.
    [Fact]
    public async Task Concurrent_SetTenantConfiguration_same_value_retry_returns_NoOp_without_duplicate_event() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();

        DomainResult firstResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "pro"), actorUserId: "owner-user"),
            currentState: state);
        firstResult.IsSuccess.ShouldBeTrue();
        state.Apply(firstResult.Events[0].ShouldBeOfType<TenantConfigurationSet>());

        DomainResult retryResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "pro"), actorUserId: "owner-user"),
            currentState: state);

        retryResult.IsNoOp.ShouldBeTrue();
        retryResult.Events.ShouldBeEmpty();
        state.Configuration["billing.plan"].ShouldBe("pro");
    }

    // Story 3.8: remove followed by set is a valid ordered sequence and not an untracked overwrite.
    [Fact]
    public async Task Concurrent_RemoveThenSetTenantConfiguration_retry_preserves_ordered_final_state() {
        var aggregate = new TenantAggregate();
        TenantState state = CreateStateWithRoles();
        state.Apply(new TenantConfigurationSet("acme", "billing.plan", "pro"));

        DomainResult removeResult = await aggregate.ProcessAsync(
            CreateCommand(new RemoveTenantConfiguration("acme", "billing.plan"), actorUserId: "owner-user"),
            currentState: state);
        removeResult.IsSuccess.ShouldBeTrue();
        state.Apply(removeResult.Events[0].ShouldBeOfType<TenantConfigurationRemoved>());

        DomainResult setResult = await aggregate.ProcessAsync(
            CreateCommand(new SetTenantConfiguration("acme", "billing.plan", "enterprise"), actorUserId: "owner-user"),
            currentState: state);
        setResult.IsSuccess.ShouldBeTrue();
        state.Apply(setResult.Events[0].ShouldBeOfType<TenantConfigurationSet>());

        state.Configuration["billing.plan"].ShouldBe("enterprise");
    }
}
