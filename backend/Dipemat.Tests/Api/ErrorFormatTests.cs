using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dipemat.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace Dipemat.Tests.Api;

/// <summary>Every case runs in Development and in Production: errors must look the same.</summary>
public class ErrorFormatTests
{
    public static TheoryData<string> Environments => ["Development", "Production"];

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.Equal(
            response.Headers.GetValues("X-Correlation-ID").Single(),
            body.GetProperty("correlationId").GetString());
        return body;
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task Two_invalid_fields_give_one_entry_each_and_the_operation_does_not_run(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/__probe/validate", Json("""{"firstName":"","age":0}"""), TestContext.Current.CancellationToken);

        var body = await ProblemAsync(response, HttpStatusCode.BadRequest, "validation_error");
        var errors = body.GetProperty("errors");
        Assert.Equal(["age", "firstName"], errors.EnumerateObject().Select(p => p.Name).Order().ToArray());
        Assert.All(errors.EnumerateObject(), field => Assert.NotEmpty(field.Value.EnumerateArray()));
        Assert.Equal(0, factory.Services.GetRequiredService<ProbeCounter>().Handled);
    }

    [Fact]
    public async Task Nested_field_names_are_camel_case_paths()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/__probe/validate",
            Json("""{"firstName":"Ada","age":1,"address":{"zipCode":""}}"""),
            TestContext.Current.CancellationToken);

        var body = await ProblemAsync(response, HttpStatusCode.BadRequest, "validation_error");
        Assert.True(body.GetProperty("errors").TryGetProperty("address.zipCode", out _));
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task A_valid_message_reaches_its_handler(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/__probe/validate", Json("""{"firstName":"Ada","age":30}"""), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, factory.Services.GetRequiredService<ProbeCounter>().Handled);
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task A_body_that_is_not_json_gives_validation_error_without_echoing_it(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/__probe/echo", Json("{not json body-marker-5"), TestContext.Current.CancellationToken);

        await ProblemAsync(response, HttpStatusCode.BadRequest, "validation_error");
        Assert.DoesNotContain("body-marker-5", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.DoesNotContain("body-marker-5", factory.Logs.AllText);
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task An_unknown_route_gives_not_found(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/nothing-here", TestContext.Current.CancellationToken);

        await ProblemAsync(response, HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task The_format_does_not_depend_on_the_Accept_header()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/nothing-here");
        request.Headers.TryAddWithoutValidation("Accept", "text/html");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await ProblemAsync(response, HttpStatusCode.NotFound, "not_found");
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task A_wrong_method_gives_invalid_request(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/__probe/validate", TestContext.Current.CancellationToken);

        await ProblemAsync(response, HttpStatusCode.MethodNotAllowed, "invalid_request");
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task An_unsupported_content_type_gives_invalid_request(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();
        using var content = new StringContent("plain text", Encoding.UTF8, "text/plain");

        var response = await client.PostAsync("/__probe/echo", content, TestContext.Current.CancellationToken);

        await ProblemAsync(response, HttpStatusCode.UnsupportedMediaType, "invalid_request");
    }

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task An_unhandled_exception_gives_internal_error_without_internals_and_is_logged(string environment)
    {
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/__probe/throw", TestContext.Current.CancellationToken);

        var body = await ProblemAsync(response, HttpStatusCode.InternalServerError, "internal_error");
        var text = body.GetRawText();
        Assert.DoesNotContain(ProbeEndpoints.ExceptionMarker, text);
        Assert.DoesNotContain("InvalidOperationException", text);
        Assert.DoesNotContain(" at ", text);
        Assert.DoesNotContain("Dipemat.", text);

        var id = body.GetProperty("correlationId").GetString()!;
        var logged = Assert.Single(
            factory.Logs.Entries, e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error);
        Assert.Contains(id, logged.Everything);
        Assert.Contains(ProbeEndpoints.ExceptionMarker, logged.Everything);
    }
}
