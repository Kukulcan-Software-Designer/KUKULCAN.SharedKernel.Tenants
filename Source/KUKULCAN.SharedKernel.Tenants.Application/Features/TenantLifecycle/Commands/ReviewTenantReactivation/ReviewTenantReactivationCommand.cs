using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.ReviewTenantReactivation;

/// <summary>Records the independent KUKULCAN review decision.</summary>
public sealed record ReviewTenantReactivationCommand(Guid RequestId, ActorReference Reviewer,
    string Reason, ReactivationReviewDecision Decision) : IRequest<Result>;

/// <summary>Applies an authorized review decision and audits it in the current transaction.</summary>
public sealed class ReviewTenantReactivationCommandHandler(
    ITenantReactivationRepository repository, IReactivationAuthorizationService authorization,
    IReactivationEvidenceVerifier evidenceVerifier, IUnitOfWork unitOfWork,
    IAuditEventWriter audit, KUKULCAN.SharedKernel.Abstractions.IClock clock)
    : IRequestHandler<ReviewTenantReactivationCommand, Result>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReviewTenantReactivationCommand request, CancellationToken cancellationToken)
    {
        if (request.Reviewer is null)
            return Result.Failure(new Error("TenantReactivation.ReviewForbidden", "A verified KUKULCAN reviewer is required."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            if (!await authorization.CanReviewAsync(request.Reviewer, cancellationToken))
                return Result.Failure(new Error("TenantReactivation.ReviewForbidden", "The actor does not have the KUKULCAN reactivation review permission."));

            TenantReactivationRequest? aggregate = await repository.GetRequestByIdAsync(request.RequestId, cancellationToken);
            if (aggregate is null)
                return Result.Failure(new Error("TenantReactivation.NotFound", "The reactivation request was not found."));
            if (request.Decision == ReactivationReviewDecision.Approved)
            {
                ReactivationEvidenceVerification verification = await evidenceVerifier.VerifyAsync(
                    aggregate.TenantId, aggregate.SuspensionId, aggregate.Evidence, cancellationToken);
                if (!verification.IsValid)
                    return Result.Failure(new Error("TenantReactivation.EvidenceUnverified", "The suspension cause or one or more evidence references could not be authoritatively verified."));
            }

            ReactivationRequestState previous = aggregate.State;
            aggregate.RecordReview(request.Reviewer, request.Reason, clock.UtcNow, request.Decision);
            await audit.WriteAsync(new AuditEventDraft("TenantReactivationRequest", aggregate.RequestId,
                "TenantReactivationReviewed", Snapshot(request.Reviewer), request.Reason,
                AuditSnapshotFactory.Serialize(new { State = previous.ToString() }),
                AuditSnapshotFactory.Serialize(new { State = aggregate.State.ToString(), aggregate.Version,
                    Decision = request.Decision.ToString(), EvidenceIds = aggregate.Evidence.Select(item => item.EvidenceId) })), cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
