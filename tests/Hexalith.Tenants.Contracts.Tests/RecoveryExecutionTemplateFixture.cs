using System.Diagnostics;
using System.Text.Json;

using Shouldly;

namespace Hexalith.Tenants.Contracts.Tests;

/// <summary>
/// Builds the immutable recovery execution Git/provenance template once per test class
/// so individual test cases copy it instead of re-running Git and provenance setup.
/// </summary>
public sealed class RecoveryExecutionTemplateFixture : IDisposable
{
    private readonly string _templateRoot;
    private readonly string _repoRoot;
    private readonly string _sourceSha;
    private readonly string _buildsSha;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecoveryExecutionTemplateFixture"/> class.
    /// </summary>
    public RecoveryExecutionTemplateFixture()
    {
        _repoRoot = FindRepoRoot();
        _templateRoot = Path.Combine(Path.GetTempPath(), $"tenants-recovery-template-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_templateRoot);
        try
        {
            using Process setup = new()
            {
                StartInfo = new ProcessStartInfo("python3")
                {
                    WorkingDirectory = _repoRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                },
            };
            setup.StartInfo.ArgumentList.Add(Path.Combine(_repoRoot, "tests/scripts/recovery_execution_fixture.py"));
            setup.StartInfo.ArgumentList.Add("--create-template");
            setup.StartInfo.ArgumentList.Add(_templateRoot);
            setup.Start();
            string output = setup.StandardOutput.ReadToEnd();
            string error = setup.StandardError.ReadToEnd();
            setup.WaitForExit();
            setup.ExitCode.ShouldBe(0, error);
            using JsonDocument document = JsonDocument.Parse(output);
            _sourceSha = document.RootElement.GetProperty("source_sha").GetString()!;
            _buildsSha = document.RootElement.GetProperty("builds_sha").GetString()!;
        }
        catch
        {
            if (Directory.Exists(_templateRoot))
            {
                Directory.Delete(_templateRoot, recursive: true);
            }

            throw;
        }
    }

    /// <summary>
    /// Gets the repository root directory.
    /// </summary>
    public string RepoRoot => _repoRoot;

    /// <summary>
    /// Instantiates an isolated execution fixture copy at <paramref name="destinationRoot"/>.
    /// </summary>
    /// <param name="destinationRoot">The private temporary directory for one test case.</param>
    /// <returns>The JSON execution metadata returned by the fixture helper.</returns>
    public async Task<string> CreateInstanceJsonAsync(string destinationRoot)
    {
        using Process setup = new()
        {
            StartInfo = new ProcessStartInfo("python3")
            {
                WorkingDirectory = destinationRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        setup.StartInfo.ArgumentList.Add(Path.Combine(_repoRoot, "tests/scripts/recovery_execution_fixture.py"));
        setup.StartInfo.ArgumentList.Add("--from-template");
        setup.StartInfo.ArgumentList.Add(_templateRoot);
        setup.StartInfo.ArgumentList.Add(_sourceSha);
        setup.StartInfo.ArgumentList.Add(_buildsSha);
        setup.StartInfo.ArgumentList.Add(destinationRoot);
        setup.Start();
        Task<string> outputTask = setup.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = setup.StandardError.ReadToEndAsync();
        await setup.WaitForExitAsync();
        string output = await outputTask;
        string error = await errorTask;
        setup.ExitCode.ShouldBe(0, error);
        return output;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(_templateRoot))
        {
            Directory.Delete(_templateRoot, recursive: true);
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "Hexalith.Tenants.slnx")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
