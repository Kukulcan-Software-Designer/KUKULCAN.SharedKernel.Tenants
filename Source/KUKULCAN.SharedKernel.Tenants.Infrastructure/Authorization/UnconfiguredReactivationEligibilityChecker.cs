using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Authorization;

/// <summary>Fails closed until authoritative incident, legal and security blocker sources are configured.</summary>
internal sealed class UnconfiguredReactivationEligibilityChecker : IReactivationEligibilityChecker
{
    /// <inheritdoc />
    public Task<ReactivationBlockerSnapshot> CheckAsync(Guid tenantId, Guid suspensionId,
        CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(
            "Tenant reactivation execution requires an authoritative incident, legal/administrative and security eligibility adapter.");
}
