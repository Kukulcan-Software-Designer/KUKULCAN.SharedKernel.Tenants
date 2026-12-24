using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Groups one jurisdiction- and identifier-type-specific legal identity for a Tenant.</summary>
public sealed class TenantLegalIdentity
{
    private readonly List<TenantLegalIdentityVersion> _versions = [];

    /// <summary>Gets the permanent legal identity identifier.</summary>
    public Guid TenantLegalIdentityId { get; private set; }
    /// <summary>Gets the immutable owning Tenant identifier.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the canonical jurisdiction code.</summary>
    public string JurisdictionCode { get; private set; } = string.Empty;
    /// <summary>Gets the canonical legal identifier type.</summary>
    public string IdentifierType { get; private set; } = string.Empty;
    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }
    /// <summary>Gets all historical versions in ascending version order.</summary>
    public IReadOnlyCollection<TenantLegalIdentityVersion> Versions
        => _versions.OrderBy(version => version.VersionNumber).ToArray();
    /// <summary>Gets the only currently effective version, independent of navigation materialization order.</summary>
    public TenantLegalIdentityVersion CurrentVersion => _versions.Single(version => version.IsCurrent);

    private TenantLegalIdentity() { }

    private TenantLegalIdentity(Guid identityId, Guid tenantId, string jurisdictionCode, string identifierType)
    {
        TenantLegalIdentityId = identityId;
        TenantId = tenantId;
        JurisdictionCode = jurisdictionCode;
        IdentifierType = identifierType;
        Version = 0;
    }

    /// <summary>Creates a stable legal identity and its first immutable version.</summary>
    public static TenantLegalIdentity Create(Guid identityId, Guid tenantId, string jurisdictionCode,
        string identifierType, Guid versionId, string originalIdentifier, string normalizedIdentifier,
        DateTimeOffset validFromUtc, DateTimeOffset recordedAtUtc, string sourceReference,
        string? evidenceReference, ActorReference actor)
    {
        ValidateIdentity(identityId, tenantId, jurisdictionCode, identifierType);
        TenantLegalIdentity identity = new(identityId, tenantId,
            NormalizeCode(jurisdictionCode, nameof(jurisdictionCode)),
            NormalizeCode(identifierType, nameof(identifierType)));
        identity.AddVersion(versionId, originalIdentifier, normalizedIdentifier, validFromUtc,
            recordedAtUtc, sourceReference, evidenceReference, actor);
        return identity;
    }

    /// <summary>Adds a new effective version while closing the previous current period once.</summary>
    public void AddVersion(Guid versionId, string originalIdentifier, string normalizedIdentifier,
        DateTimeOffset validFromUtc, DateTimeOffset recordedAtUtc, string sourceReference,
        string? evidenceReference, ActorReference actor)
    {
        if (versionId == Guid.Empty)
            throw new ArgumentException("TenantLegalIdentityVersionId cannot be empty.", nameof(versionId));
        ArgumentException.ThrowIfNullOrWhiteSpace(originalIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceReference);
        ArgumentNullException.ThrowIfNull(actor);
        if (originalIdentifier.Length > 512)
            throw new ArgumentOutOfRangeException(nameof(originalIdentifier));
        if (normalizedIdentifier.Length > 512)
            throw new ArgumentOutOfRangeException(nameof(normalizedIdentifier));
        if (sourceReference.Length > 512)
            throw new ArgumentOutOfRangeException(nameof(sourceReference));
        if (evidenceReference?.Length > 256)
            throw new ArgumentOutOfRangeException(nameof(evidenceReference));
        if (_versions.Any(version => version.TenantLegalIdentityVersionId == versionId))
            throw new InvalidOperationException("A legal identity version identifier cannot be reused.");

        TenantLegalIdentityVersion? currentVersion = _versions.Count == 0
            ? null
            : _versions.Single(version => version.IsCurrent);
        DateTimeOffset effectiveStart = validFromUtc.ToUniversalTime();
        if (currentVersion is not null && effectiveStart <= currentVersion.ValidFromUtc)
            throw new InvalidOperationException("Legal identity versions must have strictly increasing, non-overlapping validity periods.");

        int nextVersionNumber = _versions.Count == 0
            ? 1
            : checked(_versions.Max(version => version.VersionNumber) + 1);
        TenantLegalIdentityVersion version = new(versionId, TenantLegalIdentityId,
            nextVersionNumber, JurisdictionCode, IdentifierType,
            originalIdentifier, normalizedIdentifier,
            effectiveStart, recordedAtUtc, sourceReference, evidenceReference, actor);
        currentVersion?.CloseAt(effectiveStart);
        _versions.Add(version);
        Version = checked(Version + 1);
    }

    private static void ValidateIdentity(Guid identityId, Guid tenantId, string jurisdictionCode, string identifierType)
    {
        if (identityId == Guid.Empty)
            throw new ArgumentException("TenantLegalIdentityId cannot be empty.", nameof(identityId));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        _ = NormalizeCode(jurisdictionCode, nameof(jurisdictionCode));
        _ = NormalizeCode(identifierType, nameof(identifierType));
    }

    private static string NormalizeCode(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        string normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > 64 || normalized.Any(character =>
                character is not (>= 'A' and <= 'Z') and not (>= '0' and <= '9') and not '.' and not '_'))
            throw new ArgumentException("Codes must contain only uppercase ASCII letters, digits, dot or underscore and be at most 64 characters.", parameterName);
        return normalized;
    }
}
