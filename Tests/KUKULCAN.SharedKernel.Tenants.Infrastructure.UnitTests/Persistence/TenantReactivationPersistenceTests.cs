using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

/// <summary>Verifies suspension and reactivation records persist with their complete decision and evidence history.</summary>
[TestFixture]
public sealed class TenantReactivationPersistenceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");

    private static ActorReference Actor(string id, ActorType type = ActorType.Human) =>
        ActorReference.Create(type, id, "KUKULCAN.Auth", null);

    private static TenantEvidenceReference Evidence(ReactivationEvidenceType type, string reference) =>
        TenantEvidenceReference.Create(Guid.NewGuid(), type, reference, $"Evidence {reference}", Now, Actor("evidence-author"));

    [Test]
    public async Task Repository_RoundTripsSuspensionRequestReviewAuthorizationAndExecution()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using SqliteTestTenantsDbContext context = new(connection);
        await context.Database.EnsureCreatedAsync();

        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        tenant.SaaSLifecycle!.Activate();
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Confirmed security risk", TenantSuspensionOrigin.Administrative,
            null, Now, Actor("suspension-admin"),
            [Evidence(ReactivationEvidenceType.SuspensionBasis, "suspension-basis")]);
        tenant.SaaSLifecycle.Suspend(suspension);

        TenantReactivationRequest request = TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
            suspension, Actor("requester"), "Cause resolved", Now.AddDays(1),
            [Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolution")]);
        request.RecordReview(Actor("reviewer"), "Evidence verified", Now.AddDays(2),
            ReactivationReviewDecision.Approved);
        request.Authorize(Actor("authorizer"), "Approved", Now.AddDays(3));

        context.Tenants.Add(tenant);
        TenantReactivationRepository repository = new(context);
        await repository.AddSuspensionAsync(suspension);
        await repository.AddRequestAsync(request);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        SaaSTenantLifecycle reloadedLifecycle = (await repository.GetLifecycleAsync(tenant.TenantId))!;
        TenantSuspension reloadedSuspension = (await repository.GetSuspensionAsync(tenant.TenantId, suspension.SuspensionId))!;
        TenantReactivationRequest reloadedRequest = (await repository.GetRequestByIdAsync(request.RequestId))!;

        Assert.Multiple(() =>
        {
            Assert.That(reloadedLifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
            Assert.That(reloadedLifecycle.LatestSuspensionId, Is.EqualTo(suspension.SuspensionId));
            Assert.That(reloadedSuspension.Evidence, Has.Count.EqualTo(1));
            Assert.That(reloadedSuspension.SuspendedBy.ActorId, Is.EqualTo("suspension-admin"));
            Assert.That(reloadedRequest.State, Is.EqualTo(ReactivationRequestState.Authorized));
            Assert.That(reloadedRequest.Requester.ActorId, Is.EqualTo("requester"));
            Assert.That(reloadedRequest.Reviewer!.ActorId, Is.EqualTo("reviewer"));
            Assert.That(reloadedRequest.Authorizer!.ActorId, Is.EqualTo("authorizer"));
            Assert.That(reloadedRequest.Evidence, Has.Count.EqualTo(1));
            Assert.That(reloadedRequest.Version, Is.EqualTo(3));
        });

        reloadedRequest.Execute(reloadedLifecycle, new ReactivationBlockerSnapshot(false, false, false),
            Actor("tenants-service", ActorType.Service), Now.AddDays(4));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        TenantReactivationRequest executed = (await repository.GetRequestByIdAsync(request.RequestId))!;
        SaaSTenantLifecycle activeLifecycle = (await repository.GetLifecycleAsync(tenant.TenantId))!;

        Assert.Multiple(() =>
        {
            Assert.That(executed.State, Is.EqualTo(ReactivationRequestState.Executed));
            Assert.That(executed.Executor!.ActorId, Is.EqualTo("tenants-service"));
            Assert.That(executed.ExecutedAtUtc, Is.EqualTo(Now.AddDays(4)));
            Assert.That(executed.ExecutionBlockers!.HasBlockers, Is.False);
            Assert.That(executed.OpenTenantId, Is.Null);
            Assert.That(activeLifecycle.State, Is.EqualTo(TenantLifecycleState.Active));
            Assert.That(activeLifecycle.Version, Is.EqualTo(4));
        });
        Assert.That(await repository.HasOpenRequestAsync(tenant.TenantId), Is.False);
    }
}
