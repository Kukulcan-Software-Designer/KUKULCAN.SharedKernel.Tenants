using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies profile-specific Tenant identity and SaaS lifecycle invariants.</summary>
/// <summary>Verifies Tenant lifecycle and reactivation domain invariants.</summary>
[TestFixture]
public sealed class TenantProfileTests
{
    private static TenantSuspension SuspensionFor(Guid tenantId)
    {
        ActorReference actor = ActorReference.Create(ActorType.Human, "admin", "KUKULCAN.Auth", null);
        TenantEvidenceReference evidence = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.SuspensionBasis, "suspension-basis", "Documented suspension basis",
            DateTimeOffset.UtcNow, actor);
        return TenantSuspension.Create(Guid.NewGuid(), tenantId, TenantSuspensionCause.SecurityRisk,
            "Confirmed security risk", TenantSuspensionOrigin.Administrative, null,
            DateTimeOffset.UtcNow, actor, [evidence]);
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Create_SaaSTenant_CreatesPendingLifecycle()
    {
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset createdAtUtc = DateTimeOffset.Parse("2026-12-23T10:00:00+01:00");
        Tenant tenant = Tenant.Create(tenantId, TenantProfile.SaaS, createdAtUtc);

        Assert.Multiple(() =>
        {
            Assert.That(tenant.TenantId, Is.EqualTo(tenantId));
            Assert.That(tenant.Profile, Is.EqualTo(TenantProfile.SaaS));
            Assert.That(tenant.CreatedAtUtc, Is.EqualTo(createdAtUtc.ToUniversalTime()));
            Assert.That(tenant.Version, Is.EqualTo(1));
            Assert.That(tenant.SaaSLifecycle, Is.Not.Null);
            Assert.That(tenant.SaaSLifecycle!.TenantId, Is.EqualTo(tenantId));
            Assert.That(tenant.SaaSLifecycle.Profile, Is.EqualTo(TenantProfile.SaaS));
            Assert.That(tenant.SaaSLifecycle.State, Is.EqualTo(TenantLifecycleState.PendingActivation));
            Assert.That(tenant.SaaSLifecycle.Version, Is.EqualTo(1));
        });
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Create_OnPremisesTenant_HasNoSaaSLifecycleOrState()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.OnPremises,
            DateTimeOffset.Parse("2026-12-23T10:00:00Z"));

        Assert.Multiple(() =>
        {
            Assert.That(tenant.Profile, Is.EqualTo(TenantProfile.OnPremises));
            Assert.That(tenant.SaaSLifecycle, Is.Null);
            Assert.That(typeof(Tenant).GetProperty("State"), Is.Null);
        });
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Create_EmptyTenantId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Tenant.Create(Guid.Empty, TenantProfile.SaaS, DateTimeOffset.UtcNow));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Create_UndefinedProfile_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Tenant.Create(Guid.NewGuid(), (TenantProfile)99, DateTimeOffset.UtcNow));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void SaaSLifecycle_Transitions_FollowApprovedStateMachine()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, DateTimeOffset.UtcNow);
        SaaSTenantLifecycle lifecycle = tenant.SaaSLifecycle!;

        lifecycle.Activate();
        Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Active));

        lifecycle.Suspend(SuspensionFor(tenant.TenantId));
        Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));

        Assert.Throws<InvalidOperationException>(lifecycle.Activate);
        Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
        Assert.That(lifecycle.Version, Is.EqualTo(3));

        lifecycle.Archive();
        Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Archived));
        Assert.That(lifecycle.Version, Is.EqualTo(4));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void SaaSLifecycle_ArchivedIsTerminal()
    {
        Guid tenantId = Guid.NewGuid();
        SaaSTenantLifecycle lifecycle = Tenant.Create(tenantId, TenantProfile.SaaS,
            DateTimeOffset.UtcNow).SaaSLifecycle!;
        lifecycle.Archive();

        Assert.Throws<InvalidOperationException>(lifecycle.Activate);
        Assert.Throws<InvalidOperationException>(() => lifecycle.Suspend(SuspensionFor(tenantId)));
        Assert.Throws<InvalidOperationException>(lifecycle.Archive);
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void SaaSLifecycle_PendingActivationCanBeArchivedWithoutActivation()
    {
        SaaSTenantLifecycle lifecycle = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS,
            DateTimeOffset.UtcNow).SaaSLifecycle!;
        lifecycle.Archive();
        Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Archived));
    }
}
