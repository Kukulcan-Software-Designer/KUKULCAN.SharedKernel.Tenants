using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Authorization;

/// <summary>Fails closed until authoritative suspension and evidence sources are configured.</summary>
internal sealed class UnconfiguredReactivationEvidenceVerifier : IReactivationEvidenceVerifier
{
    /// <inheritdoc />
    public Task<ReactivationEvidenceVerification> VerifyAsync(Guid tenantId, Guid suspensionId,
        IReadOnlyCollection<TenantEvidenceReference> evidence, CancellationToken cancellationToken = default)
        => Task.FromResult(new ReactivationEvidenceVerification(false, false));
}
