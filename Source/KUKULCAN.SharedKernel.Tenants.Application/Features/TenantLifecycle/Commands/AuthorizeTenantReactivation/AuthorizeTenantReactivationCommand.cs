using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.AuthorizeTenantReactivation;

/// <summary>Explicitly authorizes or rejects a reviewed reactivation request.</summary>
public sealed record AuthorizeTenantReactivationCommand(Guid RequestId, ActorReference Authorizer,
    string Reason, bool Approved) : IRequest<Result>;

/// <summary>Enforces authorization permission and separation of duties before recording the decision.</summary>
public sealed class AuthorizeTenantReactivationCommandHandler(
    ITenantReactivationRepository repository, IReactivationAuthorizationService authorization,
    IUnitOfWork unitOfWork, IAuditEventWriter audit, KUKULCAN.SharedKernel.Abstractions.IClock clock)
    : IRequestHandler<AuthorizeTenantReactivationCommand, Result>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AuthorizeTenantReactivationCommand request, CancellationToken cancellationToken)
    {
        if (request.Authorizer is null)
            return Result.Failure(new Error("TenantReactivation.AuthorizationForbidden", "A verified KUKULCAN authorizer is required."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            if (!await authorization.CanAuthorizeAsync(request.Authorizer, cancellationToken))
                return Result.Failure(new Error("TenantReactivation.AuthorizationForbidden", "The actor does not have the KUKULCAN reactivation authorization permission."));

            TenantReactivationRequest? aggregate = await repository.GetRequestByIdAsync(request.RequestId, cancellationToken);
            if (aggregate is null)
                return Result.Failure(new Error("TenantReactivation.NotFound", "The reactivation request was not found."));
            if (request.Authorizer == aggregate.Requester)
                return Result.Failure(new Error("TenantReactivation.SeparationOfDuties", "The requester cannot authorize or reject their own reactivation request."));
            ReactivationRequestState previous = aggregate.State;
            if (request.Approved)
                aggregate.Authorize(request.Authorizer, request.Reason, clock.UtcNow);
            else
                aggregate.Reject(request.Authorizer, request.Reason, clock.UtcNow);

            await audit.WriteAsync(new AuditEventDraft("TenantReactivationRequest", aggregate.RequestId,
                request.Approved ? "TenantReactivationAuthorized" : "TenantReactivationRejected",
                Snapshot(request.Authorizer), request.Reason,
                AuditSnapshotFactory.Serialize(new { State = previous.ToString() }),
                AuditSnapshotFactory.Serialize(new { State = aggregate.State.ToString(), aggregate.Version,
                    EvidenceIds = aggregate.Evidence.Select(item => item.EvidenceId) })), cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
