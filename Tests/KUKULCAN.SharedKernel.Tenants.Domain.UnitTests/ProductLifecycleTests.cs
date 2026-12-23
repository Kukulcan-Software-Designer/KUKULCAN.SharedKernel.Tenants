using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>
/// Verifies Product creation, publication and lifecycle invariants.
/// </summary>
[TestFixture]
public sealed class ProductLifecycleTests
{
    private static Product CreateDraft() => Product.Create(
        Guid.NewGuid(),
        ProductCode.Create("ATLAS"),
        "Atlas",
        "Atlas product");

    /// <summary>Creates a product in Draft state with its initial version.</summary>
    [Test]
    public void Create_ValidData_StartsInDraft()
    {
        Product product = CreateDraft();

        Assert.Multiple(() =>
        {
            Assert.That(product.ProductId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(product.State, Is.EqualTo(ProductState.Draft));
            Assert.That(product.Version, Is.EqualTo(1));
            Assert.That(product.ProductCode.Value, Is.EqualTo("ATLAS"));
        });
    }

    /// <summary>Publication activates the product and increments its version.</summary>
    [Test]
    public void Publish_DraftProduct_TransitionsToActive()
    {
        Product product = CreateDraft();

        product.Publish();

        Assert.Multiple(() =>
        {
            Assert.That(product.State, Is.EqualTo(ProductState.Active));
            Assert.That(product.Version, Is.EqualTo(2));
        });
    }

    /// <summary>ProductCode can be changed before publication.</summary>
    [Test]
    public void ChangeCode_DraftProduct_ChangesCanonicalCode()
    {
        Product product = CreateDraft();

        product.ChangeCode(ProductCode.Create("ATLAS_NEXT"));

        Assert.That(product.ProductCode.Value, Is.EqualTo("ATLAS_NEXT"));
    }

    /// <summary>ProductCode cannot be changed after publication.</summary>
    [Test]
    public void ChangeCode_PublishedProduct_ThrowsInvalidOperationException()
    {
        Product product = CreateDraft();
        product.Publish();

        Assert.Throws<InvalidOperationException>(() => product.ChangeCode(ProductCode.Create("ATLAS_NEXT")));
    }

    /// <summary>Publication cannot be repeated.</summary>
    [Test]
    public void Publish_ActiveProduct_ThrowsInvalidOperationException()
    {
        Product product = CreateDraft();
        product.Publish();

        Assert.Throws<InvalidOperationException>(product.Publish);
    }

    /// <summary>An active product can be deactivated.</summary>
    [Test]
    public void Deactivate_ActiveProduct_TransitionsToInactive()
    {
        Product product = CreateDraft();
        product.Publish();

        product.Deactivate();

        Assert.That(product.State, Is.EqualTo(ProductState.Inactive));
    }

    /// <summary>An inactive product can be reactivated without changing its identity.</summary>
    [Test]
    public void Reactivate_InactiveProduct_TransitionsToActive()
    {
        Product product = CreateDraft();
        product.Publish();
        product.Deactivate();

        product.Reactivate();

        Assert.Multiple(() =>
        {
            Assert.That(product.State, Is.EqualTo(ProductState.Active));
            Assert.That(product.ProductCode.Value, Is.EqualTo("ATLAS"));
        });
    }

    /// <summary>Published descriptive attributes remain editable and increment the version.</summary>
    [Test]
    public void UpdateDetails_PublishedProduct_UpdatesDescriptionAndVersion()
    {
        Product product = CreateDraft();
        product.Publish();

        product.UpdateDetails("Atlas Enterprise", "Updated description");

        Assert.Multiple(() =>
        {
            Assert.That(product.Name, Is.EqualTo("Atlas Enterprise"));
            Assert.That(product.Description, Is.EqualTo("Updated description"));
            Assert.That(product.Version, Is.EqualTo(3));
        });
    }

    /// <summary>A null product code is rejected during creation.</summary>
    [Test]
    public void Create_NullProductCode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Product.Create(
            Guid.NewGuid(), null!, "Atlas", null));
    }

    /// <summary>A draft product cannot be deactivated before publication.</summary>
    [Test]
    public void Deactivate_DraftProduct_ThrowsInvalidOperationException()
    {
        Product product = CreateDraft();

        Assert.Throws<InvalidOperationException>(product.Deactivate);
    }

    /// <summary>Creation rejects an empty product identifier.</summary>
    [Test]
    public void Create_EmptyIdentifier_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Product.Create(
            Guid.Empty,
            ProductCode.Create("ATLAS"),
            "Atlas",
            null));
    }

    /// <summary>Creation rejects a blank product name.</summary>
    [Test]
    public void Create_BlankName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Product.Create(
            Guid.NewGuid(),
            ProductCode.Create("ATLAS"),
            " ",
            null));
    }
}
