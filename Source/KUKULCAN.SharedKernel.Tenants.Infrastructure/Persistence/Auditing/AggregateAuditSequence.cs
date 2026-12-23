namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;

/// <summary>Mutable concurrency-controlled allocator for one aggregate's append-only audit sequence.</summary>
public sealed class AggregateAuditSequence
{
    /// <summary>Gets the aggregate type.</summary>
    public string AggregateType { get; private set; } = string.Empty;
    /// <summary>Gets the aggregate identifier.</summary>
    public Guid AggregateId { get; private set; }
    /// <summary>Gets the last allocated sequence number.</summary>
    public long CurrentSequence { get; private set; }
    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }

    private AggregateAuditSequence() { }

    internal AggregateAuditSequence(string aggregateType, Guid aggregateId)
    {
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        CurrentSequence = 0;
        Version = 1;
    }

    internal long AllocateNext()
    {
        CurrentSequence = checked(CurrentSequence + 1);
        Version = checked(Version + 1);
        return CurrentSequence;
    }
}
