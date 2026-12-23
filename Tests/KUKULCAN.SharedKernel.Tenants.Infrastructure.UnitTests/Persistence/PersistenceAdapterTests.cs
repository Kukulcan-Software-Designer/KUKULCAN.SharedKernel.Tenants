using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class PersistenceAdapterTests
{
    [Test]
    public async Task ProductRepository_PersistsAndFindsCanonicalCode()
    {
        await using TestTenantsDbContext context = new(Guid.NewGuid().ToString());
        var repository = new ProductRepository(context);
        Product product = Product.Create(Guid.NewGuid(), ProductCode.Create("atlas.erp"), "Atlas", null);

        Assert.That(await repository.ExistsByCodeAsync("ATLAS.ERP"), Is.False);
        await repository.AddAsync(product);
        await context.SaveChangesAsync();

        Assert.That(await repository.ExistsByCodeAsync("ATLAS.ERP"), Is.True);
        Assert.That((await repository.GetByIdAsync(product.ProductId))!.ProductCode.Value, Is.EqualTo("ATLAS.ERP"));
    }

    [Test]
    public async Task DeploymentRepository_TracksSaaSReservationAcrossLifecycleStates()
    {
        await using TestTenantsDbContext context = new(Guid.NewGuid().ToString());
        var products = new ProductRepository(context);
        var deployments = new DeploymentRepository(context);
        Product product = Product.Create(Guid.NewGuid(), ProductCode.Create("ATLAS"), "Atlas", null);
        await products.AddAsync(product);
        Deployment deployment = Deployment.Create(Guid.NewGuid(), product.ProductId,
            DeploymentCode.Create("PRIMARY"), DeploymentType.SaaS);
        deployment.Publish();
        deployment.Deactivate();
        await deployments.AddAsync(deployment);
        await context.SaveChangesAsync();

        Assert.That(await deployments.ExistsSaaSDeploymentAsync(product.ProductId), Is.True);
        Assert.That(await deployments.HasActiveDeploymentsAsync(product.ProductId), Is.False);
        Assert.That(await deployments.ExistsByCodeAsync(product.ProductId, "PRIMARY"), Is.True);
    }

    [Test]
    public async Task DeploymentRepository_AllowsMultipleOnPremDeploymentsWithoutSaaSReservation()
    {
        await using TestTenantsDbContext context = new(Guid.NewGuid().ToString());
        var repository = new DeploymentRepository(context);
        Guid productId = Guid.NewGuid();
        await new ProductRepository(context).AddAsync(
            Product.Create(productId, ProductCode.Create("ATLAS"), "Atlas", null));
        await repository.AddAsync(Deployment.Create(Guid.NewGuid(), productId,
            DeploymentCode.Create("CUSTOMER_A"), DeploymentType.OnPremises));
        await repository.AddAsync(Deployment.Create(Guid.NewGuid(), productId,
            DeploymentCode.Create("CUSTOMER_B"), DeploymentType.OnPremises));
        await context.SaveChangesAsync();

        Assert.That(await repository.ExistsSaaSDeploymentAsync(productId), Is.False);
        Assert.That(await repository.ExistsByCodeAsync(productId, "CUSTOMER_A"), Is.True);
        Assert.That(await repository.ExistsByCodeAsync(productId, "CUSTOMER_B"), Is.True);
    }

    [Test]
    public async Task AuditEventWriter_AllocatesIndependentMonotonicSequencesPerAggregate()
    {
        await using TestTenantsDbContext context = new(Guid.NewGuid().ToString());
        var writer = new AuditEventWriter(context, new TestClock());
        Guid productId = Guid.NewGuid();
        Guid deploymentId = Guid.NewGuid();

        await writer.WriteAsync(Draft("Product", productId, "ProductCreated"));
        await writer.WriteAsync(Draft("Product", productId, "ProductPublished"));
        await writer.WriteAsync(Draft("Deployment", deploymentId, "DeploymentCreated"));
        await context.SaveChangesAsync();

        List<AuditEventRecord> events = context.Set<AuditEventRecord>().OrderBy(item => item.AggregateType).ThenBy(item => item.SequenceNumber).ToList();
        Assert.That(events.Where(item => item.AggregateId == productId).Select(item => item.SequenceNumber), Is.EqualTo(new long[] { 1, 2 }));
        Assert.That(events.Single(item => item.AggregateId == deploymentId).SequenceNumber, Is.EqualTo(1));
        Assert.That(events.Single(item => item.SequenceNumber == 1 && item.AggregateId == productId).ActorId, Is.EqualTo("user-001"));
    }

    [Test]
    public async Task AuditEventRecords_AreAppendOnlyAfterInsertion()
    {
        await using TestTenantsDbContext context = new(Guid.NewGuid().ToString());
        var writer = new AuditEventWriter(context, new TestClock());
        await writer.WriteAsync(Draft("Product", Guid.NewGuid(), "ProductCreated"));
        await context.SaveChangesAsync();
        AuditEventRecord record = context.Set<AuditEventRecord>().Single();
        context.Entry(record).Property(item => item.Reason).CurrentValue = "Tampered";

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await context.SaveChangesAsync());
    }

    private static AuditEventDraft Draft(string aggregateType, Guid aggregateId, string eventType)
        => new(aggregateType, aggregateId, eventType,
            new AuditActorSnapshot("HUMAN", "user-001", "Auth", "Test User"),
            "Test reason", "{}", "{}");
}
