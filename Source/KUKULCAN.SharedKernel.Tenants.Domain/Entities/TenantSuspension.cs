using System.Diagnostics.CodeAnalysis;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Immutable record identifying one specific SaaS Tenant suspension and its basis.</summary>
public sealed class TenantSuspension
{
    /// <summary>Gets the immutable identity of this suspension.</summary>
    public Guid SuspensionId { get; private set; }
    /// <summary>Gets the Tenant to which this suspension belongs.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the approved suspension cause.</summary>
    public TenantSuspensionCause Cause { get; private set; }
    /// <summary>Gets the explanatory description of the suspension cause.</summary>
    public string CauseDescription { get; private set; } = string.Empty;
    /// <summary>Gets whether the suspension was administrative or critical isolation.</summary>
    public TenantSuspensionOrigin Origin { get; private set; }
    /// <summary>Gets the incident identity for a critical-isolation suspension, when applicable.</summary>
    public string? IncidentId { get; private set; }
    /// <summary>Gets the UTC timestamp when the suspension took effect.</summary>
    public DateTimeOffset SuspendedAtUtc { get; private set; }
    /// <summary>Gets the immutable actor snapshot that initiated the suspension.</summary>
    public ActorReference SuspendedBy { get; private set; } = null!;
    private readonly List<TenantEvidenceReference> _evidence = [];
    /// <summary>Gets the immutable evidence references retained for the suspension.</summary>
    public IReadOnlyCollection<TenantEvidenceReference> Evidence => _evidence.AsReadOnly();

    [ExcludeFromCodeCoverage]
    private TenantSuspension() { }

    private TenantSuspension(Guid suspensionId, Guid tenantId, TenantSuspensionCause cause,
        string causeDescription, TenantSuspensionOrigin origin, string? incidentId,
        DateTimeOffset suspendedAtUtc, ActorReference suspendedBy,
        IReadOnlyCollection<TenantEvidenceReference> evidence)
    {
        SuspensionId = suspensionId;
        TenantId = tenantId;
        Cause = cause;
        CauseDescription = causeDescription;
        Origin = origin;
        IncidentId = incidentId;
        SuspendedAtUtc = suspendedAtUtc.ToUniversalTime();
        SuspendedBy = suspendedBy;
        _evidence.AddRange(evidence);
    }

    /// <summary>Creates an immutable suspension record with its provenance and basis evidence.</summary>
    public static TenantSuspension Create(Guid suspensionId, Guid tenantId, TenantSuspensionCause cause,
        string causeDescription, TenantSuspensionOrigin origin, string? incidentId,
        DateTimeOffset suspendedAtUtc, ActorReference suspendedBy,
        IEnumerable<TenantEvidenceReference> evidence)
    {
        if (suspensionId == Guid.Empty) throw new ArgumentException("SuspensionId cannot be empty.", nameof(suspensionId));
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (!Enum.IsDefined(cause)) throw new ArgumentOutOfRangeException(nameof(cause));
        if (!Enum.IsDefined(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        ArgumentException.ThrowIfNullOrWhiteSpace(causeDescription);
        ArgumentNullException.ThrowIfNull(suspendedBy);
        ArgumentNullException.ThrowIfNull(evidence);
        if (causeDescription.Length > 1024) throw new ArgumentOutOfRangeException(nameof(causeDescription));
        if (origin == TenantSuspensionOrigin.Administrative && suspendedBy.ActorType != ActorType.Human)
            throw new ArgumentException("An administrative suspension must identify its human authorizer.", nameof(suspendedBy));
        if (origin == TenantSuspensionOrigin.CriticalIsolation
            && suspendedBy.ActorType is not (ActorType.Service or ActorType.System))
            throw new ArgumentException("A critical-isolation suspension must identify its originating process.", nameof(suspendedBy));
        if (origin == TenantSuspensionOrigin.CriticalIsolation && string.IsNullOrWhiteSpace(incidentId))
            throw new ArgumentException("A critical-isolation suspension must identify its incident.", nameof(incidentId));
        if (incidentId?.Length > 256) throw new ArgumentOutOfRangeException(nameof(incidentId));

        TenantEvidenceReference[] evidenceItems = evidence.ToArray();
        if (evidenceItems.Any(item => item is null))
            throw new ArgumentException("Suspension evidence cannot contain null entries.", nameof(evidence));
        if (!evidenceItems.Any(item => item.Type == ReactivationEvidenceType.SuspensionBasis))
            throw new ArgumentException("A suspension requires evidence of its basis.", nameof(evidence));
        if (evidenceItems.Select(item => item.EvidenceId).Distinct().Count() != evidenceItems.Length)
            throw new ArgumentException("Evidence identifiers must be unique.", nameof(evidence));

        return new TenantSuspension(suspensionId, tenantId, cause, causeDescription, origin,
            string.IsNullOrWhiteSpace(incidentId) ? null : incidentId.Trim(), suspendedAtUtc,
            suspendedBy, Array.AsReadOnly(evidenceItems));
    }
}
