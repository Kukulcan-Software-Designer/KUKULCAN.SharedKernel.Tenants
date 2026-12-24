using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.SuspendSaaSTenant;

/// <summary>Suspends an active SaaS Tenant with an immutable, evidence-backed suspension record.</summary>
public sealed record SuspendSaaSTenantCommand(Guid TenantId, TenantSuspension Suspension,
    ActorReference Actor, string Reason) : IRequest<Result>;

/// <summary>Persists the suspension, lifecycle transition and audit records in one transaction.</summary>
public sealed class SuspendSaaSTenantCommandHandler(
    ITenantReactivationRepository repository, IReactivationAuthorizationService authorization,
    IUnitOfWork unitOfWork, IAuditEventWriter audit)
    : IRequestHandler<SuspendSaaSTenantCommand, Result>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SuspendSaaSTenantCommand request, CancellationToken cancellationToken)
    {
        if (request.TenantId == Guid.Empty || request.Suspension is null || request.Actor is null
            || request.Suspension.TenantId != request.TenantId || request.Suspension.SuspendedBy != request.Actor
            || string.IsNullOrWhiteSpace(request.Reason))
            return Result.Failure(new Error("TenantSuspension.InvalidRequest", "A valid Tenant, suspension, matching authenticated actor and audit reason are required."));

        if (!await authorization.CanSuspendAsync(request.TenantId, request.Actor, cancellationToken))
            return Result.Failure(new Error("TenantSuspension.Forbidden", "The actor is not authorized to suspend this Tenant."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            SaaSTenantLifecycle? lifecycle = await repository.GetLifecycleAsync(request.TenantId, cancellationToken);
            if (lifecycle is null)
                return Result.Failure(new Error("Tenant.NotFound", "The SaaS Tenant lifecycle was not found."));
            TenantLifecycleState previousState = lifecycle.State;
            int previousVersion = lifecycle.Version;
            lifecycle.Suspend(request.Suspension);
            await repository.AddSuspensionAsync(request.Suspension, cancellationToken);
            AuditActorSnapshot actor = Snapshot(request.Actor);
            await audit.WriteAsync(new AuditEventDraft("Tenant", request.TenantId, "TenantSuspended", actor,
                request.Reason, AuditSnapshotFactory.Serialize(new { State = previousState.ToString(), Version = previousVersion }),
                AuditSnapshotFactory.Serialize(new { State = lifecycle.State.ToString(), lifecycle.Version,
                    request.Suspension.SuspensionId, Cause = request.Suspension.Cause.ToString(),
                    Origin = request.Suspension.Origin.ToString() })), cancellationToken);
            await audit.WriteAsync(new AuditEventDraft("TenantSuspension", request.Suspension.SuspensionId,
                "TenantSuspensionRecorded", actor, request.Reason, "{}",
                AuditSnapshotFactory.Serialize(new { request.TenantId, request.Suspension.Cause,
                    request.Suspension.Origin, EvidenceIds = request.Suspension.Evidence.Select(item => item.EvidenceId) })),
                cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
