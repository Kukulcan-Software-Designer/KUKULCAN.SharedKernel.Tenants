using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>
/// Represents a deployment boundary belonging to one Product.
/// </summary>
public sealed class Deployment
{
    /// <summary>Gets the permanent deployment identifier.</summary>
    public Guid DeploymentId { get; }

    /// <summary>Gets the owning product identifier.</summary>
    public Guid ProductId { get; }

    /// <summary>Gets the canonical deployment code.</summary>
    public DeploymentCode DeploymentCode { get; private set; }

    /// <summary>Gets the immutable operating profile.</summary>
    public DeploymentType DeploymentType { get; }

    /// <summary>Gets the current lifecycle state.</summary>
    public DeploymentState State { get; private set; }

    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }

    private Deployment(Guid deploymentId, Guid productId, DeploymentCode deploymentCode, DeploymentType deploymentType)
    {
        DeploymentId = deploymentId;
        ProductId = productId;
        DeploymentCode = deploymentCode;
        DeploymentType = deploymentType;
        State = DeploymentState.Draft;
        Version = 1;
    }

    /// <summary>Creates a deployment in Draft state.</summary>
    /// <param name="deploymentId">The permanent deployment identifier.</param>
    /// <param name="productId">The owning product identifier.</param>
    /// <param name="deploymentCode">The canonical deployment code.</param>
    /// <param name="deploymentType">The immutable operating profile.</param>
    /// <returns>A new unpublished deployment.</returns>
    public static Deployment Create(Guid deploymentId, Guid productId, DeploymentCode deploymentCode,
        DeploymentType deploymentType)
    {
        if (deploymentId == Guid.Empty)
        {
            throw new ArgumentException("DeploymentId cannot be empty.", nameof(deploymentId));
        }

        if (productId == Guid.Empty)
        {
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        }

        ArgumentNullException.ThrowIfNull(deploymentCode);

        if (!Enum.IsDefined(deploymentType))
        {
            throw new ArgumentOutOfRangeException(nameof(deploymentType));
        }

        return new Deployment(deploymentId, productId, deploymentCode, deploymentType);
    }

    /// <summary>Changes the deployment code while the deployment is still a draft.</summary>
    /// <param name="deploymentCode">The replacement canonical code.</param>
    public void ChangeCode(DeploymentCode deploymentCode)
    {
        EnsureState(DeploymentState.Draft, "DeploymentCode is immutable after publication.");
        ArgumentNullException.ThrowIfNull(deploymentCode);

        DeploymentCode = deploymentCode;
        IncrementVersion();
    }

    /// <summary>Publishes a draft deployment, making its code immutable.</summary>
    public void Publish()
    {
        EnsureState(DeploymentState.Draft, "Only a draft deployment can be published.");

        State = DeploymentState.Active;
        IncrementVersion();
    }

    /// <summary>Deactivates a published deployment.</summary>
    public void Deactivate()
    {
        EnsureState(DeploymentState.Active, "Only an active deployment can be deactivated.");

        State = DeploymentState.Inactive;
        IncrementVersion();
    }

    /// <summary>Reactivates a previously published deployment.</summary>
    public void Reactivate()
    {
        EnsureState(DeploymentState.Inactive, "Only an inactive deployment can be reactivated.");

        State = DeploymentState.Active;
        IncrementVersion();
    }

    private void EnsureState(DeploymentState expected, string message)
    {
        if (State != expected)
        {
            throw new InvalidOperationException(message);
        }
    }

    private void IncrementVersion() => Version = checked(Version + 1);
}
