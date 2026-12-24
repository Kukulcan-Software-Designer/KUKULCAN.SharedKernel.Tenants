using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.Data.Sqlite;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

/// <summary>Verifies relational integrity, temporal history and current-location uniqueness.</summary>
[TestFixture]
public sealed class TenantLocationPersistenceTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
    private static readonly DateTimeOffset Recorded = DateTimeOffset.Parse("2026-01-02T00:00:00Z");

    private static ActorReference Actor() =>
        ActorReference.Create(ActorType.Human, "admin-1", "HostAuth", "Location administrator");

    private static TenantLocation Location(Guid tenantId, bool isMain,
        params TenantLocationPurpose[] purposes) =>
        TenantLocation.Create(Guid.NewGuid(), tenantId, Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, isMain,
            Start, Recorded, "Tenant administration", "evidence-1", Actor(), purposes);

    private static async Task<(SqliteConnection Connection, SqliteTestTenantsDbContext Context)> CreateDatabase()
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();
        return (connection, context);
    }

    /// <summary>Verifies stable identity, version and purpose association keys and restrictive relationships.</summary>
    [Test]
    public void Model_MapsLocationIdentityVersionsAndVersionPurposes()
    {
        using TenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        IModel model = context.GetService<IDesignTimeModel>().Model;
        IEntityType location = model.FindEntityType(typeof(TenantLocation))!;
        IEntityType version = model.FindEntityType(typeof(TenantLocationVersion))!;
        IEntityType purpose = model.FindEntityType(typeof(TenantLocationVersionPurpose))!;
        IForeignKey tenantForeignKey = location.GetForeignKeys().Single();
        IForeignKey locationForeignKey = version.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(TenantLocation));
        IForeignKey versionForeignKey = purpose.GetForeignKeys().Single();

        Assert.Multiple(() =>
        {
            Assert.That(location.GetTableName(), Is.EqualTo("TenantLocations"));
            Assert.That(location.FindPrimaryKey()!.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(TenantLocation.TenantLocationId) }));
            Assert.That(location.FindProperty(nameof(TenantLocation.TenantId)), Is.Not.Null);
            Assert.That(location.FindProperty(nameof(TenantLocation.Version))!.IsConcurrencyToken, Is.True);
            Assert.That(tenantForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(Tenant)));
            Assert.That(tenantForeignKey.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(TenantLocation.TenantId) }));
            Assert.That(tenantForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));

            Assert.That(version.GetTableName(), Is.EqualTo("TenantLocationVersions"));
            Assert.That(version.FindPrimaryKey()!.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(TenantLocationVersion.TenantLocationVersionId) }));
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.ValidFromUtc)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.ValidUntilUtc)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.IsMain))!.IsNullable, Is.False);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.TimeZoneId))!.IsNullable, Is.False);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.TerritorialCalendarVersionId))!.IsNullable, Is.True);
            IEntityType address = model.GetEntityTypes().Single(entity =>
                entity.ClrType == typeof(TenantLocationAddress));
            Assert.That(address.IsOwned(), Is.True);
            Assert.That(address.GetTableName(), Is.EqualTo("TenantLocationVersions"));
            Assert.That(address.FindProperty(nameof(TenantLocationAddress.CountryCode)), Is.Not.Null);
            Assert.That(address.FindProperty(nameof(TenantLocationAddress.AddressLine1)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.CurrentVersionTenantLocationId)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLocationVersion.CurrentMainTenantId)), Is.Not.Null);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique &&
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { "TenantLocationId", "VersionNumber" })), Is.True);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique &&
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { nameof(TenantLocationVersion.CurrentVersionTenantLocationId) })), Is.True);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique &&
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { nameof(TenantLocationVersion.CurrentMainTenantId) })), Is.True);
            Assert.That(locationForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(TenantLocation)));
            Assert.That(locationForeignKey.Properties.Select(property => property.Name),
                Is.EqualTo(new[]
                {
                    nameof(TenantLocationVersion.TenantLocationId),
                    nameof(TenantLocationVersion.TenantId)
                }));
            Assert.That(locationForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));

            Assert.That(purpose.GetTableName(), Is.EqualTo("TenantLocationVersionPurposes"));
            Assert.That(purpose.FindPrimaryKey()!.Properties.Select(property => property.Name),
                Is.EqualTo(new[]
                {
                    nameof(TenantLocationVersionPurpose.TenantLocationVersionId),
                    nameof(TenantLocationVersionPurpose.Purpose)
                }));
            Assert.That(versionForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(TenantLocationVersion)));
            Assert.That(versionForeignKey.Properties.Select(property => property.Name),
                Is.EqualTo(new[]
                {
                    nameof(TenantLocationVersionPurpose.TenantLocationVersionId),
                    nameof(TenantLocationVersionPurpose.TenantId)
                }));
            Assert.That(versionForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(purpose.FindProperty(nameof(TenantLocationVersionPurpose.CurrentLegalTenantId)), Is.Not.Null);
            Assert.That(purpose.GetIndexes().Any(index => index.IsUnique &&
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { nameof(TenantLocationVersionPurpose.CurrentLegalTenantId) })), Is.True);
        });
    }

    /// <summary>Verifies all version-specific purposes and their actor snapshot survive a database round trip.</summary>
    [Test]
    public async Task Persistence_ReloadsVersionHistoryAndPurposeAssociations()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            TenantLocation location = Location(tenant.TenantId, true,
                TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal, TenantLocationPurpose.Operational);
            location.AddVersion(Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, Start.AddMonths(3), Recorded.AddMonths(3),
                "Tenant administration", "evidence-2", Actor(), [TenantLocationPurpose.Operational]);

            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().Add(location);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            TenantLocation reloaded = await context.Set<TenantLocation>().IgnoreQueryFilters()
                .Include(item => item.Versions)
                .ThenInclude(version => version.PurposeAssociations)
                .SingleAsync(item => item.TenantLocationId == location.TenantLocationId);

            Assert.Multiple(() =>
            {
                Assert.That(reloaded.Versions, Has.Count.EqualTo(2));
                Assert.That(reloaded.CurrentVersion.VersionNumber, Is.EqualTo(2));
                Assert.That(reloaded.CurrentVersion.IsMain, Is.False);
                Assert.That(reloaded.CurrentVersion.PurposeAssociations.Select(item => item.Purpose),
                    Is.EquivalentTo(new[] { TenantLocationPurpose.Operational }));
                Assert.That(reloaded.Versions.Single(item => item.VersionNumber == 1).PurposeAssociations
                    .Select(item => item.Purpose), Is.EquivalentTo(new[]
                    {
                        TenantLocationPurpose.Legal,
                        TenantLocationPurpose.Fiscal,
                        TenantLocationPurpose.Operational
                    }));
                Assert.That(reloaded.CurrentVersion.Actor.ActorId, Is.EqualTo("admin-1"));
            });
        }
    }


    /// <summary>Verifies structured address, IANA time zone and optional calendar version survive persistence.</summary>
    [Test]
    public async Task Persistence_RoundTripsAddressTimeZoneAndTerritorialCalendarVersion()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            TenantLocationAddress address = TenantLocationAddress.Create(
                "ES", "Catalonia", "Barcelona", "Eixample", "08001",
                "Carrer de la Diputacio 1", "Floor 2", "Door A");
            Guid calendarVersionId = Guid.NewGuid();
            TenantLocation location = TenantLocation.Create(
                Guid.NewGuid(), tenant.TenantId, Guid.NewGuid(), address, "Europe/Madrid",
                calendarVersionId, true, Start, Recorded, "Tenant administration", "evidence-1", Actor(),
                [TenantLocationPurpose.Legal]);

            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().Add(location);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            TenantLocation reloaded = await context.Set<TenantLocation>().IgnoreQueryFilters()
                .Include(item => item.Versions)
                .SingleAsync(item => item.TenantLocationId == location.TenantLocationId);
            TenantLocationVersion version = reloaded.CurrentVersion;

            Assert.Multiple(() =>
            {
                Assert.That(version.Address, Is.EqualTo(address));
                Assert.That(version.Address.CountryCode, Is.EqualTo("ES"));
                Assert.That(version.Address.AdministrativeArea, Is.EqualTo("Catalonia"));
                Assert.That(version.Address.Locality, Is.EqualTo("Barcelona"));
                Assert.That(version.Address.DependentLocality, Is.EqualTo("Eixample"));
                Assert.That(version.Address.PostalCode, Is.EqualTo("08001"));
                Assert.That(version.Address.AddressLine1, Is.EqualTo("Carrer de la Diputacio 1"));
                Assert.That(version.Address.AddressLine2, Is.EqualTo("Floor 2"));
                Assert.That(version.Address.AddressLine3, Is.EqualTo("Door A"));
                Assert.That(version.TimeZoneId, Is.EqualTo("Europe/Madrid"));
                Assert.That(version.TerritorialCalendarVersionId, Is.EqualTo(calendarVersionId));
            });
        }
    }

    /// <summary>Verifies the database prevents two current Main locations for one Tenant.</summary>
    [Test]
    public async Task Persistence_EnforcesAtMostOneCurrentMainLocationPerTenant()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().Add(Location(tenant.TenantId, true));
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();
            context.Set<TenantLocation>().Add(Location(tenant.TenantId, true));

            await Assert.ThrowsAsync<DbUpdateException>(async () => await context.SaveChangesAsync());
        }
    }

    /// <summary>Verifies the database prevents two current Legal locations for one Tenant.</summary>
    [Test]
    public async Task Persistence_EnforcesAtMostOneCurrentLegalLocationPerTenant()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().Add(Location(tenant.TenantId, false, TenantLocationPurpose.Legal));
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();
            context.Set<TenantLocation>().Add(Location(tenant.TenantId, false, TenantLocationPurpose.Legal));

            await Assert.ThrowsAsync<DbUpdateException>(async () => await context.SaveChangesAsync());
        }
    }

    /// <summary>Verifies Fiscal and Operational purposes are not artificially exclusive per Tenant.</summary>
    [Test]
    public async Task Persistence_AllowsMultipleCurrentFiscalAndOperationalLocations()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().AddRange(
                Location(tenant.TenantId, false, TenantLocationPurpose.Fiscal),
                Location(tenant.TenantId, false, TenantLocationPurpose.Fiscal),
                Location(tenant.TenantId, false, TenantLocationPurpose.Operational),
                Location(tenant.TenantId, false, TenantLocationPurpose.Operational));
            await context.SaveChangesAsync();

            Assert.That(await context.Set<TenantLocation>().IgnoreQueryFilters().CountAsync(), Is.EqualTo(4));
        }
    }

    /// <summary>Verifies historical Main and Legal designations do not conflict with current designations.</summary>
    [Test]
    public async Task Persistence_AllowsHistoricalMainAndLegalAfterDesignationChanges()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            TenantLocation former = Location(tenant.TenantId, true, TenantLocationPurpose.Legal);
            former.AddVersion(Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, Start.AddMonths(3), Recorded.AddMonths(3),
                "Tenant administration", "evidence-2", Actor(), []);

            TenantLocation current = Location(tenant.TenantId, true, TenantLocationPurpose.Legal);
            current = TenantLocation.Create(current.TenantLocationId, tenant.TenantId,
                current.CurrentVersion.TenantLocationVersionId, TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, Start.AddMonths(3),
                Recorded.AddMonths(3), "Tenant administration", "evidence-3", Actor(),
                [TenantLocationPurpose.Legal]);

            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().AddRange(former, current);
            await context.SaveChangesAsync();

            Assert.That(await context.Set<TenantLocationVersionPurpose>().IgnoreQueryFilters().CountAsync(item =>
                item.Purpose == TenantLocationPurpose.Legal), Is.EqualTo(2));
        }
    }

    /// <summary>Verifies restrictive foreign keys protect tenant, location and version history.</summary>
    [Test]
    public async Task Persistence_RestrictsDeletionOfTenantLocationAndVersionPrincipals()
    {
        (SqliteConnection connection, SqliteTestTenantsDbContext context) = await CreateDatabase();
        await using (connection)
        await using (context)
        {
            Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
            TenantLocation location = Location(tenant.TenantId, true, TenantLocationPurpose.Legal);
            context.Tenants.Add(tenant);
            context.Set<TenantLocation>().Add(location);
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<SqliteException>(async () =>
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM Tenants WHERE TenantId = {tenant.TenantId}"));
            await Assert.ThrowsAsync<SqliteException>(async () =>
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM TenantLocations WHERE TenantLocationId = {location.TenantLocationId}"));
            await Assert.ThrowsAsync<SqliteException>(async () =>
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM TenantLocationVersions WHERE TenantLocationVersionId = {location.CurrentVersion.TenantLocationVersionId}"));
        }
    }
}
