using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.ReactivateDeployment;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="DeploymentId">Command or dependency data.</param>
/// <param name="ExpectedVersion">Command or dependency data.</param>
/// <param name="Actor">Command or dependency data.</param>
/// <param name="Reason">Command or dependency data.</param>
public sealed record ReactivateDeploymentCommand(Guid DeploymentId, int ExpectedVersion, AuditActorSnapshot Actor, string Reason) : IRequest<Result>;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="products">Command or dependency data.</param>
/// <param name="deployments">Command or dependency data.</param>
/// <param name="unitOfWork">Command or dependency data.</param>
/// <param name="audit">Command or dependency data.</param>
public sealed class ReactivateDeploymentCommandHandler(IProductRepository products, IDeploymentRepository deployments,
    IUnitOfWork unitOfWork, IAuditEventWriter audit) : IRequestHandler<ReactivateDeploymentCommand, Result>
{
/// <summary>Executes the requested operation.</summary>
/// <param name="request">The command request.</param>
/// <param name="cancellationToken">The operation cancellation token.</param>
/// <returns>The operation result.</returns>
    public async Task<Result> Handle(ReactivateDeploymentCommand request, CancellationToken cancellationToken)
    {
        var deployment = await deployments.GetByIdAsync(request.DeploymentId, cancellationToken);
        if (deployment is null) return Result.Failure(new Error("Deployment.NotFound", $"Deployment '{request.DeploymentId}' was not found."));
        if (deployment.Version != request.ExpectedVersion)
            return Result.Failure(new Error("Deployment.ConcurrencyConflict", "The Deployment has changed since it was read."));
        if (deployment.State != DeploymentState.Inactive)
            return Result.Failure(new Error("Deployment.InvalidState", "Only an Inactive Deployment can be reactivated."));
        if (!IsValidAudit(request.Actor, request.Reason))
            return Result.Failure(new Error("Audit.InvalidMetadata", "A valid actor and audit reason are required."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            var product = await products.GetByIdAsync(deployment.ProductId, cancellationToken);
            if (product is null || product.State != ProductState.Active)
                return Result.Failure(new Error("Deployment.ProductInactive", "A Deployment can only be reactivated while its Product is Active."));
            string previous = AuditSnapshotFactory.Serialize(new { State = deployment.State.ToString(), deployment.Version });
            deployment.Reactivate();
            await audit.WriteAsync(new AuditEventDraft("Deployment", deployment.DeploymentId, "DeploymentReactivated",
                request.Actor, request.Reason, previous,
                AuditSnapshotFactory.Serialize(new { State = deployment.State.ToString(), deployment.Version })), cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static bool IsValidAudit(AuditActorSnapshot? actor, string reason) =>
        actor is not null && !string.IsNullOrWhiteSpace(actor.ActorType) &&
        !string.IsNullOrWhiteSpace(actor.ActorId) && !string.IsNullOrWhiteSpace(actor.ActorSource) &&
        !string.IsNullOrWhiteSpace(reason);
}
