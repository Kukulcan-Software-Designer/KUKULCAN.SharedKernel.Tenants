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

    [TestCase(DatabaseProvider.SqlServer, "KUKULCAN_TEST_DISPOSABLE_SQLSERVER_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.PostgresSql, "KUKULCAN_TEST_DISPOSABLE_POSTGRESQL_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.MySql, "KUKULCAN_TEST_DISPOSABLE_MYSQL_CONNECTIONSTRING")]
    public async Task Provider_PersistsLegalIdentityHistoryAndCurrentIdentifierUniqueness(
        DatabaseProvider provider, string variableName)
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
            DateTimeOffset start = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
            DateTimeOffset recorded = DateTimeOffset.Parse("2026-01-02T00:00:00Z");
            Tenant firstTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, start);
            Tenant secondTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, start);
            TenantLegalIdentity firstIdentity = TenantLegalIdentity.Create(Guid.NewGuid(), firstTenant.TenantId,
                "ES", "TAX_ID", Guid.NewGuid(), "B-123", "B123", start, recorded,
                "Official registry", "evidence-1", CreateIntegrationActor());
            context.Tenants.AddRange(firstTenant, secondTenant);
            context.TenantLegalIdentities.Add(firstIdentity);
            await context.SaveChangesAsync();

            string table = QuoteIdentifier(provider, "TenantLegalIdentityVersions");
            string columns = string.Join(", ", new[]
            {
                "TenantLegalIdentityVersionId", "TenantLegalIdentityId", "CurrentVersionIdentityId", "VersionNumber",
                "JurisdictionCode", "IdentifierType", "OriginalIdentifier", "NormalizedIdentifier",
                "CurrentNormalizedIdentifier", "ValidFromUtc", "ValidUntilUtc", "SourceReference",
                "EvidenceReference", "RecordedAtUtc", "ActorType", "ActorId", "ActorSource", "ActorDisplayReference"
            }.Select(column => QuoteIdentifier(provider, column)));
            string values = string.Join(", ", Enumerable.Range(0, 18).Select(index => $"{{{index}}}"));
            string insert = $"INSERT INTO {table} ({columns}) VALUES ({values})";
            object[] parameters =
            [
                Guid.NewGuid(), firstIdentity.TenantLegalIdentityId, firstIdentity.TenantLegalIdentityId, 2,
                "ES", "TAX_ID", "B-789", "B789", "B789", start.AddMonths(1).UtcDateTime, null!,
                "Official registry", null!, recorded.AddMonths(1).UtcDateTime, "Human",
                "integration-admin-2", "HostAuth", null!
            ];
            await Assert.CatchAsync<DbException>(async () =>
                await context.Database.ExecuteSqlRawAsync(insert, parameters));

            context.TenantLegalIdentities.Add(TenantLegalIdentity.Create(Guid.NewGuid(), secondTenant.TenantId,
                "ES", "TAX_ID", Guid.NewGuid(), "B-123", "B123", start, recorded,
                "Official registry", "evidence-2", CreateIntegrationActor()));
            await using (var unitOfWork = new TenantsUnitOfWork(context))
                await Assert.ThrowsAsync<ConcurrencyException>(async () => await unitOfWork.SaveChangesAsync());
            context.ChangeTracker.Clear();

            TenantLegalIdentity persistedIdentity = await context.TenantLegalIdentities.IgnoreQueryFilters()
                .Include(identity => identity.Versions)
                .SingleAsync(identity => identity.TenantLegalIdentityId == firstIdentity.TenantLegalIdentityId);
            persistedIdentity.AddVersion(Guid.NewGuid(), "B-456", "B456", start.AddMonths(2),
                recorded.AddMonths(2), "Official registry", "evidence-3", CreateIntegrationActor());
            await context.SaveChangesAsync();

            context.TenantLegalIdentities.Add(TenantLegalIdentity.Create(Guid.NewGuid(), secondTenant.TenantId,
                "ES", "TAX_ID", Guid.NewGuid(), "B-123", "B123", start, recorded,
                "Official registry", "evidence-2", CreateIntegrationActor()));
            await context.SaveChangesAsync();

            await using TenantsDbContext verification = CreateContext(provider, connectionString);
            Assert.That(await verification.TenantLegalIdentityVersions.CountAsync(version =>
                version.CurrentNormalizedIdentifier == "B123"), Is.EqualTo(1));
            Assert.That(await verification.TenantLegalIdentityVersions.CountAsync(version =>
                version.CurrentNormalizedIdentifier == "B456"), Is.EqualTo(1));
            TenantLegalIdentityVersion historical = await verification.TenantLegalIdentityVersions
                .SingleAsync(version => version.NormalizedIdentifier == "B123" &&
                    version.CurrentNormalizedIdentifier == null);
            Assert.That(historical.ValidUntilUtc, Is.EqualTo(start.AddMonths(2)));
            Assert.That(historical.Actor.ActorSource, Is.EqualTo("HostAuth"));
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    [TestCase(DatabaseProvider.SqlServer, "KUKULCAN_TEST_DISPOSABLE_SQLSERVER_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.PostgresSql, "KUKULCAN_TEST_DISPOSABLE_POSTGRESQL_CONNECTIONSTRING")]
    [TestCase(DatabaseProvider.MySql, "KUKULCAN_TEST_DISPOSABLE_MYSQL_CONNECTIONSTRING")]
    public async Task Provider_PersistsLocationVersionPurposesAndCurrentDesignationUniqueness(
        DatabaseProvider provider, string variableName)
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
            DateTimeOffset start = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
            DateTimeOffset recorded = DateTimeOffset.Parse("2026-01-02T00:00:00Z");
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, start);
            TenantLocationAddress firstAddress = TenantLocationAddress.Create(
                "ES", "Catalonia", "Barcelona", "Eixample", "08001", "Old address", null, null);
            TenantLocationAddress secondAddress = TenantLocationAddress.Create(
                "ES", "Catalonia", "Barcelona", "Eixample", "08002", "New address", "Floor 2", null);
            Guid firstCalendarVersionId = Guid.NewGuid();
            Guid secondCalendarVersionId = Guid.NewGuid();
            TenantLocation mainLegal = TenantLocation.Create(Guid.NewGuid(), tenant.TenantId,
                Guid.NewGuid(), firstAddress, "Europe/Madrid", firstCalendarVersionId, true,
                start, recorded, "Official registry", "location-evidence-1",
                CreateIntegrationActor(), [TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal]);
            context.Tenants.Add(tenant);
            context.TenantLocations.Add(mainLegal);
            await context.SaveChangesAsync();

            await using (TenantsDbContext duplicateMainContext = CreateContext(provider, connectionString))
            {
                duplicateMainContext.TenantLocations.Add(TenantLocation.Create(Guid.NewGuid(), tenant.TenantId,
                    Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, true, start.AddDays(1), recorded.AddDays(1), "Official registry", null,
                    CreateIntegrationActor(), []));
                await Assert.ThrowsAsync<DbUpdateException>(async () =>
                    await duplicateMainContext.SaveChangesAsync());
            }

            await using (TenantsDbContext duplicateLegalContext = CreateContext(provider, connectionString))
            {
                duplicateLegalContext.TenantLocations.Add(TenantLocation.Create(Guid.NewGuid(), tenant.TenantId,
                    Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, start.AddDays(1), recorded.AddDays(1), "Official registry", null,
                    CreateIntegrationActor(), [TenantLocationPurpose.Legal]));
                await Assert.ThrowsAsync<DbUpdateException>(async () =>
                    await duplicateLegalContext.SaveChangesAsync());
            }

            mainLegal.AddVersion(Guid.NewGuid(), secondAddress, "Europe/Paris", secondCalendarVersionId,
                false, start.AddMonths(1), recorded.AddMonths(1),
                "Official registry", "location-evidence-2", CreateIntegrationActor(),
                [TenantLocationPurpose.Operational]);
            await context.SaveChangesAsync();

            await using (TenantsDbContext additionalContext = CreateContext(provider, connectionString))
            {
                TenantLocation fiscal = TenantLocation.Create(Guid.NewGuid(), tenant.TenantId,
                    Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, start, recorded, "Tax authority", null,
                    CreateIntegrationActor(), [TenantLocationPurpose.Fiscal]);
                TenantLocation operational = TenantLocation.Create(Guid.NewGuid(), tenant.TenantId,
                    Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, start, recorded, "Operations registry", null,
                    CreateIntegrationActor(), [TenantLocationPurpose.Operational]);
                additionalContext.TenantLocations.AddRange(fiscal, operational);
                await additionalContext.SaveChangesAsync();
            }

            await using TenantsDbContext verification = CreateContext(provider, connectionString);
            TenantLocation persisted = await verification.TenantLocations.IgnoreQueryFilters()
                .Include(location => location.Versions)
                .ThenInclude(version => version.PurposeAssociations)
                .SingleAsync(location => location.TenantLocationId == mainLegal.TenantLocationId);
            Assert.Multiple(() =>
            {
                Assert.That(persisted.Versions, Has.Count.EqualTo(2));
                Assert.That(persisted.CurrentVersion.IsMain, Is.False);
                Assert.That(persisted.CurrentVersion.Address, Is.EqualTo(secondAddress));
                Assert.That(persisted.CurrentVersion.TimeZoneId, Is.EqualTo("Europe/Paris"));
                Assert.That(persisted.CurrentVersion.TerritorialCalendarVersionId, Is.EqualTo(secondCalendarVersionId));
                Assert.That(persisted.Versions.Single(version => version.VersionNumber == 1).Address,
                    Is.EqualTo(firstAddress));
                Assert.That(persisted.Versions.Single(version => version.VersionNumber == 1).TimeZoneId,
                    Is.EqualTo("Europe/Madrid"));
                Assert.That(persisted.Versions.Single(version => version.VersionNumber == 1).TerritorialCalendarVersionId,
                    Is.EqualTo(firstCalendarVersionId));
                Assert.That(persisted.CurrentVersion.Purposes,
                    Is.EquivalentTo(new[] { TenantLocationPurpose.Operational }));
                Assert.That(persisted.Versions.Single(version => version.VersionNumber == 1)
                    .Purposes, Is.EquivalentTo(new[]
                    {
                        TenantLocationPurpose.Legal,
                        TenantLocationPurpose.Fiscal
                    }));
                Assert.That(verification.TenantLocationVersions.IgnoreQueryFilters()
                    .Count(version => version.CurrentMainTenantId == tenant.TenantId), Is.EqualTo(0));
                Assert.That(verification.TenantLocationVersionPurposes.IgnoreQueryFilters()
                    .Count(purpose => purpose.CurrentLegalTenantId == tenant.TenantId), Is.EqualTo(0));
                Assert.That(verification.TenantLocations.IgnoreQueryFilters().Count(), Is.EqualTo(3));
            });
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static string QuoteIdentifier(DatabaseProvider provider, string identifier)
        => provider switch
        {
            DatabaseProvider.SqlServer => $"[{identifier}]",
            DatabaseProvider.PostgresSql => $"\"{identifier}\"",
            DatabaseProvider.MySql => $"`{identifier}`",
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };

    private static ActorReference CreateIntegrationActor()
        => ActorReference.Create(ActorType.Human, "integration-admin", "HostAuth", null);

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
