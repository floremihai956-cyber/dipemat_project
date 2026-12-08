using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Dipemat.Api.Health;

/// <summary>Only the overall status: no connection or error details.</summary>
public sealed record HealthResponse(string Status);

public static class HealthEndpoints
{
    private const string ReadyTag = Infrastructure.Persistence.DatabaseHealthCheck.ReadyTag;

    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(ToResponse(report)),
        });

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = IsReadinessCheck,
            ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(ToResponse(report)),
        });

        // A normal endpoint rather than MapHealthChecks, so that it appears in the API description.
        // It shares the predicate and the body with /health/ready.
        endpoints.MapGet("/api/v1/health", async (
                HealthCheckService healthChecks, HttpContext context, CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(IsReadinessCheck, cancellationToken);
                context.Response.Headers.CacheControl = "no-store, no-cache";

                return Results.Json(
                    ToResponse(report),
                    statusCode: report.Status == HealthStatus.Unhealthy
                        ? StatusCodes.Status503ServiceUnavailable
                        : StatusCodes.Status200OK);
            })
            .WithName("GetHealth")
            .Produces<HealthResponse>()
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable);
    }

    private static bool IsReadinessCheck(HealthCheckRegistration check) => check.Tags.Contains(ReadyTag);

    private static HealthResponse ToResponse(HealthReport report) =>
        new(report.Status == HealthStatus.Unhealthy ? "Unhealthy" : "Healthy");
}
