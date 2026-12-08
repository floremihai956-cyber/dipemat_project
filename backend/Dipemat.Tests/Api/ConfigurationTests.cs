using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Api;

public class ConfigurationTests
{
    private const string SecretMarker = "secret-marker-91cd";

    [Theory]
    [InlineData("Dipemat.Api")]
    [InlineData("Dipemat.Worker")]
    public async Task Missing_connection_string_stops_startup_and_names_the_setting(string project)
    {
        var (exitCode, output) = await HostProcess.RunToExitAsync(project, new Dictionary<string, string>());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Database:ConnectionString is required", output);
    }

    [Theory]
    [InlineData("Dipemat.Api", "Host=127.0.0.1;Port=notaport;Password=" + SecretMarker)]
    [InlineData("Dipemat.Api", SecretMarker)]
    [InlineData("Dipemat.Api", "Password=" + SecretMarker + ";" + SecretMarker + "=1")]
    [InlineData("Dipemat.Worker", "Host=127.0.0.1;Port=notaport;Password=" + SecretMarker)]
    public async Task Malformed_connection_string_stops_startup_without_printing_the_value(
        string project, string value)
    {
        var (exitCode, output) = await HostProcess.RunToExitAsync(
            project, new Dictionary<string, string> { ["Database__ConnectionString"] = value });

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Database:ConnectionString is not a valid PostgreSQL connection string", output);
        Assert.DoesNotContain(SecretMarker, output);
    }
}
