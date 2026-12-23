using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.CreateDeployment;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="ProductId">Command or dependency data.</param>
/// <param name="Code">Command or dependency data.</param>
/// <param name="Type">Command or dependency data.</param>
/// <param name="Actor">Command or dependency data.</param>
/// <param name="Reason">Command or dependency data.</param>
public sealed record CreateDeploymentCommand(Guid ProductId, string Code, DeploymentType Type,
    AuditActorSnapshot Actor, string Reason) : IRequest<Result<Guid>>;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="products">Command or dependency data.</param>
/// <param name="deployments">Command or dependency data.</param>
/// <param name="unitOfWork">Command or dependency data.</param>
/// <param name="audit">Command or dependency data.</param>
public sealed class CreateDeploymentCommandHandler(IProductRepository products, IDeploymentRepository deployments,
    IUnitOfWork unitOfWork, IAuditEventWriter audit) : IRequestHandler<CreateDeploymentCommand, Result<Guid>>
{
/// <summary>Executes the requested operation.</summary>
/// <param name="request">The command request.</param>
/// <param name="cancellationToken">The operation cancellation token.</param>
/// <returns>The operation result.</returns>
    public async Task<Result<Guid>> Handle(CreateDeploymentCommand request, CancellationToken cancellationToken)
    {
        DeploymentCode code;
        try { code = DeploymentCode.Create(request.Code); }
        catch (ArgumentException ex) { return Result<Guid>.Failure(new Error("Deployment.InvalidCode", ex.Message)); }

        if (!Enum.IsDefined(request.Type))
            return Result<Guid>.Failure(new Error("Deployment.InvalidType", "The Deployment type is invalid."));
        if (!IsValidAudit(request.Actor, request.Reason))
            return Result<Guid>.Failure(new Error("Audit.InvalidMetadata", "A valid actor and audit reason are required."));

        Deployment deployment = Deployment.Create(Guid.CreateVersion7(), request.ProductId, code, request.Type);
        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            var product = await products.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result<Guid>.Failure(new Error("Product.NotFound", $"Product '{request.ProductId}' was not found."));
            if (product.State != ProductState.Active)
                return Result<Guid>.Failure(new Error("Product.Inactive", "A Deployment can only be created for an Active Product."));
            if (await deployments.ExistsByCodeAsync(request.ProductId, code.Value, cancellationToken))
                return Result<Guid>.Failure(new Error("Deployment.DuplicateCode", $"Deployment code '{code.Value}' already exists for this Product."));
            if (request.Type == DeploymentType.SaaS &&
                await deployments.ExistsSaaSDeploymentAsync(request.ProductId, cancellationToken))
                return Result<Guid>.Failure(new Error("Deployment.SaaSAlreadyExists", "A SaaS Product can have only one SaaS Deployment."));
            await deployments.AddAsync(deployment, cancellationToken);
            await audit.WriteAsync(new AuditEventDraft("Deployment", deployment.DeploymentId, "DeploymentCreated",
                request.Actor, request.Reason, "{}",
                AuditSnapshotFactory.Serialize(new { deployment.ProductId, DeploymentCode = deployment.DeploymentCode.Value,
                    DeploymentType = deployment.DeploymentType.ToString(), State = deployment.State.ToString() })), cancellationToken);
            return Result<Guid>.Success(deployment.DeploymentId);
        }, cancellationToken);
    }

    private static bool IsValidAudit(AuditActorSnapshot? actor, string reason) =>
        actor is not null && !string.IsNullOrWhiteSpace(actor.ActorType) &&
        !string.IsNullOrWhiteSpace(actor.ActorId) && !string.IsNullOrWhiteSpace(actor.ActorSource) &&
        !string.IsNullOrWhiteSpace(reason);
}
