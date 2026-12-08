using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Persistence;

/// <summary>The real Api executable, run as a process: exit codes and output are part of the contract.</summary>
public class DatabaseCommandTests(PostgresFixture postgres)
{
    private static Dictionary<string, string> Settings(string connectionString, string environment = "Production") => new()
    {
        ["Database__ConnectionString"] = connectionString,
        ["DOTNET_ENVIRONMENT"] = environment,
        ["ASPNETCORE_ENVIRONMENT"] = environment,
    };

    private static Task<(int ExitCode, string Output)> Run(string connectionString, string command, string environment = "Production") =>
        HostProcess.RunToExitAsync("Dipemat.Api", Settings(connectionString, environment), "db", command);

    private static Task<long> Count(string connectionString, string sql) =>
        DatabaseExtensions.ScalarAsync<long>(connectionString, sql);

    [Fact]
    public async Task Migrate_creates_the_schema_in_an_empty_database_and_exits_0_without_starting_the_server()
    {
        var connectionString = await postgres.CreateDatabaseAsync();

        var (exitCode, output) = await Run(connectionString, "migrate");

        Assert.Equal(0, exitCode);
        Assert.Contains("Applied 1 migration(s).", output);
        Assert.DoesNotContain("Now listening", output);
        Assert.DoesNotContain("Application started", output);
        Assert.Equal(1L, await Count(connectionString, "select count(*) from information_schema.tables where table_name = 'Tenants'"));
    }

    [Fact]
    public async Task A_second_migrate_changes_nothing()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await Run(connectionString, "migrate");
        await Run(connectionString, "seed");
        var history = await Count(connectionString, """select count(*) from "__EFMigrationsHistory" """);

        var (exitCode, output) = await Run(connectionString, "migrate");

        Assert.Equal(0, exitCode);
        Assert.Contains("already up to date", output);
        Assert.Equal(history, await Count(connectionString, """select count(*) from "__EFMigrationsHistory" """));
        Assert.Equal(10L, await Count(connectionString, """select count(*) from "Tenants" """));
    }

    [Theory]
    [InlineData("migrate")]
    [InlineData("seed")]
    public async Task A_command_exits_non_zero_when_the_database_is_unreachable_without_printing_credentials(string command)
    {
        var (exitCode, output) = await Run(PostgresFixture.Unreachable, command);

        Assert.Equal(1, exitCode);
        Assert.Contains("Database command failed", output);
        Assert.DoesNotContain("probe-password-marker", output);
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown")]
    public async Task A_missing_or_unknown_command_is_a_usage_error(string command)
    {
        var arguments = command == "" ? new[] { "db" } : ["db", command];

        var (exitCode, output) = await HostProcess.RunToExitAsync(
            "Dipemat.Api", Settings(PostgresFixture.Unreachable), arguments);

        Assert.Equal(2, exitCode);
        Assert.Contains("Usage:", output);
    }

    [Fact]
    public async Task Seed_on_a_database_that_was_not_migrated_exits_non_zero_and_creates_nothing()
    {
        var connectionString = await postgres.CreateDatabaseAsync();

        var (exitCode, output) = await Run(connectionString, "seed");

        Assert.Equal(1, exitCode);
        Assert.Contains("Database command failed", output);
        Assert.Equal(0L, await Count(connectionString, "select count(*) from information_schema.tables where table_schema = 'public'"));
    }

    [Theory]
    [InlineData("Development", "Available")]
    [InlineData("Production", "Draft")]
    [InlineData("Staging", "Draft")]
    public async Task Seed_through_the_command_uses_the_status_of_the_environment(string environment, string status)
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var (exitCode, _) = await Run(connectionString, "seed", environment);

        Assert.Equal(0, exitCode);
        Assert.Equal(10L, await Count(connectionString, $"""select count(*) from "Tenants" where "Status" = '{status}'"""));
    }

    [Fact]
    public async Task Seed_output_and_logs_never_contain_a_tenant_key()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var (_, output) = await Run(connectionString, "seed", "Development");

        await using var context = DatabaseExtensions.NewContext(connectionString);
        var keys = context.Tenants.Select(tenant => tenant.TenantKey).ToList();
        Assert.Equal(10, keys.Count);
        Assert.Contains("Created 10 tenant(s): TN-01", output);
        Assert.All(keys, key => Assert.DoesNotContain(key, output));
    }
}
