using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Associates one purpose with one immutable location version.</summary>
public sealed class TenantLocationVersionPurpose
{
    /// <summary>Gets the owning location version identifier.</summary>
    public Guid TenantLocationVersionId { get; private set; }
    /// <summary>Gets the immutable purpose value.</summary>
    public TenantLocationPurpose Purpose { get; private set; }
    /// <summary>Gets the owning Tenant identifier used for current Legal uniqueness.</summary>
    public Guid TenantId { get; private set; }
    /// <summary>Gets the Tenant identifier while this is a current Legal purpose, otherwise null.</summary>
    public Guid? CurrentLegalTenantId { get; private set; }

    private TenantLocationVersionPurpose() { }

    internal TenantLocationVersionPurpose(Guid versionId, Guid tenantId, TenantLocationPurpose purpose)
    {
        TenantLocationVersionId = versionId;
        TenantId = tenantId;
        Purpose = purpose;
        CurrentLegalTenantId = purpose == TenantLocationPurpose.Legal ? tenantId : null;
    }

    internal void CloseCurrentDesignation() => CurrentLegalTenantId = null;
}
