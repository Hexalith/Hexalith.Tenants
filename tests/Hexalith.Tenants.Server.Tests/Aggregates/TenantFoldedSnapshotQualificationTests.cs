using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.EventStore.Client.Aggregates;
using Hexalith.EventStore.Client.Discovery;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Registration;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Replay;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Serialization;
using Hexalith.EventStore.Contracts.Snapshots;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Configuration;
using Hexalith.Tenants.Configuration;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Events.Rejections;
using Hexalith.Tenants.Server.Aggregates;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Aggregates;

/// <summary>
/// Qualifies genuine convention discovery, bounded V1 event serialization, detached copying,
/// full-prefix vs JSON-restored fold-plus-tail parity, finite refusals, and both-host enrollment
/// for <see cref="TenantAggregate"/> and <see cref="TenantState"/>.
/// </summary>
public sealed class TenantFoldedSnapshotQualificationTests {
    private const string Domain = TenantFoldedSnapshotQualification.Domain;
    private const int MaxConfigurationKeys = 100;
    private const int MaxKeyLength = 256;
    private const int MaxValueLength = 1024;
    private const string GlobalAdminUserId = "global-admin-1";
    private const string OwnerUserId = "owner-1";
    private const string ContributorUserId = "contributor-1";
    private const string ReaderUserId = "reader-1";
    private const string StrangerUserId = "stranger-1";

