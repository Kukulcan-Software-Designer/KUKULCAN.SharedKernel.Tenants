using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Database.Abstractions;
using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.DomainEvents.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

internal sealed class InfrastructureTestContext(string databaseName)
{
    public TestTenantsDbContext Create() => new(databaseName);
}

internal sealed class TestTenantsDbContext : TenantsDbContext
{
    private readonly string _databaseName;

    public TestTenantsDbContext(string databaseName)
        : base(Options.Create(new KukulcanDatabaseOptions { Retry = { Enabled = false } }),
            new TestTenantContext(), new TestClock(), new TestDomainEventDispatcher())
    {
        _databaseName = databaseName;
    }

    protected override void ConfigureProvider(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseInMemoryDatabase(_databaseName)
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning));
}

internal sealed class TestTenantContext : ITenantContext { public Guid TenantId => Guid.Empty; }
internal sealed class TestClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.Parse("2026-12-23T00:00:00Z"); }
internal sealed class TestDomainEventDispatcher : IDomainEventDispatcher
{
    public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class SqliteTestTenantsDbContext : TenantsDbContext
{
    private readonly SqliteConnection _connection;

    public SqliteTestTenantsDbContext(SqliteConnection connection)
        : base(Options.Create(new KukulcanDatabaseOptions { Retry = { Enabled = false } }),
            new TestTenantContext(), new TestClock(), new TestDomainEventDispatcher())
    {
        _connection = connection;
    }

    protected override void ConfigureProvider(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlite(_connection);
}
