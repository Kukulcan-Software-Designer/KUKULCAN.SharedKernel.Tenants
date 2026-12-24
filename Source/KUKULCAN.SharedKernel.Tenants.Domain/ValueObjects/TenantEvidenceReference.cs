using System.Diagnostics.CodeAnalysis;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>Immutable reference to evidence retained by its authoritative source.</summary>
public sealed record TenantEvidenceReference
{
    /// <summary>Gets the unique evidence reference identifier.</summary>
    public Guid EvidenceId { get; private set; }
    /// <summary>Gets the evidence category.</summary>
    public ReactivationEvidenceType Type { get; private set; }
    /// <summary>Gets the immutable reference in the authoritative evidence source.</summary>
    public string Reference { get; private set; } = string.Empty;
    /// <summary>Gets the human-readable evidence description.</summary>
    public string Description { get; private set; } = string.Empty;
    /// <summary>Gets the UTC timestamp when the reference was recorded.</summary>
    public DateTimeOffset RecordedAtUtc { get; private set; }
    /// <summary>Gets the immutable contributor actor snapshot.</summary>
    public ActorReference RecordedBy { get; private set; } = null!;

    [ExcludeFromCodeCoverage]
    private TenantEvidenceReference() { }

    private TenantEvidenceReference(Guid evidenceId, ReactivationEvidenceType type, string reference,
        string description, DateTimeOffset recordedAtUtc, ActorReference recordedBy)
    {
        EvidenceId = evidenceId;
        Type = type;
        Reference = reference;
        Description = description;
        RecordedAtUtc = recordedAtUtc.ToUniversalTime();
        RecordedBy = recordedBy;
    }

    /// <summary>Creates a validated immutable evidence reference and contributor snapshot.</summary>
    public static TenantEvidenceReference Create(Guid evidenceId, ReactivationEvidenceType type,
        string reference, string description, DateTimeOffset recordedAtUtc, ActorReference recordedBy)
    {
        if (evidenceId == Guid.Empty) throw new ArgumentException("EvidenceId cannot be empty.", nameof(evidenceId));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(recordedBy);
        if (reference.Length > 512) throw new ArgumentOutOfRangeException(nameof(reference));
        if (description.Length > 1024) throw new ArgumentOutOfRangeException(nameof(description));

        return new TenantEvidenceReference(evidenceId, type, reference, description, recordedAtUtc, recordedBy);
    }
}
