using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Server.Configuration;
using Hexalith.Tenants.Server.Aggregates;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.Tenants.AppHost.Tests;

/// <summary>
/// Verifies that the Tenants AppHost enrolls the pinned upstream EventStore actor host in
/// <see cref="TenantFoldedSnapshotQualification"/> while preserving foreign declarations
/// and failing closed on malformed or conflicting operator configuration.
/// </summary>
public sealed class FoldedSnapshotEnrollmentTests {
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EventStoreResourceReceivesCompleteTenantsActorQualificationInRunAndPublishModes(bool publish) {
        List<string> args = ["--EnableKeycloak=true"];
        if (publish) {
            args.AddRange(["--publisher", "manifest", "--output-path", Path.Combine(Path.GetTempPath(), $"tenants-snapshot-model-{Guid.NewGuid():N}.json")]);
        }

        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([.. args]);

        TenantFoldedSnapshotQualification.AggregateType.ShouldBe("Hexalith.Tenants.Server.Aggregates.TenantAggregate");
        IReadOnlyDictionary<string, string> expected = TenantFoldedSnapshotQualification.CreateActorQualificationEnvironmentVariables(0);
        foreach (KeyValuePair<string, string> entry in expected) {
            context.EnvironmentVariables.ShouldContainKey(entry.Key);
            context.EnvironmentVariables[entry.Key].ShouldBe(entry.Value);
        }

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        _ = services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration);
        using ServiceProvider provider = services.BuildServiceProvider();
        FoldedSnapshotQualificationRegistry registry = new(provider.GetServices<FoldedSnapshotQualification>());
        FoldedSnapshotQualification qualification = registry
            .Find(TenantFoldedSnapshotQualification.Domain, TenantFoldedSnapshotQualification.AggregateType)
            .ShouldNotBeNull();
        qualification.ProfileId.ShouldBe(TenantFoldedSnapshotQualification.ProfileId);
        qualification.ParityEvidenceId.ShouldBe(TenantFoldedSnapshotQualification.ParityEvidenceId);
        qualification.Limits.ShouldBe(TenantFoldedSnapshotQualification.Limits);
    }

    [Fact]
    public async Task EventStoreResourcePreservesForeignActorQualificationsAndAppendsTenantsAtNextIndex() {
        string[] args = [
            "--EnableKeycloak=true",
            "--EventStore:Snapshots:ActorQualifications:0:Domain=foreign-orders",
            "--EventStore:Snapshots:ActorQualifications:0:AggregateType=OrderAggregate",
            "--EventStore:Snapshots:ActorQualifications:0:ProfileId=foreign-profile-v1",
            "--EventStore:Snapshots:ActorQualifications:0:ParityEvidenceId=foreign-parity-v1",
        ];

        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync(args);

        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__Domain"].ShouldBe("foreign-orders");
        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__AggregateType"].ShouldBe("OrderAggregate");
        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__ProfileId"].ShouldBe("foreign-profile-v1");
        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__ParityEvidenceId"].ShouldBe("foreign-parity-v1");

        IReadOnlyDictionary<string, string> expectedTenants = TenantFoldedSnapshotQualification.CreateActorQualificationEnvironmentVariables(1);
        foreach (KeyValuePair<string, string> entry in expectedTenants) {
            context.EnvironmentVariables.ShouldContainKey(entry.Key);
            context.EnvironmentVariables[entry.Key].ShouldBe(entry.Value);
        }
    }

    [Fact]
    public async Task EventStoreResourceSkipsDuplicateTenantsAppendOnlyOnExactDomainAggregateAndProfileMatch() {
        List<string> args = ["--EnableKeycloak=true"];
        args.AddRange(BuildOperatorQualificationArgs(
            index: 0,
            domain: TenantFoldedSnapshotQualification.Domain,
            aggregateType: TenantFoldedSnapshotQualification.AggregateType,
            profileId: TenantFoldedSnapshotQualification.ProfileId,
            parityEvidenceId: TenantFoldedSnapshotQualification.ParityEvidenceId));

        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([.. args]);

        context.EnvironmentVariables.ShouldNotContainKey("EventStore__Snapshots__ActorQualifications__1__Domain");

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        _ = services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration);
        using ServiceProvider provider = services.BuildServiceProvider();
        provider.GetServices<FoldedSnapshotQualification>().Count().ShouldBe(1);
    }

    [Fact]
    public async Task EventStoreResourceFailsClosedOnMalformedSectionScalar() {
        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([
            "--EnableKeycloak=true",
            "--EventStore:Snapshots:ActorQualifications=malformed-scalar",
        ]);

        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications"].ShouldBe("malformed-scalar");

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        Should.Throw<InvalidOperationException>(() => services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");
    }

    [Fact]
    public async Task EventStoreResourceFailsClosedOnMalformedEntryScalar() {
        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([
            "--EnableKeycloak=true",
            "--EventStore:Snapshots:ActorQualifications:0=malformed-entry",
        ]);

        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0"].ShouldBe("malformed-entry");

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        Should.Throw<InvalidOperationException>(() => services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");
    }

    [Fact]
    public async Task EventStoreResourceFailsClosedOnConflictingProfileIdForTenantsDomainAndAggregateType() {
        List<string> args = ["--EnableKeycloak=true"];
        args.AddRange(BuildOperatorQualificationArgs(
            index: 0,
            domain: TenantFoldedSnapshotQualification.Domain,
            aggregateType: TenantFoldedSnapshotQualification.AggregateType,
            profileId: "conflicting-profile-v1",
            parityEvidenceId: TenantFoldedSnapshotQualification.ParityEvidenceId));

        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([.. args]);

        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__ProfileId"].ShouldBe("conflicting-profile-v1");
        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__1__ProfileId"].ShouldBe(TenantFoldedSnapshotQualification.ProfileId);

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        Should.Throw<InvalidOperationException>(() => services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");
    }

    [Fact]
    public async Task EventStoreResourceFailsClosedOnConflictingAggregateTypeForTenantsDomainAndProfileId() {
        List<string> args = ["--EnableKeycloak=true"];
        args.AddRange(BuildOperatorQualificationArgs(
            index: 0,
            domain: TenantFoldedSnapshotQualification.Domain,
            aggregateType: "Hexalith.Tenants.Server.Aggregates.OtherAggregate",
            profileId: TenantFoldedSnapshotQualification.ProfileId,
            parityEvidenceId: TenantFoldedSnapshotQualification.ParityEvidenceId));

        EnvironmentCallbackContext context = await ResolveEventStoreEnvironmentAsync([.. args]);

        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__0__AggregateType"].ShouldBe("Hexalith.Tenants.Server.Aggregates.OtherAggregate");
        context.EnvironmentVariables["EventStore__Snapshots__ActorQualifications__1__AggregateType"].ShouldBe(TenantFoldedSnapshotQualification.AggregateType);

        IConfiguration effectiveConfiguration = BuildEventStoreConfiguration(context);
        ServiceCollection services = new();
        Should.Throw<InvalidOperationException>(() => services.AddEventStoreConfiguredFoldedSnapshotActorQualifications(effectiveConfiguration))
            .Message.ShouldContain("SnapshotActorQualificationConfigurationInvalid");
    }

    private static async Task<EnvironmentCallbackContext> ResolveEventStoreEnvironmentAsync(string[] args) {
        await using IDistributedApplicationTestingBuilder builder = await AppHostModelBuilder.CreateAsync(args);
        IResource eventStore = builder.Resources.Single(resource => resource.Name == "eventstore");
        EnvironmentCallbackContext context = new(builder.ExecutionContext, eventStore, new Dictionary<string, object>());
        foreach (EnvironmentCallbackAnnotation annotation in eventStore.Annotations.OfType<EnvironmentCallbackAnnotation>()) {
            await AppHostModelBuilder.ApplyEnvironmentCallbackAsync(annotation, context);
        }

        return context;
    }

    private static IConfiguration BuildEventStoreConfiguration(EnvironmentCallbackContext context) {
        Dictionary<string, string?> values = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, object> pair in context.EnvironmentVariables) {
            if (pair.Value is string stringValue) {
                values[pair.Key.Replace("__", ":", StringComparison.Ordinal)] = stringValue;
            }
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static IEnumerable<string> BuildOperatorQualificationArgs(
        int index,
        string domain,
        string aggregateType,
        string profileId,
        string parityEvidenceId) {
        IReadOnlyDictionary<string, string> defaults = TenantFoldedSnapshotQualification.CreateActorQualificationConfigurationValues(index);
        foreach (KeyValuePair<string, string> entry in defaults) {
            string value = entry.Key switch {
                _ when entry.Key.EndsWith(":Domain", StringComparison.Ordinal) => domain,
                _ when entry.Key.EndsWith(":AggregateType", StringComparison.Ordinal) => aggregateType,
                _ when entry.Key.EndsWith(":ProfileId", StringComparison.Ordinal) => profileId,
                _ when entry.Key.EndsWith(":ParityEvidenceId", StringComparison.Ordinal) => parityEvidenceId,
                _ => entry.Value,
            };
            yield return $"--{entry.Key}={value}";
        }
    }
}
