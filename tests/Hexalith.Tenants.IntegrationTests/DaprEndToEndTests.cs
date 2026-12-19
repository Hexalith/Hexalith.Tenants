#pragma warning disable CA2007

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Dapr.Actors;
using Dapr.Actors.Client;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Server.Actors;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;
using Hexalith.Tenants.Contracts.Identity;
using Hexalith.Tenants.IntegrationTests.Fixtures;
using Hexalith.Tenants.Server.Aggregates;

using Shouldly;

using EventEnvelope = Hexalith.EventStore.Server.Events.EventEnvelope;

namespace Hexalith.Tenants.IntegrationTests;

/// <summary>
/// Tier 2 DAPR slim-init end-to-end tests for Story 2.4, AC #10.
/// Validates the full command pipeline: Actor → DAPR State Store → Domain Service Invocation → /process → Aggregate → Events.
/// Requires: dapr init (Redis, Placement, Scheduler running).
/// </summary>
[Collection("TenantsDaprTest")]
[DaprTestSerialization]
public class DaprEndToEndTests : IDisposable {
    private const string GlobalAdminExtensionKey = "actor:globalAdmin";

    private readonly IDisposable _daprTestLease;
    private readonly TenantsDaprTestFixture _fixture;

    public DaprEndToEndTests(TenantsDaprTestFixture fixture) {
        _daprTestLease = DaprTestExecutionGate.Enter();
        _fixture = fixture;
    }

    public void Dispose() {
        _daprTestLease.Dispose();
        GC.SuppressFinalize(this);
    }

    [DaprFact]
    public async Task ProcessRejectsDirectAdministratorEnvelopeWithoutWorkloadCredentials()
    {
        _fixture.SkipIfUnavailable();
        var command = CreateTenantCommand(new CreateTenant($"t-direct-{Guid.NewGuid():N}", "Direct", "Untrusted"));
        using var client = new HttpClient();

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            $"{_fixture.AppEndpoint}/process", new DomainServiceRequest(command, null), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        IAggregateActor proxy = CreateActorProxy(CreateActorProxyFactory(), command);
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(0);
        (await proxy.GetEventsAsync(0)).ShouldBeEmpty();
    }

    [DaprFact]
    public async Task AuthenticatedActorCannotCreateTenantWithAnUnverifiedAdministratorFlag()
    {
        _fixture.SkipIfUnavailable();
        string tenantId = $"t-unverified-{Guid.NewGuid():N}";
        CommandEnvelope command = CreateTenantCommand(new CreateTenant(tenantId, "Unverified", null)) with
        {
            UserId = "non-administrator",
        };
        IAggregateActor proxy = CreateActorProxy(CreateActorProxyFactory(), command);

        CommandProcessingResult result = await proxy.ProcessCommandAsync(command);

        result.Accepted.ShouldBeFalse();
        EventEnvelope persisted = await AssertPersistedOnceAsync<InsufficientPermissionsRejection>(proxy, command, 1);
        InsufficientPermissionsRejection rejection = JsonSerializer.Deserialize<InsufficientPermissionsRejection>(persisted.Payload).ShouldNotBeNull();
        rejection.ActorUserId.ShouldBe(command.UserId);
        rejection.TenantId.ShouldBe(tenantId);
        rejection.CommandName.ShouldBe(nameof(CreateTenant));
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(1);
    }

    [DaprFact]
    public async Task RecoveryRetryRetainsItsOriginalSnapshotAndAFreshOperationCapturesTheCurrentAuthority()
    {
        _fixture.SkipIfUnavailable();
        string tenantId = $"t-refresh-{Guid.NewGuid():N}";
        CommandEnvelope create = CreateTenantCommand(new CreateTenant(tenantId, "Recovery", "Preserved"));
        IAggregateActor proxy = CreateActorProxy(CreateActorProxyFactory(), create);
        AssertAccepted(await proxy.ProcessCommandAsync(create), create, "Tenant setup must succeed");
        CommandEnvelope add = CreateTenantCommand(new AddUserToTenant(tenantId, "revoked", TenantRole.TenantReader));
        AssertAccepted(await proxy.ProcessCommandAsync(add), add, "Membership setup must succeed");
        CommandEnvelope refresh = CreateTenantCommand(new RefreshTenantAccess(tenantId));
        AssertAccepted(await proxy.ProcessCommandAsync(refresh), refresh, "Original recovery must succeed");
        EventEnvelope original = await AssertPersistedOnceAsync<TenantAccessRefreshed>(proxy, refresh, 3);
        TenantAccessRefreshed originalSnapshot = JsonSerializer.Deserialize<TenantAccessRefreshed>(original.Payload).ShouldNotBeNull();
        originalSnapshot.Members["revoked"].ShouldBe(TenantRole.TenantReader);
        CommandEnvelope revoke = CreateTenantCommand(new RemoveUserFromTenant(tenantId, "revoked"));
        AssertAccepted(await proxy.ProcessCommandAsync(revoke), revoke, "Revocation must succeed");
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(4);

        AssertAccepted(await proxy.ProcessCommandAsync(refresh), refresh, "Same operation ID must recover its original result");
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(4, "retry must not append a replacement snapshot");
        EventEnvelope retained = await AssertPersistedOnceAsync<TenantAccessRefreshed>(proxy, refresh, 3);
        retained.Payload.ShouldBe(original.Payload);
        CommandEnvelope fresh = CreateTenantCommand(new RefreshTenantAccess(tenantId));
        fresh.MessageId.ShouldNotBe(refresh.MessageId);
        AssertAccepted(await proxy.ProcessCommandAsync(fresh), fresh, "Fresh operation must capture current authority");
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(5);
        EventEnvelope current = await AssertPersistedOnceAsync<TenantAccessRefreshed>(proxy, fresh, 5);
        TenantAccessRefreshed currentSnapshot = JsonSerializer.Deserialize<TenantAccessRefreshed>(current.Payload).ShouldNotBeNull();
        currentSnapshot.TenantId.ShouldBe(tenantId);
        currentSnapshot.Status.ShouldBe(TenantStatus.Active);
        currentSnapshot.Members.ShouldNotContainKey("revoked");
        EventEnvelope[] stream = await proxy.GetEventsAsync(0);
        stream.Length.ShouldBe(5);
        stream.Count(item => item.EventTypeName == typeof(TenantAccessRefreshed).FullName).ShouldBe(2);
        var state = new TenantState();
        state.Apply(JsonSerializer.Deserialize<TenantCreated>(stream[0].Payload).ShouldNotBeNull());
        state.Apply(JsonSerializer.Deserialize<UserAddedToTenant>(stream[1].Payload).ShouldNotBeNull());
        state.Apply(originalSnapshot);
        state.Apply(JsonSerializer.Deserialize<UserRemovedFromTenant>(stream[3].Payload).ShouldNotBeNull());
        state.Apply(currentSnapshot);
        state.Name.ShouldBe("Recovery");
        state.Description.ShouldBe("Preserved");
        state.Users.ShouldNotContainKey("revoked");
    }

