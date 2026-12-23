using KUKULCAN.SharedKernel.Exceptions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class OptimisticConcurrencyTests
{
    [Test]
    public async Task ProductRepository_RejectsLostUpdateUsingAggregateVersion()
    {
        string databaseName = Guid.NewGuid().ToString();
        await using (TestTenantsDbContext setup = new(databaseName))
        {
            setup.Set<Product>().Add(Product.Create(Guid.NewGuid(), ProductCode.Create("ATLAS"), "Atlas", null));
            await setup.SaveChangesAsync();
        }

        await using TestTenantsDbContext first = new(databaseName);
        await using TestTenantsDbContext second = new(databaseName);
        Product firstCopy = await first.Set<Product>().SingleAsync();
        Product secondCopy = await second.Set<Product>().SingleAsync();
        firstCopy.UpdateDetails("Atlas ERP", null);
        secondCopy.UpdateDetails("Atlas Finance", null);

        await first.SaveChangesAsync();
        await using var unitOfWork = new TenantsUnitOfWork(second);
        ConcurrencyException exception = (await Assert.ThrowsAsync<ConcurrencyException>(async () => await unitOfWork.SaveChangesAsync()))!;
        Assert.That(exception.Error.Code, Is.EqualTo("Persistence.ConcurrencyConflict"));
    }

    [Test]
    public async Task AuditSequenceAllocator_RejectsConcurrentSequenceOverwrite()
    {
        string databaseName = Guid.NewGuid().ToString();
        Guid aggregateId = Guid.NewGuid();
        await using (TestTenantsDbContext setup = new(databaseName))
        {
            await new AuditEventWriter(setup, new TestClock()).WriteAsync(CreateDraft(aggregateId, "Created"));
            await setup.SaveChangesAsync();
        }

        await using TestTenantsDbContext first = new(databaseName);
        await using TestTenantsDbContext second = new(databaseName);
        var firstWriter = new AuditEventWriter(first, new TestClock());
        var secondWriter = new AuditEventWriter(second, new TestClock());
        await firstWriter.WriteAsync(CreateDraft(aggregateId, "UpdatedByFirst"));
        await secondWriter.WriteAsync(CreateDraft(aggregateId, "UpdatedBySecond"));
        await first.SaveChangesAsync();

        await using var unitOfWork = new TenantsUnitOfWork(second);
        ConcurrencyException exception = (await Assert.ThrowsAsync<ConcurrencyException>(
            async () => await unitOfWork.SaveChangesAsync()))!;
        Assert.That(exception.Error.Code, Is.EqualTo("Persistence.ConcurrencyConflict"));
    }

    private static AuditEventDraft CreateDraft(Guid aggregateId, string eventType)
        => new("Product", aggregateId, eventType,
            new AuditActorSnapshot("HUMAN", "user-001", "Auth", null),
            "Concurrency test", "{}", "{}");
}
