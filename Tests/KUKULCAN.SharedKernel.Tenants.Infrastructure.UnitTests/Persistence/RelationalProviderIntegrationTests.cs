using System.Data.Common;
using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Database.Abstractions;
using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.DomainEvents.Abstractions;
using KUKULCAN.SharedKernel.Exceptions;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class RelationalProviderIntegrationTests
{
    [TestCase(DatabaseProvider.SqlServer, "KUKULCAN_TEST_DISPOSABLE_SQLSERVER_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.PostgresSql, "KUKULCAN_TEST_DISPOSABLE_POSTGRESQL_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.MySql, "KUKULCAN_TEST_DISPOSABLE_MYSQL_CONNECTIONSTRING")]
    public async Task Provider_PersistsCatalogueAuditAndUniquenessInvariants(DatabaseProvider provider, string variableName)
    {
        string? connectionString = Environment.GetEnvironmentVariable(variableName);
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Ignore($"Set {variableName} to an isolated disposable test database to run this provider integration test.");

        EnsureDisposableDatabaseName(connectionString);
        await using TenantsDbContext context = CreateContext(provider, connectionString);
        await context.Database.EnsureDeletedAsync();
        try
        {
            Assert.That(await context.Database.EnsureCreatedAsync(), Is.True);
            Product product = Product.Create(Guid.NewGuid(), ProductCode.Create("A.B"), "Atlas", null);
            product.Publish();
            var products = new ProductRepository(context);
            var audit = new AuditEventWriter(context, new TestClock());
            await using var unitOfWork = new TenantsUnitOfWork(context);

            await unitOfWork.BeginTransactionAsync();
            await products.AddAsync(product);
            await audit.WriteAsync(Draft("Product", product.ProductId, "ProductPublished"));
            await unitOfWork.SaveChangesAsync();
            await unitOfWork.CommitTransactionAsync();
            await unitOfWork.EndTransactionAsync();

            await using (TenantsDbContext firstAuditContext = CreateContext(provider, connectionString))
            await using (TenantsDbContext secondAuditContext = CreateContext(provider, connectionString))
            {
                await new AuditEventWriter(firstAuditContext, new TestClock())
                    .WriteAsync(Draft("Product", product.ProductId, "FirstConcurrentAudit"));
                await new AuditEventWriter(secondAuditContext, new TestClock())
                    .WriteAsync(Draft("Product", product.ProductId, "SecondConcurrentAudit"));
                await firstAuditContext.SaveChangesAsync();
                await using var sequenceUnitOfWork = new TenantsUnitOfWork(secondAuditContext);
                await Assert.ThrowsAsync<ConcurrencyException>(async () => await sequenceUnitOfWork.SaveChangesAsync());
            }

            await using (TenantsDbContext firstUpdateContext = CreateContext(provider, connectionString))
            await using (TenantsDbContext secondUpdateContext = CreateContext(provider, connectionString))
            {
                Product firstCopy = await firstUpdateContext.Products.SingleAsync(item => item.ProductId == product.ProductId);
                Product secondCopy = await secondUpdateContext.Products.SingleAsync(item => item.ProductId == product.ProductId);
                firstCopy.UpdateDetails("Atlas first writer", null);
                secondCopy.UpdateDetails("Atlas stale writer", null);
                await firstUpdateContext.SaveChangesAsync();
                await using var staleUnitOfWork = new TenantsUnitOfWork(secondUpdateContext);
                await Assert.ThrowsAsync<ConcurrencyException>(async () => await staleUnitOfWork.SaveChangesAsync());
            }

            await using (TenantsDbContext duplicateContext = CreateContext(provider, connectionString))
            await using (var duplicateUnitOfWork = new TenantsUnitOfWork(duplicateContext))
            {
                await duplicateUnitOfWork.BeginTransactionAsync();
                await new ProductRepository(duplicateContext).AddAsync(
                    Product.Create(Guid.NewGuid(), ProductCode.Create("A.B"), "Duplicate", null));
                await Assert.ThrowsAsync<ConcurrencyException>(async () => await duplicateUnitOfWork.SaveChangesAsync());
                await duplicateUnitOfWork.RollbackTransactionAsync();
                await duplicateUnitOfWork.EndTransactionAsync();
            }

            await using (TenantsDbContext distinctCodeContext = CreateContext(provider, connectionString))
            {
                await new ProductRepository(distinctCodeContext).AddAsync(
                    Product.Create(Guid.NewGuid(), ProductCode.Create("A_B"), "Distinct code", null));
                await distinctCodeContext.SaveChangesAsync();
                Assert.That(await new ProductRepository(distinctCodeContext).ExistsByCodeAsync("A.B"), Is.True);
                Assert.That(await new ProductRepository(distinctCodeContext).ExistsByCodeAsync("A_B"), Is.True);
            }

            await using (TenantsDbContext deploymentContext = CreateContext(provider, connectionString))
            {
                var deployments = new DeploymentRepository(deploymentContext);
                Deployment firstSaaS = Deployment.Create(Guid.NewGuid(), product.ProductId,
                    DeploymentCode.Create("SAAS_PRIMARY"), DeploymentType.SaaS);
                firstSaaS.Publish();
                firstSaaS.Deactivate();
                await deployments.AddAsync(firstSaaS);
                await deploymentContext.SaveChangesAsync();
                Assert.That(await deployments.ExistsSaaSDeploymentAsync(product.ProductId), Is.True);
                Assert.That(await deployments.HasActiveDeploymentsAsync(product.ProductId), Is.False);
            }

            await using (TenantsDbContext duplicateSaaSContext = CreateContext(provider, connectionString))
            await using (var duplicateSaaSUnitOfWork = new TenantsUnitOfWork(duplicateSaaSContext))
            {
                await duplicateSaaSUnitOfWork.BeginTransactionAsync();
                await new DeploymentRepository(duplicateSaaSContext).AddAsync(
                    Deployment.Create(Guid.NewGuid(), product.ProductId,
                        DeploymentCode.Create("SAAS_SECOND"), DeploymentType.SaaS));
                await Assert.ThrowsAsync<ConcurrencyException>(async () => await duplicateSaaSUnitOfWork.SaveChangesAsync());
                await duplicateSaaSUnitOfWork.RollbackTransactionAsync();
                await duplicateSaaSUnitOfWork.EndTransactionAsync();
            }

            await using (TenantsDbContext onPremContext = CreateContext(provider, connectionString))
            {
                var deployments = new DeploymentRepository(onPremContext);
                await deployments.AddAsync(Deployment.Create(Guid.NewGuid(), product.ProductId,
                    DeploymentCode.Create("ONPREM_ONE"), DeploymentType.OnPremises));
                await deployments.AddAsync(Deployment.Create(Guid.NewGuid(), product.ProductId,
                    DeploymentCode.Create("ONPREM_TWO"), DeploymentType.OnPremises));
                await onPremContext.SaveChangesAsync();
                Assert.That(await deployments.ExistsSaaSDeploymentAsync(product.ProductId), Is.True);
            }

            await using (TenantsDbContext verification = CreateContext(provider, connectionString))
            {
                Assert.That(await verification.Products.CountAsync(), Is.EqualTo(2));
                Assert.That(await verification.AuditEvents.CountAsync(), Is.EqualTo(2));
                AuditEventRecord auditEvent = await verification.AuditEvents.OrderBy(item => item.SequenceNumber).FirstAsync();
                Assert.That(auditEvent.SequenceNumber, Is.EqualTo(1));
                Assert.That(await verification.AuditEvents.MaxAsync(item => item.SequenceNumber), Is.EqualTo(2));
            }
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static TenantsDbContext CreateContext(DatabaseProvider provider, string connectionString)
        => new(Options.Create(new KukulcanDatabaseOptions
        {
            Provider = provider,
            ConnectionString = connectionString,
            Retry = { Enabled = false },
            Migration = { AutoMigrateOnStartup = false, SeedDataOnStartup = false }
        }), new TestTenantContext(), new TestClock(), new TestDomainEventDispatcher());

    private static void EnsureDisposableDatabaseName(string connectionString)
    {
        DbConnectionStringBuilder builder = new() { ConnectionString = connectionString };
        string? databaseName = builder.TryGetValue("Database", out object? database)
            ? Convert.ToString(database)
            : builder.TryGetValue("Initial Catalog", out object? catalog) ? Convert.ToString(catalog) : null;
        if (string.IsNullOrWhiteSpace(databaseName)
            || !(databaseName.Contains("test", StringComparison.OrdinalIgnoreCase)
                 || databaseName.Contains("integration", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "Provider integration tests require a disposable database name containing 'test' or 'integration'; the test drops that database before and after execution.");
        }
    }

    private static AuditEventDraft Draft(string aggregateType, Guid aggregateId, string eventType)
        => new(aggregateType, aggregateId, eventType,
            new AuditActorSnapshot("HUMAN", "integration-user", "Auth", null),
            "Provider integration test", "{}", "{}");

    private sealed class TestTenantContext : ITenantContext { public Guid TenantId => Guid.Empty; }
    private sealed class TestClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
    private sealed class TestDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
