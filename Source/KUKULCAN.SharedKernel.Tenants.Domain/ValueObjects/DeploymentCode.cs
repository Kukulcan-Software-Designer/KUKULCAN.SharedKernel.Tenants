namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>
/// Represents the canonical business code of a Deployment.
/// </summary>
public sealed record DeploymentCode
{
    /// <summary>Gets the canonical uppercase ASCII representation.</summary>
    public string Value { get; }

    private DeploymentCode(string value) => Value = value;

    /// <summary>Creates a canonical deployment code.</summary>
    /// <param name="value">The input deployment code.</param>
    /// <returns>The canonical deployment code.</returns>
    public static DeploymentCode Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length is < 1 or > 64)
        {
            throw new ArgumentException("A deployment code must contain between 1 and 64 characters.", nameof(value));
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
                "A deployment code may contain only ASCII letters, digits, dots and underscores.",
                nameof(value));
        }

        return new DeploymentCode(new string(canonicalCharacters));
    }
}
