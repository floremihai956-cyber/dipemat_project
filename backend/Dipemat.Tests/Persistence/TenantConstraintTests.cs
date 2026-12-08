using Dipemat.Domain.Tenants;
using Dipemat.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Dipemat.Tests.Persistence;

public class TenantConstraintTests(PostgresFixture postgres)
{
    private const string UniqueViolation = "23505";
    private const string CheckViolation = "23514";
    private const string ValueTooLong = "22001";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Insert(string code, string key, string status = "Draft") =>
        $"""insert into "Tenants" ("Id","Code","TenantKey","Status") values (gen_random_uuid(),'{code}','{key}','{status}')""";

    [Fact]
    public async Task A_duplicate_code_is_rejected_and_adds_no_row()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var context = DatabaseExtensions.NewContext(connectionString);
        context.Tenants.Add(Tenant.Create("TN-01", TenantStatus.Draft));
        await context.SaveChangesAsync(Token);

        await using var second = DatabaseExtensions.NewContext(connectionString);
        second.Tenants.Add(Tenant.Create("TN-01", TenantStatus.Draft));
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync(Token));

        Assert.Equal(UniqueViolation, DatabaseExtensions.SqlStateOf(failure));
        Assert.Equal(1, await context.Tenants.CountAsync(Token));
    }

    [Fact]
    public async Task A_duplicate_key_is_rejected_and_adds_no_row()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await DatabaseExtensions.ExecuteAsync(connectionString, Insert("TN-01", "same-key"));

        var failure = await Assert.ThrowsAnyAsync<Exception>(
            () => DatabaseExtensions.ExecuteAsync(connectionString, Insert("TN-02", "same-key")));

        Assert.Equal(UniqueViolation, DatabaseExtensions.SqlStateOf(failure));
        Assert.Equal(1L, await DatabaseExtensions.ScalarAsync<long>(connectionString, """select count(*) from "Tenants" """));
    }

    [Theory]
    [InlineData("TN-1")]
    [InlineData("tn-01")]
    [InlineData("XX-01")]
    [InlineData("TN-0A")]
    [InlineData("TN-")]
    public async Task A_malformed_code_is_rejected(string code)
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        var failure = await Assert.ThrowsAnyAsync<Exception>(
            () => DatabaseExtensions.ExecuteAsync(connectionString, Insert(code, "key-" + code)));

        Assert.Equal(CheckViolation, DatabaseExtensions.SqlStateOf(failure));
    }

    [Fact]
    public async Task Codes_with_more_than_two_digits_are_accepted()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();

        await DatabaseExtensions.ExecuteAsync(connectionString, Insert("TN-100", "key-100"));

        Assert.Equal(1L, await DatabaseExtensions.ScalarAsync<long>(connectionString, """select count(*) from "Tenants" """));
    }

    [Fact]
    public async Task The_status_is_stored_as_text()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var context = DatabaseExtensions.NewContext(connectionString);
        context.Tenants.Add(Tenant.Create("TN-01", TenantStatus.Available));
        await context.SaveChangesAsync(Token);

        var stored = await DatabaseExtensions.ScalarAsync<string>(connectionString, """select "Status" from "Tenants" """);

        Assert.Equal("Available", stored);
    }

    [Fact]
    public async Task Every_status_round_trips()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var statuses = Enum.GetValues<TenantStatus>();
        await using (var context = DatabaseExtensions.NewContext(connectionString))
        {
            context.Tenants.AddRange(statuses.Select((status, i) => Tenant.Create($"TN-{i + 1:00}", status)));
            await context.SaveChangesAsync(Token);
        }

        await using var read = DatabaseExtensions.NewContext(connectionString);
        var loaded = (await read.Tenants.OrderBy(t => t.Code).ToListAsync(Token)).Select(t => t.Status);

        Assert.Equal(statuses, loaded);
    }

    [Fact]
    public async Task A_status_outside_the_list_is_rejected_by_the_database()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await DatabaseExtensions.ExecuteAsync(connectionString, Insert("TN-01", "key-1"));

        var failure = await Assert.ThrowsAnyAsync<Exception>(() => DatabaseExtensions.ExecuteAsync(
            connectionString, """update "Tenants" set "Status" = 'Expired'"""));

        Assert.Equal(CheckViolation, DatabaseExtensions.SqlStateOf(failure));
    }

    [Fact]
    public async Task A_name_longer_than_150_characters_is_rejected()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await DatabaseExtensions.ExecuteAsync(connectionString, Insert("TN-01", "key-1"));

        var failure = await Assert.ThrowsAnyAsync<Exception>(() => DatabaseExtensions.ExecuteAsync(
            connectionString, $"""update "Tenants" set "Name" = '{new string('a', 151)}'"""));

        Assert.Equal(ValueTooLong, DatabaseExtensions.SqlStateOf(failure));
    }

    [Fact]
    public async Task A_new_tenant_has_empty_optional_fields_and_times_come_back_in_UTC()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        var reservedUntil = new DateTimeOffset(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
        await using (var context = DatabaseExtensions.NewContext(connectionString))
        {
            context.Tenants.Add(Tenant.Create("TN-01", TenantStatus.Draft));
            var reserved = Tenant.Create("TN-02", TenantStatus.Reserved);
            reserved.ReservedUntil = reservedUntil;
            context.Tenants.Add(reserved);
            await context.SaveChangesAsync(Token);
        }

        await using var read = DatabaseExtensions.NewContext(connectionString);
        var first = await read.Tenants.SingleAsync(t => t.Code == "TN-01", Token);
        var second = await read.Tenants.SingleAsync(t => t.Code == "TN-02", Token);

        Assert.Null(first.Name);
        Assert.Null(first.OwnerUserId);
        Assert.Null(first.ReservedUntil);
        Assert.Null(first.AssignedAt);
        Assert.Null(first.ActivatedAt);
        Assert.Equal(reservedUntil, second.ReservedUntil);
        Assert.Equal(TimeSpan.Zero, second.ReservedUntil!.Value.Offset);
        Assert.Equal(
            "2026-12-01 10:30:00",
            await DatabaseExtensions.ScalarAsync<string>(
                connectionString,
                """select to_char("ReservedUntil" at time zone 'UTC', 'YYYY-MM-DD HH24:MI:SS') from "Tenants" where "Code" = 'TN-02'"""));
    }

    [Fact]
    public async Task A_stale_second_save_fails_and_the_first_change_stays()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using (var seed = DatabaseExtensions.NewContext(connectionString))
        {
            seed.Tenants.Add(Tenant.Create("TN-01", TenantStatus.Available));
            await seed.SaveChangesAsync(Token);
        }

        await using var first = DatabaseExtensions.NewContext(connectionString);
        await using var second = DatabaseExtensions.NewContext(connectionString);
        var fromFirst = await first.Tenants.SingleAsync(Token);
        var fromSecond = await second.Tenants.SingleAsync(Token);

        fromFirst.Name = "Studio One";
        await first.SaveChangesAsync(Token);
        fromSecond.Name = "Studio Two";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(Token));

        Assert.Equal(
            "Studio One",
            await DatabaseExtensions.ScalarAsync<string>(connectionString, """select "Name" from "Tenants" """));
    }

    [Fact]
    public async Task A_tenant_beyond_TN_10_is_accepted_without_any_schema_change()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var context = DatabaseExtensions.NewContext(connectionString);

        context.Tenants.Add(Tenant.Create("TN-11", TenantStatus.Draft));
        await context.SaveChangesAsync(Token);

        Assert.Equal(1, await context.Tenants.CountAsync(Token));
    }
}
