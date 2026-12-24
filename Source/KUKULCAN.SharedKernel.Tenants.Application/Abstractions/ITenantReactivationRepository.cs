using KUKULCAN.SharedKernel.Tenants.Domain.Entities;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Defines persistence operations for SaaS Tenant suspensions and reactivation requests.</summary>
public interface ITenantReactivationRepository
{
    /// <summary>Loads the tracked SaaS lifecycle for a Tenant.</summary>
    Task<SaaSTenantLifecycle?> GetLifecycleAsync(Guid tenantId, CancellationToken cancellationToken = default);
    /// <summary>Loads a suspension by its Tenant and immutable suspension identity.</summary>
    Task<TenantSuspension?> GetSuspensionAsync(Guid tenantId, Guid suspensionId, CancellationToken cancellationToken = default);
    /// <summary>Loads a tracked reactivation request.</summary>
    Task<TenantReactivationRequest?> GetRequestByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    /// <summary>Checks whether the Tenant already has an open reactivation request.</summary>
    Task<bool> HasOpenRequestAsync(Guid tenantId, CancellationToken cancellationToken = default);
    /// <summary>Persists a newly recorded suspension.</summary>
    Task AddSuspensionAsync(TenantSuspension suspension, CancellationToken cancellationToken = default);
    /// <summary>Persists a newly submitted reactivation request.</summary>
    Task AddRequestAsync(TenantReactivationRequest request, CancellationToken cancellationToken = default);
}
