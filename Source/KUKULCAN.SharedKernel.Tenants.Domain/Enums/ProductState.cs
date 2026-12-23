namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>
/// Defines the lifecycle state of a product in the catalogue.
/// </summary>
public enum ProductState
{
    /// <summary>The product is being prepared and has not been published.</summary>
    Draft = 0,

    /// <summary>The product has been published and is operational.</summary>
    Active = 1,

    /// <summary>The published product is temporarily unavailable for new operations.</summary>
    Inactive = 2
}
