using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class TenantReactivationRequestConfiguration : IEntityTypeConfiguration<TenantReactivationRequest>
{
    public void Configure(EntityTypeBuilder<TenantReactivationRequest> builder)
    {
        builder.ToTable("TenantReactivationRequests");
        builder.HasKey(item => item.RequestId);
        builder.Property(item => item.RequestId).ValueGeneratedNever();
        builder.Property(item => item.TenantId).IsRequired();
        builder.Property(item => item.SuspensionId).IsRequired();
        builder.Property(item => item.OpenTenantId);
        builder.Property(item => item.Reason).HasMaxLength(2048).IsRequired();
        builder.Property(item => item.SubmittedAtUtc).HasConversion(
            value => value.UtcDateTime,
            value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(item => item.State).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(item => item.ReviewReason).HasMaxLength(2048);
        builder.Property(item => item.ReviewDecision).HasConversion<string>().HasMaxLength(32);
        builder.Property(item => item.ReviewedAtUtc).HasConversion(
            value => value.HasValue ? value.Value.UtcDateTime : (DateTime?)null,
            value => value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) : null);
        builder.Property(item => item.AuthorizationReason).HasMaxLength(2048);
        builder.Property(item => item.AuthorizedAtUtc).HasConversion(
            value => value.HasValue ? value.Value.UtcDateTime : (DateTime?)null,
            value => value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) : null);
        builder.Property(item => item.ExecutedAtUtc).HasConversion(
            value => value.HasValue ? value.Value.UtcDateTime : (DateTime?)null,
            value => value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) : null);
        builder.Property(item => item.ExecutionAttemptedAtUtc).HasConversion(
            value => value.HasValue ? value.Value.UtcDateTime : (DateTime?)null,
            value => value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)) : null);
        builder.Property(item => item.Version).IsConcurrencyToken().IsRequired();

        builder.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TenantSuspension>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.SuspensionId })
            .HasPrincipalKey(item => new { item.TenantId, item.SuspensionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => item.OpenTenantId).IsUnique()
            .HasDatabaseName("UX_TenantReactivationRequests_OpenTenant");

        ConfigureActor(builder.OwnsOne(item => item.Requester));
        ConfigureActor(builder.OwnsOne(item => item.Reviewer));
        ConfigureActor(builder.OwnsOne(item => item.Authorizer));
        ConfigureActor(builder.OwnsOne(item => item.Executor));

        builder.OwnsOne(item => item.ExecutionBlockers, blockers =>
        {
            blockers.Property(value => value.HasPendingCriticalIncident).IsRequired();
            blockers.Property(value => value.HasLegalOrAdministrativeBlocker).IsRequired();
            blockers.Property(value => value.HasOutstandingIsolationOrSecurityVerification).IsRequired();
            blockers.Property(value => value.HasUnresolvedSuspensionCause).IsRequired();
            blockers.Property(value => value.HasInvalidOrInsufficientEvidence).IsRequired();
        });

        builder.OwnsMany(item => item.Evidence, evidence =>
        {
            evidence.ToTable("TenantReactivationEvidence");
            evidence.WithOwner().HasForeignKey("RequestId");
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

    private static void ConfigureActor(OwnedNavigationBuilder<TenantReactivationRequest, ActorReference> actor)
    {
        actor.Property(value => value.ActorType).HasConversion<string>().HasMaxLength(32).IsRequired();
        actor.Property(value => value.ActorId).HasMaxLength(256).IsRequired();
        actor.Property(value => value.ActorSource).HasMaxLength(128).IsRequired();
        actor.Property(value => value.DisplayReference).HasMaxLength(256);
    }
}
