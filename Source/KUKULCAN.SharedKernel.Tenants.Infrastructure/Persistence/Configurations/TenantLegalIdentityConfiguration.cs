using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantLegalIdentityConfiguration : IEntityTypeConfiguration<TenantLegalIdentity>
{
    public void Configure(EntityTypeBuilder<TenantLegalIdentity> builder)
    {
        builder.ToTable("TenantLegalIdentities");
        builder.HasKey(identity => identity.TenantLegalIdentityId);
        builder.Property(identity => identity.TenantLegalIdentityId).ValueGeneratedNever();
        builder.Property(identity => identity.TenantId).IsRequired();
        builder.Property(identity => identity.JurisdictionCode).HasMaxLength(64).IsRequired();
        builder.Property(identity => identity.IdentifierType).HasMaxLength(64).IsRequired();
        builder.Property(identity => identity.Version).IsConcurrencyToken().IsRequired();
        builder.HasAlternateKey(identity => new
            { identity.TenantLegalIdentityId, identity.JurisdictionCode, identity.IdentifierType });
        builder.HasIndex(identity => new { identity.TenantId, identity.JurisdictionCode, identity.IdentifierType })
            .HasDatabaseName("IX_TenantLegalIdentities_Tenant_Jurisdiction_Type");
        builder.HasOne<Tenant>().WithMany()
            .HasForeignKey(identity => identity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(identity => identity.Versions).WithOne()
            .HasForeignKey(version => new
                { version.TenantLegalIdentityId, version.JurisdictionCode, version.IdentifierType })
            .HasPrincipalKey(identity => new
                { identity.TenantLegalIdentityId, identity.JurisdictionCode, identity.IdentifierType })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(identity => identity.Versions)
            .HasField("_versions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
