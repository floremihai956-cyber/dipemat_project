using Microsoft.EntityFrameworkCore;

namespace Dipemat.Infrastructure.Persistence;

public sealed class DatabaseMigrator(AppDbContext database)
{
    /// <summary>Brings the database to the current schema. Does nothing when it is already there.</summary>
    /// <returns>The number of migrations applied.</returns>
    public async Task<int> MigrateAsync(CancellationToken cancellationToken)
    {
        var pending = (await database.Database.GetPendingMigrationsAsync(cancellationToken)).Count();
        await database.Database.MigrateAsync(cancellationToken);
        return pending;
    }
}
