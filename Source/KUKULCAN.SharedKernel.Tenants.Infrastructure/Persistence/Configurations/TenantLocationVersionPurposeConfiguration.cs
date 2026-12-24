using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantLocationVersionPurposeConfiguration
    : IEntityTypeConfiguration<TenantLocationVersionPurpose>
{
    public void Configure(EntityTypeBuilder<TenantLocationVersionPurpose> builder)
    {
        builder.ToTable("TenantLocationVersionPurposes", table =>
            table.HasCheckConstraint("CK_TenantLocationVersionPurposes_Purpose", "Purpose IN (1, 2, 3)"));
        builder.HasKey(purpose => new { purpose.TenantLocationVersionId, purpose.Purpose });
        builder.Property(purpose => purpose.TenantLocationVersionId).IsRequired();
        builder.Property(purpose => purpose.Purpose).HasConversion<int>().IsRequired();
        builder.Property(purpose => purpose.TenantId).IsRequired();
        builder.Property(purpose => purpose.CurrentLegalTenantId);

        builder.HasIndex(purpose => purpose.CurrentLegalTenantId)
            .IsUnique().HasDatabaseName("UX_TenantLocationVersionPurposes_Tenant_CurrentLegal");

    }
}
