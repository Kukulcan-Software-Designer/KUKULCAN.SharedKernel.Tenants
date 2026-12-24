using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.ReviewTenantReactivation;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

[TestFixture]
public sealed class ReviewTenantReactivationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");
    private static ActorReference Actor(string id) => ActorReference.Create(ActorType.Human, id, "KUKULCAN.Auth", null);

    private static TenantReactivationRequest PendingReview()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.SuspensionBasis, "basis", "Basis", Now, Actor("admin"));
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative, null, Now, Actor("admin"), [basis]);
        TenantEvidenceReference resolution = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.CauseResolution, "resolution", "Resolved", Now, Actor("requester"));
        return TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId, suspension, Actor("requester"), "Reactivation", Now, [resolution]);
    }

    [Test]
    public async Task Handle_KukulcanReviewer_RecordsExplicitDecisionAndAudit()
    {
        TenantReactivationRequest request = PendingReview();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var verifier = new Mock<IReactivationEvidenceVerifier>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        var clock = new Mock<IClock>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(unitOfWork);
        LifecycleTestContext.SetupAudit(audit);
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, LifecycleTestContext.Ct)).ReturnsAsync(request);
        authorization.Setup(x => x.CanReviewAsync(Actor("reviewer"), LifecycleTestContext.Ct)).ReturnsAsync(true);
        verifier.Setup(x => x.VerifyAsync(request.TenantId, request.SuspensionId, request.Evidence, LifecycleTestContext.Ct))
            .ReturnsAsync(new ReactivationEvidenceVerification(true, true));
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(1));
        var handler = new ReviewTenantReactivationCommandHandler(repository.Object, authorization.Object, verifier.Object,
            unitOfWork.Object, audit.Object, clock.Object);

        Result result = await handler.Handle(new ReviewTenantReactivationCommand(request.RequestId,
            Actor("reviewer"), "Evidence verified", ReactivationReviewDecision.Approved), LifecycleTestContext.Ct);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingAuthorization));
            Assert.That(request.Reviewer, Is.EqualTo(Actor("reviewer")));
            Assert.That(request.ReviewReason, Is.EqualTo("Evidence verified"));
        });
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantReactivationReviewed"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task Handle_ActorWithoutKukulcanReviewPermission_DoesNotLoadRequest()
    {
        TenantReactivationRequest request = PendingReview();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var verifier = new Mock<IReactivationEvidenceVerifier>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupFailedTransaction(unitOfWork);
        authorization.Setup(x => x.CanReviewAsync(Actor("outsider"), LifecycleTestContext.Ct)).ReturnsAsync(false);
        var handler = new ReviewTenantReactivationCommandHandler(repository.Object, authorization.Object, verifier.Object,
            unitOfWork.Object, audit.Object, Mock.Of<IClock>());

        Result result = await handler.Handle(new ReviewTenantReactivationCommand(request.RequestId,
            Actor("outsider"), "Review", ReactivationReviewDecision.Approved), LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        repository.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
    }
    [Test]
    public async Task Handle_ApprovedDecisionWithUnverifiedCauseOrEvidence_LeavesRequestPendingReview()
    {
        TenantReactivationRequest request = PendingReview();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var verifier = new Mock<IReactivationEvidenceVerifier>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupFailedTransaction(unitOfWork);
        authorization.Setup(x => x.CanReviewAsync(Actor("reviewer"), LifecycleTestContext.Ct)).ReturnsAsync(true);
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, LifecycleTestContext.Ct)).ReturnsAsync(request);
        verifier.Setup(x => x.VerifyAsync(request.TenantId, request.SuspensionId, request.Evidence, LifecycleTestContext.Ct))
            .ReturnsAsync(new ReactivationEvidenceVerification(false, true));
        var handler = new ReviewTenantReactivationCommandHandler(repository.Object, authorization.Object, verifier.Object,
            unitOfWork.Object, audit.Object, Mock.Of<IClock>());

        Result result = await handler.Handle(new ReviewTenantReactivationCommand(request.RequestId,
            Actor("reviewer"), "Approved", ReactivationReviewDecision.Approved), LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingReview));
        audit.VerifyNoOtherCalls();
    }

}
