using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.ExecuteTenantReactivation;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

/// <summary>Verifies transactional execution and fresh blocker validation for Tenant reactivation.</summary>
[TestFixture]
public sealed class ExecuteTenantReactivationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");

    private static ActorReference Actor(ActorType type, string id) =>
        ActorReference.Create(type, id, "KUKULCAN.Tenants", null);

    private static (SaaSTenantLifecycle Lifecycle, TenantReactivationRequest Request) AuthorizedRequest()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        SaaSTenantLifecycle lifecycle = tenant.SaaSLifecycle!;
        lifecycle.Activate();
        ActorReference human = Actor(ActorType.Human, "admin");
        TenantEvidenceReference suspensionEvidence = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.SuspensionBasis, "suspension-doc", "Suspension decision", Now, human);
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative,
            null, Now, human, [suspensionEvidence]);
        lifecycle.Suspend(suspension);

        TenantEvidenceReference resolution = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.CauseResolution, "resolution-doc", "Cause resolved", Now.AddDays(1), human);
        TenantReactivationRequest request = TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
            suspension, human, "Cause resolved", Now.AddDays(1), [resolution]);
        request.RecordReview(Actor(ActorType.Human, "reviewer"), "Reviewed", Now.AddDays(2),
            ReactivationReviewDecision.Approved);
        request.Authorize(Actor(ActorType.Human, "authorizer"), "Approved", Now.AddDays(3));
        return (lifecycle, request);
    }

    /// <summary>Verifies blocker state is queried after transaction start and audit commits with reactivation.</summary>
    [Test]
    public async Task Handle_AuthorizedRequest_RevalidatesBlockersInsideTransactionAndAuditsBothAggregates()
    {
        (SaaSTenantLifecycle lifecycle, TenantReactivationRequest request) = AuthorizedRequest();
        var events = new List<string>();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var eligibility = new Mock<IReactivationEligibilityChecker>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var verifier = new Mock<IReactivationEvidenceVerifier>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        var clock = new Mock<IClock>(MockBehavior.Strict);

        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, CancellationToken.None))
            .ReturnsAsync(request);
        repository.Setup(x => x.GetLifecycleAsync(lifecycle.TenantId, CancellationToken.None))
            .ReturnsAsync(lifecycle);
        unitOfWork.Setup(x => x.BeginTransactionAsync(CancellationToken.None))
            .Callback(() => events.Add("begin")).Returns(Task.CompletedTask);
        eligibility.Setup(x => x.CheckAsync(lifecycle.TenantId, request.SuspensionId, CancellationToken.None))
            .Callback(() => events.Add("eligibility")).ReturnsAsync(new ReactivationBlockerSnapshot(false, false, false));
        authorization.Setup(x => x.CanExecuteAsync(Actor(ActorType.Service, "tenants-service"), CancellationToken.None))
            .ReturnsAsync(true);
        verifier.Setup(x => x.VerifyAsync(lifecycle.TenantId, request.SuspensionId, request.Evidence, CancellationToken.None))
            .ReturnsAsync(new ReactivationEvidenceVerification(true, true));
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), CancellationToken.None))
            .Callback(() => events.Add("audit")).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        unitOfWork.Setup(x => x.CommitTransactionAsync(CancellationToken.None))
            .Callback(() => events.Add("commit")).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(4));

        var handler = new ExecuteTenantReactivationCommandHandler(repository.Object, eligibility.Object,
            verifier.Object, authorization.Object, unitOfWork.Object, audit.Object, clock.Object);
        Result result = await handler.Handle(
            new ExecuteTenantReactivationCommand(request.RequestId, Actor(ActorType.Service, "tenants-service")),
            CancellationToken.None);

        Result retry = await handler.Handle(
            new ExecuteTenantReactivationCommand(request.RequestId, Actor(ActorType.Service, "tenants-service")),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(retry.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.Executed));
            Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Active));
            Assert.That(events.IndexOf("begin"), Is.LessThan(events.IndexOf("eligibility")));
            Assert.That(events.IndexOf("eligibility"), Is.LessThan(events.IndexOf("audit")));
            Assert.That(events.IndexOf("audit"), Is.LessThan(events.IndexOf("commit")));
        });
        eligibility.Verify(x => x.CheckAsync(lifecycle.TenantId, request.SuspensionId, CancellationToken.None), Times.Once);
        audit.Verify(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), CancellationToken.None), Times.Exactly(2));
    }

    /// <summary>Verifies a newly detected blocker prevents the state transition and records NotExecutable.</summary>
    [Test]
    public async Task Handle_NewCriticalIncident_MarksRequestNotExecutableAndKeepsTenantSuspended()
    {
        (SaaSTenantLifecycle lifecycle, TenantReactivationRequest request) = AuthorizedRequest();
        var repository = new Mock<ITenantReactivationRepository>();
        var eligibility = new Mock<IReactivationEligibilityChecker>();
        var authorization = new Mock<IReactivationAuthorizationService>();
        var verifier = new Mock<IReactivationEvidenceVerifier>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var audit = new Mock<IAuditEventWriter>();
        var clock = new Mock<IClock>();
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, CancellationToken.None)).ReturnsAsync(request);
        repository.Setup(x => x.GetLifecycleAsync(lifecycle.TenantId, CancellationToken.None)).ReturnsAsync(lifecycle);
        eligibility.Setup(x => x.CheckAsync(lifecycle.TenantId, request.SuspensionId, CancellationToken.None))
            .ReturnsAsync(new ReactivationBlockerSnapshot(true, false, false));
        authorization.Setup(x => x.CanExecuteAsync(Actor(ActorType.Service, "tenants-service"), CancellationToken.None))
            .ReturnsAsync(true);
        verifier.Setup(x => x.VerifyAsync(lifecycle.TenantId, request.SuspensionId, request.Evidence, CancellationToken.None))
            .ReturnsAsync(new ReactivationEvidenceVerification(true, true));
        unitOfWork.Setup(x => x.BeginTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        unitOfWork.Setup(x => x.CommitTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), CancellationToken.None)).Returns(Task.CompletedTask);
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(4));

        var handler = new ExecuteTenantReactivationCommandHandler(repository.Object, eligibility.Object,
            verifier.Object, authorization.Object, unitOfWork.Object, audit.Object, clock.Object);
        Result result = await handler.Handle(
            new ExecuteTenantReactivationCommand(request.RequestId, Actor(ActorType.Service, "tenants-service")),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.NotExecutable));
            Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
        });
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantReactivationNotExecutable"),
            CancellationToken.None), Times.Once);
    }
    /// <summary>Verifies the cause and evidence are checked again at execution, after prior authorization.</summary>
    [Test]
    public async Task Handle_CauseNoLongerResolved_MarksRequestNotExecutable()
    {
        (SaaSTenantLifecycle lifecycle, TenantReactivationRequest request) = AuthorizedRequest();
        var repository = new Mock<ITenantReactivationRepository>();
        var eligibility = new Mock<IReactivationEligibilityChecker>();
        var verifier = new Mock<IReactivationEvidenceVerifier>();
        var authorization = new Mock<IReactivationAuthorizationService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var audit = new Mock<IAuditEventWriter>();
        var clock = new Mock<IClock>();
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, CancellationToken.None)).ReturnsAsync(request);
        repository.Setup(x => x.GetLifecycleAsync(lifecycle.TenantId, CancellationToken.None)).ReturnsAsync(lifecycle);
        eligibility.Setup(x => x.CheckAsync(lifecycle.TenantId, request.SuspensionId, CancellationToken.None))
            .ReturnsAsync(new ReactivationBlockerSnapshot(false, false, false));
        verifier.Setup(x => x.VerifyAsync(lifecycle.TenantId, request.SuspensionId, request.Evidence, CancellationToken.None))
            .ReturnsAsync(new ReactivationEvidenceVerification(false, true));
        authorization.Setup(x => x.CanExecuteAsync(Actor(ActorType.Service, "tenants-service"), CancellationToken.None))
            .ReturnsAsync(true);
        unitOfWork.Setup(x => x.BeginTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        unitOfWork.Setup(x => x.CommitTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        unitOfWork.Setup(x => x.EndTransactionAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        audit.Setup(x => x.WriteAsync(It.IsAny<AuditEventDraft>(), CancellationToken.None)).Returns(Task.CompletedTask);
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(4));
        var handler = new ExecuteTenantReactivationCommandHandler(repository.Object, eligibility.Object,
            verifier.Object, authorization.Object, unitOfWork.Object, audit.Object, clock.Object);

        Result result = await handler.Handle(new ExecuteTenantReactivationCommand(request.RequestId,
            Actor(ActorType.Service, "tenants-service")), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.NotExecutable));
            Assert.That(lifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
            Assert.That(request.ExecutionBlockers!.HasUnresolvedSuspensionCause, Is.True);
            Assert.That(request.ExecutionBlockers.HasBlockers, Is.True);
        });
    }

}
