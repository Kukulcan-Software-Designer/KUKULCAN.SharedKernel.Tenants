namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Defines the deployment operating profile.</summary>
public enum DeploymentType
{
    /// <summary>A centrally operated multi-tenant SaaS deployment.</summary>
    SaaS = 0,

    /// <summary>A dedicated local deployment for one On-Premises installation.</summary>
    OnPremises = 1
}
