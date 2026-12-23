using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.CreateDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.DeactivateDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.PublishDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.ReactivateDeployment;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;

[TestFixture]
public sealed class DeploymentLifecycleCommandHandlerTests
{
    [Test]
    public async Task CreateDeployment_ActiveProductAndUniqueCode_CreatesDraftAndAudits()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.ExistsByCodeAsync(product.ProductId, "PRIMARY", LifecycleTestContext.Ct)).ReturnsAsync(false);
        deployments.Setup(x => x.ExistsSaaSDeploymentAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(false);
        deployments.Setup(x => x.AddAsync(It.IsAny<Deployment>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new CreateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateDeploymentCommand(product.ProductId, "PRIMARY", DeploymentType.SaaS,
                LifecycleTestContext.Actor, "Initial deployment"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        deployments.Verify(x => x.AddAsync(It.Is<Deployment>(d =>
            d.State == DeploymentState.Draft && d.ProductId == product.ProductId), LifecycleTestContext.Ct), Times.Once);
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e =>
            e.EventType == "DeploymentCreated" && e.Reason == "Initial deployment"), LifecycleTestContext.Ct), Times.Once);
        uow.Verify(x => x.CommitTransactionAsync(LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task CreateDeployment_DuplicateCode_ReturnsConflictWithoutPersisting()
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
        deployments.Setup(x => x.ExistsByCodeAsync(product.ProductId, "PRIMARY", LifecycleTestContext.Ct)).ReturnsAsync(true);

        var sut = new CreateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateDeploymentCommand(product.ProductId, "PRIMARY", DeploymentType.OnPremises,
                LifecycleTestContext.Actor, "Duplicate"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        deployments.Verify(x => x.AddAsync(It.IsAny<Deployment>(), It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCase(ProductState.Draft)]
    [TestCase(ProductState.Inactive)]
    public async Task CreateDeployment_NonActiveProduct_ReturnsFailure(ProductState state)
    {
        Product product = LifecycleTestContext.CreateProduct(state: state);
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);

        var sut = new CreateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateDeploymentCommand(product.ProductId, "PRIMARY", DeploymentType.OnPremises,
                LifecycleTestContext.Actor, "Invalid owner"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        deployments.Verify(x => x.AddAsync(It.IsAny<Deployment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateDeployment_SaaSDeploymentAlreadyExists_EvenIfInactive_ReturnsConflict()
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
        deployments.Setup(x => x.ExistsByCodeAsync(product.ProductId, "SECONDARY", LifecycleTestContext.Ct)).ReturnsAsync(false);
        deployments.Setup(x => x.ExistsSaaSDeploymentAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(true);

        var sut = new CreateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateDeploymentCommand(product.ProductId, "SECONDARY", DeploymentType.SaaS,
                LifecycleTestContext.Actor, "Second SaaS deployment"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        deployments.Verify(x => x.AddAsync(It.IsAny<Deployment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task PublishDeployment_ActiveOwner_PublishesAndAudits()
    {
        Product product = LifecycleTestContext.CreateProduct();
        Deployment deployment = LifecycleTestContext.CreateDeployment(
            product.ProductId, state: DeploymentState.Draft);
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.GetByIdAsync(deployment.DeploymentId, LifecycleTestContext.Ct)).ReturnsAsync(deployment);

        var sut = new PublishDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishDeploymentCommand(deployment.DeploymentId, deployment.Version,
                LifecycleTestContext.Actor, "Publish"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Active));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "DeploymentPublished"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task PublishDeployment_InactiveOwner_ReturnsFailureWithoutMutation()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Inactive);
        Deployment deployment = LifecycleTestContext.CreateDeployment(
            product.ProductId, state: DeploymentState.Draft);
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.GetByIdAsync(deployment.DeploymentId, LifecycleTestContext.Ct)).ReturnsAsync(deployment);

        var sut = new PublishDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new PublishDeploymentCommand(deployment.DeploymentId, deployment.Version,
                LifecycleTestContext.Actor, "Owner inactive"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Draft));
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task DeactivateDeployment_ActiveDeployment_DeactivatesAndAudits()
    {
        Product product = LifecycleTestContext.CreateProduct();
        Deployment deployment = LifecycleTestContext.CreateDeployment(product.ProductId);
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        deployments.Setup(x => x.GetByIdAsync(deployment.DeploymentId, LifecycleTestContext.Ct)).ReturnsAsync(deployment);

        var sut = new DeactivateDeploymentCommandHandler(deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new DeactivateDeploymentCommand(deployment.DeploymentId, deployment.Version,
                LifecycleTestContext.Actor, "Deployment retired"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Inactive));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "DeploymentDeactivated"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task ReactivateDeployment_InactiveDeploymentAndActiveOwner_Reactivates()
    {
        Product product = LifecycleTestContext.CreateProduct();
        Deployment deployment = LifecycleTestContext.CreateDeployment(
            product.ProductId, state: DeploymentState.Inactive);
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.GetByIdAsync(deployment.DeploymentId, LifecycleTestContext.Ct)).ReturnsAsync(deployment);

        var sut = new ReactivateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new ReactivateDeploymentCommand(deployment.DeploymentId, deployment.Version,
                LifecycleTestContext.Actor, "Deployment restored"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Active));
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "DeploymentReactivated"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task ReactivateDeployment_InactiveOwner_ReturnsFailureWithoutMutation()
    {
        Product product = LifecycleTestContext.CreateProduct(state: ProductState.Inactive);
        Deployment deployment = LifecycleTestContext.CreateDeployment(
            product.ProductId, state: DeploymentState.Inactive);
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        uow.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        uow.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.GetByIdAsync(deployment.DeploymentId, LifecycleTestContext.Ct)).ReturnsAsync(deployment);

        var sut = new ReactivateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result result = await sut.Handle(
            new ReactivateDeploymentCommand(deployment.DeploymentId, deployment.Version,
                LifecycleTestContext.Actor, "Owner inactive"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(deployment.State, Is.EqualTo(DeploymentState.Inactive));
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Test]
    public async Task CreateDeployment_OnPremises_AllowsMultipleDeploymentsForSameProduct()
    {
        Product product = LifecycleTestContext.CreateProduct();
        var products = new Mock<IProductRepository>();
        var deployments = new Mock<IDeploymentRepository>();
        var uow = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>();
        LifecycleTestContext.SetupSuccessfulTransaction(uow);
        LifecycleTestContext.SetupAudit(audit);
        products.Setup(x => x.GetByIdAsync(product.ProductId, LifecycleTestContext.Ct)).ReturnsAsync(product);
        deployments.Setup(x => x.ExistsByCodeAsync(product.ProductId, "LOCAL_02", LifecycleTestContext.Ct)).ReturnsAsync(false);
        deployments.Setup(x => x.AddAsync(It.IsAny<Deployment>(), LifecycleTestContext.Ct)).Returns(Task.CompletedTask);

        var sut = new CreateDeploymentCommandHandler(products.Object, deployments.Object, uow.Object, audit.Object);
        Result<Guid> result = await sut.Handle(
            new CreateDeploymentCommand(product.ProductId, "LOCAL_02", DeploymentType.OnPremises,
                LifecycleTestContext.Actor, "Additional local installation"),
            LifecycleTestContext.Ct);

        Assert.That(result.IsSuccess, Is.True);
        deployments.Verify(x => x.ExistsSaaSDeploymentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        deployments.Verify(x => x.AddAsync(It.Is<Deployment>(d => d.DeploymentType == DeploymentType.OnPremises), LifecycleTestContext.Ct), Times.Once);
    }

}
