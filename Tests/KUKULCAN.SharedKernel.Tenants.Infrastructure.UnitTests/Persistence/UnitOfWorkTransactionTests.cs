using System.Data;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class UnitOfWorkTransactionTests
{
    [Test]
    public async Task BeginTransaction_UsesSerializableIsolationAndRollbackReleasesTransaction()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();
        await using var unitOfWork = new TenantsUnitOfWork(context);

        await unitOfWork.BeginTransactionAsync();
        Assert.That(context.Database.CurrentTransaction, Is.Not.Null);
        Assert.That(context.Database.CurrentTransaction!.GetDbTransaction().IsolationLevel, Is.EqualTo(IsolationLevel.Serializable));
        await unitOfWork.RollbackTransactionAsync();
        await unitOfWork.EndTransactionAsync();

        Assert.That(context.Database.CurrentTransaction, Is.Null);
    }

    [Test]
    public async Task Commit_PersistsAggregateAndAuditEventAtomically()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();
        await using var unitOfWork = new TenantsUnitOfWork(context);
        var products = new ProductRepository(context);
        var audit = new AuditEventWriter(context, new TestClock());
        Product product = Product.Create(Guid.NewGuid(), ProductCode.Create("ATLAS"), "Atlas", null);

        await unitOfWork.BeginTransactionAsync();
        await products.AddAsync(product);
        await audit.WriteAsync(CreateDraft("Product", product.ProductId, "ProductCreated"));
        await unitOfWork.SaveChangesAsync();
        await unitOfWork.CommitTransactionAsync();
        await unitOfWork.EndTransactionAsync();

        await using SqliteTestTenantsDbContext verification = new(connection);
        Assert.That(await verification.Products.CountAsync(), Is.EqualTo(1));
        Assert.That(await verification.AuditEvents.CountAsync(), Is.EqualTo(1));
        AggregateAuditSequence sequence = await verification.AggregateAuditSequences.SingleAsync();
        Assert.That(sequence.CurrentSequence, Is.EqualTo(1));
    }

    [Test]
    public async Task Rollback_RevertsAggregateAndAuditEventTogether()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();
        await using var unitOfWork = new TenantsUnitOfWork(context);
        var products = new ProductRepository(context);
        var audit = new AuditEventWriter(context, new TestClock());
        Product product = Product.Create(Guid.NewGuid(), ProductCode.Create("ATLAS"), "Atlas", null);

        await unitOfWork.BeginTransactionAsync();
        await products.AddAsync(product);
        await audit.WriteAsync(CreateDraft("Product", product.ProductId, "ProductCreated"));
        await unitOfWork.SaveChangesAsync();
        await unitOfWork.RollbackTransactionAsync();
        await unitOfWork.EndTransactionAsync();

        await using SqliteTestTenantsDbContext verification = new(connection);
        Assert.That(await verification.Products.CountAsync(), Is.Zero);
        Assert.That(await verification.AuditEvents.CountAsync(), Is.Zero);
        Assert.That(await verification.AggregateAuditSequences.CountAsync(), Is.Zero);
    }

    private static AuditEventDraft CreateDraft(string aggregateType, Guid aggregateId, string eventType)
        => new(aggregateType, aggregateId, eventType,
            new AuditActorSnapshot("HUMAN", "user-001", "Auth", null),
            "Transaction test", "{}", "{}");
}
