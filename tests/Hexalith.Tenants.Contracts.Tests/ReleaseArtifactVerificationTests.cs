namespace Hexalith.Tenants.Contracts.Tests;

/// <summary>Qualifies release artifacts using offline product controls.</summary>
public class ReleaseArtifactVerificationTests
{
    /// <summary>Normal publication validates reviewed bytes and immutable OCI evidence without writes.</summary>
    [Fact]
    public Task NormalPublicationPassesOfflineArtifactControls()
        => OfflineReleaseControls.RunAsync("test_release_artifact_verification.py");
}
