namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Immutable actor identity captured at the time of an audited operation.</summary>
public sealed record AuditActorSnapshot(
    string ActorType,
    string ActorId,
    string ActorSource,
    string? DisplayReference);

/// <summary>Application-level description of an audit event; Infrastructure assigns its sequence and persists it.</summary>
public sealed record AuditEventDraft(
    string AggregateType,
    Guid AggregateId,
    string EventType,
    AuditActorSnapshot Actor,
    string Reason,
    string PreviousValues,
    string NewValues);

/// <summary>Writes an audit event in the current unit-of-work transaction.</summary>
public interface IAuditEventWriter
{
    /// <summary>Performs the persistence operation.</summary>
    /// <returns>The asynchronous operation result.</returns>
    Task WriteAsync(AuditEventDraft draft, CancellationToken cancellationToken = default);
}
