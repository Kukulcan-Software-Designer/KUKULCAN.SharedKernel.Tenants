using System.Diagnostics.CodeAnalysis;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Owns the request, review, authorization and execution history for one Tenant reactivation.</summary>
public sealed class TenantReactivationRequest
{
    private readonly List<TenantEvidenceReference> _evidence = [];

    /// <summary>Gets the unique reactivation request identifier.</summary>
    public Guid RequestId { get; private set; }
    /// <summary>Gets the Tenant addressed by this request.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the exact suspension addressed by this request.</summary>
    public Guid SuspensionId { get; private set; }
    /// <summary>Gets the human actor who submitted the request.</summary>
    public ActorReference Requester { get; private set; } = null!;
    /// <summary>Gets the requester's explanation for reactivation.</summary>
    public string Reason { get; private set; } = string.Empty;
    /// <summary>Gets the UTC submission timestamp.</summary>
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    /// <summary>Gets the current administrative request state.</summary>
    public ReactivationRequestState State { get; private set; }
    /// <summary>Gets the immutable evidence references submitted for review.</summary>
    public IReadOnlyCollection<TenantEvidenceReference> Evidence => _evidence.AsReadOnly();
    /// <summary>Gets the Tenant identifier while the request is non-terminal, for provider-neutral uniqueness enforcement.</summary>
    public Guid? OpenTenantId { get; private set; }
    /// <summary>Gets the UTC instant of the most recent execution attempt.</summary>
    public DateTimeOffset? ExecutionAttemptedAtUtc { get; private set; }
    /// <summary>Gets the KUKULCAN reviewer, when a review has been recorded.</summary>
    public ActorReference? Reviewer { get; private set; }
    /// <summary>Gets the review findings and rationale.</summary>
    public string? ReviewReason { get; private set; }
    /// <summary>Gets the UTC review timestamp.</summary>
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    /// <summary>Gets the recorded KUKULCAN review decision.</summary>
    public ReactivationReviewDecision? ReviewDecision { get; private set; }
    /// <summary>Gets the KUKULCAN authorizer or rejecting actor.</summary>
    public ActorReference? Authorizer { get; private set; }
    /// <summary>Gets the authorization or rejection rationale.</summary>
    public string? AuthorizationReason { get; private set; }
    /// <summary>Gets the UTC authorization or rejection timestamp.</summary>
    public DateTimeOffset? AuthorizedAtUtc { get; private set; }
    /// <summary>Gets the central Tenants service actor that attempted execution.</summary>
    public ActorReference? Executor { get; private set; }
    /// <summary>Gets the UTC timestamp of successful reactivation.</summary>
    public DateTimeOffset? ExecutedAtUtc { get; private set; }
    /// <summary>Gets the blocker snapshot captured immediately before execution.</summary>
    public ReactivationBlockerSnapshot? ExecutionBlockers { get; private set; }
    /// <summary>Gets the optimistic concurrency version of the request.</summary>
    public int Version { get; private set; }

    [ExcludeFromCodeCoverage]
    private TenantReactivationRequest() { }

    private TenantReactivationRequest(Guid requestId, Guid tenantId, TenantSuspension suspension,
        ActorReference requester, string reason, DateTimeOffset submittedAtUtc,
        IEnumerable<TenantEvidenceReference> evidence)
    {
        RequestId = requestId;
        TenantId = tenantId;
        SuspensionId = suspension.SuspensionId;
        Requester = requester;
        Reason = reason;
        SubmittedAtUtc = submittedAtUtc.ToUniversalTime();
        _evidence.AddRange(evidence);
        State = HasRequiredEvidence(suspension.Origin, _evidence)
            ? ReactivationRequestState.PendingReview
            : ReactivationRequestState.PendingInformation;
        OpenTenantId = tenantId;
        Version = 1;
    }

