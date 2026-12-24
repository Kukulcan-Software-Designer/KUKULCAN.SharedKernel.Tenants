using KUKULCAN.SharedKernel.Tenants.Domain.Entities;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Persistence port for Tenant legal identity aggregates and their version history.</summary>
public interface ITenantLegalIdentityRepository
{
    /// <summary>Loads a legal identity and its complete version history for modification.</summary>
    Task<TenantLegalIdentity?> GetByIdAsync(Guid tenantLegalIdentityId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether the normalized identifier is currently assigned in this catalogue.</summary>
    /// <param name="jurisdictionCode">Canonical uppercase jurisdiction code.</param>
    /// <param name="identifierType">Canonical uppercase identifier type.</param>
    /// <param name="normalizedIdentifier">Jurisdiction-normalized identifier value.</param>
    /// <param name="excludingIdentityId">Optional identity excluded from the lookup.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<bool> ExistsCurrentIdentifierAsync(string jurisdictionCode, string identifierType,
        string normalizedIdentifier, Guid? excludingIdentityId = null, CancellationToken cancellationToken = default);

    /// <summary>Adds a new legal identity aggregate to the current unit of work.</summary>
    Task AddAsync(TenantLegalIdentity identity, CancellationToken cancellationToken = default);
}
