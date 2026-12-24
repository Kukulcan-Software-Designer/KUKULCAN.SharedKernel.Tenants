using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;

/// <summary>EF Core adapter for SaaS Tenant suspension and reactivation persistence.</summary>
public sealed class TenantReactivationRepository(TenantsDbContext context) : ITenantReactivationRepository
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public Task<SaaSTenantLifecycle?> GetLifecycleAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        _context.SaaSTenantLifecycles.IgnoreQueryFilters().SingleOrDefaultAsync(item => item.TenantId == tenantId, cancellationToken);

    /// <inheritdoc />
    public Task<TenantSuspension?> GetSuspensionAsync(Guid tenantId, Guid suspensionId,
        CancellationToken cancellationToken = default) =>
        _context.TenantSuspensions.IgnoreQueryFilters().SingleOrDefaultAsync(
            item => item.TenantId == tenantId && item.SuspensionId == suspensionId, cancellationToken);

    /// <inheritdoc />
    public Task<TenantReactivationRequest?> GetRequestByIdAsync(Guid requestId,
        CancellationToken cancellationToken = default) =>
        _context.TenantReactivationRequests.IgnoreQueryFilters().SingleOrDefaultAsync(
            item => item.RequestId == requestId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOpenRequestAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        _context.TenantReactivationRequests.IgnoreQueryFilters().AnyAsync(item => item.OpenTenantId == tenantId, cancellationToken);

    /// <inheritdoc />
    public async Task AddSuspensionAsync(TenantSuspension suspension, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(suspension);
        await _context.TenantSuspensions.AddAsync(suspension, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddRequestAsync(TenantReactivationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _context.TenantReactivationRequests.AddAsync(request, cancellationToken);
    }
}
