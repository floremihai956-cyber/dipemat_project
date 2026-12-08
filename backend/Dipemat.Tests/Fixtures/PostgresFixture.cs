using System.Text.RegularExpressions;
using Dipemat.Tests.Fixtures;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace Dipemat.Tests.Fixtures;

/// <summary>One real PostgreSQL container per test run. Each caller gets its own empty database.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    /// <summary>Nothing listens on port 1: stands for "database down".</summary>
    public const string Unreachable =
        "Host=127.0.0.1;Port=1;Database=nodb;Username=probe_user_marker;Password=probe-password-marker;Timeout=3";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(ComposeImage()).Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task<string> CreateDatabaseAsync()
    {
        var name = "t_" + Guid.NewGuid().ToString("N");

        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        return new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name }
            .ConnectionString;
    }

    /// <summary>Read from docker-compose.yml, so tests and local development never drift apart.</summary>
    private static string ComposeImage()
    {
        var compose = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "docker-compose.yml"));
        return Regex.Match(compose, @"image:\s*(pgvector/\S+)").Groups[1].Value;
    }
}
