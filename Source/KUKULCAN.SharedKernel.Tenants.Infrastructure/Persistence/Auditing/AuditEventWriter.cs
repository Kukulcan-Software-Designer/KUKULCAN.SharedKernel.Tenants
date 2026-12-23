using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;

/// <summary>Persists immutable audit snapshots and allocates their per-aggregate sequence numbers.</summary>
public sealed class AuditEventWriter(TenantsDbContext context, IClock clock) : IAuditEventWriter
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task WriteAsync(AuditEventDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.AggregateType);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.EventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.PreviousValues);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.NewValues);
        ArgumentNullException.ThrowIfNull(draft.Actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Actor.ActorType);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Actor.ActorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Actor.ActorSource);
        if (draft.AggregateId == Guid.Empty)
            throw new ArgumentException("AggregateId cannot be empty.", nameof(draft));

        AggregateAuditSequence? allocator = await _context.AggregateAuditSequences.FindAsync(
            [draft.AggregateType, draft.AggregateId], cancellationToken).ConfigureAwait(false);
        if (allocator is null)
        {
            allocator = new AggregateAuditSequence(draft.AggregateType, draft.AggregateId);
            _context.AggregateAuditSequences.Add(allocator);
        }

        long sequenceNumber = allocator.AllocateNext();
        _context.AuditEvents.Add(new AuditEventRecord(
            Guid.NewGuid(), draft.AggregateType, draft.AggregateId, sequenceNumber,
            draft.EventType, _clock.UtcNow, draft.Actor.ActorType, draft.Actor.ActorId,
            draft.Actor.ActorSource, draft.Actor.DisplayReference, draft.Reason,
            draft.PreviousValues, draft.NewValues));
    }
}
