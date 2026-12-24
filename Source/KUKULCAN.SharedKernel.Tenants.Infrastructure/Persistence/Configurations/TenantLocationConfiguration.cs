using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantLocationConfiguration : IEntityTypeConfiguration<TenantLocation>
{
    public void Configure(EntityTypeBuilder<TenantLocation> builder)
    {
        builder.ToTable("TenantLocations");
        builder.HasKey(location => location.TenantLocationId);
        builder.Property(location => location.TenantLocationId).ValueGeneratedNever();
        builder.Property(location => location.TenantId).IsRequired();
        builder.Property(location => location.Version).IsConcurrencyToken().IsRequired();
        builder.HasAlternateKey(location => new { location.TenantLocationId, location.TenantId });
        builder.HasOne<Tenant>().WithMany()
            .HasForeignKey(location => location.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(location => location.Versions).WithOne()
            .HasForeignKey(version => new { version.TenantLocationId, version.TenantId })
            .HasPrincipalKey(location => new { location.TenantLocationId, location.TenantId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(location => location.Versions)
            .HasField("_versions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
