using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.Catalog;
using KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.AttachReactivationEvidence;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Moq;
using NUnit.Framework;
using KUKULCAN.SharedKernel.Results;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests.Features.TenantLifecycle;

[TestFixture]
public sealed class AttachReactivationEvidenceCommandHandlerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");
    private static ActorReference Actor(string id) => ActorReference.Create(ActorType.Human, id, "KUKULCAN.Auth", null);

    [Test]
    public async Task Handle_AccreditedRequesterAddsMissingResolutionEvidence_AdvancesToReviewAndAudits()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantEvidenceReference basis = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.SuspensionBasis, "basis", "Basis", Now, Actor("admin"));
        TenantSuspension suspension = TenantSuspension.Create(Guid.NewGuid(), tenant.TenantId,
            TenantSuspensionCause.SecurityRisk, "Security incident", TenantSuspensionOrigin.Administrative, null, Now, Actor("admin"), [basis]);
        TenantReactivationRequest request = TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
            suspension, Actor("requester"), "Reactivation", Now, []);
        TenantEvidenceReference resolution = TenantEvidenceReference.Create(Guid.NewGuid(), ReactivationEvidenceType.CauseResolution,
            "resolution", "Cause resolved", Now.AddDays(1), Actor("requester"));
        var repository = new Mock<ITenantReactivationRepository>(MockBehavior.Strict);
        var authorization = new Mock<IReactivationAuthorizationService>(MockBehavior.Strict);
        var unitOfWork = LifecycleTestContext.UnitOfWork();
        var audit = new Mock<IAuditEventWriter>(MockBehavior.Strict);
        LifecycleTestContext.SetupSuccessfulTransaction(unitOfWork);
        LifecycleTestContext.SetupAudit(audit);
        repository.Setup(x => x.GetRequestByIdAsync(request.RequestId, LifecycleTestContext.Ct)).ReturnsAsync(request);
        repository.Setup(x => x.GetSuspensionAsync(tenant.TenantId, suspension.SuspensionId, LifecycleTestContext.Ct)).ReturnsAsync(suspension);
        authorization.Setup(x => x.CanSubmitAsync(tenant.TenantId, Actor("requester"), LifecycleTestContext.Ct)).ReturnsAsync(true);
        var handler = new AttachReactivationEvidenceCommandHandler(repository.Object, authorization.Object,
            unitOfWork.Object, audit.Object);

        Result result = await handler.Handle(new AttachReactivationEvidenceCommand(request.RequestId,
            Actor("requester"), resolution, "Cause resolution evidence received"), LifecycleTestContext.Ct);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingReview));
            Assert.That(request.Evidence, Has.Count.EqualTo(1));
        });
        audit.Verify(x => x.WriteAsync(It.Is<AuditEventDraft>(e => e.EventType == "TenantReactivationEvidenceAdded"), LifecycleTestContext.Ct), Times.Once);
    }
}
