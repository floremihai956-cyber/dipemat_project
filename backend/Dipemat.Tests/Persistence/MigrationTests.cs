using Dipemat.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Dipemat.Tests.Persistence;

public class MigrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task The_initial_migration_applies_to_an_empty_database_and_creates_the_tenant_table()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var context = DatabaseExtensions.NewContext(connectionString);
        var token = TestContext.Current.CancellationToken;

        Assert.NotEmpty(await context.Database.GetPendingMigrationsAsync(token));
        await context.Database.MigrateAsync(token);

        Assert.Empty(await context.Database.GetPendingMigrationsAsync(token));
        Assert.Equal(
            1L,
            await DatabaseExtensions.ScalarAsync<long>(
                connectionString,
                "select count(*) from information_schema.tables where table_name = 'Tenants'"));
    }

    [Fact]
    public async Task The_model_has_no_change_that_lacks_a_migration()
    {
        await using var context = DatabaseExtensions.NewContext(await postgres.CreateDatabaseAsync());

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Version_is_the_xmin_system_column_and_not_a_stored_column()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var listedColumns = await DatabaseExtensions.ScalarAsync<long>(
            connectionString,
            "select count(*) from information_schema.columns where table_name = 'Tenants' and column_name = 'xmin'");

        Assert.Equal(0L, listedColumns);
    }
}
