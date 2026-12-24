using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantSuspensionConfiguration : IEntityTypeConfiguration<TenantSuspension>
{
    public void Configure(EntityTypeBuilder<TenantSuspension> builder)
    {
        builder.ToTable("TenantSuspensions");
        builder.HasKey(item => item.SuspensionId);
        builder.Property(item => item.SuspensionId).ValueGeneratedNever();
        builder.Property(item => item.TenantId).IsRequired();
        builder.Property(item => item.Cause).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.CauseDescription).HasMaxLength(1024).IsRequired();
        builder.Property(item => item.Origin).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.IncidentId).HasMaxLength(256);
        builder.Property(item => item.SuspendedAtUtc).HasConversion(
            value => value.UtcDateTime,
            value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.HasAlternateKey(item => new { item.TenantId, item.SuspensionId });
        builder.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(item => item.SuspendedBy, actor =>
        {
            actor.Property(value => value.ActorType).HasConversion<string>().HasMaxLength(32).IsRequired();
            actor.Property(value => value.ActorId).HasMaxLength(256).IsRequired();
            actor.Property(value => value.ActorSource).HasMaxLength(128).IsRequired();
            actor.Property(value => value.DisplayReference).HasMaxLength(256);
        });
        builder.OwnsMany(item => item.Evidence, evidence =>
        {
            evidence.ToTable("TenantSuspensionEvidence");
            evidence.WithOwner().HasForeignKey("SuspensionId");
            evidence.HasKey(value => value.EvidenceId);
            evidence.Property(value => value.EvidenceId).ValueGeneratedNever();
            evidence.Property(value => value.Type).HasConversion<string>().HasMaxLength(48).IsRequired();
            evidence.Property(value => value.Reference).HasMaxLength(512).IsRequired();
            evidence.Property(value => value.Description).HasMaxLength(1024).IsRequired();
            evidence.Property(value => value.RecordedAtUtc).HasConversion(
                value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
            evidence.OwnsOne(value => value.RecordedBy, actor =>
            {
                actor.Property(item => item.ActorType).HasConversion<string>().HasMaxLength(32).IsRequired();
                actor.Property(item => item.ActorId).HasMaxLength(256).IsRequired();
                actor.Property(item => item.ActorSource).HasMaxLength(128).IsRequired();
                actor.Property(item => item.DisplayReference).HasMaxLength(256);
            });
        });
        builder.Navigation(item => item.Evidence).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
