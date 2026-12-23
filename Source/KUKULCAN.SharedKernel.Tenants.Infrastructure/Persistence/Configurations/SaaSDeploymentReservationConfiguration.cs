using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class SaaSDeploymentReservationConfiguration : IEntityTypeConfiguration<SaaSDeploymentReservation>
{
    public void Configure(EntityTypeBuilder<SaaSDeploymentReservation> builder)
    {
        builder.ToTable("SaaSDeploymentReservations");
        builder.HasKey(reservation => reservation.ProductId);
        builder.Property(reservation => reservation.ProductId).ValueGeneratedNever();
        builder.Property(reservation => reservation.DeploymentId).IsRequired();
        builder.HasIndex(reservation => reservation.DeploymentId).IsUnique()
            .HasDatabaseName("UX_SaaSDeploymentReservations_DeploymentId");
        builder.HasOne<KUKULCAN.SharedKernel.Tenants.Domain.Entities.Product>().WithMany()
            .HasForeignKey(reservation => reservation.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<KUKULCAN.SharedKernel.Tenants.Domain.Entities.Deployment>().WithOne()
            .HasForeignKey<SaaSDeploymentReservation>(reservation => new { reservation.DeploymentId, reservation.ProductId })
            .HasPrincipalKey<KUKULCAN.SharedKernel.Tenants.Domain.Entities.Deployment>(deployment => new { deployment.DeploymentId, deployment.ProductId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
