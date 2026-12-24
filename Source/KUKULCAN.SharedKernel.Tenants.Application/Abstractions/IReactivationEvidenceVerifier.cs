using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Verifies suspension-cause resolution and authoritative provenance of reactivation evidence.</summary>
public interface IReactivationEvidenceVerifier
{
    /// <summary>Checks that the exact suspension cause is resolved and all evidence references are valid.</summary>
    Task<ReactivationEvidenceVerification> VerifyAsync(Guid tenantId, Guid suspensionId,
        IReadOnlyCollection<TenantEvidenceReference> evidence, CancellationToken cancellationToken = default);
}
