namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Classifies the purpose served by one effective Tenant location version.</summary>
public enum TenantLocationPurpose
{
    /// <summary>The location is used as the Tenant's legal address.</summary>
    Legal = 1,
    /// <summary>The location is used for tax and fiscal purposes.</summary>
    Fiscal = 2,
    /// <summary>The location is used for operational activities.</summary>
    Operational = 3
}
