namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Identifies the authority and persistence profile of a Tenant.</summary>
public enum TenantProfile
{
    /// <summary>Tenant belongs to the central SaaS catalogue.</summary>
    SaaS = 1,
    /// <summary>Tenant belongs to one independent On-Premises installation.</summary>
    OnPremises = 2
}
