using System.Text.RegularExpressions;

namespace Dipemat.Api.Correlation;

/// <summary>
/// First in the pipeline: gives each request a correlation ID and writes its single log entry.
/// The entry holds no body, no header and no query string.
/// </summary>
public sealed partial class CorrelationMiddleware(
    RequestDelegate next,
    ILogger<CorrelationMiddleware> logger,
    TimeProvider timeProvider)
{
    public const string HeaderName = "X-Correlation-ID";

    private static readonly object ItemKey = new();

    public static string GetId(HttpContext context) =>
        context.Items[ItemKey] as string ?? context.TraceIdentifier;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Resolve(context.Request.Headers[HeaderName]);
        context.Items[ItemKey] = correlationId;

        // Set when the response starts: error handling clears headers set earlier.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            var start = timeProvider.GetTimestamp();
            var method = context.Request.Method;
            var path = context.Request.Path.Value;
            var failed = true;

            try
            {
                await next(context);
                failed = false;
            }
            finally
            {
                LogRequest(
                    logger,
                    method,
                    path,
                    failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode,
                    timeProvider.GetElapsedTime(start).TotalMilliseconds,
                    correlationId);
            }
        }
    }

    private static string Resolve(string? supplied) =>
        supplied is not null && SafeId().IsMatch(supplied) ? supplied : Guid.NewGuid().ToString("N");

    // \z, not $: $ would also accept a trailing newline.
    [GeneratedRegex(@"^[A-Za-z0-9-]{8,64}\z")]
    private static partial Regex SafeId();

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path} responded {StatusCode} in {DurationMs} ms ({CorrelationId})")]
    private static partial void LogRequest(
        ILogger logger, string method, string? path, int statusCode, double durationMs, string correlationId);
}
