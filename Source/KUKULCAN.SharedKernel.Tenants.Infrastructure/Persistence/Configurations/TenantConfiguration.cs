using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(tenant => tenant.TenantId);
        builder.Property(tenant => tenant.TenantId).ValueGeneratedNever();
        builder.Property(tenant => tenant.Profile).IsRequired();
        builder.Property(tenant => tenant.CreatedAtUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)))
            .IsRequired();
        builder.Property(tenant => tenant.Version).IsConcurrencyToken().IsRequired();
        builder.HasAlternateKey(tenant => new { tenant.TenantId, tenant.Profile });
        builder.HasOne(tenant => tenant.SaaSLifecycle).WithOne()
            .HasForeignKey<SaaSTenantLifecycle>(lifecycle => new { lifecycle.TenantId, lifecycle.Profile })
            .HasPrincipalKey<Tenant>(tenant => new { tenant.TenantId, tenant.Profile })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(tenant => new { tenant.Profile, tenant.CreatedAtUtc })
            .HasDatabaseName("IX_Tenants_Profile_CreatedAtUtc");
    }
}
