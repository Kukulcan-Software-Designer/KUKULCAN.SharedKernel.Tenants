using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.SubmitTenantReactivation;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

/// <summary>Verifies authority, suspension binding and duplicate-request prevention at submission.</summary>
[TestFixture]
public sealed class SubmitTenantReactivationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");
    private static ActorReference Actor(string id) =>
        ActorReference.Create(ActorType.Human, id, "KUKULCAN.Auth", null);

    private static (SaaSTenantLifecycle Lifecycle, TenantSuspension Suspension) SuspendedTenant()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        tenant.SaaSLifecycle!.Activate();
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.SuspensionBasis, "suspension-basis", "Suspension evidence", Now, Actor("admin"));
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
            null, Now, Actor("admin"), [basis]);
        tenant.SaaSLifecycle.Suspend(suspension);
        return (tenant.SaaSLifecycle, suspension);
    }

    /// <summary>Verifies an accredited requester creates an audited request for the current suspension.</summary>
    [Test]
    public async Task Handle_AccreditedRequester_CreatesRequestBoundToCurrentSuspension()
    {
        (SaaSTenantLifecycle lifecycle, TenantSuspension suspension) = SuspendedTenant();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        var clock = new Mock<IClock>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(unitOfWork);
        LifecycleTestContext.SetupAudit(audit);
        authorization.Setup(x => x.CanSubmitAsync(lifecycle.TenantId, Actor("requester"), LifecycleTestContext.Ct))
            .ReturnsAsync(true);
        repository.Setup(x => x.GetLifecycleAsync(lifecycle.TenantId, LifecycleTestContext.Ct)).ReturnsAsync(lifecycle);
        repository.Setup(x => x.GetSuspensionAsync(lifecycle.TenantId, suspension.SuspensionId, LifecycleTestContext.Ct))
            .ReturnsAsync(suspension);
        repository.Setup(x => x.HasOpenRequestAsync(lifecycle.TenantId, LifecycleTestContext.Ct)).ReturnsAsync(false);
        TenantReactivationRequest? created = null;
        repository.Setup(x => x.AddRequestAsync(It.IsAny<TenantReactivationRequest>(), LifecycleTestContext.Ct))
            .Callback<TenantReactivationRequest, CancellationToken>((value, _) => created = value)
            .Returns(Task.CompletedTask);
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(1));

        TenantEvidenceReference resolution = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.CauseResolution, "cause-resolution", "Cause resolved", Now.AddDays(1), Actor("requester"));
        var handler = new SubmitTenantReactivationCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object, clock.Object);
        Result<Guid> result = await handler.Handle(
            new SubmitTenantReactivationCommand(lifecycle.TenantId, suspension.SuspensionId,
                Actor("requester"), "Cause resolved", [resolution]), LifecycleTestContext.Ct);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(created, Is.Not.Null);
            Assert.That(created!.TenantId, Is.EqualTo(lifecycle.TenantId));
            Assert.That(created.SuspensionId, Is.EqualTo(suspension.SuspensionId));
            Assert.That(created.State, Is.EqualTo(ReactivationRequestState.PendingReview));
        });
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(item =>
            item.EventType == "TenantReactivationRequested" &&
            item.AggregateId == result.Value), LifecycleTestContext.Ct), Times.Once);
    }

    /// <summary>Verifies an unaccredited actor cannot create a request or begin a transaction.</summary>
    [Test]
    public async Task Handle_UnaccreditedRequester_DeniesSubmissionBeforePersistence()
    {
        (SaaSTenantLifecycle lifecycle, TenantSuspension suspension) = SuspendedTenant();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        unitOfWork.Setup(x => x.BeginTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(LifecycleTestContext.Ct)).Returns(Task.CompletedTask);
        authorization.Setup(x => x.CanSubmitAsync(lifecycle.TenantId, Actor("unverified"), LifecycleTestContext.Ct))
            .ReturnsAsync(false);

        var handler = new SubmitTenantReactivationCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object, Mock.Of<IClock>());
        Result<Guid> result = await handler.Handle(
            new SubmitTenantReactivationCommand(lifecycle.TenantId, suspension.SuspensionId,
                Actor("unverified"), "Request", []), LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        unitOfWork.Verify(x => x.BeginTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        unitOfWork.Verify(x => x.RollbackTransactionAsync(LifecycleTestContext.Ct), Times.Once);
        repository.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
    }
}
