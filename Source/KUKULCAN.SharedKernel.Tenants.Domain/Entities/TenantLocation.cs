using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Stable identity for one Tenant location and owner of its temporal versions.</summary>
public sealed class TenantLocation
{
    private readonly List<TenantLocationVersion> _versions = [];

    /// <summary>Gets the permanent location identifier.</summary>
    public Guid TenantLocationId { get; private set; }
    /// <summary>Gets the immutable owning Tenant identifier.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }
    /// <summary>Gets all location versions in ascending version order.</summary>
    public IReadOnlyCollection<TenantLocationVersion> Versions
        => _versions.OrderBy(version => version.VersionNumber).ToArray();
    /// <summary>Gets the only current version, independent of navigation materialization order.</summary>
    public TenantLocationVersion CurrentVersion => _versions.Single(version => version.IsCurrent);

    private TenantLocation() { }

    private TenantLocation(Guid locationId, Guid tenantId)
    {
        TenantLocationId = locationId;
        TenantId = tenantId;
        Version = 0;
    }

    /// <summary>Creates a stable location identity and its first immutable effective version.</summary>
    public static TenantLocation Create(Guid locationId, Guid tenantId, Guid versionId,
        TenantLocationAddress address, string timeZoneId, Guid? territorialCalendarVersionId, bool isMain, DateTimeOffset validFromUtc, DateTimeOffset recordedAtUtc, string sourceReference,
        string? evidenceReference, ActorReference actor, IReadOnlyCollection<TenantLocationPurpose> purposes)
    {
        if (locationId == Guid.Empty)
            throw new ArgumentException("TenantLocationId cannot be empty.", nameof(locationId));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));

        TenantLocation location = new(locationId, tenantId);
        location.AddVersion(versionId, address, timeZoneId, territorialCalendarVersionId, isMain, validFromUtc, recordedAtUtc,
            sourceReference, evidenceReference, actor, purposes);
        return location;
    }

    /// <summary>Adds a new effective version and closes the previous version at the new start instant.</summary>
    public void AddVersion(Guid versionId, TenantLocationAddress address, string timeZoneId,
        Guid? territorialCalendarVersionId, bool isMain, DateTimeOffset validFromUtc,
        DateTimeOffset recordedAtUtc, string sourceReference, string? evidenceReference,
        ActorReference actor, IReadOnlyCollection<TenantLocationPurpose> purposes)
    {
        ArgumentNullException.ThrowIfNull(purposes);
        if (versionId == Guid.Empty)
            throw new ArgumentException("TenantLocationVersionId cannot be empty.", nameof(versionId));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceReference);
        ArgumentNullException.ThrowIfNull(actor);
        if (sourceReference.Length > 512)
            throw new ArgumentOutOfRangeException(nameof(sourceReference));
        if (evidenceReference?.Length > 256)
            throw new ArgumentOutOfRangeException(nameof(evidenceReference));
        if (purposes.Any(purpose => !Enum.IsDefined(purpose)))
            throw new ArgumentOutOfRangeException(nameof(purposes));
        if (purposes.Count != purposes.Distinct().Count())
            throw new ArgumentException("A location version cannot contain duplicate purposes.", nameof(purposes));
        if (_versions.Any(version => version.TenantLocationVersionId == versionId))
            throw new InvalidOperationException("A location version identifier cannot be reused.");

        TenantLocationVersion? currentVersion = _versions.Count == 0
            ? null
            : _versions.Single(version => version.IsCurrent);
        DateTimeOffset effectiveStart = validFromUtc.ToUniversalTime();
        if (currentVersion is not null && effectiveStart <= currentVersion.ValidFromUtc)
            throw new InvalidOperationException("Location versions must have strictly increasing, non-overlapping validity periods.");

        int nextVersionNumber = _versions.Count == 0
            ? 1
            : checked(_versions.Max(version => version.VersionNumber) + 1);
        TenantLocationVersion version = new(versionId, TenantLocationId, TenantId,
            nextVersionNumber, address, timeZoneId, territorialCalendarVersionId, isMain, effectiveStart, recordedAtUtc,
            sourceReference, evidenceReference, actor, purposes);
        currentVersion?.CloseAt(effectiveStart);
        _versions.Add(version);
        Version = checked(Version + 1);
    }
}
