using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Database.Abstractions;
using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.DomainEvents.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class TenantsDbContextModelTests
{
    [TestCase(DatabaseProvider.SqlServer, "Latin1_General_100_BIN2")]
    [TestCase(DatabaseProvider.PostgresSql, "C")]
    [TestCase(DatabaseProvider.MySql, "utf8mb4_bin")]
    public void Model_UsesProviderSpecificBinaryCollationForCanonicalCodes(DatabaseProvider provider, string expectedCollation)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string? productCollation = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Product))!
            .FindProperty(nameof(Product.ProductCode))!.GetCollation();
        string? deploymentCollation = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Deployment))!
            .FindProperty(nameof(Deployment.DeploymentCode))!.GetCollation();

        Assert.That(productCollation, Is.EqualTo(expectedCollation));
        Assert.That(deploymentCollation, Is.EqualTo(expectedCollation));
    }

    [Test]
    public void Model_MapsProductCodeAndEnforcesUniqueCodeAndConcurrencyVersion()
    {
        using TenantsDbContext context = CreateProviderContext(DatabaseProvider.SqlServer);
        IEntityType entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Product))!;
        IProperty code = entity.FindProperty(nameof(Product.ProductCode))!;

        Assert.That(entity.GetTableName(), Is.EqualTo("Products"));
        Assert.That(code.GetMaxLength(), Is.EqualTo(64));
        Assert.That(code.GetValueConverter()!.ProviderClrType, Is.EqualTo(typeof(string)));
        Assert.That(entity.GetIndexes().Single(index => index.Properties.Contains(code)).IsUnique, Is.True);
        Assert.That(entity.FindProperty(nameof(Product.Version))!.IsConcurrencyToken, Is.True);
    }

    [Test]
    public void Model_MapsDeploymentProductRelationshipAndProductScopedUniqueCode()
    {
        using TenantsDbContext context = CreateProviderContext(DatabaseProvider.SqlServer);
        IEntityType entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Deployment))!;
        IProperty code = entity.FindProperty(nameof(Deployment.DeploymentCode))!;
        IIndex codeIndex = entity.GetIndexes().Single(index => index.Properties.Contains(code));
        IForeignKey productForeignKey = entity.GetForeignKeys().Single();

        Assert.That(entity.GetTableName(), Is.EqualTo("Deployments"));
        Assert.That(codeIndex.IsUnique, Is.True);
        Assert.That(codeIndex.Properties.Select(property => property.Name),
            Is.EqualTo(new[] { nameof(Deployment.ProductId), nameof(Deployment.DeploymentCode) }));
        Assert.That(productForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
        Assert.That(entity.GetIndexes().Any(index => index.Properties.Select(property => property.Name)
            .SequenceEqual(new[] { nameof(Deployment.ProductId), nameof(Deployment.State) })), Is.True);
        Assert.That(entity.FindProperty(nameof(Deployment.Version))!.IsConcurrencyToken, Is.True);
    }

    [Test]
    public void Model_MapsSaaSReservationAndAppendOnlyAuditSequenceTables()
    {
        using TenantsDbContext context = CreateProviderContext(DatabaseProvider.SqlServer);
        IEntityType reservation = context.GetService<IDesignTimeModel>().Model.FindEntityType("KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.SaaSDeploymentReservation")!;
        IEntityType audit = context.GetService<IDesignTimeModel>().Model.FindEntityType("KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing.AuditEventRecord")!;
        IEntityType sequence = context.GetService<IDesignTimeModel>().Model.FindEntityType("KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing.AggregateAuditSequence")!;

        Assert.That(reservation.GetTableName(), Is.EqualTo("SaaSDeploymentReservations"));
        Assert.That(reservation.FindPrimaryKey()!.Properties.Select(property => property.Name), Is.EqualTo(new[] { "ProductId" }));
        Assert.That(audit.GetTableName(), Is.EqualTo("AuditEvents"));
        Assert.That(audit.GetIndexes().Any(index => index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(new[] { "AggregateType", "AggregateId", "SequenceNumber" })), Is.True);
        Assert.That(sequence.GetTableName(), Is.EqualTo("AggregateAuditSequences"));
        Assert.That(sequence.FindProperty("Version")!.IsConcurrencyToken, Is.True);
    }

    [TestCase(DatabaseProvider.SqlServer, "KUKULCAN.SharedKernel.Tenants.Migrations.SqlServer")]
    [TestCase(DatabaseProvider.PostgresSql, "KUKULCAN.SharedKernel.Tenants.Migrations.PostgreSql")]
    [TestCase(DatabaseProvider.MySql, "KUKULCAN.SharedKernel.Tenants.Migrations.MySql")]
    public void Context_UsesProviderSpecificMigrationsAssembly(DatabaseProvider provider, string expectedAssembly)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string? actualAssembly = context.GetService<IMigrationsAssembly>().Assembly.GetName().Name;

        Assert.That(actualAssembly, Is.EqualTo(expectedAssembly));
    }

    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void Model_GeneratesRelationalSchemaForEverySupportedProvider(DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string script = context.Database.GenerateCreateScript();

        Assert.That(script, Does.Contain("Products"));
        Assert.That(script, Does.Contain("Deployments"));
        Assert.That(script, Does.Contain("SaaSDeploymentReservations"));
        Assert.That(script, Does.Contain("AuditEvents"));
        Assert.That(script, Does.Contain("AggregateAuditSequences"));
    }

    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void CanonicalCodeLookups_AreTranslatedByEveryRelationalProvider(DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string productSql = context.Products.Where(product =>
            product.ProductCode == KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects.ProductCode.Create("ATLAS.ERP"))
            .ToQueryString();
        string deploymentSql = context.Deployments.Where(deployment =>
            deployment.DeploymentCode == KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects.DeploymentCode.Create("PRIMARY"))
            .ToQueryString();

        Assert.That(productSql, Does.Contain("ATLAS.ERP"));
        Assert.That(deploymentSql, Does.Contain("PRIMARY"));
    }

    private static TenantsDbContext CreateProviderContext(DatabaseProvider provider)
        => new(Options.Create(new KukulcanDatabaseOptions
        {
            Provider = provider,
            ConnectionString = provider switch
            {
                DatabaseProvider.SqlServer => "Server=localhost;Database=Tenants;User Id=sa;Password=Test_password_123!;TrustServerCertificate=True",
                DatabaseProvider.PostgresSql => "Host=localhost;Database=Tenants;Username=test;Password=test",
                DatabaseProvider.MySql => "Server=localhost;Database=Tenants;User=test;Password=test",
                _ => throw new ArgumentOutOfRangeException(nameof(provider))
            },
            Retry = { Enabled = false }
        }), new TestTenantContext(), new TestClock(), new TestDomainEventDispatcher());

    private sealed class TestTenantContext : ITenantContext { public Guid TenantId => Guid.Empty; }
    private sealed class TestClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
    private sealed class TestDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
