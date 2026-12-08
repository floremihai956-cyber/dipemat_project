using Dipemat.Infrastructure;
using Dipemat.Infrastructure.Persistence;

namespace Dipemat.Api.Cli;

/// <summary>
/// "db migrate" and "db seed": run once and exit, without starting the web server.
/// Exit codes: 0 done, 1 failed, 2 wrong usage.
/// </summary>
public static class DatabaseCommands
{
    private const string Usage = "Usage: Dipemat.Api db migrate | db seed [--environment <name>]";

    public static bool IsCommand(string[] args) => args.Length > 0 && args[0] == "db";

    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length < 2 || args[1] is not ("migrate" or "seed"))
        {
            await Console.Error.WriteLineAsync(Usage);
            return 2;
        }

        try
        {
            // The same builder as the web host, so the environment is found the same way
            // (ASPNETCORE_ENVIRONMENT, DOTNET_ENVIRONMENT, launch profile). It is built, never run.
            var builder = WebApplication.CreateBuilder(args[2..]);
            builder.Logging.ClearProviders();
            builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
            builder.Services.AddInfrastructure(builder.Configuration);

            await using var app = builder.Build();
            await using var scope = app.Services.CreateAsyncScope();

            if (args[1] == "migrate")
            {
                var applied = await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>()
                    .MigrateAsync(CancellationToken.None);
                Console.WriteLine(applied == 0
                    ? "Database already up to date."
                    : $"Applied {applied} migration(s).");
            }
            else
            {
                var result = await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>()
                    .SeedAsync(CancellationToken.None);
                Console.WriteLine(result.Created.Count == 0
                    ? $"Nothing to seed: {result.AlreadyPresent} of {DatabaseSeeder.PoolSize} tenants already present."
                    : $"Created {result.Created.Count} tenant(s): {string.Join(", ", result.Created)}.");
            }

            return 0;
        }
        catch (Exception exception)
        {
            // Type and message only: no stack trace, and never the connection string.
            await Console.Error.WriteLineAsync($"Database command failed: {exception.GetType().Name}: {exception.Message}");
            return 1;
        }
    }
}
