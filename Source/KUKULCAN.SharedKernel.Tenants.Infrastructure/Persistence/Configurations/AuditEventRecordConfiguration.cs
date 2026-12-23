using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class AuditEventRecordConfiguration : IEntityTypeConfiguration<AuditEventRecord>
{
    public void Configure(EntityTypeBuilder<AuditEventRecord> builder)
    {
        builder.ToTable("AuditEvents");
        builder.HasKey(item => item.AuditEventId);
        builder.Property(item => item.AuditEventId).ValueGeneratedNever();
        builder.Property(item => item.AggregateType).HasMaxLength(128).IsRequired();
        builder.Property(item => item.AggregateId).IsRequired();
        builder.Property(item => item.SequenceNumber).IsRequired();
        builder.Property(item => item.EventType).HasMaxLength(128).IsRequired();
        builder.Property(item => item.OccurredAtUtc)
            .HasConversion(value => value.UtcDateTime,
                value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).IsRequired();
        builder.Property(item => item.ActorType).HasMaxLength(32).IsRequired();
        builder.Property(item => item.ActorId).HasMaxLength(256).IsRequired();
        builder.Property(item => item.ActorSource).HasMaxLength(128).IsRequired();
        builder.Property(item => item.DisplayReference).HasMaxLength(256);
        builder.Property(item => item.Reason).IsRequired();
        builder.Property(item => item.PreviousValues).IsRequired();
        builder.Property(item => item.NewValues).IsRequired();
        builder.HasIndex(item => new { item.AggregateType, item.AggregateId, item.SequenceNumber })
            .IsUnique().HasDatabaseName("UX_AuditEvents_Aggregate_Sequence");
    }
}
