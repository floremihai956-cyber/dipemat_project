using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dipemat.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF command line tools to build migrations. It never connects:
/// the migration scripts do not depend on the connection string.
/// </summary>
internal sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=dipemat_design_time_only")
            .Options);
}
