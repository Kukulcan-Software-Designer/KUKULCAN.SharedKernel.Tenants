using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.SubmitTenantReactivation;

/// <summary>Submits a reactivation request bound to one specific suspension.</summary>
public sealed record SubmitTenantReactivationCommand(Guid TenantId, Guid SuspensionId,
    ActorReference Requester, string Reason, IReadOnlyCollection<TenantEvidenceReference> Evidence)
    : IRequest<Result<Guid>>;

/// <summary>Creates and audits a reactivation request after verifying submitter authority.</summary>
public sealed class SubmitTenantReactivationCommandHandler(
    ITenantReactivationRepository repository, IReactivationAuthorizationService authorization,
    IUnitOfWork unitOfWork, IAuditEventWriter audit, KUKULCAN.SharedKernel.Abstractions.IClock clock)
    : IRequestHandler<SubmitTenantReactivationCommand, Result<Guid>>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(SubmitTenantReactivationCommand request, CancellationToken cancellationToken)
    {
        if (request.Requester is null)
            return Result<Guid>.Failure(new Error("TenantReactivation.SubmissionForbidden", "A verified human requester is required."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            if (!await authorization.CanSubmitAsync(request.TenantId, request.Requester, cancellationToken))
                return Result<Guid>.Failure(new Error("TenantReactivation.SubmissionForbidden", "The actor is not an accredited Tenant representative or authorized KUKULCAN requester."));

            SaaSTenantLifecycle? lifecycle = await repository.GetLifecycleAsync(request.TenantId, cancellationToken);
            if (lifecycle is null)
                return Result<Guid>.Failure(new Error("Tenant.NotFound", "The SaaS Tenant was not found."));

            TenantSuspension? suspension = await repository.GetSuspensionAsync(request.TenantId, request.SuspensionId, cancellationToken);
            if (suspension is null || lifecycle.State != TenantLifecycleState.Suspended || lifecycle.LatestSuspensionId != request.SuspensionId)
                return Result<Guid>.Failure(new Error("TenantReactivation.InvalidSuspension", "The Tenant is not suspended by the specified suspension."));

            if (await repository.HasOpenRequestAsync(request.TenantId, cancellationToken))
                return Result<Guid>.Failure(new Error("TenantReactivation.OpenRequestExists", "An open reactivation request already exists for this Tenant."));
            TenantReactivationRequest aggregate = TenantReactivationRequest.Create(Guid.NewGuid(), request.TenantId,
                suspension, request.Requester, request.Reason, clock.UtcNow, request.Evidence);
            await repository.AddRequestAsync(aggregate, cancellationToken);
            await audit.WriteAsync(new AuditEventDraft("TenantReactivationRequest", aggregate.RequestId,
                "TenantReactivationRequested", Snapshot(request.Requester), request.Reason, "{}",
                AuditSnapshotFactory.Serialize(new { aggregate.TenantId, aggregate.SuspensionId,
                    State = aggregate.State.ToString(), aggregate.Version,
                    EvidenceIds = aggregate.Evidence.Select(item => item.EvidenceId) })), cancellationToken);
            return Result<Guid>.Success(aggregate.RequestId);
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
