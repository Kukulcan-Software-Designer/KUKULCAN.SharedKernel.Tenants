using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Immutable legal identifier data for one effective period.</summary>
public sealed class TenantLegalIdentityVersion
{
    /// <summary>Gets the permanent version identifier.</summary>
    public Guid TenantLegalIdentityVersionId { get; private set; }
    /// <summary>Gets the stable legal identity identifier.</summary>
    public Guid TenantLegalIdentityId { get; private set; }
    /// <summary>Gets the monotonically increasing version number.</summary>
    public int VersionNumber { get; private set; }
    /// <summary>Gets the immutable jurisdiction-code snapshot.</summary>
    public string JurisdictionCode { get; private set; } = string.Empty;
    /// <summary>Gets the immutable identifier-type snapshot.</summary>
    public string IdentifierType { get; private set; } = string.Empty;
    /// <summary>Gets the original official identifier.</summary>
    public string OriginalIdentifier { get; private set; } = string.Empty;
    /// <summary>Gets the jurisdiction-normalized comparison identifier.</summary>
    public string NormalizedIdentifier { get; private set; } = string.Empty;
    /// <summary>Gets the inclusive UTC start of the effective period.</summary>
    public DateTimeOffset ValidFromUtc { get; private set; }
    /// <summary>Gets the exclusive UTC end of the effective period, or null while current.</summary>
    public DateTimeOffset? ValidUntilUtc { get; private set; }
    /// <summary>Gets the source used to establish or verify the identifier.</summary>
    public string SourceReference { get; private set; } = string.Empty;
    /// <summary>Gets the optional supporting evidence reference.</summary>
    public string? EvidenceReference { get; private set; }
    /// <summary>Gets the UTC instant at which this version was recorded.</summary>
    public DateTimeOffset RecordedAtUtc { get; private set; }
    /// <summary>Gets the immutable actor snapshot responsible for recording this version.</summary>
    public ActorReference Actor { get; private set; } = null!;
    /// <summary>Gets the owning identity identifier while this version is current, otherwise null.</summary>
    public Guid? CurrentVersionIdentityId { get; private set; }
    /// <summary>Gets the normalized identifier while this version is current, otherwise null for provider-neutral uniqueness.</summary>
    public string? CurrentNormalizedIdentifier { get; private set; }
    /// <summary>Gets whether this version has an open-ended validity period.</summary>
    public bool IsCurrent => ValidUntilUtc is null;

    private TenantLegalIdentityVersion() { }

    internal TenantLegalIdentityVersion(Guid versionId, Guid identityId, int versionNumber,
        string jurisdictionCode, string identifierType, string originalIdentifier, string normalizedIdentifier,
        DateTimeOffset validFromUtc,
        DateTimeOffset recordedAtUtc, string sourceReference, string? evidenceReference, ActorReference actor)
    {
        TenantLegalIdentityVersionId = versionId;
        TenantLegalIdentityId = identityId;
        VersionNumber = versionNumber;
        JurisdictionCode = jurisdictionCode;
        IdentifierType = identifierType;
        OriginalIdentifier = originalIdentifier;
        NormalizedIdentifier = normalizedIdentifier;
        CurrentVersionIdentityId = identityId;
        CurrentNormalizedIdentifier = normalizedIdentifier;
        ValidFromUtc = validFromUtc.ToUniversalTime();
        RecordedAtUtc = recordedAtUtc.ToUniversalTime();
        SourceReference = sourceReference;
        EvidenceReference = evidenceReference;
        Actor = actor;
    }

    internal void CloseAt(DateTimeOffset validUntilUtc)
    {
        DateTimeOffset end = validUntilUtc.ToUniversalTime();
        if (!IsCurrent)
            throw new InvalidOperationException("A legal identity version validity period can only be closed once.");
        if (end <= ValidFromUtc)
            throw new ArgumentOutOfRangeException(nameof(validUntilUtc), "Validity end must be later than validity start.");
        ValidUntilUtc = end;
        CurrentVersionIdentityId = null;
        CurrentNormalizedIdentifier = null;
    }
}
