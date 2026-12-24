using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using Microsoft.Data.Sqlite;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class TenantPersistenceModelTests
{
    [Test]
    public void Model_MapsTenantIdentityAndProfileWithoutLifecycleState()
    {
        using TenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        IEntityType entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Tenant))!;

        Assert.Multiple(() =>
        {
            Assert.That(entity.GetTableName(), Is.EqualTo("Tenants"));
            Assert.That(entity.FindProperty(nameof(Tenant.TenantId)), Is.Not.Null);
            Assert.That(entity.FindProperty(nameof(Tenant.Profile))!.IsNullable, Is.False);
            Assert.That(entity.FindProperty("State"), Is.Null);
            Assert.That(entity.FindProperty(nameof(Tenant.Version))!.IsConcurrencyToken, Is.True);
        });
    }

    [Test]
    public void Model_MapsSaaSLifecycleSeparatelyWithTenantPrimaryForeignKey()
    {
        using TenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        IEntityType entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(SaaSTenantLifecycle))!;
        IForeignKey tenantForeignKey = entity.GetForeignKeys().Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Tenant));

        Assert.Multiple(() =>
        {
            Assert.That(entity.GetTableName(), Is.EqualTo("SaaSTenantLifecycle"));
            Assert.That(entity.FindPrimaryKey()!.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { nameof(SaaSTenantLifecycle.TenantId) }));
            Assert.That(entity.FindProperty(nameof(SaaSTenantLifecycle.State))!.IsNullable, Is.False);
            Assert.That(entity.FindProperty(nameof(SaaSTenantLifecycle.Version))!.IsConcurrencyToken, Is.True);
            Assert.That(tenantForeignKey.PrincipalEntityType.ClrType, Is.EqualTo(typeof(Tenant)));
            Assert.That(tenantForeignKey.Properties.Select(property => property.Name),
                Is.EqualTo(new[] { "TenantId", "Profile" }));
            Assert.That(tenantForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
            Assert.That(entity.GetCheckConstraints().Single().Sql, Is.EqualTo("Profile = 1"));
        });
    }

    [Test]
    public async Task Persistence_OnPremisesTenantHasNoSaaSLifecycleRecord()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();

        Tenant onPremises = Tenant.Create(Guid.NewGuid(), TenantProfile.OnPremises, DateTimeOffset.UtcNow);
        Tenant saas = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, DateTimeOffset.UtcNow);
        context.Tenants.AddRange(onPremises, saas);
        int savedEntries = await context.SaveChangesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(savedEntries, Is.EqualTo(3));
            Assert.That(context.Tenants.IgnoreQueryFilters().Count(), Is.EqualTo(2));
            Assert.That(context.SaaSTenantLifecycles.IgnoreQueryFilters().Select(item => item.TenantId).ToArray(),
                Is.EqualTo(new[] { saas.TenantId }));
            Assert.That(context.SaaSTenantLifecycles.IgnoreQueryFilters()
                .Any(item => item.TenantId == onPremises.TenantId), Is.False);
        });

        await Assert.ThrowsAsync<SqliteException>(async () =>
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO SaaSTenantLifecycle (TenantId, Profile, State, Version)
                VALUES ({onPremises.TenantId}, {(int)TenantProfile.SaaS}, 'PendingActivation', 1)
                """));
    }

    [Test]
    public void Model_ConstrainsSaaSLifecycleProfileToSaaS()
    {
        using TenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        IEntityType entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(SaaSTenantLifecycle))!;

        Assert.That(entity.FindProperty(nameof(SaaSTenantLifecycle.Profile))!.IsNullable, Is.False);
    }
}
