using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantLegalIdentityVersionConfiguration : IEntityTypeConfiguration<TenantLegalIdentityVersion>
{
    public void Configure(EntityTypeBuilder<TenantLegalIdentityVersion> builder)
    {
        builder.ToTable("TenantLegalIdentityVersions", table =>
        {
            table.HasCheckConstraint("CK_TenantLegalIdentityVersions_VersionNumber", "VersionNumber > 0");
            table.HasCheckConstraint("CK_TenantLegalIdentityVersions_Validity", "ValidUntilUtc IS NULL OR ValidUntilUtc > ValidFromUtc");
        });
        builder.HasKey(version => version.TenantLegalIdentityVersionId);
        builder.Property(version => version.TenantLegalIdentityVersionId).ValueGeneratedNever();
        builder.Property(version => version.TenantLegalIdentityId).IsRequired();
        builder.Property(version => version.VersionNumber).IsRequired();
        builder.Property(version => version.JurisdictionCode).HasMaxLength(64).IsRequired();
        builder.Property(version => version.IdentifierType).HasMaxLength(64).IsRequired();
        builder.Property(version => version.OriginalIdentifier).HasMaxLength(512).IsRequired();
        builder.Property(version => version.NormalizedIdentifier).HasMaxLength(512).IsRequired();
        builder.Property(version => version.CurrentVersionIdentityId);
        builder.Property(version => version.CurrentNormalizedIdentifier).HasMaxLength(512);
        builder.Property(version => version.ValidFromUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(version => version.ValidUntilUtc)
            .HasConversion<DateTime?>(value => value.HasValue ? value.Value.UtcDateTime : null,
                value => value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) : null);
        builder.Property(version => version.RecordedAtUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(version => version.SourceReference).HasMaxLength(512).IsRequired();
        builder.Property(version => version.EvidenceReference).HasMaxLength(256);
        builder.Ignore(version => version.IsCurrent);

        builder.OwnsOne(version => version.Actor, actor =>
        {
            actor.Property(item => item.ActorType).HasConversion<string>()
                .HasMaxLength(32).HasColumnName("ActorType").IsRequired();
            actor.Property(item => item.ActorId).HasMaxLength(256).HasColumnName("ActorId").IsRequired();
            actor.Property(item => item.ActorSource).HasMaxLength(128).HasColumnName("ActorSource").IsRequired();
            actor.Property(item => item.DisplayReference).HasMaxLength(256).HasColumnName("ActorDisplayReference");
        });

        builder.HasIndex(version => new { version.TenantLegalIdentityId, version.VersionNumber })
            .IsUnique().HasDatabaseName("UX_TenantLegalIdentityVersions_Identity_Version");
        builder.HasIndex(version => new
            { version.JurisdictionCode, version.IdentifierType, version.CurrentNormalizedIdentifier })
            .IsUnique().HasDatabaseName("UX_TenantLegalIdentityVersions_CurrentIdentifier");
        builder.HasIndex(version => version.CurrentVersionIdentityId)
            .IsUnique().HasDatabaseName("UX_TenantLegalIdentityVersions_Identity_Current");
    }
}
