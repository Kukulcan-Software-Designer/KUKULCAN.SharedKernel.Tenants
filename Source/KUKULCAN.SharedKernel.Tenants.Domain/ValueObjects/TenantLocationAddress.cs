using System.Globalization;

namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>Immutable structured postal address captured by a Tenant location version.</summary>
public sealed record TenantLocationAddress
{
    /// <summary>Gets the ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode { get; private init; } = string.Empty;
    /// <summary>Gets the state, province or administrative region.</summary>
    public string? AdministrativeArea { get; private init; }
    /// <summary>Gets the municipality or city.</summary>
    public string? Locality { get; private init; }
    /// <summary>Gets the district or dependent locality.</summary>
    public string? DependentLocality { get; private init; }
    /// <summary>Gets the postal code, preserved as text.</summary>
    public string? PostalCode { get; private init; }
    /// <summary>Gets the required primary street/address line.</summary>
    public string AddressLine1 { get; private init; } = string.Empty;
    /// <summary>Gets the optional second address line.</summary>
    public string? AddressLine2 { get; private init; }
    /// <summary>Gets the optional third address line.</summary>
    public string? AddressLine3 { get; private init; }

    private TenantLocationAddress() { }

    /// <summary>Creates a validated immutable structured address.</summary>
    public static TenantLocationAddress Create(string countryCode, string? administrativeArea,
        string? locality, string? dependentLocality, string? postalCode,
        string addressLine1, string? addressLine2, string? addressLine3)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        string normalizedCountryCode = countryCode.Trim();
        if (normalizedCountryCode.Length != 2 ||
            normalizedCountryCode.Any(character => character is < 'A' or > 'Z'))
            throw new ArgumentException("CountryCode must be an uppercase ISO 3166-1 alpha-2 code.", nameof(countryCode));
        try
        {
            if (!string.Equals(new RegionInfo(normalizedCountryCode).TwoLetterISORegionName,
                    normalizedCountryCode, StringComparison.Ordinal))
                throw new ArgumentException("CountryCode must identify an ISO 3166-1 alpha-2 region.", nameof(countryCode));
        }
        catch (ArgumentException exception) when (exception.ParamName != nameof(countryCode))
        {
            throw new ArgumentException("CountryCode must identify an ISO 3166-1 alpha-2 region.", nameof(countryCode), exception);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(addressLine1);
        return new TenantLocationAddress
        {
            CountryCode = normalizedCountryCode,
            AdministrativeArea = NormalizeOptional(administrativeArea),
            Locality = NormalizeOptional(locality),
            DependentLocality = NormalizeOptional(dependentLocality),
            PostalCode = NormalizeOptional(postalCode),
            AddressLine1 = addressLine1.Trim(),
            AddressLine2 = NormalizeOptional(addressLine2),
            AddressLine3 = NormalizeOptional(addressLine3)
        };
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
