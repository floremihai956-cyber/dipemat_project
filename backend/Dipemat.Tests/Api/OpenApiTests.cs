using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Api;

public class OpenApiTests
{
    private const string Url = "/openapi/v1.json";

    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    private static string ExportPath => Path.Combine(RepositoryPaths.Backend, "openapi", "v1.json");

    [Fact]
    public async Task The_document_is_served_in_Development_and_lists_the_health_endpoint()
    {
        using var factory = new ApiFactory("Development");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.NotNull(document["paths"]!["/api/v1/health"]!["get"]);
    }

    [Fact]
    public async Task The_document_only_describes_api_v1_endpoints()
    {
        using var factory = new ApiFactory("Development");
        using var client = factory.CreateClient();

        var document = JsonNode.Parse(
            await client.GetStringAsync(Url, TestContext.Current.CancellationToken))!;

        Assert.All(document["paths"]!.AsObject().Select(path => path.Key),
            path => Assert.StartsWith("/api/v1/", path, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task The_document_is_not_served_outside_Development(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_exported_copy_matches_the_current_document()
    {
        using var factory = new ApiFactory("Development");
        using var client = factory.CreateClient();
        var current = Normalize(await client.GetStringAsync(Url, TestContext.Current.CancellationToken));

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ExportPath)!);
            await File.WriteAllTextAsync(ExportPath, current, TestContext.Current.CancellationToken);
            return;
        }

        Assert.True(File.Exists(ExportPath), Instruction);
        var exported = Normalize(await File.ReadAllTextAsync(ExportPath, TestContext.Current.CancellationToken));
        Assert.True(exported == current, Instruction);
    }

    private static string Instruction =>
        "backend/openapi/v1.json is out of date. Regenerate it: set UPDATE_OPENAPI=1 and run 'dotnet test' " +
        "(PowerShell: $env:UPDATE_OPENAPI='1'; dotnet test; Remove-Item Env:UPDATE_OPENAPI. bash: UPDATE_OPENAPI=1 dotnet test).";

    /// <summary>Same text on every machine: no server list, fixed formatting and line endings.</summary>
    private static string Normalize(string json)
    {
        var document = JsonNode.Parse(json)!.AsObject();
        document.Remove("servers");
        return document.ToJsonString(Pretty).ReplaceLineEndings("\n") + "\n";
    }
}
