using Dipemat.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dipemat.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        var statuses = string.Join(", ", Enum.GetNames<TenantStatus>().Select(name => $"'{name}'"));

        builder.ToTable("Tenants", table =>
        {
            table.HasCheckConstraint("CK_Tenants_Code_Format", "\"Code\" ~ '^TN-[0-9]{2,}$'");
            table.HasCheckConstraint("CK_Tenants_Status_Known", $"\"Status\" IN ({statuses})");
        });

        builder.HasKey(tenant => tenant.Id);
        builder.Property(tenant => tenant.Id).ValueGeneratedNever();

        builder.Property(tenant => tenant.Code).HasMaxLength(Tenant.CodeMaxLength).IsRequired();
        builder.HasIndex(tenant => tenant.Code).IsUnique();

        builder.Property(tenant => tenant.TenantKey).HasMaxLength(Tenant.KeyMaxLength).IsRequired();
        builder.HasIndex(tenant => tenant.TenantKey).IsUnique();

        builder.Property(tenant => tenant.Name).HasMaxLength(Tenant.NameMaxLength);

        // Text, not a PostgreSQL enum: readable in plain SQL and simple to migrate.
        builder.Property(tenant => tenant.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        // No foreign key yet: the user table comes with Identity.
        builder.Property(tenant => tenant.OwnerUserId);

        builder.Property(tenant => tenant.ReservedUntil);
        builder.Property(tenant => tenant.AssignedAt);
        builder.Property(tenant => tenant.ActivatedAt);

        // xmin: changes on every update, so a stale save is detected without an extra column.
        builder.Property(tenant => tenant.Version).IsRowVersion();
    }
}
