using System.Diagnostics;

using Shouldly;

namespace Hexalith.Tenants.Contracts.Tests;

/// <summary>Runs each offline release suite in its own bounded child process.</summary>
internal static class OfflineReleaseControls
{
    /// <summary>Requires the complete Python suite to report success.</summary>
    internal static async Task RunAsync(string script)
    {
        string repository = FindRepoRoot();
        using Process process = new()
        {
            StartInfo = new ProcessStartInfo("python3")
            {
                WorkingDirectory = repository,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        process.StartInfo.ArgumentList.Add(Path.Combine(repository, "tests", "scripts", "run_unittest_parallel.py"));
        process.StartInfo.ArgumentList.Add(Path.Combine(repository, "tests", "scripts", script));
        process.StartInfo.Environment.Remove("NUGET_USER");
        process.StartInfo.Environment.Remove("NUGET_API_KEY");

        process.Start();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        using CancellationTokenSource deadline = new(TimeSpan.FromMinutes(15));
        try
        {
            await process.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw;
        }

        string diagnostics = await output + await error;
        process.ExitCode.ShouldBe(0, diagnostics);
        diagnostics.ShouldContain("OK");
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
