using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class DeploymentConfiguration : IEntityTypeConfiguration<Deployment>
{
    public void Configure(EntityTypeBuilder<Deployment> builder)
    {
        builder.ToTable("Deployments");
        builder.HasKey(deployment => deployment.DeploymentId);
        builder.Property(deployment => deployment.DeploymentId).ValueGeneratedNever();
        builder.Property(deployment => deployment.ProductId).IsRequired();
        builder.Property(deployment => deployment.DeploymentCode)
            .HasConversion(new ValueConverter<DeploymentCode, string>(code => code.Value, value => DeploymentCode.Create(value)))
            .HasMaxLength(64).IsRequired();
        builder.Property(deployment => deployment.DeploymentType).HasConversion<string>().IsRequired();
        builder.Property(deployment => deployment.State).HasConversion<string>().IsRequired();
        builder.Property(deployment => deployment.Version).IsConcurrencyToken().IsRequired();
        builder.HasAlternateKey(deployment => new { deployment.DeploymentId, deployment.ProductId });
        builder.HasOne<Product>().WithMany().HasForeignKey(deployment => deployment.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(deployment => new { deployment.ProductId, deployment.DeploymentCode })
            .IsUnique().HasDatabaseName("UX_Deployments_ProductId_DeploymentCode");
        builder.HasIndex(deployment => new { deployment.ProductId, deployment.State })
            .HasDatabaseName("IX_Deployments_ProductId_State");
    }
}