    /// <summary>Creates a request bound to the exact Tenant suspension and supplied evidence.</summary>
    public static TenantReactivationRequest Create(Guid requestId, Guid tenantId,
        TenantSuspension suspension, ActorReference requester, string reason,
        DateTimeOffset submittedAtUtc, IEnumerable<TenantEvidenceReference> evidence)
    {
        if (requestId == Guid.Empty) throw new ArgumentException("RequestId cannot be empty.", nameof(requestId));
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        ArgumentNullException.ThrowIfNull(suspension);
        ArgumentNullException.ThrowIfNull(requester);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentNullException.ThrowIfNull(evidence);
        if (suspension.TenantId != tenantId)
            throw new InvalidOperationException("The suspension belongs to a different Tenant.");
        if (requester.ActorType != ActorType.Human)
            throw new ArgumentException("A reactivation request must be submitted by a verified human actor.", nameof(requester));
        if (reason.Length > 2048) throw new ArgumentOutOfRangeException(nameof(reason));

        TenantEvidenceReference[] evidenceItems = evidence.ToArray();
        if (evidenceItems.Any(item => item is null))
            throw new ArgumentException("Evidence cannot contain null entries.", nameof(evidence));
        if (evidenceItems.Select(item => item.EvidenceId).Distinct().Count() != evidenceItems.Length)
            throw new ArgumentException("Evidence identifiers must be unique.", nameof(evidence));

        return new TenantReactivationRequest(requestId, tenantId, suspension, requester,
            reason.Trim(), submittedAtUtc, evidenceItems);
    }

    /// <summary>Attaches evidence while awaiting information and advances to review when complete.</summary>
    internal void AddEvidence(TenantSuspension suspension, TenantEvidenceReference evidence)
    {
        ArgumentNullException.ThrowIfNull(suspension);
        ArgumentNullException.ThrowIfNull(evidence);
        EnsureState(ReactivationRequestState.PendingInformation);
        EnsureSuspension(suspension);
        if (_evidence.Any(item => item.EvidenceId == evidence.EvidenceId))
            throw new InvalidOperationException("Evidence has already been attached to this request.");

        _evidence.Add(evidence);
        if (HasRequiredEvidence(suspension.Origin, _evidence))
            SetState(ReactivationRequestState.PendingReview);
        IncrementVersion();
    }

    /// <summary>Records the independent KUKULCAN review and its decision.</summary>
    internal void RecordReview(ActorReference reviewer, string reason, DateTimeOffset reviewedAtUtc,
        ReactivationReviewDecision decision)
    {
        ArgumentNullException.ThrowIfNull(reviewer);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureState(ReactivationRequestState.PendingReview);
        if (reviewer.ActorType != ActorType.Human)
            throw new ArgumentException("A KUKULCAN review must be performed by a human administrator.", nameof(reviewer));
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        if (reason.Length > 2048) throw new ArgumentOutOfRangeException(nameof(reason));

        Reviewer = reviewer;
        ReviewReason = reason.Trim();
        ReviewedAtUtc = reviewedAtUtc.ToUniversalTime();
        ReviewDecision = decision;
        if (decision == ReactivationReviewDecision.Approved)
            SetState(ReactivationRequestState.PendingAuthorization);
        else if (decision == ReactivationReviewDecision.RequiresInformation)
            SetState(ReactivationRequestState.PendingInformation);
        else
            SetState(ReactivationRequestState.NotExecutable);
        IncrementVersion();
    }

    /// <summary>Authorizes the reviewed request by a human actor distinct from the requester.</summary>
    internal void Authorize(ActorReference authorizer, string reason, DateTimeOffset authorizedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(authorizer);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureState(ReactivationRequestState.PendingAuthorization);
        if (authorizer.ActorType != ActorType.Human)
            throw new ArgumentException("Reactivation authorization requires a human KUKULCAN administrator.", nameof(authorizer));
        if (authorizer == Requester)
            throw new InvalidOperationException("The requester cannot authorize their own reactivation request.");
        if (reason.Length > 2048) throw new ArgumentOutOfRangeException(nameof(reason));

        Authorizer = authorizer;
        AuthorizationReason = reason.Trim();
        AuthorizedAtUtc = authorizedAtUtc.ToUniversalTime();
        SetState(ReactivationRequestState.Authorized);
        IncrementVersion();
    }

