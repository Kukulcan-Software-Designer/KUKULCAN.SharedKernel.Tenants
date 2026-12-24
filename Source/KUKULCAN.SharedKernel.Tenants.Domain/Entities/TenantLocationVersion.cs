using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Immutable temporal data and purpose assignments for one Tenant location period.</summary>
public sealed class TenantLocationVersion
{
    private readonly List<TenantLocationVersionPurpose> _purposeAssociations = [];

    /// <summary>Gets the permanent version identifier.</summary>
    public Guid TenantLocationVersionId { get; private set; }
    /// <summary>Gets the stable location identifier.</summary>
    public Guid TenantLocationId { get; private set; }
    /// <summary>Gets the owning Tenant identifier snapshot.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the monotonically increasing version number.</summary>
    public int VersionNumber { get; private set; }
    /// <summary>Gets the immutable structured address captured by this version.</summary>
    public TenantLocationAddress Address { get; private set; } = null!;
    /// <summary>Gets the IANA TZDB time-zone identifier applicable to this location version.</summary>
    public string TimeZoneId { get; private set; } = string.Empty;
    /// <summary>Gets the optional immutable territorial calendar version reference.</summary>
    public Guid? TerritorialCalendarVersionId { get; private set; }
    /// <summary>Gets whether this version designates the location as the Tenant's main location.</summary>
    public bool IsMain { get; private set; }
    /// <summary>Gets the inclusive UTC start of the effective period.</summary>
    public DateTimeOffset ValidFromUtc { get; private set; }
    /// <summary>Gets the exclusive UTC end of the effective period, or null while current.</summary>
    public DateTimeOffset? ValidUntilUtc { get; private set; }
    /// <summary>Gets the source used to establish or verify the location data.</summary>
    public string SourceReference { get; private set; } = string.Empty;
    /// <summary>Gets the optional supporting evidence reference.</summary>
    public string? EvidenceReference { get; private set; }
    /// <summary>Gets the UTC instant at which this version was recorded.</summary>
    public DateTimeOffset RecordedAtUtc { get; private set; }
    /// <summary>Gets the immutable actor snapshot responsible for recording this version.</summary>
    public ActorReference Actor { get; private set; } = null!;
    /// <summary>Gets the owning location identifier while current, otherwise null for provider-neutral uniqueness.</summary>
    public Guid? CurrentVersionTenantLocationId { get; private set; }
    /// <summary>Gets the owning Tenant identifier while this is its current Main version, otherwise null.</summary>
    public Guid? CurrentMainTenantId { get; private set; }
    /// <summary>Gets all purpose association records for this version.</summary>
    public IReadOnlyCollection<TenantLocationVersionPurpose> PurposeAssociations => _purposeAssociations;
    /// <summary>Gets the purpose values assigned to this version.</summary>
    public IReadOnlyCollection<TenantLocationPurpose> Purposes
        => _purposeAssociations.Select(association => association.Purpose).ToArray();
    /// <summary>Gets whether this version has an open-ended validity period.</summary>
    public bool IsCurrent => ValidUntilUtc is null;

    private TenantLocationVersion() { }

    internal TenantLocationVersion(Guid versionId, Guid locationId, Guid tenantId, int versionNumber,
        TenantLocationAddress address, string timeZoneId, Guid? territorialCalendarVersionId,
        bool isMain, DateTimeOffset validFromUtc, DateTimeOffset recordedAtUtc,
        string sourceReference, string? evidenceReference, ActorReference actor,
        IReadOnlyCollection<TenantLocationPurpose> purposes)
    {
        TenantLocationVersionId = versionId;
        TenantLocationId = locationId;
        TenantId = tenantId;
        VersionNumber = versionNumber;
        Address = address ?? throw new ArgumentNullException(nameof(address));
        TimeZoneId = ValidateIanaTimeZoneId(timeZoneId);
        if (territorialCalendarVersionId == Guid.Empty)
            throw new ArgumentException("TerritorialCalendarVersionId cannot be empty when supplied.", nameof(territorialCalendarVersionId));
        TerritorialCalendarVersionId = territorialCalendarVersionId;
        IsMain = isMain;
        CurrentVersionTenantLocationId = locationId;
        CurrentMainTenantId = isMain ? tenantId : null;
        ValidFromUtc = validFromUtc.ToUniversalTime();
        RecordedAtUtc = recordedAtUtc.ToUniversalTime();
        SourceReference = sourceReference;
        EvidenceReference = evidenceReference;
        Actor = actor;
        foreach (TenantLocationPurpose purpose in purposes)
            _purposeAssociations.Add(new TenantLocationVersionPurpose(versionId, tenantId, purpose));
    }

    private static string ValidateIanaTimeZoneId(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        string normalized = timeZoneId.Trim();
        if ((normalized != "UTC" && !normalized.Contains('/', StringComparison.Ordinal)) ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(normalized, out _))
            throw new ArgumentException("TimeZoneId must be a valid IANA TZDB identifier.", nameof(timeZoneId));
        return normalized;
    }

    internal void CloseAt(DateTimeOffset validUntilUtc)
    {
        DateTimeOffset end = validUntilUtc.ToUniversalTime();
        if (!IsCurrent)
            throw new InvalidOperationException("A location version validity period can only be closed once.");
        if (end <= ValidFromUtc)
            throw new ArgumentOutOfRangeException(nameof(validUntilUtc), "Validity end must be later than validity start.");
        ValidUntilUtc = end;
        CurrentVersionTenantLocationId = null;
        CurrentMainTenantId = null;
        foreach (TenantLocationVersionPurpose purpose in _purposeAssociations)
            purpose.CloseCurrentDesignation();
    }
}
