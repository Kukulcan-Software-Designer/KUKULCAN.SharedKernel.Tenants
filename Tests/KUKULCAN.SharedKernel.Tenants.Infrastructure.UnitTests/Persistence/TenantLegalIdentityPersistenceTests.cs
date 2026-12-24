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

/// <summary>Verifies provider-neutral persistence of legal identity and version history.</summary>
[TestFixture]
public sealed class TenantLegalIdentityPersistenceTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
    private static readonly DateTimeOffset Recorded = DateTimeOffset.Parse("2026-01-02T00:00:00Z");

    private static ActorReference Actor() => ActorReference.Create(ActorType.Human, "admin-1", "HostAuth", null);

    private static TenantLegalIdentity Identity(Guid tenantId, string original, string normalized) =>
        TenantLegalIdentity.Create(Guid.NewGuid(), tenantId, "ES", "TAX_ID", Guid.NewGuid(),
            original, normalized, Start, Recorded, "Official registry", "evidence-1", Actor());

    /// <summary>Verifies the relational mappings, constraints and immutable actor snapshot columns.</summary>
    [Test]
    public void Model_MapsLegalIdentityAndVersionHistory()
    {
        using TenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        IModel model = context.GetService<IDesignTimeModel>().Model;
        IEntityType identity = model.FindEntityType(typeof(TenantLegalIdentity))!;
        IEntityType version = model.FindEntityType(typeof(TenantLegalIdentityVersion))!;
        IForeignKey tenantForeignKey = identity.GetForeignKeys().Single();
        IForeignKey identityForeignKey = version.GetForeignKeys().Single();
        IEntityType actor = version.FindNavigation(nameof(TenantLegalIdentityVersion.Actor))!.TargetEntityType;

        Assert.Multiple(() =>
        {
            Assert.That(identity.GetTableName(), Is.EqualTo("TenantLegalIdentities"));
            Assert.That(identity.FindPrimaryKey()!.Properties.Single().Name,
                Is.EqualTo(nameof(TenantLegalIdentity.TenantLegalIdentityId)));
            Assert.That(identity.FindProperty(nameof(TenantLegalIdentity.Version))!.IsConcurrencyToken, Is.True);
            Assert.That(tenantForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(Tenant)));
            Assert.That(tenantForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(identity.GetKeys().Any(key => key.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantLegalIdentityId", "JurisdictionCode", "IdentifierType" })), Is.True);

            Assert.That(version.GetTableName(), Is.EqualTo("TenantLegalIdentityVersions"));
            Assert.That(version.FindPrimaryKey()!.Properties.Single().Name,
                Is.EqualTo(nameof(TenantLegalIdentityVersion.TenantLegalIdentityVersionId)));
            Assert.That(identityForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(TenantLegalIdentity)));
            Assert.That(identityForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.ValidFromUtc)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.ValidUntilUtc)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.CurrentNormalizedIdentifier)), Is.Not.Null);
            Assert.That(version.FindProperty(nameof(TenantLegalIdentityVersion.CurrentVersionIdentityId)), Is.Not.Null);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantLegalIdentityId", "VersionNumber" })), Is.True);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "JurisdictionCode", "IdentifierType", "CurrentNormalizedIdentifier" })), Is.True);
            Assert.That(version.GetIndexes().Any(index => index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "CurrentVersionIdentityId" })), Is.True);
            Assert.That(actor.FindProperty(nameof(ActorReference.ActorType)), Is.Not.Null);
            Assert.That(actor.FindProperty(nameof(ActorReference.ActorId)), Is.Not.Null);
            Assert.That(actor.FindProperty(nameof(ActorReference.ActorSource)), Is.Not.Null);
            Assert.That(actor.FindProperty(nameof(ActorReference.DisplayReference)), Is.Not.Null);
        });
    }

    /// <summary>Verifies current version selection does not depend on database collection materialization order.</summary>
    [Test]
    public async Task Persistence_CurrentVersionIsSelectedByValidityNotNavigationOrder()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();

        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
        TenantLegalIdentity identity = TenantLegalIdentity.Create(Guid.NewGuid(), tenant.TenantId,
            "ES", "TAX_ID", Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
            "B-123", "B123", Start, Recorded, "Official registry", null, Actor());
        identity.AddVersion(Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "B-456", "B456", Start.AddMonths(2), Recorded.AddMonths(2), "Official registry", null, Actor());
        context.Tenants.Add(tenant);
        context.TenantLegalIdentities.Add(identity);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        TenantLegalIdentity reloaded = await context.TenantLegalIdentities.IgnoreQueryFilters()
            .Include(item => item.Versions)
            .SingleAsync(item => item.TenantLegalIdentityId == identity.TenantLegalIdentityId);

        Assert.Multiple(() =>
        {
            Assert.That(reloaded.CurrentVersion.VersionNumber, Is.EqualTo(2));
            Assert.That(reloaded.CurrentVersion.NormalizedIdentifier, Is.EqualTo("B456"));
            Assert.That(reloaded.Versions.Select(version => version.VersionNumber), Is.EqualTo(new[] { 1, 2 }));
        });
    }

    /// <summary>Verifies current identifier uniqueness and permits historical reuse after validity ends.</summary>
    [Test]
    public async Task Persistence_CurrentIdentifierIsUniqueAndHistoricalIdentifierCanBeReused()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();

        Tenant firstTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
        Tenant secondTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
        TenantLegalIdentity firstIdentity = Identity(firstTenant.TenantId, "B-123", "B123");
        context.Tenants.AddRange(firstTenant, secondTenant);
        context.TenantLegalIdentities.Add(firstIdentity);
        await context.SaveChangesAsync();

        TenantLegalIdentity secondIdentity = Identity(secondTenant.TenantId, "B-123", "B123");
        context.TenantLegalIdentities.Add(secondIdentity);
        await Assert.ThrowsAsync<DbUpdateException>(async () => await context.SaveChangesAsync());
        context.ChangeTracker.Clear();

        TenantLegalIdentity persistedFirst = await context.TenantLegalIdentities
            .IgnoreQueryFilters()
            .Include(item => item.Versions)
            .SingleAsync(item => item.TenantLegalIdentityId == firstIdentity.TenantLegalIdentityId);
        persistedFirst.AddVersion(Guid.NewGuid(), "B-456", "B456", Start.AddMonths(2),
            Recorded.AddMonths(2), "Official registry", "evidence-2", Actor());
        await context.SaveChangesAsync();

        TenantLegalIdentity reusedIdentity = Identity(secondTenant.TenantId, "B-123", "B123");
        context.TenantLegalIdentities.Add(reusedIdentity);
        await context.SaveChangesAsync();

        Assert.That(await context.TenantLegalIdentityVersions.CountAsync(version =>
            version.NormalizedIdentifier == "B123" && version.CurrentNormalizedIdentifier == "B123"), Is.EqualTo(1));
        context.ChangeTracker.Clear();
        TenantLegalIdentityVersion historical = await context.TenantLegalIdentityVersions.AsNoTracking()
            .SingleAsync(version => version.NormalizedIdentifier == "B123" &&
                version.CurrentNormalizedIdentifier == null);
        Assert.Multiple(() =>
        {
            Assert.That(historical.ValidUntilUtc, Is.EqualTo(Start.AddMonths(2)));
            Assert.That(historical.CurrentVersionIdentityId, Is.Null);
            Assert.That(historical.Actor.ActorType, Is.EqualTo(ActorType.Human));
            Assert.That(historical.Actor.ActorId, Is.EqualTo("admin-1"));
            Assert.That(historical.Actor.ActorSource, Is.EqualTo("HostAuth"));
        });
    }

    /// <summary>Verifies the database rejects more than one current version for a stable legal identity.</summary>
    [Test]
    public async Task Persistence_EnforcesAtMostOneCurrentVersionPerIdentity()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();

        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
        TenantLegalIdentity identity = Identity(tenant.TenantId, "B-123", "B123");
        context.Tenants.Add(tenant);
        context.TenantLegalIdentities.Add(identity);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<SqliteException>(async () =>
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO TenantLegalIdentityVersions (
                    TenantLegalIdentityVersionId, TenantLegalIdentityId, CurrentVersionIdentityId, VersionNumber,
                    JurisdictionCode, IdentifierType, OriginalIdentifier, NormalizedIdentifier,
                    CurrentNormalizedIdentifier, ValidFromUtc, ValidUntilUtc, SourceReference,
                    EvidenceReference, RecordedAtUtc, ActorType, ActorId, ActorSource, ActorDisplayReference)
                VALUES (
                    {Guid.NewGuid()}, {identity.TenantLegalIdentityId}, {identity.TenantLegalIdentityId}, {2},
                    {"ES"}, {"TAX_ID"}, {"B-456"}, {"B456"}, {"B456"},
                    {"2026-06-01T00:00:00.0000000Z"}, {null}, {"Official registry"},
                    {null}, {"2026-06-02T00:00:00.0000000Z"}, {"Human"}, {"admin-2"}, {"HostAuth"}, {null})
                """));
    }

    /// <summary>Verifies optimistic concurrency prevents two writers from closing the same current version.</summary>
    [Test]
    public async Task Persistence_ConcurrentVersionChangesRejectStaleWriter()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext firstContext = new(connection);
        await using SqliteTestTenantsDbContext secondContext = new(connection);
        await firstContext.Database.EnsureCreatedAsync();

        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Start);
        TenantLegalIdentity identity = Identity(tenant.TenantId, "B-123", "B123");
        firstContext.Tenants.Add(tenant);
        firstContext.TenantLegalIdentities.Add(identity);
        await firstContext.SaveChangesAsync();

        TenantLegalIdentity firstWriter = await firstContext.TenantLegalIdentities.IgnoreQueryFilters()
            .Include(item => item.Versions)
            .SingleAsync(item => item.TenantLegalIdentityId == identity.TenantLegalIdentityId);
        TenantLegalIdentity secondWriter = await secondContext.TenantLegalIdentities.IgnoreQueryFilters()
            .Include(item => item.Versions)
            .SingleAsync(item => item.TenantLegalIdentityId == identity.TenantLegalIdentityId);

        firstWriter.AddVersion(Guid.NewGuid(), "B-456", "B456", Start.AddMonths(2),
            Recorded.AddMonths(2), "Official registry", "evidence-2", Actor());
        secondWriter.AddVersion(Guid.NewGuid(), "B-789", "B789", Start.AddMonths(3),
            Recorded.AddMonths(3), "Official registry", "evidence-3", Actor());
        await firstContext.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () => await secondContext.SaveChangesAsync());
    }
}
