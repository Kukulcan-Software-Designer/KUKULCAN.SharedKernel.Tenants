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
    [TestCase(DatabaseProvider.SqlServer, "Tenants")]
    [TestCase(DatabaseProvider.PostgresSql, "Tenants")]
    [TestCase(DatabaseProvider.MySql, null)]
    public void Model_UsesTenantsSchemaWhereProviderSupportsSchemas(DatabaseProvider provider, string? expectedSchema)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        IModel model = context.GetService<IDesignTimeModel>().Model;

        Assert.That(model.GetDefaultSchema(), Is.EqualTo(expectedSchema));
        foreach (IEntityType entity in model.GetEntityTypes().Where(entity => entity.GetTableName() is not null))
            Assert.That(entity.GetSchema() ?? model.GetDefaultSchema(), Is.EqualTo(expectedSchema), entity.DisplayName());

        string createScript = context.Database.GenerateCreateScript();
        switch (provider)
        {
            case DatabaseProvider.SqlServer:
                Assert.That(createScript, Does.Contain("[Tenants].[Products]"));
                break;
            case DatabaseProvider.PostgresSql:
                Assert.That(createScript, Does.Contain("\"Tenants\".\"Products\""));
                break;
            case DatabaseProvider.MySql:
                Assert.That(createScript, Does.Contain("`Products`"));
                Assert.That(createScript, Does.Not.Contain("`Tenants`.`Products`"));
                break;
        }
    }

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

    [TestCase(DatabaseProvider.SqlServer, "Latin1_General_100_BIN2")]
    [TestCase(DatabaseProvider.PostgresSql, "C")]
    [TestCase(DatabaseProvider.MySql, "utf8mb4_bin")]
    public void Model_UsesProviderSpecificBinaryCollationForLegalIdentityComparison(DatabaseProvider provider, string expectedCollation)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        IModel model = context.GetService<IDesignTimeModel>().Model;
        IEntityType identity = model.FindEntityType(typeof(TenantLegalIdentity))!;
        IEntityType version = model.FindEntityType(typeof(TenantLegalIdentityVersion))!;

        Assert.Multiple(() =>
        {
            Assert.That(identity.FindProperty(nameof(TenantLegalIdentity.JurisdictionCode))!.GetCollation(), Is.EqualTo(expectedCollation));
            Assert.That(identity.FindProperty(nameof(TenantLegalIdentity.IdentifierType))!.GetCollation(), Is.EqualTo(expectedCollation));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.JurisdictionCode))!.GetCollation(), Is.EqualTo(expectedCollation));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.IdentifierType))!.GetCollation(), Is.EqualTo(expectedCollation));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.NormalizedIdentifier))!.GetCollation(), Is.EqualTo(expectedCollation));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.CurrentNormalizedIdentifier))!.GetCollation(), Is.EqualTo(expectedCollation));
        });
    }

    [TestCase(DatabaseProvider.SqlServer, "[CurrentNormalizedIdentifier] IS NOT NULL", "[CurrentVersionIdentityId] IS NOT NULL")]
    [TestCase(DatabaseProvider.PostgresSql, null, null)]
    [TestCase(DatabaseProvider.MySql, null, null)]
    public void Model_EnforcesCurrentLegalIdentifierUniquenessWithProviderCompatibleNullSemantics(
        DatabaseProvider provider, string? expectedFilter, string? expectedIdentityFilter)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        IEntityType version = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(TenantLegalIdentityVersion))!;
        IIndex currentIdentifier = version.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(
                new[] { "JurisdictionCode", "IdentifierType", "CurrentNormalizedIdentifier" }));
        IIndex oneCurrentPerIdentity = version.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(
                new[] { "CurrentVersionIdentityId" }));

        Assert.Multiple(() =>
        {
            Assert.That(currentIdentifier.IsUnique, Is.True);
            Assert.That(currentIdentifier.GetFilter(), Is.EqualTo(expectedFilter));
            Assert.That(oneCurrentPerIdentity.IsUnique, Is.True);
            Assert.That(oneCurrentPerIdentity.GetFilter(), Is.EqualTo(expectedIdentityFilter));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.CurrentNormalizedIdentifier))!.IsNullable, Is.True);
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.CurrentVersionIdentityId))!.IsNullable, Is.True);
        });
    }

    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void Model_GeneratesLegalIdentitySchemaForEverySupportedProvider(DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string script = context.Database.GenerateCreateScript();

        Assert.That(script, Does.Contain("TenantLegalIdentities"));
        Assert.That(script, Does.Contain("TenantLegalIdentityVersions"));
        Assert.That(script, Does.Contain("CurrentNormalizedIdentifier"));
        Assert.That(script, Does.Contain("CurrentVersionIdentityId"));
        Assert.That(script, Does.Contain("UX_TenantLegalIdentityVersions_Identity_Current"));
        Assert.That(script, Does.Contain("ActorSource"));
    }

    [Test]
    public void Model_QuotesPascalCaseCheckConstraintColumnsForPostgreSql()
    {
        using TenantsDbContext context = CreateProviderContext(DatabaseProvider.PostgresSql);
        IEntityType lifecycle = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(SaaSTenantLifecycle))!;
        IEntityType identityVersion = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(TenantLegalIdentityVersion))!;

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.GetCheckConstraints().Single().Sql, Is.EqualTo("\"Profile\" = 1"));
            Assert.That(identityVersion.GetCheckConstraints().Single(item =>
                item.Name == "CK_TenantLegalIdentityVersions_VersionNumber").Sql, Is.EqualTo("\"VersionNumber\" > 0"));
            Assert.That(identityVersion.GetCheckConstraints().Single(item =>
                item.Name == "CK_TenantLegalIdentityVersions_Validity").Sql,
                Is.EqualTo("\"ValidUntilUtc\" IS NULL OR \"ValidUntilUtc\" > \"ValidFromUtc\""));
        });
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

        Assert.That(script, Does.Contain("Tenants"));
        Assert.That(script, Does.Contain("SaaSTenantLifecycle"));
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


    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void Model_GeneratesLocationAddressTimeZoneAndCalendarReferenceForEveryProvider(
        DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string script = context.Database.GenerateCreateScript();
        IEntityType version = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(TenantLocationVersion))!;

        Assert.Multiple(() =>
        {
            Assert.That(script, Does.Contain("TenantLocationVersions"));
            Assert.That(script, Does.Contain("AddressCountryCode"));
            Assert.That(script, Does.Contain("AddressLine1"));
            Assert.That(script, Does.Contain("AddressPostalCode"));
            Assert.That(script, Does.Contain("TimeZoneId"));
            Assert.That(script, Does.Contain("TerritorialCalendarVersionId"));
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.TimeZoneId))!.IsNullable, Is.False);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.TerritorialCalendarVersionId))!.IsNullable, Is.True);
        });
    }

    [TestCase(DatabaseProvider.SqlServer, "[OpenTenantId] IS NOT NULL")]
    [TestCase(DatabaseProvider.PostgresSql, null)]
    [TestCase(DatabaseProvider.MySql, null)]
    public void Model_EnforcesOneOpenReactivationRequestPerTenantWithProviderCompatibleNullSemantics(
        DatabaseProvider provider, string? expectedFilter)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        IEntityType request = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(TenantReactivationRequest))!;
        IIndex openRequest = request.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(TenantReactivationRequest.OpenTenantId) }));

        Assert.Multiple(() =>
        {
            Assert.That(openRequest.IsUnique, Is.True);
            Assert.That(openRequest.GetFilter(), Is.EqualTo(expectedFilter));
            Assert.That(request.FindProperty(nameof(TenantReactivationRequest.OpenTenantId))!.IsNullable, Is.True);
        });
    }

    [Test]
    public void Model_MapsSuspensionReactivationRequestAndCurrentSuspensionRelationship()
    {
        using TenantsDbContext context = CreateProviderContext(DatabaseProvider.SqlServer);
        IModel model = context.GetService<IDesignTimeModel>().Model;
        IEntityType suspension = model.FindEntityType(typeof(TenantSuspension))!;
        IEntityType request = model.FindEntityType(typeof(TenantReactivationRequest))!;
        IEntityType lifecycle = model.FindEntityType(typeof(SaaSTenantLifecycle))!;
        IForeignKey requestSuspension = request.GetForeignKeys().Single(foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(TenantSuspension));
        IForeignKey lifecycleSuspension = lifecycle.GetForeignKeys().Single(foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(TenantSuspension));

        Assert.Multiple(() =>
        {
            Assert.That(suspension.GetTableName(), Is.EqualTo("TenantSuspensions"));
            Assert.That(suspension.FindPrimaryKey()!.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(TenantSuspension.SuspensionId) }));
            Assert.That(suspension.GetKeys().Any(key => key.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(TenantSuspension.TenantId), nameof(TenantSuspension.SuspensionId) })), Is.True);
            Assert.That(request.GetTableName(), Is.EqualTo("TenantReactivationRequests"));
            Assert.That(request.FindProperty(nameof(TenantReactivationRequest.Version))!.IsConcurrencyToken, Is.True);
            Assert.That(request.FindProperty(nameof(TenantReactivationRequest.OpenTenantId))!.IsNullable, Is.True);
            Assert.That(request.GetIndexes().Any(index => index.IsUnique &&
                index.Properties.Select(property => property.Name).SequenceEqual(new[] { nameof(TenantReactivationRequest.OpenTenantId) })), Is.True);
            Assert.That(requestSuspension.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(TenantReactivationRequest.TenantId), nameof(TenantReactivationRequest.SuspensionId) }));
            Assert.That(requestSuspension.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(lifecycle.FindProperty(nameof(SaaSTenantLifecycle.LatestSuspensionId))!.IsNullable, Is.True);
            Assert.That(lifecycleSuspension.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(request.GetNavigations().Any(navigation => navigation.Name == nameof(TenantReactivationRequest.Evidence)), Is.True);
        });
    }

    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void Model_GeneratesSuspensionAndReactivationSchemaForEveryProvider(DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string script = context.Database.GenerateCreateScript();

        Assert.Multiple(() =>
        {
            Assert.That(script, Does.Contain("TenantSuspensions"));
            Assert.That(script, Does.Contain("TenantSuspensionEvidence"));
            Assert.That(script, Does.Contain("TenantReactivationRequests"));
            Assert.That(script, Does.Contain("TenantReactivationEvidence"));
            Assert.That(script, Does.Contain("LatestSuspensionId"));
            Assert.That(script, Does.Contain("OpenTenantId"));
            Assert.That(script, Does.Contain("ActorSource"));
        });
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

    [TestCase(DatabaseProvider.SqlServer, "[CurrentVersionTenantLocationId] IS NOT NULL",
        "[CurrentMainTenantId] IS NOT NULL", "[CurrentLegalTenantId] IS NOT NULL")]
    [TestCase(DatabaseProvider.PostgresSql, null, null, null)]
    [TestCase(DatabaseProvider.MySql, null, null, null)]
    public void Model_EnforcesCurrentLocationAndDesignationUniquenessWithProviderCompatibleNullSemantics(
        DatabaseProvider provider, string? currentVersionFilter, string? mainFilter, string? legalFilter)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        IModel model = context.GetService<IDesignTimeModel>().Model;
        IEntityType version = model.FindEntityType(typeof(TenantLocationVersion))!;
        IEntityType purpose = model.FindEntityType(typeof(TenantLocationVersionPurpose))!;
        IIndex currentVersion = version.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(TenantLocationVersion.CurrentVersionTenantLocationId) }));
        IIndex currentMain = version.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(TenantLocationVersion.CurrentMainTenantId) }));
        IIndex currentLegal = purpose.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(TenantLocationVersionPurpose.CurrentLegalTenantId) }));

        Assert.Multiple(() =>
        {
            Assert.That(currentVersion.IsUnique, Is.True);
            Assert.That(currentVersion.GetFilter(), Is.EqualTo(currentVersionFilter));
            Assert.That(currentMain.IsUnique, Is.True);
            Assert.That(currentMain.GetFilter(), Is.EqualTo(mainFilter));
            Assert.That(currentLegal.IsUnique, Is.True);
            Assert.That(currentLegal.GetFilter(), Is.EqualTo(legalFilter));
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.CurrentVersionTenantLocationId))!.IsNullable, Is.True);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.CurrentMainTenantId))!.IsNullable, Is.True);
            Assert.That(purpose.FindProperty(nameof(TenantLocationVersionPurpose.CurrentLegalTenantId))!.IsNullable, Is.True);
        });
    }

    [TestCase(DatabaseProvider.SqlServer)]
    [TestCase(DatabaseProvider.PostgresSql)]
    [TestCase(DatabaseProvider.MySql)]
    public void Model_GeneratesLocationIdentityVersionAndPurposeSchemaForEverySupportedProvider(
        DatabaseProvider provider)
    {
        using TenantsDbContext context = CreateProviderContext(provider);
        string script = context.Database.GenerateCreateScript();

        Assert.Multiple(() =>
        {
            Assert.That(script, Does.Contain("TenantLocations"));
            Assert.That(script, Does.Contain("TenantLocationVersions"));
            Assert.That(script, Does.Contain("TenantLocationVersionPurposes"));
            Assert.That(script, Does.Contain("CurrentVersionTenantLocationId"));
            Assert.That(script, Does.Contain("CurrentMainTenantId"));
            Assert.That(script, Does.Contain("CurrentLegalTenantId"));
            Assert.That(script, Does.Contain("CK_TenantLocationVersionPurposes_Purpose"));
        });
    }
}
