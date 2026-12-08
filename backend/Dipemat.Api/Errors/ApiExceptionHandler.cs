using System.Text.Json;
using Dipemat.Api.Correlation;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Dipemat.Api.Errors;

public sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case ValidationException validation:
                await ApiProblem.WriteAsync(
                    httpContext, StatusCodes.Status400BadRequest, ToFieldErrors(validation), cancellationToken);
                break;

            // Not logged: the message can repeat parts of the request body.
            case BadHttpRequestException badRequest:
                await ApiProblem.WriteAsync(
                    httpContext, badRequest.StatusCode, cancellationToken: cancellationToken);
                break;

            default:
                LogUnhandled(logger, exception, CorrelationMiddleware.GetId(httpContext));
                await ApiProblem.WriteAsync(
                    httpContext, StatusCodes.Status500InternalServerError, cancellationToken: cancellationToken);
                break;
        }

        return true;
    }

    private static Dictionary<string, string[]> ToFieldErrors(ValidationException exception) =>
        exception.Errors
            .GroupBy(failure => ToCamelCasePath(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

    /// <summary>"Address.ZipCode" becomes "address.zipCode", as in the request JSON.</summary>
    private static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception ({CorrelationId})")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string correlationId);
}
