namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>
/// Represents the canonical business code of a KUKULCAN product.
/// </summary>
public sealed record ProductCode
{
    /// <summary>
    /// Gets the canonical uppercase ASCII representation.
    /// </summary>
    public string Value { get; }

    private ProductCode(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Creates a canonical product code.
    /// </summary>
    /// <param name="value">The input product code.</param>
    /// <returns>The canonical product code.</returns>
    /// <exception cref="ArgumentNullException">The input is null.</exception>
    /// <exception cref="ArgumentException">The input is empty, too long or contains unsupported characters.</exception>
    public static ProductCode Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length is < 1 or > 64)
        {
            throw new ArgumentException("A product code must contain between 1 and 64 characters.", nameof(value));
        }

        char[] canonicalCharacters = new char[value.Length];

        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];

            if (character is >= 'a' and <= 'z')
            {
                canonicalCharacters[index] = (char)(character - ('a' - 'A'));
                continue;
            }

            if (character is >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_')
            {
                canonicalCharacters[index] = character;
                continue;
            }

            throw new ArgumentException(
                "A product code may contain only ASCII letters, digits, dots and underscores.",
                nameof(value));
        }

        return new ProductCode(new string(canonicalCharacters));
    }
}
