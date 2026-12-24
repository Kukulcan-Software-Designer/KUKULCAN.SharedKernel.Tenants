using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.AttachReactivationEvidence;

/// <summary>Attaches additional evidence to a request awaiting information.</summary>
public sealed record AttachReactivationEvidenceCommand(Guid RequestId, ActorReference Actor,
    TenantEvidenceReference Evidence, string Reason) : IRequest<Result>;

/// <summary>Validates submitter authority, updates the request and audits it transactionally.</summary>
public sealed class AttachReactivationEvidenceCommandHandler(
    ITenantReactivationRepository repository, IReactivationAuthorizationService authorization,
    IUnitOfWork unitOfWork, IAuditEventWriter audit)
    : IRequestHandler<AttachReactivationEvidenceCommand, Result>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AttachReactivationEvidenceCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return Result.Failure(new Error("TenantReactivation.InvalidAuditReason", "An audit reason is required when attaching evidence."));
        if (request.Actor is null || request.Evidence is null || request.Evidence.RecordedBy != request.Actor)
            return Result.Failure(new Error("TenantReactivation.InvalidEvidenceActor", "The evidence contributor must match the authenticated actor."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            TenantReactivationRequest? aggregate = await repository.GetRequestByIdAsync(request.RequestId, cancellationToken);
            if (aggregate is null)
                return Result.Failure(new Error("TenantReactivation.NotFound", "The reactivation request was not found."));
            if (request.Actor is null || !await authorization.CanSubmitAsync(aggregate.TenantId, request.Actor, cancellationToken))
                return Result.Failure(new Error("TenantReactivation.SubmissionForbidden", "The actor is not authorized to provide reactivation information."));

            TenantSuspension? suspension = await repository.GetSuspensionAsync(aggregate.TenantId, aggregate.SuspensionId, cancellationToken);
            if (suspension is null)
                return Result.Failure(new Error("TenantReactivation.SuspensionNotFound", "The suspension addressed by this request was not found."));

            aggregate.AddEvidence(suspension, request.Evidence);
            await audit.WriteAsync(new AuditEventDraft("TenantReactivationRequest", aggregate.RequestId,
                "TenantReactivationEvidenceAdded", Snapshot(request.Actor), request.Reason, "{}",
                AuditSnapshotFactory.Serialize(new { State = aggregate.State.ToString(), aggregate.Version,
                    EvidenceId = request.Evidence.EvidenceId, EvidenceType = request.Evidence.Type.ToString() })),
                cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
