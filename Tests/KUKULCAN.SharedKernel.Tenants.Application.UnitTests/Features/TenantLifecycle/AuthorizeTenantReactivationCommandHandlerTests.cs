using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.AuthorizeTenantReactivation;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

[TestFixture]
public sealed class AuthorizeTenantReactivationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");
    private static ActorReference Actor(string id) => ActorReference.Create(ActorType.Human, id, "KUKULCAN.Auth", null);

    private static TenantReactivationRequest PendingAuthorization()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.SuspensionBasis, "basis", "Basis", Now, Actor("admin"));
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative, null, Now, Actor("admin"), [basis]);
        TenantEvidenceReference resolution = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.CauseResolution, "resolution", "Resolved", Now, Actor("requester"));
        TenantReactivationRequest request = TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId, suspension, Actor("requester"), "Reactivation", Now, [resolution]);
        request.RecordReview(Actor("reviewer"), "Reviewed", Now.AddDays(1), ReactivationReviewDecision.Approved);
        return request;
    }

    [Test]
    public async Task Handle_DifferentKukulcanAuthorizer_ExplicitlyAuthorizesRequest()
    {
        TenantReactivationRequest request = PendingAuthorization();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        var clock = new Mock<IClock>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(unitOfWork);
        LifecycleTestContext.SetupAudit(audit);
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, LifecycleTestContext.Ct)).ReturnsAsync(request);
        authorization.Setup(x => x.CanAuthorizeAsync(Actor("authorizer"), LifecycleTestContext.Ct)).ReturnsAsync(true);
        clock.SetupGet(x => x.UtcNow).Returns(Now.AddDays(2));
        var handler = new AuthorizeTenantReactivationCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object, clock.Object);

        Result result = await handler.Handle(new AuthorizeTenantReactivationCommand(request.RequestId,
            Actor("authorizer"), "Approved", true), LifecycleTestContext.Ct);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.Authorized));
            Assert.That(request.Authorizer, Is.EqualTo(Actor("authorizer")));
        });
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantReactivationAuthorized"), LifecycleTestContext.Ct), Times.Once);
    }

    [Test]
    public async Task Handle_RequesterCannotAuthorizeEvenWhenPermissionAdapterApproves()
    {
        TenantReactivationRequest request = PendingAuthorization();
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupFailedTransaction(unitOfWork);
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, LifecycleTestContext.Ct)).ReturnsAsync(request);
        authorization.Setup(x => x.CanAuthorizeAsync(Actor("requester"), LifecycleTestContext.Ct)).ReturnsAsync(true);
        var handler = new AuthorizeTenantReactivationCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object, Mock.Of<IClock>());

        Result result = await handler.Handle(new AuthorizeTenantReactivationCommand(request.RequestId,
            Actor("requester"), "Self approval", true), LifecycleTestContext.Ct);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingAuthorization));
        audit.VerifyNoOtherCalls();
    }
}
