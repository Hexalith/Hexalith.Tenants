namespace Hexalith.Tenants.Contracts.Tests;

/// <summary>Qualifies partial release recovery using offline product controls.</summary>
public class PartialReleaseRecoveryWorkflowTests
{
    /// <summary>The production scripts repair isolated destinations and reject conflicting evidence.</summary>
    [Fact]
    public Task RecoveryPipelinePassesOfflineDestinationControls()
        => OfflineReleaseControls.RunAsync("test_partial_release_recovery.py");
}