    [DaprFact]
    public async Task SameIdentityRecoveryPersistsTheOriginalDomainEventExactlyOnce()
    {
        _fixture.SkipIfUnavailable();
        foreach (string kind in new[] { "create", "add", "change", "metadata" })
        {
            _fixture.EventPublisher.Reset();
            string tenantId = $"t-retained-{Guid.NewGuid():N}";
            CommandEnvelope create = CreateTenantCommand(new CreateTenant(tenantId, "Original", "Original description"));
            IAggregateActor proxy = CreateActorProxy(CreateActorProxyFactory(), create);
            long expectedSequence = 1;
            if (kind != "create")
            {
                AssertAccepted(await proxy.ProcessCommandAsync(create), create, "Create setup must succeed");
                expectedSequence++;
            }
            if (kind == "change")
            {
                CommandEnvelope add = CreateTenantCommand(new AddUserToTenant(tenantId, "literal-user", TenantRole.TenantReader));
                AssertAccepted(await proxy.ProcessCommandAsync(add), add, "Membership setup must succeed");
                expectedSequence++;
            }
            CommandEnvelope command = kind switch
            {
                "create" => create,
                "add" => CreateTenantCommand(new AddUserToTenant(tenantId, "literal-user", TenantRole.TenantReader)),
                "change" => CreateTenantCommand(new ChangeUserRole(tenantId, "literal-user", TenantRole.TenantContributor)),
                _ => CreateTenantCommand(new UpdateTenant(tenantId, "Updated", "Original edit intent")),
            };
            AssertAccepted(await proxy.ProcessCommandAsync(command), command, "Original delivery must succeed");
            AssertAccepted(await proxy.ProcessCommandAsync(command), command, "Same identity recovery must remain accepted");
            (await proxy.GetCurrentSequenceAsync()).ShouldBe(expectedSequence);
            EventEnvelope persisted = kind switch
            {
                "create" => await AssertPersistedOnceAsync<TenantCreated>(proxy, command, expectedSequence),
                "add" => await AssertPersistedOnceAsync<UserAddedToTenant>(proxy, command, expectedSequence),
                "change" => await AssertPersistedOnceAsync<UserRoleChanged>(proxy, command, expectedSequence),
                _ => await AssertPersistedOnceAsync<TenantUpdated>(proxy, command, expectedSequence),
            };
            persisted.AggregateId.ShouldBe(tenantId);
            persisted.CorrelationId.ShouldBe(command.CorrelationId);
            switch (kind)
            {
                case "create":
                    TenantCreated created = JsonSerializer.Deserialize<TenantCreated>(persisted.Payload).ShouldNotBeNull();
                    created.TenantId.ShouldBe(tenantId);
                    created.Name.ShouldBe("Original");
                    created.Description.ShouldBe("Original description");
                    break;
                case "add":
                    UserAddedToTenant added = JsonSerializer.Deserialize<UserAddedToTenant>(persisted.Payload).ShouldNotBeNull();
                    added.TenantId.ShouldBe(tenantId);
                    added.UserId.ShouldBe("literal-user");
                    added.Role.ShouldBe(TenantRole.TenantReader);
                    break;
                case "change":
                    UserRoleChanged changed = JsonSerializer.Deserialize<UserRoleChanged>(persisted.Payload).ShouldNotBeNull();
                    changed.TenantId.ShouldBe(tenantId);
                    changed.UserId.ShouldBe("literal-user");
                    changed.OldRole.ShouldBe(TenantRole.TenantReader);
                    changed.NewRole.ShouldBe(TenantRole.TenantContributor);
                    break;
                default:
                    TenantUpdated updated = JsonSerializer.Deserialize<TenantUpdated>(persisted.Payload).ShouldNotBeNull();
                    updated.TenantId.ShouldBe(tenantId);
                    updated.Name.ShouldBe("Updated");
                    updated.Description.ShouldBe("Original edit intent");
                    break;
            }
        }
    }

