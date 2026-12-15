using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

using Hexalith.Tenants.Server.Aggregates;

using Shouldly;

namespace Hexalith.Tenants.AppHost.Tests;

/// <summary>
/// Verifies that the Tenants AppHost enrolls the pinned upstream EventStore actor host in
/// <see cref="TenantFoldedSnapshotQualification"/> while preserving foreign declarations.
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

        await using IDistributedApplicationTestingBuilder builder = await AppHostModelBuilder.CreateAsync([.. args]);
        IResource eventStore = builder.Resources.Single(resource => resource.Name == "eventstore");
        EnvironmentCallbackContext context = new(builder.ExecutionContext, eventStore, new Dictionary<string, object>());
        foreach (EnvironmentCallbackAnnotation annotation in eventStore.Annotations.OfType<EnvironmentCallbackAnnotation>()) {
            await AppHostModelBuilder.ApplyEnvironmentCallbackAsync(annotation, context);
        }

        TenantFoldedSnapshotQualification.AggregateType.ShouldBe("Hexalith.Tenants.Server.Aggregates.TenantAggregate");
        IReadOnlyDictionary<string, string> expected = TenantFoldedSnapshotQualification.CreateActorQualificationEnvironmentVariables(0);
        foreach (KeyValuePair<string, string> entry in expected) {
            context.EnvironmentVariables.ShouldContainKey(entry.Key);
            context.EnvironmentVariables[entry.Key].ShouldBe(entry.Value);
        }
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

        await using IDistributedApplicationTestingBuilder builder = await AppHostModelBuilder.CreateAsync(args);
        IResource eventStore = builder.Resources.Single(resource => resource.Name == "eventstore");
        EnvironmentCallbackContext context = new(builder.ExecutionContext, eventStore, new Dictionary<string, object>());
        foreach (EnvironmentCallbackAnnotation annotation in eventStore.Annotations.OfType<EnvironmentCallbackAnnotation>()) {
            await AppHostModelBuilder.ApplyEnvironmentCallbackAsync(annotation, context);
        }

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
}
