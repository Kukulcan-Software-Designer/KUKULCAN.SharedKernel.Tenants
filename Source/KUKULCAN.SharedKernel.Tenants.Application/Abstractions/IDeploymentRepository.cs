using KUKULCAN.SharedKernel.Tenants.Domain.Entities;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Persistence port for Deployment aggregates and product-scoped constraints.</summary>
public interface IDeploymentRepository
{
    /// <summary>Loads a Deployment aggregate for modification within the current unit of work.</summary>
    Task<Deployment?> GetByIdAsync(Guid deploymentId, CancellationToken cancellationToken = default);

    /// <summary>Checks DeploymentCode uniqueness within the owning Product using provider-independent equality.</summary>
    Task<bool> ExistsByCodeAsync(Guid productId, string canonicalCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether any SaaS Deployment exists for the Product, regardless of its lifecycle state.
    /// </summary>
    Task<bool> ExistsSaaSDeploymentAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether the Product currently has at least one Active Deployment.</summary>
    Task<bool> HasActiveDeploymentsAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Deployment aggregate to the current unit of work.</summary>
    Task AddAsync(Deployment deployment, CancellationToken cancellationToken = default);
}
