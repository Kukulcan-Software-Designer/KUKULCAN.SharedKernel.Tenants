using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>
/// Verifies Deployment preparation, publication and lifecycle invariants.
/// </summary>
[TestFixture]
public sealed class DeploymentLifecycleTests
{
    private static Deployment CreateDraft() => Deployment.Create(
        Guid.NewGuid(),
        Guid.NewGuid(),
        DeploymentCode.Create("ATLAS_SAAS"),
        DeploymentType.SaaS);

    /// <summary>A deployment starts in Draft with immutable product and type identity.</summary>
    [Test]
    public void Create_ValidData_StartsInDraft()
    {
        Guid productId = Guid.NewGuid();
        Deployment deployment = Deployment.Create(
            Guid.NewGuid(), productId, DeploymentCode.Create("ATLAS"), DeploymentType.SaaS);

        Assert.Multiple(() =>
        {
            Assert.That(deployment.DeploymentId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(deployment.State, Is.EqualTo(DeploymentState.Draft));
            Assert.That(deployment.ProductId, Is.EqualTo(productId));
            Assert.That(deployment.DeploymentType, Is.EqualTo(DeploymentType.SaaS));
            Assert.That(deployment.Version, Is.EqualTo(1));
        });
    }

    /// <summary>Publication activates the deployment.</summary>
    [Test]
    public void Publish_DraftDeployment_TransitionsToActive()
    {
        Deployment deployment = CreateDraft();

        deployment.Publish();

        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Active));
    }

    /// <summary>DeploymentCode can be changed before publication.</summary>
    [Test]
    public void ChangeCode_DraftDeployment_ChangesCanonicalCode()
    {
        Deployment deployment = CreateDraft();

        deployment.ChangeCode(DeploymentCode.Create("ATLAS_PRIMARY"));

        Assert.That(deployment.DeploymentCode.Value, Is.EqualTo("ATLAS_PRIMARY"));
    }

    /// <summary>DeploymentCode cannot be changed after publication.</summary>
    [Test]
    public void ChangeCode_PublishedDeployment_ThrowsInvalidOperationException()
    {
        Deployment deployment = CreateDraft();
        deployment.Publish();

        Assert.Throws<InvalidOperationException>(() => deployment.ChangeCode(DeploymentCode.Create("ATLAS_NEXT")));
    }

    /// <summary>DeploymentType cannot be changed after creation.</summary>
    [Test]
    public void DeploymentType_IsReadOnly()
    {
        Deployment deployment = CreateDraft();

        Assert.That(typeof(Deployment).GetProperty(nameof(Deployment.DeploymentType))!.SetMethod, Is.Null);
    }

    /// <summary>A deployment can be deactivated and reactivated.</summary>
    [Test]
    public void DeactivateAndReactivate_PublishedDeployment_RestoresActiveState()
    {
        Deployment deployment = CreateDraft();
        deployment.Publish();

        deployment.Deactivate();
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Inactive));

        deployment.Reactivate();
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Active));
    }

    /// <summary>Creation rejects an undefined deployment profile.</summary>
    [Test]
    public void Create_UndefinedDeploymentType_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Deployment.Create(
            Guid.NewGuid(), Guid.NewGuid(), DeploymentCode.Create("ATLAS"), (DeploymentType)99));
    }

    /// <summary>Creation rejects a null deployment code.</summary>
    [Test]
    public void Create_NullDeploymentCode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Deployment.Create(
            Guid.NewGuid(), Guid.NewGuid(), null!, DeploymentType.SaaS));
    }

    /// <summary>A draft deployment cannot be deactivated.</summary>
    [Test]
    public void Deactivate_DraftDeployment_ThrowsInvalidOperationException()
    {
        Deployment deployment = CreateDraft();

        Assert.Throws<InvalidOperationException>(deployment.Deactivate);
    }

    /// <summary>Creation rejects empty deployment and product identifiers.</summary>
    [TestCase(true, false)]
    [TestCase(false, true)]
    public void Create_EmptyIdentifier_ThrowsArgumentException(bool emptyDeploymentId, bool emptyProductId)
    {
        Assert.Throws<ArgumentException>(() => Deployment.Create(
            emptyDeploymentId ? Guid.Empty : Guid.NewGuid(),
            emptyProductId ? Guid.Empty : Guid.NewGuid(),
            DeploymentCode.Create("ATLAS"),
            DeploymentType.SaaS));
    }
}
