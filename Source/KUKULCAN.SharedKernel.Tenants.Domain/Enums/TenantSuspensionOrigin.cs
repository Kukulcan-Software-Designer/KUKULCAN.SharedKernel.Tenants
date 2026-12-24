namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Identifies whether a suspension followed an administrative decision or critical isolation.</summary>
public enum TenantSuspensionOrigin
{
    /// <summary>Identifies a suspension made under a human administrative decision.</summary>
    Administrative = 1,
    /// <summary>Identifies an automated critical-incident isolation suspension.</summary>
    CriticalIsolation = 2
}
