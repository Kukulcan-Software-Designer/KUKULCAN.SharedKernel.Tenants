namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Defines the lifecycle state of a Deployment.</summary>
public enum DeploymentState
{
    /// <summary>The deployment is being prepared and has not been published.</summary>
    Draft = 0,

    /// <summary>The deployment has been published and is operational.</summary>
    Active = 1,

    /// <summary>The published deployment is temporarily unavailable for new operations.</summary>
    Inactive = 2
}
