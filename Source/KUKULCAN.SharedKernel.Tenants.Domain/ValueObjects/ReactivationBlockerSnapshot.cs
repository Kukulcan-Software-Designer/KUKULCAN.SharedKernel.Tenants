namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>Fresh authoritative blocker results obtained immediately before reactivation execution.</summary>
public sealed record ReactivationBlockerSnapshot(
    bool HasPendingCriticalIncident,
    bool HasLegalOrAdministrativeBlocker,
    bool HasOutstandingIsolationOrSecurityVerification,
    bool HasUnresolvedSuspensionCause = false,
    bool HasInvalidOrInsufficientEvidence = false)
{
    /// <summary>Indicates whether any execution blocker is present.</summary>
    public bool HasBlockers => HasPendingCriticalIncident
        || HasLegalOrAdministrativeBlocker
        || HasOutstandingIsolationOrSecurityVerification
        || HasUnresolvedSuspensionCause
        || HasInvalidOrInsufficientEvidence;
}
