namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;

/// <summary>Durable uniqueness claim reserving the single SaaS Deployment allowed for a Product.</summary>
public sealed class SaaSDeploymentReservation
{
    /// <summary>Gets the Product whose SaaS Deployment slot is reserved.</summary>
    public Guid ProductId { get; private set; }

    /// <summary>Gets the Deployment holding the SaaS reservation.</summary>
    public Guid DeploymentId { get; private set; }

    private SaaSDeploymentReservation() { }

    internal SaaSDeploymentReservation(Guid productId, Guid deploymentId)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (deploymentId == Guid.Empty) throw new ArgumentException("DeploymentId cannot be empty.", nameof(deploymentId));
        ProductId = productId;
        DeploymentId = deploymentId;
    }

    internal static SaaSDeploymentReservation Create(Guid productId, Guid deploymentId)
        => new(productId, deploymentId);
}
