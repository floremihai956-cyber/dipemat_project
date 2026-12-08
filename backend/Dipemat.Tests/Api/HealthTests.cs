using System.Diagnostics;
using System.Net;
using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Api;

public class HealthTests(PostgresFixture postgres)
{
    private static readonly string[] ReadinessPaths = ["/health/ready", "/api/v1/health"];

    public static TheoryData<string> Readiness => [.. ReadinessPaths];

    [Fact]
    public async Task Liveness_is_200_with_the_database_down()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Liveness_is_200_with_the_database_up()
    {
        using var factory = new ApiFactory(connectionString: await postgres.CreateDatabaseAsync());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Readiness))]
    public async Task Readiness_is_200_when_the_database_accepts_connections(string path)
    {
        using var factory = new ApiFactory(connectionString: await postgres.CreateDatabaseAsync());
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"status":"Healthy"}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [MemberData(nameof(Readiness))]
    public async Task Readiness_is_503_within_10_seconds_without_details_when_the_database_is_down(string path)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var clock = Stopwatch.StartNew();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), $"took {clock.Elapsed}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("""{"status":"Unhealthy"}""", body);
        foreach (var detail in new[] { "127.0.0.1", "probe_user_marker", "probe-password-marker", "Npgsql", "Exception" })
        {
            Assert.DoesNotContain(detail, body);
            Assert.DoesNotContain(detail, string.Join(' ', response.Headers.Select(h => string.Join(' ', h.Value))));
        }
    }

    [Fact]
    public async Task The_failure_is_logged_without_the_connection_details()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.DoesNotContain("probe-password-marker", factory.Logs.AllText);
        Assert.DoesNotContain("probe_user_marker", factory.Logs.AllText);
    }

    [Fact]
    public async Task The_API_path_matches_readiness_in_status_and_body_in_both_states()
    {
        foreach (var connectionString in new[] { await postgres.CreateDatabaseAsync(), PostgresFixture.Unreachable })
        {
            using var factory = new ApiFactory(connectionString: connectionString);
            using var client = factory.CreateClient();

            var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
            var api = await client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

            Assert.Equal(ready.StatusCode, api.StatusCode);
            Assert.Equal(
                await ready.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
                await api.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }
}
