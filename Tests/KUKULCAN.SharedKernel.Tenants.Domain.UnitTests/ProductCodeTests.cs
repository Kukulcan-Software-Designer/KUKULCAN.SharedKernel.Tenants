using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>
/// Verifies the canonical representation and validation rules of ProductCode.
/// </summary>
[TestFixture]
public sealed class ProductCodeTests
{
    /// <summary>Verifies canonical uppercase normalization for valid product codes.</summary>
    [TestCase("atlas", "ATLAS")]
    [TestCase("Atlas.Core_2", "ATLAS.CORE_2")]
    [TestCase("A1", "A1")]
    public void Create_WithValidCode_ReturnsCanonicalUppercaseValue(string input, string expected)
    {
        ProductCode code = ProductCode.Create(input);

        Assert.That(code.Value, Is.EqualTo(expected));
    }

    /// <summary>Accepts a code at the maximum permitted length.</summary>
    [Test]
    public void Create_WithMaximumLengthCode_Accepts64Characters()
    {
        string input = new('a', 64);

        ProductCode code = ProductCode.Create(input);

        Assert.That(code.Value, Has.Length.EqualTo(64));
    }

    /// <summary>Rejects empty codes and characters outside the canonical alphabet.</summary>
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("ATLAS-CORE")]
    [TestCase("ATLAS CORE")]
    [TestCase("ATLAS/CORE")]
    [TestCase("ÁTLAS")]
    public void Create_WithInvalidCode_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => ProductCode.Create(input));
    }

    /// <summary>Rejects a null input.</summary>
    [Test]
    public void Create_WithNullCode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProductCode.Create(null!));
    }

    /// <summary>Rejects a code longer than the permitted maximum.</summary>
    [Test]
    public void Create_WithMoreThan64Characters_ThrowsArgumentException()
    {
        string input = new('A', 65);

        Assert.Throws<ArgumentException>(() => ProductCode.Create(input));
    }
}
