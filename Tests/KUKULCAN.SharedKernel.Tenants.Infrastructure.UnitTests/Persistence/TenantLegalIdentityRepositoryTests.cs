using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

/// <summary>Verifies legal identity repository loading and current-identifier lookup behavior.</summary>
[TestFixture]
public sealed class TenantLegalIdentityRepositoryTests
{
    private static TenantLegalIdentity CreateIdentity(Guid tenantId)
    {
        ActorReference actor = ActorReference.Create(ActorType.Human, "admin", "HostAuth", null);
        TenantLegalIdentity identity = TenantLegalIdentity.Create(Guid.NewGuid(), tenantId,
            "ES", "TAX_ID", Guid.NewGuid(), "B-123", "B123",
            DateTimeOffset.Parse("2026-01-01T00:00:00Z"), DateTimeOffset.Parse("2026-01-02T00:00:00Z"),
            "Official registry", "evidence-1", actor);
        identity.AddVersion(Guid.NewGuid(), "B-456", "B456",
            DateTimeOffset.Parse("2026-06-01T00:00:00Z"), DateTimeOffset.Parse("2026-06-02T00:00:00Z"),
            "Official registry", "evidence-2", actor);
        return identity;
    }

    /// <summary>Verifies GetByIdAsync loads the complete version history.</summary>
    [Test]
    public async Task GetByIdAsync_LoadsAllVersions()
    {
        using TestTenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, DateTimeOffset.UtcNow);
        TenantLegalIdentity identity = CreateIdentity(tenant.TenantId);
        context.Tenants.Add(tenant);
        context.TenantLegalIdentities.Add(identity);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        TenantLegalIdentity? loaded = await new TenantLegalIdentityRepository(context)
            .GetByIdAsync(identity.TenantLegalIdentityId);

        Assert.Multiple(() =>
        {
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded!.Versions, Has.Count.EqualTo(2));
            Assert.That(loaded.CurrentVersion.NormalizedIdentifier, Is.EqualTo("B456"));
        });
    }

    /// <summary>Verifies ExistsCurrentIdentifierAsync ignores historical versions.</summary>
    [Test]
    public async Task ExistsCurrentIdentifierAsync_OnlyMatchesCurrentVersions()
    {
        using TestTenantsDbContext context = new InfrastructureTestContext(Guid.NewGuid().ToString()).Create();
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, DateTimeOffset.UtcNow);
        TenantLegalIdentity identity = CreateIdentity(tenant.TenantId);
        context.Tenants.Add(tenant);
        context.TenantLegalIdentities.Add(identity);
        await context.SaveChangesAsync();
        TenantLegalIdentityRepository repository = new(context);

        bool historicalExists = await repository.ExistsCurrentIdentifierAsync("ES", "TAX_ID", "B123");
        bool currentExists = await repository.ExistsCurrentIdentifierAsync("ES", "TAX_ID", "B456");
        bool excludingIdentityExists = await repository.ExistsCurrentIdentifierAsync("ES", "TAX_ID", "B456",
            identity.TenantLegalIdentityId);

        Assert.Multiple(() =>
        {
            Assert.That(historicalExists, Is.False);
            Assert.That(currentExists, Is.True);
            Assert.That(excludingIdentityExists, Is.False);
        });
    }
}
