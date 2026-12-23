using NUnit.Framework;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.CreateProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.DeactivateProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.PublishProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.ReactivateProduct;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using Moq;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;

[TestFixture]
public sealed class ProductLifecycleCommandHandlerTests
{
    [Test]
    public async Task CreateProduct_UniqueCode_CreatesDraftAndWritesAuditInTransaction()
    {
        var products = new Mock<IProductRepository>(MockBehavior.Strict);
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.ExistsByCodeAsync(It.IsAny<string>(), LifecycleTestContext.Ct)).ReturnsAsync(false);
        products.Setup(x => x.AddAsync(It.IsAny<Product>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new CreateProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateProductCommand("ATLAS", "Atlas", "ERP", LifecycleTestContext.Actor, "Initial registration"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        products.Verify(x => x.AddAsync(It.Is<Product>(p => p.State == ProductState.Draft), LifecycleTestContext.Ct), Times.Once);
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e =>
            e.AggregateType == "Product" && e.AggregateId == result.Value &&
            e.EventType == "ProductCreated" && e.Actor == LifecycleTestContext.Actor &&
            e.Reason == "Initial registration" && e.PreviousValues == "{}" &&
            e.NewValues.Contains("\"State\":\"Draft\"")), LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.BeginTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task CreateProduct_DuplicateCode_ReturnsConflictWithoutWriting()
    {
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        products.Setup(x => x.ExistsByCodeAsync("ATLAS", LifecycleTestContext.Ct)).ReturnsAsync(true);

        var sut = new CreateProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateProductCommand("ATLAS", "Atlas", null, LifecycleTestContext.Actor, "Duplicate"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        products.Verify(x => x.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.BeginTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task PublishProduct_DraftProduct_PublishesAndAudits()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Go live"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Active));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "ProductPublished"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task PublishProduct_AlreadyPublished_ReturnsFailureWithoutAudit()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Invalid repeat"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task DeactivateProduct_NoActiveDeployments_DeactivatesWithoutCascade()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.HasActiveDeploymentsAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(false);

        var sut = new DeactivateProductCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new DeactivateProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Retired product"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Inactive));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "ProductDeactivated"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task DeactivateProduct_ActiveDeploymentExists_ReturnsConflictAndDoesNotCascade()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.HasActiveDeploymentsAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(true);

        var sut = new DeactivateProductCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new DeactivateProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Blocked"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Active));
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.BeginTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task ReactivateProduct_InactiveProduct_ReactivatesAndAudits()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Inactive);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new ReactivateProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new ReactivateProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Renewed"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Active));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "ProductReactivated"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task ReactivateProduct_ActiveProduct_ReturnsFailureWithoutAudit()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new ReactivateProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new ReactivateProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Invalid repeat"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Active));
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
