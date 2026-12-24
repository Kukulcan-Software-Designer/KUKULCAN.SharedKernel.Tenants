using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class SaaSTenantLifecycleConfiguration : IEntityTypeConfiguration<SaaSTenantLifecycle>
{
    public void Configure(EntityTypeBuilder<SaaSTenantLifecycle> builder)
    {
        builder.ToTable("SaaSTenantLifecycle", table =>
            table.HasCheckConstraint("CK_SaaSTenantLifecycle_Profile_SaaS", "Profile = 1"));
        builder.HasKey(lifecycle => lifecycle.TenantId);
        builder.Property(lifecycle => lifecycle.TenantId).ValueGeneratedNever();
        builder.Property(lifecycle => lifecycle.Profile).IsRequired();
        builder.Property(lifecycle => lifecycle.State).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(lifecycle => lifecycle.LatestSuspensionId);
        builder.Property(lifecycle => lifecycle.Version).IsConcurrencyToken().IsRequired();
        builder.HasIndex(lifecycle => lifecycle.State).HasDatabaseName("IX_SaaSTenantLifecycle_State");
        builder.HasOne(lifecycle => lifecycle.LatestSuspension).WithMany()
            .HasForeignKey(lifecycle => new { lifecycle.TenantId, lifecycle.LatestSuspensionId })
            .HasPrincipalKey(suspension => new { suspension.TenantId, suspension.SuspensionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
