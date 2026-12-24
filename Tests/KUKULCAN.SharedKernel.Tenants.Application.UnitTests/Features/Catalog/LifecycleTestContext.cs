using NUnit.Framework;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;

internal static class LifecycleTestContext
{
    public static readonly CancellationToken Ct = CancellationToken.None;

    public static AuditActorSnapshot Actor => new("HUMAN", "user-001", "Auth", "Test User");

    public static Product CreateProduct(string code = "ATLAS", ProductState state = ProductState.Active)
    {
        Product product = Product.Create(Guid.NewGuid(), ProductCode.Create(code), "Atlas", "Test product");
        if (state is ProductState.Active)
            product.Publish();
        else if (state is ProductState.Inactive)
        {
            product.Publish();
            product.Deactivate();
        }

        return product;
    }

    public static Deployment CreateDeployment(
        Guid productId, string code = "PRIMARY",
        DeploymentType type = DeploymentType.SaaS,
        DeploymentState state = DeploymentState.Active)
    {
        Deployment deployment = Deployment.Create(
            Guid.NewGuid(), productId, DeploymentCode.Create(code), type);
        if (state is DeploymentState.Active)
            deployment.Publish();
        else if (state is DeploymentState.Inactive)
        {
            deployment.Publish();
            deployment.Deactivate();
        }

        return deployment;
    }

    public static Mock<IUnitOfWork> UnitOfWork() => new(MockBehavior.Strict);

    public static void SetupSuccessfulTransaction(Mock<IUnitOfWork> unitOfWork)
    {
        unitOfWork.Setup(x => x.BeginTransactionAsync(Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);
        unitOfWork.Setup(x => x.CommitTransactionAsync(Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(Ct)).Returns(Task.CompletedTask);
    }

    public static void SetupFailedTransaction(Mock<IUnitOfWork> unitOfWork)
    {
        unitOfWork.Setup(x => x.BeginTransactionAsync(Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.RollbackTransactionAsync(Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(Ct)).Returns(Task.CompletedTask);
    }

    public static void SetupAudit(Mock<IAuditEventWriter> audit)
    {
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), Ct)).Returns(Task.CompletedTask);
    }
}
