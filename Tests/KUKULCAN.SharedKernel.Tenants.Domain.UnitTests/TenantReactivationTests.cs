using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies Tenant lifecycle and reactivation domain invariants.</summary>
[TestFixture]
public sealed class TenantReactivationTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-24T10:00:00Z");

    private static ActorReference Actor(string id) =>
        ActorReference.Create(ActorType.Human, id, "KUKULCAN.Auth", null);

    private static TenantEvidenceReference Evidence(ReactivationEvidenceType type, string id) =>
        TenantEvidenceReference.Create(Guid.NewGuid(), type, id, $"Verified evidence {id}", Now, Actor("evidence-reviewer"));

    private static TenantSuspension CreateSuspension(Tenant tenant, TenantSuspensionOrigin origin = TenantSuspensionOrigin.Administrative)
    {
        ActorReference suspensionActor = origin == TenantSuspensionOrigin.CriticalIsolation
            ? ActorReference.Create(ActorType.Service, "isolation-response", "KUKULCAN.Security", null)
            : Actor("suspension-authorizer");
        return TenantSuspension.Create(
            Guid.NewGuid(), tenant.TenantId, TenantSuspensionCause.SecurityRisk,
            "Confirmed security risk", origin,
            origin == TenantSuspensionOrigin.CriticalIsolation ? "INC-2026-001" : null,
            Now, suspensionActor,
            [Evidence(ReactivationEvidenceType.SuspensionBasis, "suspension-basis")]);
    }

    private static TenantReactivationRequest CreateRequest(
        Tenant tenant,
        TenantSuspension suspension,
        ActorReference? requester = null,
        IEnumerable<TenantEvidenceReference>? evidence = null)
    {
        return TenantReactivationRequest.Create(
            Guid.NewGuid(), tenant.TenantId, suspension,
            requester ?? Actor("requester"), "The suspension cause has been resolved.",
            Now.AddDays(1), evidence ?? []);
    }

    /// <summary>Verifies the SaaS lifecycle factory rejects On-Premises Tenant profiles.</summary>
    [Test]
    public void SaaSLifecycle_CreateRejectsOnPremisesTenant()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.OnPremises, Now);
        Assert.Throws<InvalidOperationException>(() => SaaSTenantLifecycle.Create(tenant));
        Assert.Throws<ArgumentNullException>(() => SaaSTenantLifecycle.Create(null!));
    }

    /// <summary>Verifies suspension transitions reject null and non-active lifecycle records.</summary>
    [Test]
    public void Suspend_RequiresAnActiveLifecycleAndUniqueSuspensionIdentity()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        SaaSTenantLifecycle lifecycle = tenant.SaaSLifecycle!;
        TenantSuspension suspension = CreateSuspension(tenant);
        Assert.Throws<ArgumentNullException>(() => lifecycle.Suspend(null!));
        Assert.Throws<InvalidOperationException>(() => lifecycle.Suspend(suspension));
        lifecycle.Activate();
        lifecycle.Suspend(suspension);

        TenantReactivationRequest request = CreateAuthorizedRequest(tenant, suspension);
        request.Execute(lifecycle, new ReactivationBlockerSnapshot(false, false, false),
            ActorReference.Create(ActorType.Service, "executor", "KUKULCAN.Tenants", null), Now.AddDays(4));
        Assert.Throws<InvalidOperationException>(() => lifecycle.Suspend(suspension));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void ReactivationAuthorizationAndExecutionTransitions_AreNotPublicDomainEntryPoints()
    {
        Assert.Multiple(() =>
        {
            Assert.That(typeof(SaaSTenantLifecycle).GetMethod("Reactivate"), Is.Null);
            Assert.That(typeof(SaaSTenantLifecycle).GetMethod("Suspend"), Is.Null);
            Assert.That(typeof(TenantReactivationRequest).GetMethod("Authorize"), Is.Null);
            Assert.That(typeof(TenantReactivationRequest).GetMethod("Reject"), Is.Null);
            Assert.That(typeof(TenantReactivationRequest).GetMethod("RecordReview"), Is.Null);
            Assert.That(typeof(TenantReactivationRequest).GetMethod("Execute"), Is.Null);
        });
    }

    /// <summary>Verifies a suspension is bound to the exact Tenant identity.</summary>
    [Test]
    public void Suspend_RecordsTheSpecificSuspensionAndRejectsAnotherTenant()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        Tenant otherTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        otherTenant.SaaSLifecycle!.Activate();

        Assert.Throws<InvalidOperationException>(() => otherTenant.SaaSLifecycle.Suspend(suspension));

        tenant.SaaSLifecycle!.Activate();
        tenant.SaaSLifecycle.Suspend(suspension);

        Assert.Multiple(() =>
        {
            Assert.That(tenant.SaaSLifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
            Assert.That(tenant.SaaSLifecycle.LatestSuspensionId, Is.EqualTo(suspension.SuspensionId));
        });
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Create_ReactivationRequestWithoutCauseResolutionEvidence_RemainsPendingInformation()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        TenantReactivationRequest request = CreateRequest(tenant, suspension);

        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingInformation));
        Assert.That(request.Evidence, Is.Empty);
        tenant.SaaSLifecycle!.Activate();
        tenant.SaaSLifecycle.Suspend(suspension);
        Assert.Throws<InvalidOperationException>(() => tenant.SaaSLifecycle.Reactivate(request));
        Assert.Throws<InvalidOperationException>(() =>
            request.RecordReview(Actor("reviewer"), "Reviewed", Now.AddDays(2), ReactivationReviewDecision.Approved));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void CriticalIsolationRequest_WithAllRequiredEvidence_CanEnterReview()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant, TenantSuspensionOrigin.CriticalIsolation);
        TenantReactivationRequest request = CreateRequest(tenant, suspension, evidence:
        [
            Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolved"),
            Evidence(ReactivationEvidenceType.IncidentInvestigation, "incident-investigated"),
            Evidence(ReactivationEvidenceType.TechnicalRemediation, "remediation-complete"),
            Evidence(ReactivationEvidenceType.IsolationSecurityVerification, "security-verified")
        ]);

        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingReview));
    }

    /// <summary>Verifies the ordinary and critical-isolation evidence requirements.</summary>
    [Test]
    public void ReactivationRequest_RequiresCauseResolutionAndForCriticalIsolationAllInvestigationEvidence()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension ordinary = CreateSuspension(tenant);
        TenantReactivationRequest ordinaryRequest = CreateRequest(tenant, ordinary,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolved")]);

        TenantSuspension critical = CreateSuspension(tenant, TenantSuspensionOrigin.CriticalIsolation);
        TenantReactivationRequest criticalRequest = CreateRequest(tenant, critical,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolved")]);

        Assert.Multiple(() =>
        {
            Assert.That(ordinaryRequest.State, Is.EqualTo(ReactivationRequestState.PendingReview));
            Assert.That(criticalRequest.State, Is.EqualTo(ReactivationRequestState.PendingInformation));
        });
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void ReactivationRequest_RequiresReviewAndDifferentAuthorizer()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        TenantReactivationRequest request = CreateRequest(tenant, suspension,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolved")]);

        request.RecordReview(Actor("reviewer"), "Cause resolution and evidence verified.",
            Now.AddDays(2), ReactivationReviewDecision.Approved);

        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingAuthorization));
        Assert.Throws<InvalidOperationException>(() =>
            request.Authorize(Actor("requester"), "Approved", Now.AddDays(3)));

        request.Authorize(Actor("authorizer"), "Approved after independent review.", Now.AddDays(3));

        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.Authorized));
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Execute_WithNewBlocker_ClosesRequestWithoutChangingTenantState()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        tenant.SaaSLifecycle!.Activate();
        tenant.SaaSLifecycle.Suspend(suspension);
        TenantReactivationRequest request = CreateAuthorizedRequest(tenant, suspension);

        request.Execute(tenant.SaaSLifecycle,
            new ReactivationBlockerSnapshot(true, false, false),
            ActorReference.Create(ActorType.Service, "tenants-execution", "KUKULCAN.Tenants", null), Now.AddDays(4));

        Assert.Multiple(() =>
        {
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.NotExecutable));
            Assert.That(tenant.SaaSLifecycle.State, Is.EqualTo(TenantLifecycleState.Suspended));
        });
    }

    /// <summary>Verifies the specified lifecycle or reactivation behavior.</summary>
    [Test]
    public void Execute_AuthorizedRequestWithFreshClearChecks_AtomicallyReactivatesTenant()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        tenant.SaaSLifecycle!.Activate();
        tenant.SaaSLifecycle.Suspend(suspension);
        TenantReactivationRequest request = CreateAuthorizedRequest(tenant, suspension);

        request.Execute(tenant.SaaSLifecycle,
            new ReactivationBlockerSnapshot(false, false, false),
            ActorReference.Create(ActorType.Service, "tenants-execution", "KUKULCAN.Tenants", null), Now.AddDays(4));

        Assert.Multiple(() =>
        {
            Assert.That(request.State, Is.EqualTo(ReactivationRequestState.Executed));
            Assert.That(tenant.SaaSLifecycle.State, Is.EqualTo(TenantLifecycleState.Active));
            Assert.That(tenant.SaaSLifecycle.Version, Is.EqualTo(4));
        });

        Assert.Throws<InvalidOperationException>(() =>
            request.Execute(tenant.SaaSLifecycle,
                new ReactivationBlockerSnapshot(false, false, false),
                ActorReference.Create(ActorType.Service, "tenants-execution", "KUKULCAN.Tenants", null), Now.AddDays(5)));
    }

    /// <summary>Verifies evidence references reject missing identifiers and metadata.</summary>
    [Test]
    public void TenantEvidenceReference_ValidatesIdentityAndRequiredMetadata()
    {
        ActorReference actor = Actor("evidence-author");
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => TenantEvidenceReference.Create(Guid.Empty,
                ReactivationEvidenceType.CauseResolution, "ref", "description", Now, actor));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                (ReactivationEvidenceType)99, "ref", "description", Now, actor));
            Assert.Throws<ArgumentException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                ReactivationEvidenceType.CauseResolution, " ", "description", Now, actor));
            Assert.Throws<ArgumentException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                ReactivationEvidenceType.CauseResolution, "ref", " ", Now, actor));
            Assert.Throws<ArgumentNullException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                ReactivationEvidenceType.CauseResolution, "ref", "description", Now, null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                ReactivationEvidenceType.CauseResolution, new string('x', 513), "description", Now, actor));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantEvidenceReference.Create(Guid.NewGuid(),
                ReactivationEvidenceType.CauseResolution, "ref", new string('x', 1025), Now, actor));
        });

        TenantEvidenceReference systemEvidence = TenantEvidenceReference.Create(Guid.NewGuid(),
            ReactivationEvidenceType.IncidentInvestigation, "incident", "System-generated incident evidence", Now,
            ActorReference.Create(ActorType.System, "incident-monitor", "KUKULCAN.Security", null));
        Assert.That(systemEvidence.RecordedBy.ActorType, Is.EqualTo(ActorType.System));
    }

    /// <summary>Verifies suspension records enforce actor provenance, incident identity and basis evidence.</summary>
    [Test]
    public void TenantSuspension_EnforcesOriginActorIncidentAndBasisEvidence()
    {
        Guid tenantId = Guid.NewGuid();
        TenantEvidenceReference basis = Evidence(ReactivationEvidenceType.SuspensionBasis, "basis");
        ActorReference service = ActorReference.Create(ActorType.Service, "response", "KUKULCAN.Security", null);
        ActorReference human = Actor("administrator");

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.Empty, tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, [basis]));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), Guid.Empty,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, [basis]));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                (TenantSuspensionCause)99, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, [basis]));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", (TenantSuspensionOrigin)99,
                null, Now, human, [basis]));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, service, [basis]));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.CriticalIsolation,
                "INC-1", Now, human, [basis]));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.CriticalIsolation,
                null, Now, service, [basis]));
            Assert.Throws<ArgumentNullException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, null!));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, []));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, [null!]));
            Assert.Throws<ArgumentException>(() => TenantSuspension.Create(Guid.NewGuid(), tenantId,
                TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.Administrative,
                null, Now, human, [basis, basis]));
        });

        TenantSuspension critical = TenantSuspension.Create(Guid.NewGuid(), tenantId,
            TenantSuspensionCause.SecurityRisk, "Security risk", TenantSuspensionOrigin.CriticalIsolation,
            "INC-1", Now, service, [basis]);
        Assert.That(critical.IncidentId, Is.EqualTo("INC-1"));
        Assert.That(critical.Evidence, Has.Count.EqualTo(1));
    }

    /// <summary>Verifies reactivation requests bind a real suspension and a human requester.</summary>
    [Test]
    public void TenantReactivationRequest_CreateRejectsInvalidIdentityTenantActorAndEvidence()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        Tenant otherTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        TenantSuspension otherSuspension = CreateSuspension(otherTenant);
        ActorReference requester = Actor("requester");
        TenantEvidenceReference causeResolution = Evidence(ReactivationEvidenceType.CauseResolution, "cause");

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.Empty, tenant.TenantId,
                suspension, requester, "Reason", Now, [causeResolution]));
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), Guid.Empty,
                suspension, requester, "Reason", Now, [causeResolution]));
            Assert.Throws<InvalidOperationException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                otherSuspension, requester, "Reason", Now, [causeResolution]));
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, ActorReference.Create(ActorType.Service, "service", "Tenants", null), "Reason", Now, [causeResolution]));
            Assert.Throws<ArgumentOutOfRangeException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, requester, new string('x', 2049), Now, [causeResolution]));
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, requester, "Reason", Now, [causeResolution, causeResolution]));
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, requester, "Reason", Now, [null!]));
            Assert.Throws<ArgumentNullException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                null!, requester, "Reason", Now, [causeResolution]));
            Assert.Throws<ArgumentNullException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, null!, "Reason", Now, [causeResolution]));
            Assert.Throws<ArgumentException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, requester, " ", Now, [causeResolution]));
            Assert.Throws<ArgumentNullException>(() => TenantReactivationRequest.Create(Guid.NewGuid(), tenant.TenantId,
                suspension, requester, "Reason", Now, null!));
        });
    }

    /// <summary>Verifies evidence completion and review decisions advance only the valid request states.</summary>
    [Test]
    public void AddEvidenceAndReview_EnforceWorkflowStateAndRequiredEvidence()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        TenantReactivationRequest request = CreateRequest(tenant, suspension);
        TenantSuspension otherSuspension = CreateSuspension(Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now));

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => request.AddEvidence(null!, Evidence(ReactivationEvidenceType.CauseResolution, "cause")));
            Assert.Throws<ArgumentNullException>(() => request.AddEvidence(suspension, null!));
            Assert.Throws<InvalidOperationException>(() => request.AddEvidence(otherSuspension, Evidence(ReactivationEvidenceType.CauseResolution, "cause")));
        });

        TenantEvidenceReference other = Evidence(ReactivationEvidenceType.Other, "other");
        request.AddEvidence(suspension, other);
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingInformation));
        Assert.Throws<InvalidOperationException>(() => request.AddEvidence(suspension, other));
        request.AddEvidence(suspension, Evidence(ReactivationEvidenceType.CauseResolution, "cause"));
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingReview));

        Assert.Throws<ArgumentNullException>(() => request.RecordReview(null!, "review", Now, ReactivationReviewDecision.Approved));
        Assert.Throws<ArgumentException>(() => request.RecordReview(ActorReference.Create(ActorType.Service, "service", "Tenants", null), "review", Now, ReactivationReviewDecision.Approved));
        Assert.Throws<ArgumentException>(() => request.RecordReview(Actor("reviewer"), " ", Now, ReactivationReviewDecision.Approved));
        Assert.Throws<ArgumentOutOfRangeException>(() => request.RecordReview(Actor("reviewer"), "review", Now, (ReactivationReviewDecision)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => request.RecordReview(Actor("reviewer"), new string('x', 2049), Now, ReactivationReviewDecision.Approved));

        request.RecordReview(Actor("reviewer"), "Additional information required", Now,
            ReactivationReviewDecision.RequiresInformation);
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingInformation));
        request.AddEvidence(suspension, Evidence(ReactivationEvidenceType.Other, "review-follow-up"));
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.PendingReview));
        request.RecordReview(Actor("reviewer"), "Cannot proceed", Now.AddDays(1), ReactivationReviewDecision.NotExecutable);
        Assert.That(request.State, Is.EqualTo(ReactivationRequestState.NotExecutable));
        Assert.That(request.OpenTenantId, Is.Null);
    }

    /// <summary>Verifies authorization, rejection and execution reject invalid actors and lifecycle bindings.</summary>
    [Test]
    public void AuthorizationAndExecution_RejectInvalidActorsAndMismatchedLifecycle()
    {
        Tenant tenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension suspension = CreateSuspension(tenant);
        tenant.SaaSLifecycle!.Activate();
        tenant.SaaSLifecycle.Suspend(suspension);
        TenantReactivationRequest request = CreateRequest(tenant, suspension,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "cause")]);
        request.RecordReview(Actor("reviewer"), "Reviewed", Now, ReactivationReviewDecision.Approved);

        Assert.Throws<ArgumentNullException>(() => request.Authorize(null!, "Approved", Now));
        Assert.Throws<ArgumentException>(() => request.Authorize(ActorReference.Create(ActorType.Service, "service", "Tenants", null), "Approved", Now));
        Assert.Throws<InvalidOperationException>(() => request.Authorize(Actor("requester"), "Approved", Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => request.Authorize(Actor("authorizer"), new string('x', 2049), Now));
        request.Authorize(Actor("authorizer"), "Approved", Now);

        ActorReference service = ActorReference.Create(ActorType.Service, "executor", "KUKULCAN.Tenants", null);
        ReactivationBlockerSnapshot clear = new(false, false, false);
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => request.Execute(null!, clear, service, Now));
            Assert.Throws<ArgumentNullException>(() => request.Execute(tenant.SaaSLifecycle, null!, service, Now));
            Assert.Throws<ArgumentNullException>(() => request.Execute(tenant.SaaSLifecycle, clear, null!, Now));
            Assert.Throws<ArgumentException>(() => request.Execute(tenant.SaaSLifecycle, clear, Actor("human-executor"), Now));
        });

        Tenant otherTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        Assert.Throws<InvalidOperationException>(() => request.Execute(otherTenant.SaaSLifecycle!, clear, service, Now));

        TenantReactivationRequest wrongTenantRequest = CreateRequest(otherTenant, CreateSuspension(otherTenant),
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "other-cause")]);
        Assert.Throws<InvalidOperationException>(() => tenant.SaaSLifecycle.Reactivate(wrongTenantRequest));

        Tenant archivedTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension archivedSuspension = CreateSuspension(archivedTenant);
        archivedTenant.SaaSLifecycle!.Activate();
        archivedTenant.SaaSLifecycle.Suspend(archivedSuspension);
        TenantReactivationRequest archivedRequest = CreateAuthorizedRequest(archivedTenant, archivedSuspension);
        archivedTenant.SaaSLifecycle.Archive();
        Assert.Throws<InvalidOperationException>(() => archivedRequest.Execute(archivedTenant.SaaSLifecycle,
            clear, service, Now.AddDays(4)));

        Tenant rejectedTenant = Tenant.Create(Guid.NewGuid(), TenantProfile.SaaS, Now);
        TenantSuspension rejectedSuspension = CreateSuspension(rejectedTenant);
        TenantReactivationRequest rejected = CreateRequest(rejectedTenant, rejectedSuspension,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "reject-cause")]);
        rejected.RecordReview(Actor("reviewer"), "Reviewed", Now, ReactivationReviewDecision.Approved);
        Assert.Throws<ArgumentNullException>(() => rejected.Reject(null!, "Rejected", Now));
        Assert.Throws<InvalidOperationException>(() => rejected.Reject(ActorReference.Create(ActorType.Service, "service", "Tenants", null), "Rejected", Now));
        Assert.Throws<InvalidOperationException>(() => rejected.Reject(Actor("requester"), "Rejected", Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => rejected.Reject(Actor("authorizer"), new string('x', 2049), Now));
        rejected.Reject(Actor("authorizer"), "Rejected after review", Now);
        Assert.That(rejected.OpenTenantId, Is.Null);
    }

    private static TenantReactivationRequest CreateAuthorizedRequest(Tenant tenant, TenantSuspension suspension)
    {
        TenantReactivationRequest request = CreateRequest(tenant, suspension,
            evidence: [Evidence(ReactivationEvidenceType.CauseResolution, "cause-resolved")]);
        request.RecordReview(Actor("reviewer"), "Evidence verified.", Now.AddDays(2),
            ReactivationReviewDecision.Approved);
        request.Authorize(Actor("authorizer"), "Approved.", Now.AddDays(3));
        return request;
    }
}
