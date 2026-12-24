namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Lifecycle states supported exclusively by the central SaaS catalogue.</summary>
public enum TenantLifecycleState
{
    /// <summary>Tenant registration is pending activation.</summary>
    PendingActivation = 1,
    /// <summary>Tenant is active in the central catalogue.</summary>
    Active = 2,
    /// <summary>Tenant is temporarily suspended.</summary>
    Suspended = 3,
    /// <summary>Tenant is permanently archived.</summary>
    Archived = 4
}
