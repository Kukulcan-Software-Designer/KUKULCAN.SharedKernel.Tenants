using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies canonical deployment code validation.</summary>
[TestFixture]
public sealed class DeploymentCodeTests
{
    /// <summary>Valid codes are normalized to uppercase ASCII.</summary>
    [TestCase("atlas", "ATLAS")]
    [TestCase("Atlas.Core_2", "ATLAS.CORE_2")]
    [TestCase("D1", "D1")]
    public void Create_ValidCode_ReturnsCanonicalValue(string input, string expected)
    {
        Assert.That(DeploymentCode.Create(input).Value, Is.EqualTo(expected));
    }

    /// <summary>Codes at the maximum length are accepted.</summary>
    [Test]
    public void Create_64Characters_AcceptsCode()
    {
        Assert.That(DeploymentCode.Create(new string('A', 64)).Value, Has.Length.EqualTo(64));
    }

    /// <summary>Empty, oversized and unsupported values are rejected.</summary>
    [TestCase("")]
    [TestCase("ATLAS-CORE")]
    [TestCase("ATLAS CORE")]
    [TestCase("ÁTLAS")]
    public void Create_InvalidCode_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => DeploymentCode.Create(input));
    }

    /// <summary>Null input is rejected.</summary>
    [Test]
    public void Create_Null_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DeploymentCode.Create(null!));
    }

    /// <summary>Codes longer than 64 characters are rejected.</summary>
    [Test]
    public void Create_65Characters_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => DeploymentCode.Create(new string('A', 65)));
    }
}
