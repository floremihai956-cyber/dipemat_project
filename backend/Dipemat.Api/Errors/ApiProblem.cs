using System.Text.Json;
using Dipemat.Api.Correlation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Dipemat.Api.Errors;

/// <summary>The one place that shapes error responses.</summary>
public static class ApiProblem
{
    private const string ContentType = "application/problem+json";

    /// <summary>Adds "code" (unless already set) and "correlationId".</summary>
    public static void Enrich(ProblemDetails problem, HttpContext context)
    {
        problem.Extensions.TryAdd("code", DefaultCode(problem.Status ?? context.Response.StatusCode));
        problem.Extensions["correlationId"] = CorrelationMiddleware.GetId(context);
    }

    /// <summary>
    /// Writes the problem directly: the framework writer skips requests whose Accept header does not
    /// allow JSON, and every error here must be problem+json.
    /// </summary>
    public static Task WriteAsync(
        HttpContext context,
        int statusCode,
        IDictionary<string, string[]>? errors = null,
        CancellationToken cancellationToken = default)
    {
        ProblemDetails problem = errors is null ? new ProblemDetails() : new HttpValidationProblemDetails(errors);
        problem.Status = statusCode;
        problem.Title = ReasonPhrases.GetReasonPhrase(statusCode);
        Enrich(problem, context);

        context.Response.StatusCode = statusCode;

        // The runtime type, so that "errors" is serialized too.
        return context.Response.WriteAsJsonAsync(
            problem, problem.GetType(), (JsonSerializerOptions?)null, ContentType, cancellationToken);
    }

    private static string DefaultCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => ErrorCodes.ValidationError,
        StatusCodes.Status404NotFound => ErrorCodes.NotFound,
        >= 400 and < 500 => ErrorCodes.InvalidRequest,
        _ => ErrorCodes.InternalError,
    };
}
