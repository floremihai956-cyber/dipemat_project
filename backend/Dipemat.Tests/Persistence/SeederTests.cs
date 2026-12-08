using Dipemat.Domain.Tenants;
using Dipemat.Infrastructure.Persistence;
using Dipemat.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Dipemat.Tests.Persistence;

public class SeederTests(PostgresFixture postgres)
{
    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Dipemat.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<SeedResult> Seed(string connectionString, string environment = "Development")
    {
        await using var context = DatabaseExtensions.NewContext(connectionString);
        return await new DatabaseSeeder(context, new FakeEnvironment(environment)).SeedAsync(Token);
    }

    private static async Task<List<Tenant>> All(string connectionString)
    {
        await using var context = DatabaseExtensions.NewContext(connectionString);
        return await context.Tenants.AsNoTracking().OrderBy(tenant => tenant.Code).ToListAsync(Token);
    }

    [Fact]
    public async Task The_first_seed_creates_exactly_TN_01_to_TN_10()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var result = await Seed(connectionString);

        Assert.Equal(10, result.Created.Count);
        Assert.Equal(
            Enumerable.Range(1, 10).Select(n => $"TN-{n:00}"),
            (await All(connectionString)).Select(tenant => tenant.Code));
    }

    [Theory]
    [InlineData("Development", TenantStatus.Available)]
    [InlineData("Production", TenantStatus.Draft)]
    [InlineData("Staging", TenantStatus.Draft)]
    [InlineData("Test", TenantStatus.Draft)]
    public async Task The_status_depends_on_the_environment(string environment, TenantStatus expected)
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        await Seed(connectionString, environment);

        Assert.All(await All(connectionString), tenant => Assert.Equal(expected, tenant.Status));
    }

    [Fact]
    public async Task Seeded_tenants_are_unassigned()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        await Seed(connectionString);

        Assert.All(await All(connectionString), tenant =>
        {
            Assert.Null(tenant.Name);
            Assert.Null(tenant.OwnerUserId);
            Assert.Null(tenant.ReservedUntil);
            Assert.Null(tenant.AssignedAt);
            Assert.Null(tenant.ActivatedAt);
        });
    }

    [Fact]
    public async Task A_second_run_keeps_a_changed_name_status_and_key()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await Seed(connectionString);
        await DatabaseExtensions.ExecuteAsync(
            connectionString,
            """update "Tenants" set "Name" = 'Studio Rossi', "Status" = 'Active', "TenantKey" = 'custom-key' where "Code" = 'TN-03'""");

        var result = await Seed(connectionString);

        Assert.Empty(result.Created);
        Assert.Equal(10, result.AlreadyPresent);
        var tenants = await All(connectionString);
        Assert.Equal(10, tenants.Count);
        var changed = tenants.Single(tenant => tenant.Code == "TN-03");
        Assert.Equal("Studio Rossi", changed.Name);
        Assert.Equal(TenantStatus.Active, changed.Status);
        Assert.Equal("custom-key", changed.TenantKey);
    }

    [Fact]
    public async Task A_development_reseed_leaves_draft_tenants_draft()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await Seed(connectionString, "Production");

        await Seed(connectionString, "Development");

        Assert.All(await All(connectionString), tenant => Assert.Equal(TenantStatus.Draft, tenant.Status));
    }

    [Fact]
    public async Task Only_the_missing_code_is_created_again()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await Seed(connectionString);
        var before = (await All(connectionString)).ToDictionary(tenant => tenant.Code);
        await DatabaseExtensions.ExecuteAsync(connectionString, """delete from "Tenants" where "Code" = 'TN-05'""");

        var result = await Seed(connectionString);

        Assert.Equal(["TN-05"], result.Created);
        var after = (await All(connectionString)).ToDictionary(tenant => tenant.Code);
        Assert.Equal(10, after.Count);
        Assert.NotEqual(before["TN-05"].TenantKey, after["TN-05"].TenantKey);
        Assert.All(
            before.Keys.Where(code => code != "TN-05"),
            code => Assert.Equal(before[code].TenantKey, after[code].TenantKey));
    }

    [Fact]
    public async Task A_tenant_beyond_TN_10_is_left_untouched()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await Seed(connectionString);
        await DatabaseExtensions.ExecuteAsync(
            connectionString,
            """insert into "Tenants" ("Id","Code","TenantKey","Status","Name") values (gen_random_uuid(),'TN-11','key-11','Retired','Old studio')""");

        await Seed(connectionString);

        var tenants = await All(connectionString);
        Assert.Equal(11, tenants.Count);
        var extra = tenants.Single(tenant => tenant.Code == "TN-11");
        Assert.Equal(("key-11", TenantStatus.Retired, "Old studio"), (extra.TenantKey, extra.Status, extra.Name));
    }

    [Fact]
    public async Task Parallel_runs_both_succeed_and_leave_exactly_ten_tenants()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => Seed(connectionString))));

        Assert.Equal(10, results.Sum(result => result.Created.Count));
        Assert.Equal(10, (await All(connectionString)).Count);
    }

    [Fact]
    public async Task Keys_are_different_in_two_separate_databases()
    {
        var first = await postgres.CreateMigratedDatabaseAsync();
        var second = await postgres.CreateMigratedDatabaseAsync();

        await Seed(first);
        await Seed(second);

        var keys = (await All(first)).Concat(await All(second)).Select(tenant => tenant.TenantKey).ToList();
        Assert.Equal(20, keys.Distinct().Count());
    }
}
