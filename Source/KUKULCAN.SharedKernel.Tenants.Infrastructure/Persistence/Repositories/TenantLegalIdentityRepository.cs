using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of the Tenant legal identity repository port.</summary>
public sealed class TenantLegalIdentityRepository(TenantsDbContext context) : ITenantLegalIdentityRepository
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public Task<TenantLegalIdentity?> GetByIdAsync(Guid tenantLegalIdentityId,
        CancellationToken cancellationToken = default)
        => _context.TenantLegalIdentities.IgnoreQueryFilters()
            .Include(identity => identity.Versions)
            .SingleOrDefaultAsync(identity => identity.TenantLegalIdentityId == tenantLegalIdentityId,
                cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsCurrentIdentifierAsync(string jurisdictionCode, string identifierType,
        string normalizedIdentifier, Guid? excludingIdentityId = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jurisdictionCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(identifierType);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedIdentifier);
        string canonicalJurisdiction = jurisdictionCode.Trim().ToUpperInvariant();
        string canonicalType = identifierType.Trim().ToUpperInvariant();
        return _context.TenantLegalIdentityVersions.IgnoreQueryFilters().AnyAsync(version =>
            version.JurisdictionCode == canonicalJurisdiction &&
            version.IdentifierType == canonicalType &&
            version.CurrentNormalizedIdentifier == normalizedIdentifier &&
            (excludingIdentityId == null || version.TenantLegalIdentityId != excludingIdentityId),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(TenantLegalIdentity identity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(identity);
        await _context.TenantLegalIdentities.AddAsync(identity, cancellationToken).ConfigureAwait(false);
    }
}