    private static readonly Dictionary<string, string> s_globalAdminExtensions = new(StringComparer.Ordinal) {
        ["actor:globalAdmin"] = "true",
    };

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(20)]
    public async Task FullPrefixAndJsonRestoredFoldPlusTailHaveCompleteStateCommandAndReplayParity(int cut) {
        using ServiceProvider provider = CreateDomainProvider();
        const string tenantId = "tenant-parity-1";

        // Cover every supported TenantAggregate command/event family: create, update, add/change/remove user,
        // set/remove config (including Unicode), disable/enable, refresh access, persisted rejections, and NoOp.
        (object Command, string UserId, bool IsGlobalAdmin)[] script = [
            (new CreateTenant(tenantId, "Initial 日本語 Name", "Desc — alpha 🚀"), GlobalAdminUserId, true),
            (new CreateTenant(tenantId, "Duplicate", null), GlobalAdminUserId, true), // TenantAlreadyExistsRejection
            (new AddUserToTenant(tenantId, OwnerUserId, TenantRole.TenantOwner), GlobalAdminUserId, true),
            (new AddUserToTenant(tenantId, OwnerUserId, TenantRole.TenantOwner), OwnerUserId, false), // UserAlreadyInTenantRejection
            (new AddUserToTenant(tenantId, ContributorUserId, TenantRole.TenantContributor), OwnerUserId, false),
            (new AddUserToTenant(tenantId, ReaderUserId, TenantRole.TenantReader), OwnerUserId, false),
            (new AddUserToTenant(tenantId, "bad-role", TenantRole.Unknown), OwnerUserId, false), // RoleEscalationRejection
            (new ChangeUserRole(tenantId, ContributorUserId, TenantRole.TenantOwner), OwnerUserId, false),
            (new ChangeUserRole(tenantId, ContributorUserId, TenantRole.TenantOwner), OwnerUserId, false), // NoOp
            (new ChangeUserRole(tenantId, "missing-user", TenantRole.TenantReader), OwnerUserId, false), // UserNotInTenantRejection
            (new UpdateTenant(tenantId, "Renamed — 日本語", "Updated description \"quoted\" \\ slash"), ContributorUserId, false),
            (new UpdateTenant(tenantId, "Denied", null), ReaderUserId, false), // InsufficientPermissionsRejection
            (new SetTenantConfiguration(tenantId, "feature.unicode.日本語", "value-✓-\"escaped\""), OwnerUserId, false),
            (new SetTenantConfiguration(tenantId, "feature.unicode.日本語", "value-✓-\"escaped\""), OwnerUserId, false), // NoOp
            (new SetTenantConfiguration(tenantId, "feature.remove-me", "temporary"), OwnerUserId, false),
            (new SetTenantConfiguration(tenantId, string.Empty, "empty-key"), OwnerUserId, false), // ConfigurationKeyRequiredRejection
            (new SetTenantConfiguration(tenantId, new string('k', MaxKeyLength + 1), "v"), OwnerUserId, false), // ConfigurationLimitExceededRejection
            (new RemoveTenantConfiguration(tenantId, "feature.remove-me"), OwnerUserId, false),
            (new RemoveTenantConfiguration(tenantId, "feature.missing"), OwnerUserId, false), // ConfigurationKeyNotFoundRejection
            (new RefreshTenantAccess(tenantId), OwnerUserId, false), // TenantAccessRefreshed
            (new DisableTenant(tenantId), GlobalAdminUserId, true),
            (new DisableTenant(tenantId), GlobalAdminUserId, true), // TenantLifecycleStateAlreadySetRejection
            (new UpdateTenant(tenantId, "While Disabled", null), GlobalAdminUserId, true), // TenantDisabledRejection
            (new EnableTenant(tenantId), GlobalAdminUserId, true),
            (new RemoveUserFromTenant(tenantId, ReaderUserId), OwnerUserId, false),
        ];

        List<EventEnvelope> prefix = [];
        JsonElement? snapshot = null;
        int snapshotSequence = 0;

        for (int index = 0; index < script.Length; index++) {
            (object cmd, string userId, bool isGlobalAdmin) = script[index];
            bool requestSnapshot = snapshot is null && prefix.Count >= cut;
            DomainServiceRequest request = BuildRequest(
                cmd,
                tenantId,
                userId,
                isGlobalAdmin,
                new DomainServiceCurrentState(null, prefix.ToArray(), 0, prefix.Count),
                includePostCommandState: requestSnapshot);
            DomainServiceWireResult wire = await DomainServiceRequestRouter.ProcessAsync(provider, request);
            foreach (DomainServiceWireEvent wireEvent in wire.Events) {
                prefix.Add(ToEventEnvelope(wireEvent, tenantId, prefix.Count + 1));
            }

            if (requestSnapshot && wire.Events.Count > 0) {
                snapshot = JsonSerializer.Deserialize<JsonElement>(wire.PostCommandStateJson.ShouldNotBeNull());
                snapshotSequence = prefix.Count;
            }
        }

        snapshot.ShouldNotBeNull();
        snapshotSequence.ShouldBeGreaterThan(0);

        // Process the same tail command through full-prefix replay and JSON-restored fold-plus-tail.
        SetTenantConfiguration tailCommand = new(tenantId, "feature.tail", "final-value");
        DomainServiceWireResult fullResult = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                tailCommand,
                tenantId,
                OwnerUserId,
                isGlobalAdmin: false,
                new DomainServiceCurrentState(null, prefix.ToArray(), 0, prefix.Count),
                includePostCommandState: true));

        DomainServiceWireResult restoredResult = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                tailCommand,
                tenantId,
                OwnerUserId,
                isGlobalAdmin: false,
                new DomainServiceCurrentState(snapshot.Value, prefix.Skip(snapshotSequence).ToArray(), snapshotSequence, prefix.Count),
                includePostCommandState: true));

        AssertEqualWireBatch(fullResult, restoredResult);
        JsonNode.DeepEquals(
            JsonNode.Parse(fullResult.PostCommandStateJson.ShouldNotBeNull()),
            JsonNode.Parse(restoredResult.PostCommandStateJson.ShouldNotBeNull())).ShouldBeTrue();

        TenantState restoredState = JsonSerializer.Deserialize<TenantState>(
            restoredResult.PostCommandStateJson!,
            EventStorePayloadSerialization.Options)!;
        restoredState.TenantId.ShouldBe(tenantId);
        restoredState.Name.ShouldBe("Renamed — 日本語");
        restoredState.Description.ShouldBe("Updated description \"quoted\" \\ slash");
        restoredState.Status.ShouldBe(TenantStatus.Active);
        restoredState.HasMembershipHistory.ShouldBeTrue();
        restoredState.IsSynthetic.ShouldBeNull();
        restoredState.Users.Count.ShouldBe(2);
        restoredState.Users[OwnerUserId].ShouldBe(TenantRole.TenantOwner);
        restoredState.Users[ContributorUserId].ShouldBe(TenantRole.TenantOwner);
        restoredState.Users.ShouldNotContainKey(ReaderUserId);
        restoredState.Configuration.Count.ShouldBe(2);
        restoredState.Configuration["feature.unicode.日本語"].ShouldBe("value-✓-\"escaped\"");
        restoredState.Configuration["feature.tail"].ShouldBe("final-value");

        // Verify both synchronous and asynchronous replay routes accept canonical FullName and agree with folded state.
        prefix.Add(ToEventEnvelope(fullResult.Events.ShouldHaveSingleItem(), tenantId, prefix.Count + 1));
        AggregateReconstructionRequest replayRequest = new(
            "system",
            Domain,
            TenantFoldedSnapshotQualification.AggregateType,
            tenantId,
            prefix.Count,
            prefix.Select(item => new ReplayEventEnvelope(
                item.Metadata.SequenceNumber,
                item.Metadata.EventTypeName,
                item.Payload,
                item.Metadata.SerializationFormat,
                1,
                item.Metadata.MessageId,
                item.Metadata.CorrelationId,
                item.Metadata.CausationId)).ToArray(),
            false,
            "replay-parity");

        AggregateReconstructionResult syncReplay = DomainServiceRequestRouter.Replay(provider, replayRequest);
        AggregateReconstructionResult asyncReplay = await DomainServiceRequestRouter.ReplayAsync(provider, replayRequest);
        syncReplay.Status.ShouldBe(AggregateReconstructionStatus.Succeeded);
        asyncReplay.Status.ShouldBe(AggregateReconstructionStatus.Succeeded);
        JsonNode.DeepEquals(JsonNode.Parse(syncReplay.StateJson!), JsonNode.Parse(restoredResult.PostCommandStateJson!)).ShouldBeTrue();
        asyncReplay.StateJson.ShouldBe(syncReplay.StateJson);
        asyncReplay.LastAppliedSequenceNumber.ShouldBe(prefix.Count);

        // Legacy short/conventional names remain accepted while unknown aggregate types are rejected.
        foreach (string legacyAggregateType in new[] { "TenantAggregate", "Tenant" }) {
            AggregateReconstructionRequest legacyRequest = replayRequest with { AggregateType = legacyAggregateType };
            AggregateReconstructionResult legacySync = DomainServiceRequestRouter.Replay(provider, legacyRequest);
            AggregateReconstructionResult legacyAsync = await DomainServiceRequestRouter.ReplayAsync(provider, legacyRequest);
            legacySync.Status.ShouldBe(AggregateReconstructionStatus.Succeeded);
            legacyAsync.Status.ShouldBe(AggregateReconstructionStatus.Succeeded);
            legacySync.StateJson.ShouldBe(syncReplay.StateJson);
            legacyAsync.StateJson.ShouldBe(syncReplay.StateJson);
        }

        AggregateReconstructionRequest unknownRequest = replayRequest with { AggregateType = "UnknownAggregate" };
        AggregateReconstructionResult unknownSync = DomainServiceRequestRouter.Replay(provider, unknownRequest);
        AggregateReconstructionResult unknownAsync = await DomainServiceRequestRouter.ReplayAsync(provider, unknownRequest);
        unknownSync.Status.ShouldBe(AggregateReconstructionStatus.Failed);
        unknownSync.ErrorCategory.ShouldBe(AggregateReconstructionErrorCategory.UnknownAggregateType);
        unknownAsync.Status.ShouldBe(AggregateReconstructionStatus.Failed);
        unknownAsync.ErrorCategory.ShouldBe(AggregateReconstructionErrorCategory.UnknownAggregateType);

        // Verify genuine convention discovery and interface mappings preserve EventStoreAggregate<TenantState> Replay/ReplayAsync.
        provider.GetRequiredKeyedService<IAggregateReplay>(Domain).ShouldBeOfType<TenantAggregate>();
        provider.GetRequiredKeyedService<IAsyncAggregateReplay>(Domain).ShouldBeOfType<TenantAggregate>();
        provider.GetRequiredKeyedService<IAsyncDomainProcessor>(Domain).ShouldBeOfType<TenantAggregate>();

        InterfaceMapping syncMap = typeof(TenantAggregate).GetInterfaceMap(typeof(IAggregateReplay));
        int syncReplayIndex = Array.FindIndex(syncMap.InterfaceMethods, method => method.Name == nameof(IAggregateReplay.Replay));
        syncReplayIndex.ShouldBeGreaterThanOrEqualTo(0);
        syncMap.TargetMethods[syncReplayIndex].DeclaringType.ShouldBe(typeof(EventStoreAggregate<TenantState>));

        InterfaceMapping asyncMap = typeof(TenantAggregate).GetInterfaceMap(typeof(IAsyncAggregateReplay));
        int asyncReplayIndex = Array.FindIndex(asyncMap.InterfaceMethods, method => method.Name == nameof(IAsyncAggregateReplay.ReplayAsync));
        asyncReplayIndex.ShouldBeGreaterThanOrEqualTo(0);
        asyncMap.TargetMethods[asyncReplayIndex].DeclaringType.ShouldBe(typeof(EventStoreAggregate<TenantState>));
    }

    [Fact]
    public async Task EmptyAfterMembershipHistoryRestoredStateStillDeniesNonAdminBootstrapPrivilege() {
        using ServiceProvider provider = CreateDomainProvider();
        const string tenantId = "tenant-empty-history";

        List<EventEnvelope> prefix = [];
        DomainServiceWireResult created = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(new CreateTenant(tenantId, "History Tenant", null), tenantId, GlobalAdminUserId, true, null, false));
        prefix.Add(ToEventEnvelope(created.Events.ShouldHaveSingleItem(), tenantId, 1));

        DomainServiceWireResult added = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                new AddUserToTenant(tenantId, OwnerUserId, TenantRole.TenantOwner),
                tenantId,
                GlobalAdminUserId,
                true,
                new DomainServiceCurrentState(null, prefix.ToArray(), 0, prefix.Count),
                false));
        prefix.Add(ToEventEnvelope(added.Events.ShouldHaveSingleItem(), tenantId, 2));

        // Remove the last historical member and capture the folded snapshot at that exact cut.
        DomainServiceWireResult removed = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                new RemoveUserFromTenant(tenantId, OwnerUserId),
                tenantId,
                OwnerUserId,
                false,
                new DomainServiceCurrentState(null, prefix.ToArray(), 0, prefix.Count),
                includePostCommandState: true));
        prefix.Add(ToEventEnvelope(removed.Events.ShouldHaveSingleItem(), tenantId, 3));

        string foldedJson = removed.PostCommandStateJson.ShouldNotBeNull();
        JsonElement snapshotElement = JsonSerializer.Deserialize<JsonElement>(foldedJson);
        TenantState restored = JsonSerializer.Deserialize<TenantState>(foldedJson, EventStorePayloadSerialization.Options)!;
        restored.Users.ShouldBeEmpty();
        restored.HasMembershipHistory.ShouldBeTrue();

        // A non-global-admin attempting to add themselves after the last owner was removed must be denied.
        AddUserToTenant attempt = new(tenantId, StrangerUserId, TenantRole.TenantOwner);
        DomainServiceWireResult fullDecision = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(attempt, tenantId, StrangerUserId, false, new DomainServiceCurrentState(null, prefix.ToArray(), 0, prefix.Count), true));
        DomainServiceWireResult restoredDecision = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(attempt, tenantId, StrangerUserId, false, new DomainServiceCurrentState(snapshotElement, [], 3, 3), true));

        fullDecision.IsRejection.ShouldBeTrue();
        restoredDecision.IsRejection.ShouldBeTrue();
        restoredDecision.Events.ShouldHaveSingleItem().EventTypeName.ShouldBe(typeof(InsufficientPermissionsRejection).FullName);
        AssertEqualWireBatch(fullDecision, restoredDecision);
        JsonNode.DeepEquals(
            JsonNode.Parse(fullDecision.PostCommandStateJson.ShouldNotBeNull()),
            JsonNode.Parse(restoredDecision.PostCommandStateJson.ShouldNotBeNull())).ShouldBeTrue();
    }

    [Fact]
    public async Task SyntheticTenantFlagSurvivesFoldedSnapshotCaptureAndRestoredNoOpParity() {
        using ServiceProvider provider = CreateDomainProvider();
        const string tenantId = "synthetic-tenant-1";

        DomainServiceWireResult created = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(new CreateSyntheticTenant(tenantId), tenantId, GlobalAdminUserId, true, null, includePostCommandState: true));
        string foldedJson = created.PostCommandStateJson.ShouldNotBeNull();
        TenantState restored = JsonSerializer.Deserialize<TenantState>(foldedJson, EventStorePayloadSerialization.Options)!;
        restored.IsSynthetic.ShouldBe(true);

        JsonElement snapshotElement = JsonSerializer.Deserialize<JsonElement>(foldedJson);
        DomainServiceWireResult repeatOnRestored = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                new CreateSyntheticTenant(tenantId),
                tenantId,
                GlobalAdminUserId,
                true,
                new DomainServiceCurrentState(snapshotElement, [], 1, 1),
                includePostCommandState: true));

        repeatOnRestored.IsRejection.ShouldBeFalse();
        repeatOnRestored.Events.ShouldBeEmpty();
        repeatOnRestored.PostCommandStateJson.ShouldBeNull();
    }

    [Fact]
    public async Task MaximumFr23UnicodeConfigurationFitsWithinDeclaredLimitsAndPreservesFullParity() {
        using ServiceProvider provider = CreateDomainProvider();
        const string tenantId = "tenant-max-config";

        // Build 99 max-length Unicode configuration entries (256-char key, 1024-char value), then apply the 100th through the router.
        TenantState state = new() {
            TenantId = tenantId,
            Name = "Max Config Tenant",
            Description = "FR23 max boundary",
            Status = TenantStatus.Active,
            CreatedAt = DateTimeOffset.UnixEpoch,
            HasMembershipHistory = true,
            Users = new Dictionary<string, TenantRole>(StringComparer.Ordinal) {
                [OwnerUserId] = TenantRole.TenantOwner,
            },
            Configuration = new Dictionary<string, string>(StringComparer.Ordinal),
        };
        for (int index = 0; index < MaxConfigurationKeys - 1; index++) {
            string prefix = $"k{index:D3}-日-";
            string key = prefix + new string('あ', MaxKeyLength - prefix.Length);
            string value = new string('漢', MaxValueLength);
            state.Configuration[key] = value;
        }

        string lastPrefix = "k099-日-";
        string lastKey = lastPrefix + new string('あ', MaxKeyLength - lastPrefix.Length);
        string lastValue = new string('字', MaxValueLength);

        DomainServiceWireResult captured = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(new SetTenantConfiguration(tenantId, lastKey, lastValue), tenantId, OwnerUserId, false, state, includePostCommandState: true));

        captured.IsRejection.ShouldBeFalse();
        captured.Events.ShouldHaveSingleItem().EventTypeName.ShouldBe(typeof(TenantConfigurationSet).FullName);
        string foldedJson = captured.PostCommandStateJson.ShouldNotBeNull();
        System.Text.Encoding.UTF8.GetByteCount(foldedJson).ShouldBeLessThanOrEqualTo(TenantFoldedSnapshotQualification.Limits.MaximumStateJsonBytes);

        TenantState restored = JsonSerializer.Deserialize<TenantState>(foldedJson, EventStorePayloadSerialization.Options)!;
        restored.Configuration.Count.ShouldBe(MaxConfigurationKeys);
        restored.Configuration[lastKey].ShouldBe(lastValue);

        // Adding a 101st distinct key on the restored snapshot must still trigger ConfigurationLimitExceededRejection.
        JsonElement snapshotElement = JsonSerializer.Deserialize<JsonElement>(foldedJson);
        DomainServiceWireResult overflow = await DomainServiceRequestRouter.ProcessAsync(
            provider,
            BuildRequest(
                new SetTenantConfiguration(tenantId, "k100-overflow", "v"),
                tenantId,
                OwnerUserId,
                false,
                new DomainServiceCurrentState(snapshotElement, [], 100, 100),
                includePostCommandState: true));
        overflow.IsRejection.ShouldBeTrue();
        overflow.Events.ShouldHaveSingleItem().EventTypeName.ShouldBe(typeof(ConfigurationLimitExceededRejection).FullName);
        overflow.PostCommandStateJson.ShouldNotBeNull();
    }

    [Fact]
    public async Task BoundedV1SerializerPreservesExactLegacyWireBytesForAllTwentyFourTenantEvents() {
        using ServiceProvider provider = CreateDomainProvider();
        DateTimeOffset timestamp = DateTimeOffset.Parse("2026-12-14T00:00:00Z");

        IEventPayload[] allTenantEvents = [
            new TenantCreated("t-1", "Name 日本語", "Desc", timestamp, IsSynthetic: true),
            new TenantUpdated("t-1", "Updated", null, timestamp),
            new TenantDisabled("t-1", timestamp),
            new TenantEnabled("t-1", timestamp),
            new UserAddedToTenant("t-1", "u-1", TenantRole.TenantOwner),
            new UserRemovedFromTenant("t-1", "u-1"),
            new UserRoleChanged("t-1", "u-1", TenantRole.TenantReader, TenantRole.TenantContributor),
            new TenantConfigurationSet("t-1", "k-1", "v-1"),
            new TenantConfigurationRemoved("t-1", "k-1"),
            new TenantAccessRefreshed(
                "t-1",
                TenantStatus.Active,
                new Dictionary<string, TenantRole>(StringComparer.Ordinal) { ["u-1"] = TenantRole.TenantOwner },
                ["k-1"]),
            new ConfigurationLimitExceededRejection("t-1", "KeyCount", 100, 100),
            new ConfigurationKeyRequiredRejection("t-1"),
            new ConfigurationKeyNotFoundRejection("t-1", "k-missing"),
            new InsufficientPermissionsRejection("t-1", "u-1", TenantRole.TenantReader, nameof(UpdateTenant)),
            new RoleEscalationRejection("t-1", "u-1", TenantRole.Unknown),
            new TenantAlreadyExistsRejection("t-1"),
            new SyntheticTenantIdInvalidRejection("BAD ID"),
            new TenantDisabledRejection("t-1"),
            new TenantLifecycleStateAlreadySetRejection("t-1", TenantStatus.Disabled, TenantStatus.Disabled, nameof(DisableTenant)),
            new TenantNotFoundRejection("t-1"),
            new UserAlreadyInTenantRejection("t-1", "u-1", TenantRole.TenantOwner),
            new UserNotInTenantRejection("t-1", "u-1"),
            new TenantAccessSnapshotLimitExceededRejection("t-1", "entries", 5000, 4096),
            new TenantAccessStateMalformedRejection("t-1", "status"),
        ];

        // Verify the inventory covers every single TenantState.Apply(event) parameter type with zero omissions.
        HashSet<Type> applyEventTypes = typeof(TenantState)
            .GetMethods()
            .Where(method => method.Name == "Apply" && method.GetParameters().Length == 1)
            .Select(method => method.GetParameters()[0].ParameterType)
            .ToHashSet();
        allTenantEvents.Select(item => item.GetType()).ToHashSet().SetEquals(applyEventTypes).ShouldBeTrue();

        foreach (IEventPayload payload in allTenantEvents) {
            DomainResult domainResult = payload is IRejectionEvent rejection
                ? DomainResult.Rejection([rejection])
                : DomainResult.Success([payload]);
            DomainServiceWireResult legacy = DomainServiceWireResult.FromDomainResult(domainResult);

            // Route through the actual keyed BoundedV1DomainResultProducer via an isolated processor.
            using ServiceProvider singleEventProvider = CreateSingleResultProvider(domainResult);
            DomainServiceWireResult bounded = await DomainServiceRequestRouter.ProcessAsync(
                singleEventProvider,
                BuildRequest(new UpdateTenant("t-1", "x", null), "t-1", GlobalAdminUserId, true, null, includePostCommandState: false));

            AssertEqualWireBatch(bounded, legacy);
        }
    }

    [Fact]
    public void DetachedCopierIsolatesMutableMapsPreservesAllFieldsAndRejectsMalformedOrOversizedState() {
        TenantState original = new();
        DateTimeOffset createdAt = DateTimeOffset.Parse("2026-12-01T12:00:00Z");
        original.Apply(new TenantCreated("tenant-detach", "Detach Name", "Detach Desc", createdAt, IsSynthetic: true));
        original.Apply(new UserAddedToTenant("tenant-detach", OwnerUserId, TenantRole.TenantOwner));
        original.Apply(new TenantConfigurationSet("tenant-detach", "a", "1"));
        original.Apply(new TenantDisabled("tenant-detach", createdAt));

        TenantState copy = TenantFoldedSnapshotQualification.CopyState(
            original,
            TenantFoldedSnapshotQualification.Limits.MaximumPreCommandStateGraphBytes,
            onCopy: null,
            CancellationToken.None);

        copy.ShouldNotBeSameAs(original);
        copy.Users.ShouldNotBeSameAs(original.Users);
        copy.Configuration.ShouldNotBeSameAs(original.Configuration);
        copy.TenantId.ShouldBe(original.TenantId);
        copy.Name.ShouldBe(original.Name);
        copy.Description.ShouldBe(original.Description);
        copy.Status.ShouldBe(original.Status);
        copy.HasMembershipHistory.ShouldBeTrue();
        copy.CreatedAt.ShouldBe(original.CreatedAt);
        copy.IsSynthetic.ShouldBe(true);

        // Mutating the original must never mutate the detached copy.
        original.Users[StrangerUserId] = TenantRole.TenantReader;
        original.Configuration["b"] = "2";
        copy.Users.ShouldNotContainKey(StrangerUserId);
        copy.Configuration.ShouldNotContainKey("b");

        // Null required properties fail cleanly as SnapshotStateInvalid.
        TenantState malformed = new() { TenantId = "t", Name = "n", Users = null! };
        Should.Throw<InvalidOperationException>(() =>
            TenantFoldedSnapshotQualification.CopyState(malformed, 4096, null, CancellationToken.None))
            .Message.ShouldBe("SnapshotStateInvalid");

        // Oversized graph fails before allocation with SnapshotCaptureLimitExceeded.
        Should.Throw<InvalidOperationException>(() =>
            TenantFoldedSnapshotQualification.CopyState(original, 512, null, CancellationToken.None))
            .Message.ShouldBe("SnapshotCaptureLimitExceeded");

        // Cancellation fails immediately with OperationCanceledException.
        using CancellationTokenSource cts = new();
        cts.Cancel();
        _ = Should.Throw<OperationCanceledException>(() =>
            TenantFoldedSnapshotQualification.CopyState(original, 65_536, null, cts.Token));
    }

    [Theory]
    [InlineData("profile")]
    [InlineData("domain")]
    [InlineData("state")]
    [InlineData("parity")]
    [InlineData("limits")]
    [InlineData("registry")]
    [InlineData("producer")]
    public async Task MismatchedOrMissingEnrollmentNeverCapturesAndPreservesOrdinaryBatch(string mismatch) {
        using ServiceProvider provider = CreateDomainProvider(mismatch: mismatch);
        TenantState state = CreateActiveTenantState("tenant-mismatch");
        DomainServiceRequest request = BuildRequest(
            new SetTenantConfiguration("tenant-mismatch", "mismatch-key", "mismatch-val"),
            "tenant-mismatch",
            OwnerUserId,
            false,
            state,
            includePostCommandState: true) with {
                SnapshotCaptureProfileId = mismatch == "profile"
                    ? "wrong-profile-id"
                    : TenantFoldedSnapshotQualification.ProfileId,
            };

        DomainServiceWireResult result = await DomainServiceRequestRouter.ProcessAsync(provider, request);
        DomainServiceWireResult baseline = await DomainServiceRequestRouter.ProcessAsync(provider, request with { IncludePostCommandState = false });

        result.PostCommandStateJson.ShouldBeNull();
        AssertEqualWireBatch(result, baseline);
        result.Events.ShouldHaveSingleItem().EventTypeName.ShouldBe(typeof(TenantConfigurationSet).FullName);
    }

    [Theory]
    [InlineData("bytes")]
    [InlineData("nodes")]
    [InlineData("depth")]
    [InlineData("scratch")]
    [InlineData("graph")]
    public async Task FiniteCaptureRefusalsLeaveValidEventsAndCallerStateIntact(string boundary) {
        FoldedSnapshotCaptureLimits restricted = CreateRestrictedLimits(boundary);
        using ServiceProvider provider = CreateDomainProvider(limitsOverride: restricted);
        TenantState state = CreateActiveTenantState("tenant-limit");
        string beforeJson = JsonSerializer.Serialize(state);
        JsonElement wireState = JsonSerializer.SerializeToElement(state, EventStorePayloadSerialization.Options);

        DomainServiceRequest request = BuildRequest(
            new SetTenantConfiguration("tenant-limit", "cfg-key", "cfg-val"),
            "tenant-limit",
            OwnerUserId,
            false,
            wireState,
            includePostCommandState: true);

        DomainServiceWireResult result = await DomainServiceRequestRouter.ProcessAsync(provider, request);
        DomainServiceWireResult baseline = await DomainServiceRequestRouter.ProcessAsync(provider, request with { IncludePostCommandState = false });

        result.PostCommandStateJson.ShouldBeNull();
        AssertEqualWireBatch(result, baseline);
        JsonSerializer.Serialize(state).ShouldBe(beforeJson);
    }

    [Fact]
    public async Task OptionalCopyFailurePreservesOrdinaryBatchAndCancellationPropagates() {
        // 1. Copy failure during optional snapshot capture leaves the valid command result intact.
        using (ServiceProvider provider = CreateDomainProvider(onCopy: _ =>
            throw new InvalidOperationException("simulated-copy-failure"))) {
            TenantState state = CreateActiveTenantState("tenant-copy-fail");
            DomainServiceRequest request = BuildRequest(
                new UpdateTenant("tenant-copy-fail", "New Name", "New Desc"),
                "tenant-copy-fail",
                OwnerUserId,
                false,
                state,
                includePostCommandState: true);

            DomainServiceWireResult result = await DomainServiceRequestRouter.ProcessAsync(provider, request);
            result.PostCommandStateJson.ShouldBeNull();
            result.Events.ShouldHaveSingleItem().EventTypeName.ShouldBe(typeof(TenantUpdated).FullName);
        }

        // 2. Cancellation during optional copy propagates OperationCanceledException without running the command.
        using CancellationTokenSource cts = new();
        using (ServiceProvider provider = CreateDomainProvider(onCopy: _ => cts.Cancel())) {
            TenantState state = CreateActiveTenantState("tenant-cancel");
            DomainServiceRequest request = BuildRequest(
                new UpdateTenant("tenant-cancel", "Cancelled", null),
                "tenant-cancel",
                OwnerUserId,
                false,
                state,
                includePostCommandState: true);

            OperationCanceledException thrown = await Should.ThrowAsync<OperationCanceledException>(() =>
                DomainServiceRequestRouter.ProcessAsync(provider, request, cts.Token));
            thrown.CancellationToken.ShouldBe(cts.Token);
        }
    }

    [Fact]
    public async Task ApplyFailureDuringOptionalCapturePreservesOrdinaryBatch() {
        TenantState? detachedCopy = null;
        FoldedSnapshotCaptureProfile<TenantState> brokenCopyProfile = new(
            TenantFoldedSnapshotQualification.ProfileId,
            TenantFoldedSnapshotQualification.ParityEvidenceId,
            new DetachedStateCapture<TenantState>(
                TenantFoldedSnapshotQualification.Limits.MaximumPreCommandStateGraphBytes,
                (current, cancellationToken) => {
                    TenantState copy = TenantFoldedSnapshotQualification.CopyState(
                        current,
                        TenantFoldedSnapshotQualification.Limits.MaximumPreCommandStateGraphBytes,
                        onCopy: null,
                        cancellationToken);
                    copy.Configuration = null!;
                    detachedCopy = copy;
                    return copy;
                }),
            TenantFoldedSnapshotQualification.Limits);

        ServiceCollection services = new();
        _ = services.AddEventStore(typeof(TenantAggregate).Assembly);
        TenantAggregate customAggregate = new(brokenCopyProfile);
        _ = services.AddKeyedSingleton<IAsyncDomainProcessor>(Domain, (_, _) => customAggregate);
        _ = services.AddKeyedSingleton<IAggregateReplay>(Domain, (_, _) => customAggregate);
        _ = services.AddKeyedSingleton<IAsyncAggregateReplay>(Domain, (_, _) => customAggregate);
        _ = services.AddTenantFoldedSnapshotDomainQualification();
        using ServiceProvider provider = services.BuildServiceProvider();

        TenantState state = CreateActiveTenantState("tenant-apply-fail");
        DomainServiceRequest request = BuildRequest(
            new SetTenantConfiguration("tenant-apply-fail", "feature.flag", "enabled"),
            "tenant-apply-fail",
            OwnerUserId,
            false,
            state,
            includePostCommandState: true);

        DomainServiceWireResult result = await DomainServiceRequestRouter.ProcessAsync(provider, request);

        result.PostCommandStateJson.ShouldBeNull();
        DomainServiceWireEvent wireEvent = result.Events.ShouldHaveSingleItem();
        wireEvent.EventTypeName.ShouldBe(typeof(TenantConfigurationSet).FullName);
        wireEvent.SerializationFormat.ShouldBe("json");
        TenantConfigurationSet deserialized = JsonSerializer.Deserialize<TenantConfigurationSet>(wireEvent.Payload).ShouldNotBeNull();
        deserialized.TenantId.ShouldBe("tenant-apply-fail");
        deserialized.Key.ShouldBe("feature.flag");
        deserialized.Value.ShouldBe("enabled");
        state.Configuration.ShouldNotContainKey("feature.flag");

        TenantState capturedCopy = detachedCopy.ShouldNotBeNull();
        _ = Should.Throw<NullReferenceException>(() => capturedCopy.Apply(deserialized));
    }

    [Fact]
    public void ActorHostConfigurationRegistrationMatchesDomainDeclarationAndRefusesMalformedSettings() {
        // 1. Valid configuration produced by TenantFoldedSnapshotQualification binds cleanly in AddEventStoreServer.
        IConfiguration validConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(TenantFoldedSnapshotQualification.CreateActorQualificationConfigurationValues(0)
                .Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();
        ServiceCollection validServices = new();
        _ = validServices.AddEventStoreServer(validConfig);
        using ServiceProvider actorProvider = validServices.BuildServiceProvider();
        FoldedSnapshotQualificationRegistry registry = actorProvider.GetRequiredService<FoldedSnapshotQualificationRegistry>();
        FoldedSnapshotQualification? qualification = registry.Find(
            TenantFoldedSnapshotQualification.Domain,
            TenantFoldedSnapshotQualification.AggregateType);
        qualification.ShouldNotBeNull();
        qualification.ProfileId.ShouldBe(TenantFoldedSnapshotQualification.ProfileId);
        qualification.ParityEvidenceId.ShouldBe(TenantFoldedSnapshotQualification.ParityEvidenceId);
        qualification.Limits.ShouldBe(TenantFoldedSnapshotQualification.Limits);

        // 2. Missing a required limit key fails fast with SnapshotActorQualificationConfigurationInvalid.
        Dictionary<string, string?> missingLimit = TenantFoldedSnapshotQualification
            .CreateActorQualificationConfigurationValues(0)
            .Where(pair => !pair.Key.EndsWith(nameof(FoldedSnapshotCaptureLimits.MaximumDepth), StringComparison.Ordinal))
            .ToDictionary(pair => pair.Key, pair => (string?)pair.Value, StringComparer.Ordinal);
        IConfiguration invalidConfig = new ConfigurationBuilder().AddInMemoryCollection(missingLimit).Build();
        ServiceCollection invalidServices = new();
        Should.Throw<InvalidOperationException>(() => invalidServices.AddEventStoreServer(invalidConfig))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");

        // 3. Unknown extra property fails fast.
        Dictionary<string, string?> unknownField = TenantFoldedSnapshotQualification
            .CreateActorQualificationConfigurationValues(0)
            .ToDictionary(pair => pair.Key, pair => (string?)pair.Value, StringComparer.Ordinal);
        unknownField["EventStore:Snapshots:ActorQualifications:0:UnexpectedField"] = "tampered";
        IConfiguration extraFieldConfig = new ConfigurationBuilder().AddInMemoryCollection(unknownField).Build();
        ServiceCollection extraFieldServices = new();
        Should.Throw<InvalidOperationException>(() => extraFieldServices.AddEventStoreServer(extraFieldConfig))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");
    }

    private static ServiceProvider CreateDomainProvider(
        FoldedSnapshotCaptureLimits? limitsOverride = null,
        string? mismatch = null,
        Action<CancellationToken>? onCopy = null) {
        ServiceCollection services = new();
        _ = services.AddEventStore(typeof(TenantAggregate).Assembly);

        FoldedSnapshotCaptureLimits effectiveLimits = limitsOverride ?? TenantFoldedSnapshotQualification.Limits;
        if (limitsOverride is not null || onCopy is not null) {
            TenantAggregate customAggregate = new(TenantFoldedSnapshotQualification.CreateProfile(effectiveLimits, onCopy));
            _ = services.AddKeyedSingleton<IAsyncDomainProcessor>(Domain, (_, _) => customAggregate);
            _ = services.AddKeyedSingleton<IAggregateReplay>(Domain, (_, _) => customAggregate);
        }

        if (mismatch is null && limitsOverride is null) {
            _ = services.AddTenantFoldedSnapshotDomainQualification();
            return services.BuildServiceProvider();
        }

        if (mismatch != "registry") {
            FoldedSnapshotCaptureLimits registryLimits = mismatch == "limits"
                ? CreateRestrictedLimits("nodes")
                : effectiveLimits;
            _ = services.AddSingleton(new FoldedSnapshotQualification(
                mismatch == "domain" ? "other-domain" : Domain,
                TenantFoldedSnapshotQualification.AggregateType,
                mismatch == "state" ? typeof(object) : typeof(TenantState),
                TenantFoldedSnapshotQualification.ProfileId,
                mismatch == "parity" ? "other-parity-id" : TenantFoldedSnapshotQualification.ParityEvidenceId,
                registryLimits));
            _ = services.AddSingleton<FoldedSnapshotQualificationRegistry>();
        }

        if (mismatch != "producer") {
            _ = services.AddEventStoreBoundedV1DomainSerialization(
                Domain,
                TenantFoldedSnapshotServiceCollectionExtensions.ConfigureBoundedV1Serialization);
        }

        return services.BuildServiceProvider();
    }

    private static ServiceProvider CreateSingleResultProvider(DomainResult fixedResult) {
        ServiceCollection services = new();
        _ = services.AddKeyedSingleton<IAsyncDomainProcessor>(Domain, (_, _) => new FixedResultProcessor(fixedResult));
        _ = services.AddEventStoreBoundedV1DomainSerialization(
            Domain,
            TenantFoldedSnapshotServiceCollectionExtensions.ConfigureBoundedV1Serialization);
        return services.BuildServiceProvider();
    }

    private static FoldedSnapshotCaptureLimits CreateRestrictedLimits(string boundary) {
        int stateBytes = boundary == "bytes" ? 64 : 16_384;
        int nodes = boundary == "nodes" ? 2 : 2048;
        int depth = boundary == "depth" ? 1 : 8;
        long scratchBytes = boundary == "scratch" ? 16_384 : 2_097_152;
        long graphBytes = boundary == "graph" ? 512 : 65_536;
        return new FoldedSnapshotCaptureLimits(
            maximumCaptureWorkspaceBytes: 8_388_608,
            maximumPreCommandStateGraphBytes: graphBytes,
            maximumWorkingStateGraphBytes: graphBytes,
            maximumDetachedEventGraphBytes: 66_560,
            maximumEventCount: 4,
            maximumEventBytes: 65_536,
            maximumStateJsonBytes: stateBytes,
            maximumDomainParsedStateGraphBytes: 524_288,
            maximumEscapedWireStateBytes: checked(6 * stateBytes + 2),
            maximumActorParsedStateBytes: stateBytes,
            maximumActorParsedGraphBytes: 524_288,
            maximumCanonicalStateMeasurementBytes: stateBytes,
            maximumCanonicalEnvelopeBytes: stateBytes + 4096,
            maximumNodeCount: nodes,
            maximumDepth: depth,
            maximumSerializerScratchBytes: scratchBytes,
            maximumSimultaneousLiveBytes: 8_388_608,
            maximumActorWorkspaceBytes: 8_388_608);
    }

    private static TenantState CreateActiveTenantState(string tenantId)
        => new() {
            TenantId = tenantId,
            Name = "Active Tenant",
            Description = "Tenant description",
            Status = TenantStatus.Active,
            HasMembershipHistory = true,
            CreatedAt = DateTimeOffset.UnixEpoch,
            Users = new Dictionary<string, TenantRole>(StringComparer.Ordinal) {
                [OwnerUserId] = TenantRole.TenantOwner,
            },
            Configuration = new Dictionary<string, string>(StringComparer.Ordinal) {
                ["existing"] = "value",
            },
        };

    private static DomainServiceRequest BuildRequest(
        object command,
        string tenantId,
        string userId,
        bool isGlobalAdmin,
        object? currentState,
        bool includePostCommandState) {
        CommandEnvelope envelope = new(
            Guid.NewGuid().ToString("N"),
            "system",
            Domain,
            tenantId,
            command.GetType().Name,
            JsonSerializer.SerializeToUtf8Bytes(command, command.GetType()),
            Guid.NewGuid().ToString("N"),
            null,
            userId,
            isGlobalAdmin ? s_globalAdminExtensions : null);

        return new DomainServiceRequest(envelope, currentState) {
            IncludePostCommandState = includePostCommandState,
            SnapshotCaptureProfileId = includePostCommandState ? TenantFoldedSnapshotQualification.ProfileId : null,
        };
    }

    private static EventEnvelope ToEventEnvelope(DomainServiceWireEvent wireEvent, string tenantId, long sequenceNumber) {
        EventMetadata metadata = new(
            Guid.NewGuid().ToString("N"),
            tenantId,
            TenantFoldedSnapshotQualification.AggregateType,
            "system",
            Domain,
            sequenceNumber,
            0,
            DateTimeOffset.UnixEpoch,
            "corr-parity",
            "cause-parity",
            GlobalAdminUserId,
            "1.0.0",
            wireEvent.EventTypeName,
            wireEvent.MetadataVersion ?? 1,
            wireEvent.SerializationFormat) {
                PayloadVersion = wireEvent.PayloadVersion,
            };
        return new EventEnvelope(metadata, wireEvent.Payload, null);
    }

    private static void AssertEqualWireBatch(DomainServiceWireResult actual, DomainServiceWireResult expected) {
        actual.IsRejection.ShouldBe(expected.IsRejection);
        actual.ResultPayload.ShouldBe(expected.ResultPayload);
        actual.Events.Count.ShouldBe(expected.Events.Count);
        for (int index = 0; index < expected.Events.Count; index++) {
            actual.Events[index].EventTypeName.ShouldBe(expected.Events[index].EventTypeName);
            actual.Events[index].SerializationFormat.ShouldBe(expected.Events[index].SerializationFormat);
            actual.Events[index].PayloadVersion.ShouldBe(expected.Events[index].PayloadVersion);
            actual.Events[index].Payload.ShouldBe(expected.Events[index].Payload);
        }
    }

    [Fact]
    public async Task CohostedContainerResolvesCanonicalAggregateTypeMatchingAdminMetadataWithoutDuplicateException() {
        // 1. Canonical AggregateType must equal typeof(TenantAggregate).FullName and match AdminOperationalIndexMetadata.
        string expectedAggregateType = typeof(TenantAggregate).FullName!;
        TenantFoldedSnapshotQualification.AggregateType.ShouldBe("Hexalith.Tenants.Server.Aggregates.TenantAggregate");
        TenantFoldedSnapshotQualification.AggregateType.ShouldBe(expectedAggregateType);

        DiscoveryResult discovery = new(
            [new DiscoveredDomain(typeof(TenantAggregate), Domain, typeof(TenantState), DomainKind.Aggregate)],
            []);
        AdminOperationalIndexMetadata.Response metadata = AdminOperationalIndexMetadata.Create(discovery, [Domain]);
        AdminOperationalIndexMetadata.DomainMetadata domainMetadata = metadata.Domains.ShouldHaveSingleItem();
        domainMetadata.Domain.ShouldBe(Domain);
        domainMetadata.AggregateTypes.ShouldContain(TenantFoldedSnapshotQualification.AggregateType);

        // 2. Cohosted container (AddEventStoreServer with empty config + AddEventStore + AddTenantFoldedSnapshotDomainQualification
        //    + ICommandAggregateTypeResolver) resolves FoldedSnapshotQualificationRegistry cleanly without throwing
        //    ArgumentException, serving both AggregateActor.Find and DomainServiceRequestRouter.FindByProfile.
        IConfiguration emptyConfig = new ConfigurationBuilder().Build();
        ServiceCollection cohosted = new();
        _ = cohosted.AddEventStoreServer(emptyConfig);
        _ = cohosted.AddEventStore(typeof(TenantAggregate).Assembly);
        _ = cohosted.AddTenantFoldedSnapshotDomainQualification();
        _ = cohosted.AddSingleton<ICommandAggregateTypeResolver>(new CohostedTenantAggregateTypeResolver());

        using ServiceProvider provider = cohosted.BuildServiceProvider();
        FoldedSnapshotQualificationRegistry registry = Should.NotThrow(
            () => provider.GetRequiredService<FoldedSnapshotQualificationRegistry>());

        FoldedSnapshotQualification? actorMatch = registry.Find(Domain, expectedAggregateType);
        actorMatch.ShouldNotBeNull();
        actorMatch.StateType.ShouldBe(typeof(TenantState));
        actorMatch.ProfileId.ShouldBe(TenantFoldedSnapshotQualification.ProfileId);
        actorMatch.ParityEvidenceId.ShouldBe(TenantFoldedSnapshotQualification.ParityEvidenceId);
        actorMatch.Limits.ShouldBe(TenantFoldedSnapshotQualification.Limits);

        FoldedSnapshotQualification? domainMatch = registry.FindByProfile(Domain, TenantFoldedSnapshotQualification.ProfileId);
        domainMatch.ShouldNotBeNull();
        domainMatch.ShouldBeSameAs(actorMatch);

        ICommandAggregateTypeResolver resolver = provider.GetRequiredService<ICommandAggregateTypeResolver>();
        CommandEnvelope tenantCommand = new(
            Guid.NewGuid().ToString("N"),
            "system",
            Domain,
            "tenant-cohost-1",
            nameof(CreateTenant),
            [],
            Guid.NewGuid().ToString("N"),
            null,
            GlobalAdminUserId,
            null);
        (await resolver.ResolveAsync(tenantCommand)).ShouldBe(expectedAggregateType);

        CommandEnvelope otherCommand = tenantCommand with { Domain = "global-administrators" };
        (await resolver.ResolveAsync(otherCommand)).ShouldBeNull();

        // 3. Negative guard: registering ActorQualifications config AND AddTenantFoldedSnapshotDomainQualification
        //    on the same cohosted container collides in FoldedSnapshotQualificationRegistry.
        IConfiguration duplicateConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(TenantFoldedSnapshotQualification.CreateActorQualificationConfigurationValues(0)
                .Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();
        ServiceCollection duplicated = new();
        _ = duplicated.AddEventStoreServer(duplicateConfig);
        _ = duplicated.AddTenantFoldedSnapshotDomainQualification();
        using ServiceProvider duplicatedProvider = duplicated.BuildServiceProvider();
        Should.Throw<ArgumentException>(
            () => duplicatedProvider.GetRequiredService<FoldedSnapshotQualificationRegistry>())
            .Message.ShouldContain("duplicate qualification");
    }

    private sealed class CohostedTenantAggregateTypeResolver : ICommandAggregateTypeResolver {
        public Task<string?> ResolveAsync(CommandEnvelope command, CancellationToken cancellationToken = default) {
            ArgumentNullException.ThrowIfNull(command);
            return Task.FromResult<string?>(
                string.Equals(command.Domain, TenantFoldedSnapshotQualification.Domain, StringComparison.Ordinal)
                    ? TenantFoldedSnapshotQualification.AggregateType
                    : null);
        }
    }

    private sealed class FixedResultProcessor(DomainResult fixedResult) : IAsyncDomainProcessor {
        public Task<DomainResult> ProcessAsync(CommandEnvelope command, object? currentState, CancellationToken cancellationToken = default)
            => Task.FromResult(fixedResult);
    }
}
