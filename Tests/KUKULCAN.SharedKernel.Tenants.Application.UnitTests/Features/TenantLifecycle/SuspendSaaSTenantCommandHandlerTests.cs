using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.SuspendSaaSTenant;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

[TestFixture]
public sealed class SuspendSaaSTenantCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");
    private static ActorReference Actor => ActorReference.Create(ActorType.Human, "kukulcan-admin", "KUKULCAN.Auth", null);

    [Test]
    public async Task Handle_AuthorizedSuspension_PersistsLifecycleAndAuditAtomically()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        tenant.SaaSLifecycle!.Activate();
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.SuspensionBasis,
            "case-123", "Approved suspension decision", Now, Actor);
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative,
            null, Now, Actor, [basis]);
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(unitOfWork);
        LifecycleTestContext.SetupAudit(audit);
        repository.Setup(x => x.GetLifecycleAsync(tenant.TenantId, LifecycleTestContext.Ct)).ReturnsAsync(tenant.SaaSLifecycle);
        repository.Setup(x => x.AddSuspensionAsync(suspension, LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        authorization.Setup(x => x.CanSuspendAsync(tenant.TenantId, Actor, LifecycleTestContext.Ct)).ReturnsAsync(true);

        var handler = new SuspendSaaSTenantCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object);
        Result result = await handler.Handle(new SuspendSaaSTenantCommand(tenant.TenantId, suspension, Actor,
            "Approved security suspension"), LifecycleTestContext.Ct);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(tenant.SaaSLifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
            Assert.That(tenant.SaaSLifecycle.LatestSuspensionId, Is.EqualTo(suspension.SuspensionId));
        });
        repository.Verify(x => x.AddSuspensionAsync(suspension, LifecycleTestContext.Ct), Times.Once);
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantSuspended"), LifecycleTestContext.Ct), Times.Once);
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantSuspensionRecorded"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task Handle_UnauthorizedActor_DoesNotLoadOrChangeLifecycle()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        authorization.Setup(x => x.CanSuspendAsync(tenant.TenantId, Actor, LifecycleTestContext.Ct)).ReturnsAsync(false);
        var handler = new SuspendSaaSTenantCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object);
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.SuspensionBasis,
            "case-123", "Suspension decision", Now, Actor);
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative,
            null, Now, Actor, [basis]);

        Result result = await handler.Handle(new SuspendSaaSTenantCommand(tenant.TenantId, suspension, Actor, "Reason"), LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        repository.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
        unitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
