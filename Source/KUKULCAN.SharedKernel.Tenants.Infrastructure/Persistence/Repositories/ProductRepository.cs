using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of the Product repository port.</summary>
public sealed class ProductRepository(TenantsDbContext context) : IProductRepository
{
    private readonly TenantsDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public Task<Product?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
        => _context.Products.SingleOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(string canonicalCode, CancellationToken cancellationToken = default)
    {
        ProductCode code = ProductCode.Create(canonicalCode);
        return _context.Products.AnyAsync(product => product.ProductCode == code, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        await _context.Products.AddAsync(product, cancellationToken).ConfigureAwait(false);
    }
}
