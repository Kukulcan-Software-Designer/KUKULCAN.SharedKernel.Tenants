using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>
/// Represents a product registered in a Tenants catalogue.
/// </summary>
public sealed class Product
{
    /// <summary>Gets the permanent product identifier.</summary>
    public Guid ProductId { get; }

    /// <summary>Gets the canonical business code.</summary>
    public ProductCode ProductCode { get; private set; }

    /// <summary>Gets the product name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the optional product description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the current lifecycle state.</summary>
    public ProductState State { get; private set; }

    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }

    private Product(Guid productId, ProductCode productCode, string name, string? description)
    {
        ProductId = productId;
        ProductCode = productCode;
        Name = name;
        Description = description;
        State = ProductState.Draft;
        Version = 1;
    }

    /// <summary>
    /// Creates a product in Draft state.
    /// </summary>
    /// <param name="productId">The permanent product identifier.</param>
    /// <param name="productCode">The canonical product code.</param>
    /// <param name="name">The product name.</param>
    /// <param name="description">The optional product description.</param>
    /// <returns>A new unpublished product.</returns>
    public static Product Create(Guid productId, ProductCode productCode, string name, string? description)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        }

        ArgumentNullException.ThrowIfNull(productCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Product(productId, productCode, name, description);
    }

    /// <summary>
    /// Changes the product code while the product is still a draft.
    /// </summary>
    /// <param name="productCode">The replacement canonical code.</param>
    public void ChangeCode(ProductCode productCode)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(productCode);

        ProductCode = productCode;
        IncrementVersion();
    }

    /// <summary>
    /// Updates descriptive product attributes.
    /// </summary>
    /// <param name="name">The new product name.</param>
    /// <param name="description">The new optional description.</param>
    public void UpdateDetails(string name, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name;
        Description = description;
        IncrementVersion();
    }

    /// <summary>
    /// Publishes a draft product, making its code immutable.
    /// </summary>
    public void Publish()
    {
        EnsureState(ProductState.Draft, "Only a draft product can be published.");

        State = ProductState.Active;
        IncrementVersion();
    }

    /// <summary>
    /// Deactivates a published product.
    /// </summary>
    public void Deactivate()
    {
        EnsureState(ProductState.Active, "Only an active product can be deactivated.");

        State = ProductState.Inactive;
        IncrementVersion();
    }

    /// <summary>
    /// Reactivates a previously published product.
    /// </summary>
    public void Reactivate()
    {
        EnsureState(ProductState.Inactive, "Only an inactive product can be reactivated.");

        State = ProductState.Active;
        IncrementVersion();
    }

    private void EnsureDraft()
    {
        EnsureState(ProductState.Draft, "ProductCode is immutable after publication.");
    }

    private void EnsureState(ProductState expected, string message)
    {
        if (State != expected)
        {
            throw new InvalidOperationException(message);
        }
    }

    private void IncrementVersion()
    {
        Version = checked(Version + 1);
    }
}
