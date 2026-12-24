using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Represents a tenant identity within one catalogue authority.</summary>
public sealed class Tenant
{
    /// <summary>Gets the permanent tenant identifier.</summary>
    public Guid TenantId { get; private set; }

    /// <summary>Gets the immutable persistence and authority profile.</summary>
    public TenantProfile Profile { get; private set; }

    /// <summary>Gets the UTC instant at which the tenant was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the SaaS-only lifecycle aggregate; On-Premises tenants never have one.</summary>
    public SaaSTenantLifecycle? SaaSLifecycle { get; private set; }

    private Tenant() { }

    private Tenant(Guid tenantId, TenantProfile profile, DateTimeOffset createdAtUtc)
    {
        TenantId = tenantId;
        Profile = profile;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        Version = 1;
    }

    /// <summary>Creates a tenant identity and, for SaaS, its initial lifecycle record atomically.</summary>
    public static Tenant Create(Guid tenantId, TenantProfile profile, DateTimeOffset createdAtUtc)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));

        if (!Enum.IsDefined(profile))
            throw new ArgumentOutOfRangeException(nameof(profile));

        Tenant tenant = new(tenantId, profile, createdAtUtc);
        if (profile == TenantProfile.SaaS)
            tenant.SaaSLifecycle = SaaSTenantLifecycle.Create(tenant);

        return tenant;
    }
}
