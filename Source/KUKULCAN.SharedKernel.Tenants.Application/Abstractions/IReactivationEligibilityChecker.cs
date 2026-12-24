using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Obtains fresh authoritative incident, legal/administrative and security blocker state.</summary>
public interface IReactivationEligibilityChecker
{
    /// <summary>Revalidates all execution blockers for the exact Tenant suspension.</summary>
    Task<ReactivationBlockerSnapshot> CheckAsync(Guid tenantId, Guid suspensionId,
        CancellationToken cancellationToken = default);
}
