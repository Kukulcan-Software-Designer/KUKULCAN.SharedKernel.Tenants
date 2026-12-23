using KUKULCAN.SharedKernel.Tenants.Domain.Entities;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Persistence port for Product aggregates.</summary>
public interface IProductRepository
{
    /// <summary>Loads a Product aggregate for modification within the current unit of work.</summary>
    Task<Product?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the canonical ProductCode in the catalogue. Infrastructure must apply provider-independent
    /// equality semantics matching the uppercase ASCII code contract.
    /// </summary>
    Task<bool> ExistsByCodeAsync(string canonicalCode, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Product aggregate to the current unit of work.</summary>
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
}
