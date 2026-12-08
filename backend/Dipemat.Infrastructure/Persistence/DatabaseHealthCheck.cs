using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Dipemat.Infrastructure.Persistence;

/// <summary>Connects and runs a trivial query. It does not look for pending migrations.</summary>
public sealed partial class DatabaseHealthCheck(
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    public const string ReadyTag = "ready";

    private const int TimeoutSeconds = 5;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(options.Value.ConnectionString)
        {
            Timeout = TimeoutSeconds,
            CommandTimeout = TimeoutSeconds,
        }.ConnectionString;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(timeout.Token);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(timeout.Token);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Only the type: the message can name hosts and users.
            LogUnavailable(logger, exception.GetType().Name);
            return HealthCheckResult.Unhealthy();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database not reachable ({ExceptionType})")]
    private static partial void LogUnavailable(ILogger logger, string exceptionType);
}
