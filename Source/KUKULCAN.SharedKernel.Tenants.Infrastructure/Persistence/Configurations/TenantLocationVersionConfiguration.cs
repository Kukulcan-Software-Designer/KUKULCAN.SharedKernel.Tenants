using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantLocationVersionConfiguration : IEntityTypeConfiguration<TenantLocationVersion>
{
    public void Configure(EntityTypeBuilder<TenantLocationVersion> builder)
    {
        builder.ToTable("TenantLocationVersions", table =>
        {
            table.HasCheckConstraint("CK_TenantLocationVersions_VersionNumber", "VersionNumber > 0");
            table.HasCheckConstraint("CK_TenantLocationVersions_Validity",
                "ValidUntilUtc IS NULL OR ValidUntilUtc > ValidFromUtc");
        });
        builder.HasKey(version => version.TenantLocationVersionId);
        builder.Property(version => version.TenantLocationVersionId).ValueGeneratedNever();
        builder.HasAlternateKey(version => new { version.TenantLocationVersionId, version.TenantId });
        builder.Property(version => version.TenantLocationId).IsRequired();
        builder.Property(version => version.TenantId).IsRequired();
        builder.Property(version => version.VersionNumber).IsRequired();
        builder.Property(version => version.IsMain).IsRequired();
        builder.Property(version => version.TimeZoneId).IsRequired();
        builder.Property(version => version.TerritorialCalendarVersionId);
        builder.OwnsOne(version => version.Address, address =>
        {
            address.Property(item => item.CountryCode).HasMaxLength(2)
                .HasColumnName("AddressCountryCode").IsRequired();
            address.Property(item => item.AdministrativeArea).HasColumnName("AddressAdministrativeArea");
            address.Property(item => item.Locality).HasColumnName("AddressLocality");
            address.Property(item => item.DependentLocality).HasColumnName("AddressDependentLocality");
            address.Property(item => item.PostalCode).HasColumnName("AddressPostalCode");
            address.Property(item => item.AddressLine1).HasColumnName("AddressLine1").IsRequired();
            address.Property(item => item.AddressLine2).HasColumnName("AddressLine2");
            address.Property(item => item.AddressLine3).HasColumnName("AddressLine3");
        });
        builder.Navigation(version => version.Address).IsRequired();
        builder.Property(version => version.ValidFromUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(version => version.ValidUntilUtc)
            .HasConversion<DateTime?>(value => value.HasValue ? value.Value.UtcDateTime : null,
                value => value.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                    : null);
        builder.Property(version => version.RecordedAtUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(version => version.SourceReference).HasMaxLength(512).IsRequired();
        builder.Property(version => version.EvidenceReference).HasMaxLength(256);
        builder.Property(version => version.CurrentVersionTenantLocationId);
        builder.Property(version => version.CurrentMainTenantId);
        builder.Ignore(version => version.IsCurrent);
        builder.Ignore(version => version.Purposes);

        builder.OwnsOne(version => version.Actor, actor =>
        {
            actor.Property(item => item.ActorType).HasConversion<string>()
                .HasMaxLength(32).HasColumnName("ActorType").IsRequired();
            actor.Property(item => item.ActorId).HasMaxLength(256).HasColumnName("ActorId").IsRequired();
            actor.Property(item => item.ActorSource).HasMaxLength(128).HasColumnName("ActorSource").IsRequired();
            actor.Property(item => item.DisplayReference).HasMaxLength(256)
                .HasColumnName("ActorDisplayReference");
        });

        builder.HasMany(version => version.PurposeAssociations).WithOne()
            .HasForeignKey(purpose => new { purpose.TenantLocationVersionId, purpose.TenantId })
            .HasPrincipalKey(version => new { version.TenantLocationVersionId, version.TenantId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(version => version.PurposeAssociations)
            .HasField("_purposeAssociations")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(version => new { version.TenantLocationId, version.VersionNumber })
            .IsUnique().HasDatabaseName("UX_TenantLocationVersions_Location_Version");
        builder.HasIndex(version => version.CurrentVersionTenantLocationId)
            .IsUnique().HasDatabaseName("UX_TenantLocationVersions_Location_Current");
        builder.HasIndex(version => version.CurrentMainTenantId)
            .IsUnique().HasDatabaseName("UX_TenantLocationVersions_Tenant_CurrentMain");
    }
}
