using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.TenantLifecycle.Commands.ExecuteTenantReactivation;

/// <summary>Executes an authorized reactivation after fresh blocker checks.</summary>
public sealed record ExecuteTenantReactivationCommand(Guid RequestId, ActorReference Executor) : IRequest<Result>;

/// <summary>Revalidates blockers inside a serializable transaction and atomically changes lifecycle and audit.</summary>
public sealed class ExecuteTenantReactivationCommandHandler(
    ITenantReactivationRepository repository, IReactivationEligibilityChecker eligibility,
    IReactivationEvidenceVerifier evidenceVerifier, IReactivationAuthorizationService authorization,
    IUnitOfWork unitOfWork,
    IAuditEventWriter audit, KUKULCAN.SharedKernel.Abstractions.IClock clock)
    : IRequestHandler<ExecuteTenantReactivationCommand, Result>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ExecuteTenantReactivationCommand request, CancellationToken cancellationToken)
    {
        if (request.Executor is null || request.Executor.ActorType is not (ActorType.Service or ActorType.System))
            return Result.Failure(new Error("TenantReactivation.InvalidExecutor", "Only the central Tenants service can execute reactivation."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            if (!await authorization.CanExecuteAsync(request.Executor, cancellationToken))
                return Result.Failure(new Error("TenantReactivation.ExecutionForbidden", "The caller is not the authorized central Tenants execution service."));

            TenantReactivationRequest? aggregate = await repository.GetRequestByIdAsync(request.RequestId, cancellationToken);
            if (aggregate is null)
                return Result.Failure(new Error("TenantReactivation.NotFound", "The reactivation request was not found."));
            if (aggregate.State == ReactivationRequestState.Executed)
                return Result.Success();
            if (aggregate.State != ReactivationRequestState.Authorized)
                return Result.Failure(new Error("TenantReactivation.InvalidState", "Only an Authorized reactivation request can execute."));
            SaaSTenantLifecycle? lifecycle = await repository.GetLifecycleAsync(aggregate.TenantId, cancellationToken);
            if (lifecycle is null)
                return Result.Failure(new Error("Tenant.NotFound", "The SaaS Tenant lifecycle was not found."));

            ReactivationRequestState previousRequestState = aggregate.State;
            TenantLifecycleState previousTenantState = lifecycle.State;
            int previousTenantVersion = lifecycle.Version;
            ReactivationBlockerSnapshot blockers = await eligibility.CheckAsync(
                aggregate.TenantId, aggregate.SuspensionId, cancellationToken);
            ReactivationEvidenceVerification evidence = await evidenceVerifier.VerifyAsync(
                aggregate.TenantId, aggregate.SuspensionId, aggregate.Evidence, cancellationToken);
            blockers = blockers with
            {
                HasUnresolvedSuspensionCause = !evidence.IsCauseResolved,
                HasInvalidOrInsufficientEvidence = !evidence.AreEvidenceReferencesValid
            };

            aggregate.Execute(lifecycle, blockers, request.Executor, clock.UtcNow);
            await audit.WriteAsync(new AuditEventDraft("TenantReactivationRequest", aggregate.RequestId,
                aggregate.State == ReactivationRequestState.Executed
                    ? "TenantReactivationExecuted" : "TenantReactivationNotExecutable",
                Snapshot(request.Executor), aggregate.AuthorizationReason ?? "Authorized reactivation",
                AuditSnapshotFactory.Serialize(new { State = previousRequestState.ToString() }),
                AuditSnapshotFactory.Serialize(new { State = aggregate.State.ToString(), aggregate.Version,
                    aggregate.SuspensionId, aggregate.ExecutionBlockers })), cancellationToken);

            if (aggregate.State == ReactivationRequestState.Executed)
            {
                await audit.WriteAsync(new AuditEventDraft("Tenant", aggregate.TenantId,
                    "TenantReactivated", Snapshot(request.Executor), aggregate.AuthorizationReason ?? "Authorized reactivation",
                    AuditSnapshotFactory.Serialize(new { State = previousTenantState.ToString(), Version = previousTenantVersion }),
                    AuditSnapshotFactory.Serialize(new { State = lifecycle.State.ToString(), lifecycle.Version,
                        aggregate.RequestId, aggregate.SuspensionId })), cancellationToken);
            }

            return Result.Success();
        }, cancellationToken);
    }

    private static AuditActorSnapshot Snapshot(ActorReference actor) =>
        new(actor.ActorType.ToString().ToUpperInvariant(), actor.ActorId, actor.ActorSource, actor.DisplayReference);
}
