using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class AggregateAuditSequenceConfiguration : IEntityTypeConfiguration<AggregateAuditSequence>
{
    public void Configure(EntityTypeBuilder<AggregateAuditSequence> builder)
    {
        builder.ToTable("AggregateAuditSequences");
        builder.HasKey(item => new { item.AggregateType, item.AggregateId });
        builder.Property(item => item.AggregateType).HasMaxLength(128).IsRequired();
        builder.Property(item => item.AggregateId).IsRequired();
        builder.Property(item => item.CurrentSequence).IsRequired();
        builder.Property(item => item.Version).IsConcurrencyToken().IsRequired();
    }
}