    /// <summary>Rejects the reviewed request by a human actor distinct from the requester.</summary>
    internal void Reject(ActorReference authorizer, string reason, DateTimeOffset rejectedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(authorizer);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureState(ReactivationRequestState.PendingAuthorization);
        if (authorizer.ActorType != ActorType.Human || authorizer == Requester)
            throw new InvalidOperationException("Rejection requires a distinct human KUKULCAN authorizer.");
        if (reason.Length > 2048) throw new ArgumentOutOfRangeException(nameof(reason));
        Authorizer = authorizer;
        AuthorizationReason = reason.Trim();
        AuthorizedAtUtc = rejectedAtUtc.ToUniversalTime();
        SetState(ReactivationRequestState.Rejected);
        IncrementVersion();
    }

    /// <summary>Revalidates blockers and performs the guarded Tenant transition.</summary>
    internal void Execute(SaaSTenantLifecycle lifecycle, ReactivationBlockerSnapshot blockers,
        ActorReference executor, DateTimeOffset executedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(blockers);
        ArgumentNullException.ThrowIfNull(executor);
        EnsureState(ReactivationRequestState.Authorized);
        if (executor.ActorType is not (ActorType.Service or ActorType.System))
            throw new ArgumentException("Reactivation execution must be performed by the central Tenants service.", nameof(executor));
        if (lifecycle.TenantId != TenantId || lifecycle.LatestSuspensionId != SuspensionId)
            throw new InvalidOperationException("The Tenant is not suspended by the suspension addressed by this request.");
        if (lifecycle.State != TenantLifecycleState.Suspended)
            throw new InvalidOperationException("The Tenant is no longer suspended.");

        Executor = executor;
        ExecutionBlockers = blockers;
        ExecutionAttemptedAtUtc = executedAtUtc.ToUniversalTime();
        if (blockers.HasBlockers)
        {
            SetState(ReactivationRequestState.NotExecutable);
            IncrementVersion();
            return;
        }

        lifecycle.Reactivate(this);
        ExecutedAtUtc = executedAtUtc.ToUniversalTime();
        SetState(ReactivationRequestState.Executed);
        IncrementVersion();
    }

    private void EnsureSuspension(TenantSuspension suspension)
    {
        if (suspension.TenantId != TenantId || suspension.SuspensionId != SuspensionId)
            throw new InvalidOperationException("Evidence must be attached to the suspension addressed by this request.");
    }

    private static bool HasRequiredEvidence(TenantSuspensionOrigin origin,
        IEnumerable<TenantEvidenceReference> evidence)
    {
        HashSet<ReactivationEvidenceType> types = evidence.Select(item => item.Type).ToHashSet();
        if (!types.Contains(ReactivationEvidenceType.CauseResolution)) return false;
        return origin != TenantSuspensionOrigin.CriticalIsolation
            || (types.Contains(ReactivationEvidenceType.IncidentInvestigation)
                && types.Contains(ReactivationEvidenceType.TechnicalRemediation)
                && types.Contains(ReactivationEvidenceType.IsolationSecurityVerification));
    }

    private void EnsureState(ReactivationRequestState expected)
    {
        if (State != expected)
            throw new InvalidOperationException($"The reactivation request must be in state '{expected}'.");
    }

    private void SetState(ReactivationRequestState state)
    {
        State = state;
        OpenTenantId = state is ReactivationRequestState.Rejected or ReactivationRequestState.Withdrawn
            or ReactivationRequestState.NotExecutable or ReactivationRequestState.Executed ? null : TenantId;
    }

    private void IncrementVersion() => Version = checked(Version + 1);
}
