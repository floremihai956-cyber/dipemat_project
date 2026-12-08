using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Api;

public class CorrelationAndLoggingTests
{
    private const string Header = "X-Correlation-ID";

    private static string IdOf(HttpResponseMessage response) => response.Headers.GetValues(Header).Single();

    [Fact]
    public async Task Each_request_without_an_id_gets_a_new_one()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = TestContext.Current.CancellationToken;

        var first = IdOf(await client.GetAsync("/health/live", token));
        var second = IdOf(await client.GetAsync("/health/live", token));

        Assert.Matches("^[0-9a-f]{32}$", first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task A_valid_client_id_is_reused()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(Header, "client-id-1234");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("client-id-1234", IdOf(response));
    }

    [Theory]
    [InlineData("short")]                      // fewer than 8 characters
    [InlineData("has space in the middle")]
    [InlineData("under_score_not_allowed")]
    [InlineData("semicolon;injection")]
    public async Task An_unsafe_client_id_is_replaced(string supplied)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.TryAddWithoutValidation(Header, supplied);

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.NotEqual(supplied, IdOf(response));
        Assert.Matches("^[0-9a-f]{32}$", IdOf(response));
    }

    [Fact]
    public async Task A_client_id_longer_than_64_characters_is_replaced()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var tooLong = new string('a', 65);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(Header, tooLong);

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.NotEqual(tooLong, IdOf(response));
    }

    [Fact]
    public async Task The_request_log_holds_the_facts_and_none_of_the_sensitive_input()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/__probe/echo?secret=query-marker-1")
        {
            Content = new StringContent("""{"firstName":"body-marker-2","age":5}""", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Cookie", "session=cookie-marker-3");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "bearer-marker-4");
        request.Headers.Add(Header, "trace-request-0001");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var logs = factory.Logs.AllText;
        foreach (var marker in new[] { "query-marker-1", "body-marker-2", "cookie-marker-3", "bearer-marker-4" })
        {
            Assert.DoesNotContain(marker, logs);
        }

        var entry = Assert.Single(
            factory.Logs.Entries, e => e.Message.StartsWith("HTTP POST /__probe/echo", StringComparison.Ordinal));
        Assert.Contains("responded 204", entry.Message);
        Assert.Contains(" ms", entry.Message);
        Assert.Contains("trace-request-0001", entry.Everything);
    }

    [Fact]
    public async Task Other_log_entries_of_the_request_carry_the_correlation_id()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/__probe/throw", TestContext.Current.CancellationToken);

        var id = IdOf(response);
        var error = Assert.Single(factory.Logs.Entries, e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error);
        Assert.Contains(id, error.Everything);
    }
}
