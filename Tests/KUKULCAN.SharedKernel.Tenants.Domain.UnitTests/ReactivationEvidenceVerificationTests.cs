using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies the combined authoritative cause and evidence outcome.</summary>
[TestFixture]
public sealed class ReactivationEvidenceVerificationTests
{
    /// <summary>Verifies the result is valid only when both cause and evidence checks succeed.</summary>
    [Test]
    public void IsValid_CauseResolvedAndEveryReferenceValid_ReturnsTrue()
    {
        ReactivationEvidenceVerification verification = new(true, true);

        Assert.That(verification.IsValid, Is.True);
    }

    /// <summary>Verifies any failed cause or evidence check makes the combined result invalid.</summary>
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(false, false)]
    public void IsValid_CauseOrEvidenceInvalid_ReturnsFalse(bool causeResolved, bool referencesValid)
    {
        ReactivationEvidenceVerification verification = new(causeResolved, referencesValid);

        Assert.That(verification.IsValid, Is.False);
    }
}
