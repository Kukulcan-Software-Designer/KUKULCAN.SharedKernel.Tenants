using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.CreateProduct;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.PublishProduct;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;

[TestFixture]
public sealed class ApplicationTransactionTests
{
    [Test]
    public async Task PublishProduct_WritesAuditBeforeSaveAndCommitsAsOneTransaction()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var order = new List<string>();
        var products = new Mock<IProductRepository>();
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct))
            .Callback(() => order.Add("begin")).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), LifecycleTestContext.Ct))
            .Callback(() => order.Add("audit")).Returns(Task.CompletedTask);
        uow.Setup(x => x.SaveChangesAsync(LifecycleTestContext.Ct))
            .Callback(() => order.Add("save")).ReturnsAsync(1);
        uow.Setup(x => x.CommitTransactionAsync(LifecycleTestContext.Ct))
            .Callback(() => order.Add("commit")).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct))
            .Callback(() => order.Add("end")).Returns(Task.CompletedTask);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Publish"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(order, Is.EqualTo(new[] { "begin", "audit", "save", "commit", "end" }));
    }

    [Test]
    public void PublishProduct_AuditWriteFails_RollsBackAndDoesNotCommit()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), LifecycleTestContext.Ct))
            .ThrowsAsync(new InvalidOperationException("Audit persistence failed."));

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Assert.ThrowsAsync<InvalidOperationException>(() => sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Publish"),
            LifecycleTestContext.Ct));

        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task PublishProduct_StaleExpectedVersion_ReturnsConcurrencyFailureBeforeTransaction()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version + 1, LifecycleTestContext.Actor, "Stale request"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(product.State, Is.EqualTo(ProductState.Draft));
        uow.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Test]
    public void PublishProduct_SaveChangesFails_RollsBackAndDoesNotCommit()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.SaveChangesAsync(LifecycleTestContext.Ct)).ThrowsAsync(new InvalidOperationException("Database write failed."));
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Assert.ThrowsAsync<InvalidOperationException>(() => sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Publish"),
            LifecycleTestContext.Ct));

        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }


    [Test]
    public async Task CreateProduct_OptimisticConcurrencyConflict_ReturnsFailureAndRollsBack()
    {
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.ExistsByCodeAsync("ATLAS", LifecycleTestContext.Ct)).ReturnsAsync(false);
        products.Setup(x => x.AddAsync(It.IsAny<Product>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.SaveChangesAsync(LifecycleTestContext.Ct))
            .ThrowsAsync(new KUKULCAN.SharedKernel.Exceptions.ConcurrencyException(
                new Error("Product.ConcurrencyConflict", "The Product was modified concurrently.")));
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new CreateProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateProductCommand("ATLAS", "Atlas", "ERP", LifecycleTestContext.Actor, "Concurrent create"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }


    [Test]
    public async Task PublishProduct_OptimisticConcurrencyConflict_ReturnsFailureAndRollsBack()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Draft);
        var products = new Mock<IProductRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.SaveChangesAsync(LifecycleTestContext.Ct))
            .ThrowsAsync(new KUKULCAN.SharedKernel.Exceptions.ConcurrencyException(
                new Error("Product.ConcurrencyConflict", "The Product was modified concurrently.")));
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new PublishProductCommandHandler(products.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishProductCommand(product.ProductId, product.Version, LifecycleTestContext.Actor, "Concurrent publish"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        uow.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
