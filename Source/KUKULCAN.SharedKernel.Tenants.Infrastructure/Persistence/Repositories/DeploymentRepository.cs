using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of the Deployment repository port.</summary>
public sealed class DeploymentRepository(TenantsDbContext context) : IDeploymentRepository
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public Task<Deployment?> GetByIdAsync(Guid deploymentId, CancellationToken cancellationToken = default)
        => _context.Deployments.SingleOrDefaultAsync(deployment => deployment.DeploymentId == deploymentId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(Guid productId, string canonicalCode, CancellationToken cancellationToken = default)
    {
        DeploymentCode code = DeploymentCode.Create(canonicalCode);
        return _context.Deployments.AnyAsync(
            deployment => deployment.ProductId == productId && deployment.DeploymentCode == code,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsSaaSDeploymentAsync(Guid productId, CancellationToken cancellationToken = default)
        => _context.SaaSDeploymentReservations.AnyAsync(reservation => reservation.ProductId == productId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasActiveDeploymentsAsync(Guid productId, CancellationToken cancellationToken = default)
        => _context.Deployments.AnyAsync(
            deployment => deployment.ProductId == productId && deployment.State == DeploymentState.Active,
            cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(Deployment deployment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deployment);
        await _context.Deployments.AddAsync(deployment, cancellationToken).ConfigureAwait(false);
        if (deployment.DeploymentType is DeploymentType.SaaS)
        {
            await _context.SaaSDeploymentReservations.AddAsync(
                SaaSDeploymentReservation.Create(deployment.ProductId, deployment.DeploymentId),
                cancellationToken).ConfigureAwait(false);
        }
    }
}
