using Dipemat.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Dipemat.Infrastructure.Persistence;

/// <param name="Created">Codes inserted by this run. Never the tenant keys.</param>
/// <param name="AlreadyPresent">How many of the expected codes were already there.</param>
public sealed record SeedResult(IReadOnlyList<string> Created, int AlreadyPresent);

public sealed class DatabaseSeeder(AppDbContext database, IHostEnvironment environment)
{
    public const int PoolSize = 10;

    /// <summary>Arbitrary constant: all seeders take the same lock.</summary>
    private const long LockKey = 7_301_001_001;

    /// <summary>
    /// Inserts the tenants TN-01..TN-10 that are missing. Never updates or deletes: existing tenants,
    /// and tenants beyond TN-10, are left exactly as they are.
    /// </summary>
    public async Task<SeedResult> SeedAsync(CancellationToken cancellationToken)
    {
        // Available only while developing: elsewhere a tenant must be configured before it is offered.
        var status = environment.IsDevelopment() ? TenantStatus.Available : TenantStatus.Draft;
        var expected = Enumerable.Range(1, PoolSize).Select(number => $"TN-{number:00}").ToArray();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Concurrent runs wait here instead of colliding; the unique index stays the last guard.
        await database.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({LockKey})", cancellationToken);

        var existing = await database.Tenants
            .Where(tenant => expected.Contains(tenant.Code))
            .Select(tenant => tenant.Code)
            .ToListAsync(cancellationToken);

        var missing = expected.Except(existing).ToList();
        database.Tenants.AddRange(missing.Select(code => Tenant.Create(code, status)));

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new SeedResult(missing, existing.Count);
    }
}