    [DaprFact]
    public async Task CreateTenant_succeeds_end_to_end_with_events_published() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-create-{Guid.NewGuid():N}";
        CommandEnvelope command = CreateTenantCommand(
            new CreateTenant(tenantId, "Acme Corp", "E2E test tenant"));

        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, command);

        // Act
        CommandProcessingResult result = await proxy.ProcessCommandAsync(command);

        // Assert
        _ = result.ShouldNotBeNull();
        AssertAccepted(result, command, "CreateTenant should be accepted");
        result.EventCount.ShouldBe(1, "CreateTenant should produce 1 TenantCreated event");
        result.CorrelationId.ShouldBe(command.CorrelationId);

        EventEnvelope persisted = await AssertPersistedOnceAsync<TenantCreated>(
            proxy,
            command,
            expectedSequence: 1);
        persisted.AggregateId.ShouldBe(tenantId);
    }

    [DaprFact]
    public async Task AddUserToTenant_succeeds_end_to_end_with_user_added_event_published() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create an enabled tenant, then add a member through the actor pipeline.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-add-user-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Membership Target", "Add user E2E"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        // Act
        CommandEnvelope addUserCmd = CreateTenantCommand(new AddUserToTenant(tenantId, "alice", TenantRole.TenantContributor));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(addUserCmd);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue(
            $"AddUserToTenant should be accepted but got error: {result.ErrorMessage}"
            + (_fixture.LastProcessDiagnostic is not null ? $"\nServer diagnostic: {_fixture.LastProcessDiagnostic}" : ""));
        result.EventCount.ShouldBe(1, "AddUserToTenant should produce 1 UserAddedToTenant event");

        EventEnvelope persisted = await AssertPersistedOnceAsync<UserAddedToTenant>(
            proxy,
            addUserCmd,
            expectedSequence: 2);
        persisted.AggregateId.ShouldBe(tenantId);
    }

    [DaprFact]
    public async Task Duplicate_AddUserToTenant_is_rejected_end_to_end_without_duplicate_UserAdded_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create the tenant and add the user once.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-dup-add-user-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Duplicate Membership Target", "Add user once"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        CommandEnvelope firstAddCmd = CreateTenantCommand(new AddUserToTenant(tenantId, "alice", TenantRole.TenantReader));
        CommandProcessingResult firstAddResult = await proxy.ProcessCommandAsync(firstAddCmd);
        firstAddResult.Accepted.ShouldBeTrue("Setup: first AddUserToTenant must succeed");

        _ = await AssertPersistedOnceAsync<UserAddedToTenant>(
            proxy,
            firstAddCmd,
            expectedSequence: 2);

        // Act — submit the duplicate add with a different requested role.
        CommandEnvelope duplicateAddCmd = CreateTenantCommand(new AddUserToTenant(tenantId, "alice", TenantRole.TenantOwner));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(duplicateAddCmd);

        // Assert — the duplicate is a structured rejection and no second UserAddedToTenant event is published.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("Duplicate AddUserToTenant should be rejected");
        result.EventCount.ShouldBe(1, "Duplicate AddUserToTenant should persist one rejection event");
        _ = await AssertPersistedOnceAsync<UserAlreadyInTenantRejection>(
            proxy,
            duplicateAddCmd,
            expectedSequence: 3);
    }

    [DaprFact]
    public async Task Duplicate_RemoveUserFromTenant_is_rejected_end_to_end_without_duplicate_UserRemoved_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create the tenant, add a user, and remove that user once.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-dup-remove-user-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Duplicate Remove Target", "Remove user once"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        CommandEnvelope addUserCmd = CreateTenantCommand(new AddUserToTenant(tenantId, "alice", TenantRole.TenantReader));
        CommandProcessingResult addUserResult = await proxy.ProcessCommandAsync(addUserCmd);
        addUserResult.Accepted.ShouldBeTrue("Setup: AddUserToTenant must succeed");

        CommandEnvelope firstRemoveCmd = CreateTenantCommand(new RemoveUserFromTenant(tenantId, "alice"));
        CommandProcessingResult firstRemoveResult = await proxy.ProcessCommandAsync(firstRemoveCmd);
        firstRemoveResult.Accepted.ShouldBeTrue("Setup: first RemoveUserFromTenant must succeed");

        _ = await AssertPersistedOnceAsync<UserRemovedFromTenant>(
            proxy,
            firstRemoveCmd,
            expectedSequence: 3);

        // Act — submit the duplicate remove command after retry rehydration would observe the missing user.
        CommandEnvelope duplicateRemoveCmd = CreateTenantCommand(new RemoveUserFromTenant(tenantId, "alice"));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(duplicateRemoveCmd);

        // Assert — the duplicate is structured and no second UserRemovedFromTenant event is produced.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("Duplicate RemoveUserFromTenant should be rejected");
        result.EventCount.ShouldBe(1, "Duplicate RemoveUserFromTenant should persist one rejection event");

        _ = await AssertPersistedOnceAsync<UserNotInTenantRejection>(
            proxy,
            duplicateRemoveCmd,
            expectedSequence: 4);
    }

    [DaprFact]
    public async Task Duplicate_ChangeUserRole_converges_to_noop_end_to_end_without_duplicate_UserRoleChanged_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create the tenant, add a user, and change the user's role once.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-dup-change-role-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Duplicate Role Target", "Change role once"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        CommandEnvelope addUserCmd = CreateTenantCommand(new AddUserToTenant(tenantId, "alice", TenantRole.TenantReader));
        CommandProcessingResult addUserResult = await proxy.ProcessCommandAsync(addUserCmd);
        addUserResult.Accepted.ShouldBeTrue("Setup: AddUserToTenant must succeed");

        CommandEnvelope firstChangeCmd = CreateTenantCommand(new ChangeUserRole(tenantId, "alice", TenantRole.TenantContributor));
        CommandProcessingResult firstChangeResult = await proxy.ProcessCommandAsync(firstChangeCmd);
        firstChangeResult.Accepted.ShouldBeTrue("Setup: first ChangeUserRole must succeed");

        _ = await AssertPersistedOnceAsync<UserRoleChanged>(
            proxy,
            firstChangeCmd,
            expectedSequence: 3);
        long sequenceBeforeDuplicate = await proxy.GetCurrentSequenceAsync();

        // Act — submit the duplicate role change after retry rehydration would observe the new role.
        CommandEnvelope duplicateChangeCmd = CreateTenantCommand(new ChangeUserRole(tenantId, "alice", TenantRole.TenantContributor));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(duplicateChangeCmd);

        // Assert — same-role retry is a deterministic no-op, not an unordered overwrite.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue("Duplicate same-role ChangeUserRole should converge to a no-op");
        result.EventCount.ShouldBe(0);
        (await proxy.GetCurrentSequenceAsync()).ShouldBe(sequenceBeforeDuplicate);
    }

    [DaprFact]
    public async Task SetTenantConfiguration_same_key_updates_preserve_ordered_persisted_state() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create a tenant, then apply same-key configuration updates through the actor pipeline.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-config-order-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Configuration Target", "Ordered config E2E"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        CommandEnvelope firstSetCmd = CreateTenantCommand(new SetTenantConfiguration(tenantId, "billing.plan", "pro"));
        CommandEnvelope secondSetCmd = CreateTenantCommand(new SetTenantConfiguration(tenantId, "billing.plan", "enterprise"));

        // Act
        CommandProcessingResult firstResult = await proxy.ProcessCommandAsync(firstSetCmd);
        CommandProcessingResult secondResult = await proxy.ProcessCommandAsync(secondSetCmd);

        // Assert — persisted actor state remains gapless and final state is the last ordered event.
        firstResult.Accepted.ShouldBeTrue("First SetTenantConfiguration should be accepted");
        firstResult.EventCount.ShouldBe(1);
        secondResult.Accepted.ShouldBeTrue("Second SetTenantConfiguration should be accepted");
        secondResult.EventCount.ShouldBe(1);

        EventEnvelope firstPersisted = await AssertPersistedOnceAsync<TenantConfigurationSet>(
            proxy,
            firstSetCmd,
            expectedSequence: 2);
        EventEnvelope secondPersisted = await AssertPersistedOnceAsync<TenantConfigurationSet>(
            proxy,
            secondSetCmd,
            expectedSequence: 3);

        TenantConfigurationSet firstPayload = JsonSerializer.Deserialize<TenantConfigurationSet>(firstPersisted.Payload)!;
        TenantConfigurationSet secondPayload = JsonSerializer.Deserialize<TenantConfigurationSet>(secondPersisted.Payload)!;

        firstPayload.Key.ShouldBe("billing.plan");
        firstPayload.Value.ShouldBe("pro");
        secondPayload.Key.ShouldBe("billing.plan");
        secondPayload.Value.ShouldBe("enterprise");

    }

    [DaprFact]
    public async Task RemoveTenantConfiguration_after_set_preserves_order_and_duplicate_remove_is_rejected() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create a tenant, set a configuration key, then remove the same key.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-config-remove-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Configuration Remove Target", "Remove config E2E"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        CommandEnvelope setCmd = CreateTenantCommand(new SetTenantConfiguration(tenantId, "billing.plan", "pro"));
        CommandProcessingResult setResult = await proxy.ProcessCommandAsync(setCmd);
        setResult.Accepted.ShouldBeTrue("Setup: SetTenantConfiguration must succeed");

        CommandEnvelope removeCmd = CreateTenantCommand(new RemoveTenantConfiguration(tenantId, "billing.plan"));
        CommandProcessingResult removeResult = await proxy.ProcessCommandAsync(removeCmd);

        // Assert — set and remove are persisted in a gapless ordered stream.
        removeResult.Accepted.ShouldBeTrue("RemoveTenantConfiguration should be accepted for an existing key");
        removeResult.EventCount.ShouldBe(1);
        _ = await AssertPersistedOnceAsync<TenantConfigurationSet>(
            proxy,
            setCmd,
            expectedSequence: 2);
        _ = await AssertPersistedOnceAsync<TenantConfigurationRemoved>(
            proxy,
            removeCmd,
            expectedSequence: 3);

        // Act — submit the duplicate remove after retry rehydration would observe the missing key.
        CommandEnvelope duplicateRemoveCmd = CreateTenantCommand(new RemoveTenantConfiguration(tenantId, "billing.plan"));
        CommandProcessingResult duplicateRemoveResult = await proxy.ProcessCommandAsync(duplicateRemoveCmd);

        // Assert — the duplicate remove is observable as a structured rejection without another remove event.
        duplicateRemoveResult.Accepted.ShouldBeFalse("Duplicate RemoveTenantConfiguration should be rejected");
        duplicateRemoveResult.EventCount.ShouldBe(1);

        _ = await AssertPersistedOnceAsync<ConfigurationKeyNotFoundRejection>(
            proxy,
            duplicateRemoveCmd,
            expectedSequence: 4);
    }

    [DaprFact]
    public async Task UpdateTenant_succeeds_end_to_end_with_events_published() {
        _fixture.SkipIfUnavailable();

        // Arrange — create tenant first, then update metadata on the same aggregate actor.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-update-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(
            new CreateTenant(tenantId, "Update Target", "Original metadata"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        AssertAccepted(createResult, createCmd, "Setup: CreateTenant must succeed");

        // Act
        CommandEnvelope updateCmd = CreateTenantCommand(
            new UpdateTenant(tenantId, "Updated Target", "Updated metadata"));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(updateCmd);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue(
            $"UpdateTenant should be accepted but got error: {result.ErrorMessage}"
            + (_fixture.LastProcessDiagnostic is not null ? $"\nServer diagnostic: {_fixture.LastProcessDiagnostic}" : ""));
        result.EventCount.ShouldBe(1, "UpdateTenant should produce 1 TenantUpdated event");

        _ = await AssertPersistedOnceAsync<TenantUpdated>(
            proxy,
            updateCmd,
            expectedSequence: 2);
    }

    [DaprFact]
    public async Task DisableTenant_succeeds_end_to_end_with_events_published() {
        _fixture.SkipIfUnavailable();

        // Arrange — create tenant first, then disable it
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-disable-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Disable Target", "Will be disabled"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        createResult.Accepted.ShouldBeTrue("Setup: CreateTenant must succeed");

        // Act — disable the tenant
        CommandEnvelope disableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(disableCmd);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue(
            $"DisableTenant should be accepted but got error: {result.ErrorMessage}"
            + (_fixture.LastProcessDiagnostic is not null ? $"\nServer diagnostic: {_fixture.LastProcessDiagnostic}" : ""));
        result.EventCount.ShouldBe(1, "DisableTenant should produce 1 TenantDisabled event");

        _ = await AssertPersistedOnceAsync<TenantDisabled>(
            proxy,
            disableCmd,
            expectedSequence: 2);
    }

    [DaprFact]
    public async Task EnableTenant_succeeds_end_to_end_with_events_published() {
        _fixture.SkipIfUnavailable();

        // Arrange — create tenant, disable it, then enable it
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-enable-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Enable Target", "Will be re-enabled"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        createResult.Accepted.ShouldBeTrue("Setup: CreateTenant must succeed");

        CommandEnvelope disableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult disableResult = await proxy.ProcessCommandAsync(disableCmd);
        disableResult.Accepted.ShouldBeTrue(
            $"Setup: DisableTenant must succeed. Error: {disableResult.ErrorMessage}"
            + (_fixture.LastProcessDiagnostic is not null ? $"\nServer diagnostic: {_fixture.LastProcessDiagnostic}" : ""));

        // Act — enable the tenant
        CommandEnvelope enableCmd = CreateTenantCommand(new EnableTenant(tenantId));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(enableCmd);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue("EnableTenant should be accepted");
        result.EventCount.ShouldBe(1, "EnableTenant should produce 1 TenantEnabled event");

        _ = await AssertPersistedOnceAsync<TenantEnabled>(
            proxy,
            enableCmd,
            expectedSequence: 3);
    }

    [DaprFact]
    public async Task Tenant_lifecycle_commands_remain_source_of_truth_when_pubsub_publish_fails() {
        _fixture.SkipIfUnavailable();

        await AssertPublishFailurePreservesSourceOfTruthAsync<TenantCreated>(
            $"t-pubsub-create-{Guid.NewGuid():N}",
            _ => Array.Empty<CommandEnvelope>(),
            tenantId => CreateTenantCommand(new CreateTenant(tenantId, "PubSub Create", "Publish failure create")));

        await AssertPublishFailurePreservesSourceOfTruthAsync<TenantUpdated>(
            $"t-pubsub-update-{Guid.NewGuid():N}",
            tenantId => [
                CreateTenantCommand(new CreateTenant(tenantId, "PubSub Update", "Original metadata")),
            ],
            tenantId => CreateTenantCommand(new UpdateTenant(tenantId, "PubSub Updated", "Updated while pub/sub is unavailable")));

        await AssertPublishFailurePreservesSourceOfTruthAsync<TenantDisabled>(
            $"t-pubsub-disable-{Guid.NewGuid():N}",
            tenantId => [
                CreateTenantCommand(new CreateTenant(tenantId, "PubSub Disable", "Will be disabled")),
            ],
            tenantId => CreateTenantCommand(new DisableTenant(tenantId)));

        await AssertPublishFailurePreservesSourceOfTruthAsync<TenantEnabled>(
            $"t-pubsub-enable-{Guid.NewGuid():N}",
            tenantId => [
                CreateTenantCommand(new CreateTenant(tenantId, "PubSub Enable", "Will be re-enabled")),
                CreateTenantCommand(new DisableTenant(tenantId)),
            ],
            tenantId => CreateTenantCommand(new EnableTenant(tenantId)));
    }

    [DaprFact]
    public async Task Duplicate_DisableTenant_is_rejected_end_to_end_without_duplicate_TenantDisabled_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create and disable the tenant once.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-dup-disable-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Duplicate Disable Target", "Will be disabled once"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        createResult.Accepted.ShouldBeTrue("Setup: CreateTenant must succeed");

        CommandEnvelope firstDisableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult firstDisableResult = await proxy.ProcessCommandAsync(firstDisableCmd);
        firstDisableResult.Accepted.ShouldBeTrue("Setup: first DisableTenant must succeed");

        _ = await AssertPersistedOnceAsync<TenantDisabled>(
            proxy,
            firstDisableCmd,
            expectedSequence: 2);

        // Act — submit the duplicate disable command.
        CommandEnvelope duplicateDisableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(duplicateDisableCmd);

        // Assert — the duplicate is a structured rejection and no second TenantDisabled event is published.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("Duplicate DisableTenant should be rejected");
        result.EventCount.ShouldBe(1, "Duplicate DisableTenant should persist one rejection event");
        _ = await AssertPersistedOnceAsync<TenantLifecycleStateAlreadySetRejection>(
            proxy,
            duplicateDisableCmd,
            expectedSequence: 3);
    }

    [DaprFact]
    public async Task Duplicate_EnableTenant_is_rejected_end_to_end_without_duplicate_TenantEnabled_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create, disable, and re-enable the tenant once.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-dup-enable-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Duplicate Enable Target", "Will be enabled once"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        createResult.Accepted.ShouldBeTrue("Setup: CreateTenant must succeed");

        CommandEnvelope disableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult disableResult = await proxy.ProcessCommandAsync(disableCmd);
        disableResult.Accepted.ShouldBeTrue("Setup: DisableTenant must succeed");

        CommandEnvelope firstEnableCmd = CreateTenantCommand(new EnableTenant(tenantId));
        CommandProcessingResult firstEnableResult = await proxy.ProcessCommandAsync(firstEnableCmd);
        firstEnableResult.Accepted.ShouldBeTrue("Setup: first EnableTenant must succeed");

        _ = await AssertPersistedOnceAsync<TenantEnabled>(
            proxy,
            firstEnableCmd,
            expectedSequence: 3);

        // Act — submit the duplicate enable command.
        CommandEnvelope duplicateEnableCmd = CreateTenantCommand(new EnableTenant(tenantId));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(duplicateEnableCmd);

        // Assert — the duplicate is a structured rejection and no second TenantEnabled event is published.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("Duplicate EnableTenant should be rejected");
        result.EventCount.ShouldBe(1, "Duplicate EnableTenant should persist one rejection event");
        _ = await AssertPersistedOnceAsync<TenantLifecycleStateAlreadySetRejection>(
            proxy,
            duplicateEnableCmd,
            expectedSequence: 4);
    }

    [DaprFact]
    public async Task UpdateTenant_on_disabled_tenant_is_rejected_end_to_end_without_TenantUpdated_event() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange — create and disable the tenant.
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string tenantId = $"t-disabled-update-{Guid.NewGuid():N}";

        CommandEnvelope createCmd = CreateTenantCommand(new CreateTenant(tenantId, "Disabled Update Target", "Cannot be updated while disabled"));
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, createCmd);
        CommandProcessingResult createResult = await proxy.ProcessCommandAsync(createCmd);
        createResult.Accepted.ShouldBeTrue("Setup: CreateTenant must succeed");

        CommandEnvelope disableCmd = CreateTenantCommand(new DisableTenant(tenantId));
        CommandProcessingResult disableResult = await proxy.ProcessCommandAsync(disableCmd);
        disableResult.Accepted.ShouldBeTrue("Setup: DisableTenant must succeed");

        // Act — submit a non-recovery state-changing command.
        CommandEnvelope updateCmd = CreateTenantCommand(new UpdateTenant(tenantId, "Blocked Update", "Should be rejected"));
        CommandProcessingResult result = await proxy.ProcessCommandAsync(updateCmd);

        // Assert — disabled tenants reject non-enable mutations immediately.
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("UpdateTenant should be rejected while the tenant is disabled");
        result.EventCount.ShouldBe(1, "UpdateTenant should persist one TenantDisabledRejection event");
        _ = await AssertPersistedOnceAsync<TenantDisabledRejection>(
            proxy,
            updateCmd,
            expectedSequence: 3);
    }

    [DaprFact]
    public async Task BootstrapGlobalAdmin_succeeds_end_to_end_with_events_published() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        // Arrange
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();

        // Use a unique aggregate ID to avoid collision with other test runs.
        // The global-administrators aggregate is a singleton, but we use a unique suffix
        // to avoid interference between parallel test runs sharing the same Redis.
        string uniqueAggId = $"global-administrators-{Guid.NewGuid():N}";
        CommandEnvelope command = CreateGlobalAdminCommand(
            new BootstrapGlobalAdmin("admin-e2e-1"),
            uniqueAggId,
            "admin-e2e-1");

        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, command);

        // Act
        CommandProcessingResult result = await proxy.ProcessCommandAsync(command);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeTrue("BootstrapGlobalAdmin should be accepted on first run");
        result.EventCount.ShouldBe(1, "BootstrapGlobalAdmin should produce 1 GlobalAdministratorSet event");

        EventEnvelope persisted = await AssertPersistedOnceAsync<GlobalAdministratorSet>(
            proxy,
            command,
            expectedSequence: 1);
        persisted.TenantId.ShouldBe(TenantIdentity.DefaultTenantId);
        persisted.Domain.ShouldBe(TenantIdentity.GlobalAdministratorsDomain);
        persisted.AggregateId.ShouldBe(uniqueAggId);
        GlobalAdministratorSet created = JsonSerializer.Deserialize<GlobalAdministratorSet>(persisted.Payload).ShouldNotBeNull();
        created.UserId.ShouldBe(command.UserId);
        created.ActorUserId.ShouldBe(command.UserId);
        persisted.UserId.ShouldBe(command.UserId);
    }

    [DaprFact]
    public async Task BootstrapMismatchPersistsOnlyRejectionAndAllowsAuthenticatedActorBootstrap()
    {
        _fixture.SkipIfUnavailable();
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string aggregateId = $"global-administrators-{Guid.NewGuid():N}";
        CommandEnvelope mismatch = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("target-admin"), aggregateId, "authenticated-admin");
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, mismatch);

        CommandProcessingResult denied = await proxy.ProcessCommandAsync(mismatch);

        denied.Accepted.ShouldBeFalse();
        EventEnvelope rejectionEnvelope = await AssertPersistedOnceAsync<InsufficientPermissionsRejection>(proxy, mismatch, 1);
        InsufficientPermissionsRejection rejection = JsonSerializer.Deserialize<InsufficientPermissionsRejection>(rejectionEnvelope.Payload).ShouldNotBeNull();
        rejection.ActorUserId.ShouldBe(mismatch.UserId);
        rejection.CommandName.ShouldBe(nameof(BootstrapGlobalAdmin));
        EventEnvelope[] rejectedStream = await proxy.GetEventsAsync(0);
        rejectedStream.Length.ShouldBe(1);
        rejectedStream.ShouldNotContain(static e => e.EventTypeName == typeof(GlobalAdministratorSet).FullName);

        CommandEnvelope valid = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("authenticated-admin"), aggregateId, "authenticated-admin");
        CommandProcessingResult accepted = await proxy.ProcessCommandAsync(valid);
        accepted.Accepted.ShouldBeTrue();
        EventEnvelope createdEnvelope = await AssertPersistedOnceAsync<GlobalAdministratorSet>(proxy, valid, 2);
        GlobalAdministratorSet created = JsonSerializer.Deserialize<GlobalAdministratorSet>(createdEnvelope.Payload).ShouldNotBeNull();
        created.UserId.ShouldBe(valid.UserId);
        created.ActorUserId.ShouldBe(valid.UserId);

        CommandEnvelope duplicate = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("next-admin"), aggregateId, "next-admin");
        CommandProcessingResult alreadyBootstrapped = await proxy.ProcessCommandAsync(duplicate);
        alreadyBootstrapped.Accepted.ShouldBeFalse();
        _ = await AssertPersistedOnceAsync<GlobalAdminAlreadyBootstrappedRejection>(proxy, duplicate, 3);
        EventEnvelope[] stream = await proxy.GetEventsAsync(0);
        stream.Length.ShouldBe(3);
        stream.Count(static e => e.EventTypeName == typeof(GlobalAdministratorSet).FullName).ShouldBe(1);
        var state = new GlobalAdministratorsState();
        state.Apply(rejection);
        state.Apply(created);
        state.Apply(JsonSerializer.Deserialize<GlobalAdminAlreadyBootstrappedRejection>(stream[2].Payload).ShouldNotBeNull());
        state.Bootstrapped.ShouldBeTrue();
        state.Administrators.ShouldBe(["authenticated-admin"]);
    }

    [DaprFact]
    public async Task BootstrapGlobalAdmin_duplicate_produces_rejection() {
        _fixture.SkipIfUnavailable();

        // Arrange — bootstrap once, then try again
        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string uniqueAggId = $"global-administrators-{Guid.NewGuid():N}";

        CommandEnvelope firstCmd = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("admin-e2e-dup"), uniqueAggId, "admin-e2e-dup");
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, firstCmd);
        CommandProcessingResult firstResult = await proxy.ProcessCommandAsync(firstCmd);
        firstResult.Accepted.ShouldBeTrue("Setup: first bootstrap must succeed");

        // Act — second bootstrap should be rejected
        CommandEnvelope secondCmd = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("admin-e2e-dup2"), uniqueAggId, "admin-e2e-dup2");
        CommandProcessingResult result = await proxy.ProcessCommandAsync(secondCmd);

        // Assert
        _ = result.ShouldNotBeNull();
        result.Accepted.ShouldBeFalse("Duplicate BootstrapGlobalAdmin should be rejected");
        result.EventCount.ShouldBe(1, "Rejection event should be persisted");
        _ = await AssertPersistedOnceAsync<GlobalAdminAlreadyBootstrappedRejection>(proxy, secondCmd, 2);
    }

    [DaprFact]
    public async Task GlobalAdministrator_events_publish_to_shared_tenants_events_topic_with_global_domain_preserved() {
        _fixture.SkipIfUnavailable();
        _fixture.EventPublisher.Reset();

        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        string uniqueAggId = $"global-administrators-{Guid.NewGuid():N}";
        CommandEnvelope bootstrapCmd = CreateGlobalAdminCommand(new BootstrapGlobalAdmin("admin-e2e-shared-1"), uniqueAggId, "admin-e2e-shared-1");
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, bootstrapCmd);

        CommandProcessingResult bootstrapResult = await proxy.ProcessCommandAsync(bootstrapCmd);
        CommandEnvelope setCmd = CreateGlobalAdminCommand(new SetGlobalAdministrator("admin-e2e-shared-2"), uniqueAggId, "admin-e2e-shared-1");
        CommandProcessingResult setResult = await proxy.ProcessCommandAsync(setCmd);
        CommandEnvelope removeCmd = CreateGlobalAdminCommand(new RemoveGlobalAdministrator("admin-e2e-shared-1"), uniqueAggId, "admin-e2e-shared-2");
        CommandProcessingResult removeResult = await proxy.ProcessCommandAsync(removeCmd);

        bootstrapResult.Accepted.ShouldBeTrue("BootstrapGlobalAdmin should produce GlobalAdministratorSet");
        setResult.Accepted.ShouldBeTrue("SetGlobalAdministrator should produce GlobalAdministratorSet");
        removeResult.Accepted.ShouldBeTrue("RemoveGlobalAdministrator should produce GlobalAdministratorRemoved");

        _ = await AssertPersistedOnceAsync<GlobalAdministratorSet>(
            proxy,
            bootstrapCmd,
            expectedSequence: 1);
        EventEnvelope globalAdminEnvelope = await AssertPersistedOnceAsync<GlobalAdministratorSet>(
            proxy,
            setCmd,
            expectedSequence: 2);
        _ = await AssertPersistedOnceAsync<GlobalAdministratorRemoved>(
            proxy,
            removeCmd,
            expectedSequence: 3);

        globalAdminEnvelope.TenantId.ShouldBe(TenantIdentity.DefaultTenantId);
        globalAdminEnvelope.Domain.ShouldBe(TenantIdentity.GlobalAdministratorsDomain);
        globalAdminEnvelope.AggregateId.ShouldBe(uniqueAggId);

        GlobalAdministratorSet payload = JsonSerializer.Deserialize<GlobalAdministratorSet>(globalAdminEnvelope.Payload)!;
        payload.TenantId.ShouldBe(TenantIdentity.DefaultTenantId);
    }

    private ActorProxyFactory CreateActorProxyFactory()
        => new(new ActorProxyOptions { HttpEndpoint = _fixture.DaprHttpEndpoint });

    private IAggregateActor CreateActorProxy(ActorProxyFactory factory, CommandEnvelope command)
        => factory.CreateActorProxy<IAggregateActor>(
            new ActorId(command.AggregateIdentity.ActorId),
            _fixture.AggregateActorTypeName);

    private async Task AssertPublishFailurePreservesSourceOfTruthAsync<TEvent>(
        string tenantId,
        Func<string, IReadOnlyList<CommandEnvelope>> setupCommandsFactory,
        Func<string, CommandEnvelope> failingCommandFactory) {
        _fixture.EventPublisher.Reset();

        ActorProxyFactory actorProxyFactory = CreateActorProxyFactory();
        CommandEnvelope failingCommand = failingCommandFactory(tenantId);
        IAggregateActor proxy = CreateActorProxy(actorProxyFactory, failingCommand);

        foreach (CommandEnvelope setupCommand in setupCommandsFactory(tenantId)) {
            CommandProcessingResult setupResult = await proxy.ProcessCommandAsync(setupCommand);
            AssertAccepted(setupResult, setupCommand, $"Setup command {setupCommand.CommandType} must succeed before publish-failure assertion.");
        }

        _fixture.EventPublisher.Reset();
        _fixture.EventPublisher.SetupFailureForCorrelation(failingCommand.CorrelationId, "Pub/sub unavailable");
        string topic = failingCommand.AggregateIdentity.PubSubTopic;

        try {
            long sequenceBeforeFailure = await proxy.GetCurrentSequenceAsync();
            CommandProcessingResult result = await proxy.ProcessCommandAsync(failingCommand);

            AssertAccepted(result, failingCommand, $"{failingCommand.CommandType} should remain accepted after the event is persisted");
            result.EventCount.ShouldBe(1);
            result.ErrorMessage.ShouldBeNull();
            _fixture.EventPublisher.GetEventsForTopic(topic)
                .Where(e => e.CorrelationId == failingCommand.CorrelationId)
                .ShouldBeEmpty("failed publication must not add an event to the fake publisher topic");

            EventEnvelope persisted = await AssertPersistedOnceAsync<TEvent>(
                proxy,
                failingCommand,
                sequenceBeforeFailure + 1);

            IReadOnlyList<CommandStatusRecord> historyBeforeDrain = _fixture.CommandStatusStore.GetStatusHistory(
                failingCommand.TenantId,
                failingCommand.MessageId);
            if (historyBeforeDrain.Count > 0) {
                AssertEventsStoredThenPublishFailed(historyBeforeDrain);
                historyBeforeDrain.Select(x => x.Status).ShouldNotContain(
                    CommandStatus.Completed,
                    "drain recovery has not run yet, so Completed must not be required before recovery");
            }

            _ = await AssertPersistedOnceAsync<TEvent>(
                proxy,
                failingCommand,
                persisted.SequenceNumber);
        }
        finally {
            _fixture.EventPublisher.ClearFailureForCorrelation(failingCommand.CorrelationId);
        }

        await WaitForDrainRecoveryAsync(failingCommand, topic);
    }

    private async Task WaitForDrainRecoveryAsync(CommandEnvelope command, string topic) {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(20);
        while (DateTimeOffset.UtcNow < deadline) {
            bool published = _fixture.EventPublisher
                .GetEventsForTopic(topic)
                .Any(e => e.CorrelationId == command.CorrelationId);
            bool completed = _fixture.CommandStatusStore
                .GetStatusHistory(command.TenantId, command.MessageId)
                .Any(static x => x.Status is CommandStatus.Completed or CommandStatus.Rejected);

            if (published && completed) {
                return;
            }

            await Task.Delay(250);
        }

        throw new TimeoutException(
            $"Drain recovery did not complete for {command.CommandType} within the test timeout."
            + $"\nCommand ids: correlation={command.CorrelationId}; actor={command.AggregateIdentity.ActorId}"
            + $"\nStatus history: {FormatStatusHistory(command)}"
            + $"\nRecent diagnostics: {_fixture.FormatRecentDiagnostics()}");
    }

    private string FormatStatusHistory(CommandEnvelope command)
        => string.Join(
            " -> ",
            _fixture.CommandStatusStore
                .GetStatusHistory(command.TenantId, command.MessageId)
                .Select(static x => $"{x.Status}:{x.FailureReason ?? "ok"}"));

    private void AssertAccepted(CommandProcessingResult result, CommandEnvelope command, string reason)
        => result.Accepted.ShouldBeTrue(
            $"{reason}. Error: {result.ErrorMessage}"
            + $"\nCommand ids: correlation={command.CorrelationId}; causation={command.CausationId ?? "<null>"}; message={command.MessageId}; actor={command.AggregateIdentity.ActorId}"
            + $"\nStatus history: {FormatStatusHistory(command)}"
            + $"\nDead letter: {FormatDeadLetter(command.CorrelationId)}"
            + $"\nRecent diagnostics: {_fixture.FormatRecentDiagnostics()}"
            + (_fixture.LastProcessDiagnostic is not null ? $"\nProcess diagnostic: {_fixture.LastProcessDiagnostic}" : ""));

    private string FormatDeadLetter(string correlationId) {
        (Hexalith.EventStore.Contracts.Identity.AggregateIdentity Identity, Hexalith.EventStore.Server.Events.DeadLetterMessage Message)? deadLetter = _fixture.DeadLetterPublisher
            .GetDeadLetterMessageByCorrelationId(correlationId);
        return deadLetter is null
            ? "<none>"
            : $"{deadLetter.Value.Message.FailureStage}:{deadLetter.Value.Message.ExceptionType}:{deadLetter.Value.Message.ErrorMessage}";
    }

    private static async Task<EventEnvelope> AssertPersistedOnceAsync<TEvent>(
        IAggregateActor proxy,
        CommandEnvelope command,
        long expectedSequence) {
        EventEnvelope[] stream = await proxy.GetEventsAsync(0);
        EventEnvelope[] matches = [
            .. stream.Where(e =>
                e.CorrelationId == command.CorrelationId
                && e.EventTypeName == typeof(TEvent).FullName),
        ];

        matches.Length.ShouldBe(1, "the persisted source event stream must not duplicate the command event");
        matches[0].SequenceNumber.ShouldBe(expectedSequence);
        matches[0].AggregateId.ShouldBe(command.AggregateId);
        matches[0].TenantId.ShouldBe(command.TenantId);
        matches[0].Domain.ShouldBe(command.Domain);
        matches[0].CorrelationId.ShouldBe(command.CorrelationId);
        return matches[0];
    }

    private static void AssertEventsStoredThenPublishFailed(IReadOnlyList<CommandStatusRecord> history) {
        int eventsStoredIndex = -1;
        int publishFailedIndex = -1;

        for (int i = 0; i < history.Count; i++) {
            if (history[i].Status == CommandStatus.EventsStored && eventsStoredIndex < 0) {
                eventsStoredIndex = i;
            }

            if (history[i].Status == CommandStatus.PublishFailed && publishFailedIndex < 0) {
                publishFailedIndex = i;
            }
        }

        string statusSequence = string.Join(" -> ", history.Select(x => x.Status));
        eventsStoredIndex.ShouldBeGreaterThanOrEqualTo(0, $"Recorded status sequence: {statusSequence}");
        publishFailedIndex.ShouldBeGreaterThanOrEqualTo(0, $"Recorded status sequence: {statusSequence}");
        publishFailedIndex.ShouldBeGreaterThan(eventsStoredIndex);
        history[publishFailedIndex].FailureReason.ShouldBe("Pub/sub unavailable");
    }

    private static CommandEnvelope CreateTenantCommand<T>(T command) where T : notnull
        => new(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            "system",
            "tenants",
            ((dynamic)command).TenantId,
            typeof(T).Name,
            JsonSerializer.SerializeToUtf8Bytes(command),
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            null,
            TenantsDaprTestFixture.VerifiedGlobalAdministrator,
            GlobalAdminExtensions());

    private static CommandEnvelope CreateGlobalAdminCommand<T>(
        T command,
        string aggregateId,
        string actorUserId) where T : notnull
        => new(
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            "system",
            TenantIdentity.GlobalAdministratorsDomain,
            aggregateId,
            typeof(T).Name,
            JsonSerializer.SerializeToUtf8Bytes(command),
            UniqueIdHelper.GenerateSortableUniqueStringId(),
            null,
            actorUserId,
            null);

    private static Dictionary<string, string> GlobalAdminExtensions()
        => new(StringComparer.OrdinalIgnoreCase) { [GlobalAdminExtensionKey] = "true" };
}
