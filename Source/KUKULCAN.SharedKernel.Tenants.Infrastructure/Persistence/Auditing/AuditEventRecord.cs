using KUKULCAN.SharedKernel.Database.Abstractions;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;

/// <summary>Persisted immutable audit-event snapshot.</summary>
public sealed class AuditEventRecord : IImmutable
{
    /// <summary>Gets the permanent audit-event identifier.</summary>
    public Guid AuditEventId { get; private set; }
    /// <summary>Gets the aggregate type.</summary>
    public string AggregateType { get; private set; } = string.Empty;
    /// <summary>Gets the aggregate identifier.</summary>
    public Guid AggregateId { get; private set; }
    /// <summary>Gets the sequence number within the aggregate audit stream.</summary>
    public long SequenceNumber { get; private set; }
    /// <summary>Gets the event type.</summary>
    public string EventType { get; private set; } = string.Empty;
    /// <summary>Gets the UTC instant when the event was recorded.</summary>
    public DateTimeOffset OccurredAtUtc { get; private set; }
    /// <summary>Gets the actor type snapshot.</summary>
    public string ActorType { get; private set; } = string.Empty;
    /// <summary>Gets the actor identifier snapshot.</summary>
    public string ActorId { get; private set; } = string.Empty;
    /// <summary>Gets the actor source snapshot.</summary>
    public string ActorSource { get; private set; } = string.Empty;
    /// <summary>Gets the optional actor display reference snapshot.</summary>
    public string? DisplayReference { get; private set; }
    /// <summary>Gets the reason supplied for the audited operation.</summary>
    public string Reason { get; private set; } = string.Empty;
    /// <summary>Gets the normalized JSON representation of previous aggregate values.</summary>
    public string PreviousValues { get; private set; } = string.Empty;
    /// <summary>Gets the normalized JSON representation of new aggregate values.</summary>
    public string NewValues { get; private set; } = string.Empty;

    private AuditEventRecord() { }

    internal AuditEventRecord(Guid auditEventId, string aggregateType, Guid aggregateId, long sequenceNumber,
        string eventType, DateTimeOffset occurredAtUtc, string actorType, string actorId, string actorSource,
        string? displayReference, string reason, string previousValues, string newValues)
    {
        AuditEventId = auditEventId;
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        SequenceNumber = sequenceNumber;
        EventType = eventType;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
        ActorType = actorType;
        ActorId = actorId;
        ActorSource = actorSource;
        DisplayReference = displayReference;
        Reason = reason;
        PreviousValues = previousValues;
        NewValues = newValues;
    }
}
