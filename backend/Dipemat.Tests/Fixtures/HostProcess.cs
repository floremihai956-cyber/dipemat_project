using System.Diagnostics;

namespace Dipemat.Tests.Fixtures;

/// <summary>Runs the built Api or Worker as a real process, from its own output folder.</summary>
public static class HostProcess
{
    public static async Task<(int ExitCode, string Output)> RunToExitAsync(
        string project, IReadOnlyDictionary<string, string> variables, params string[] arguments)
    {
        // The test output is <project>/bin/<configuration>/<framework>: reuse the last two parts.
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var folder = Path.Combine(RepositoryPaths.Backend, project, "bin", output.Parent!.Name, output.Name);

        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(Path.Combine(folder, project + ".dll"));
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // Production unless the caller says otherwise; then user secrets are not read either.
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment.Remove("Database__ConnectionString");
        foreach (var (name, value) in variables)
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{project} did not exit within 60 seconds.");
        }

        return (process.ExitCode, await stdout + await stderr);
    }
}
