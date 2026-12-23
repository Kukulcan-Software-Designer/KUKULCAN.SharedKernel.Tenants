using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.PublishProduct;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="ProductId">Command or dependency data.</param>
/// <param name="ExpectedVersion">Command or dependency data.</param>
/// <param name="Actor">Command or dependency data.</param>
/// <param name="Reason">Command or dependency data.</param>
public sealed record PublishProductCommand(Guid ProductId, int ExpectedVersion, AuditActorSnapshot Actor, string Reason) : IRequest<Result>;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="products">Command or dependency data.</param>
/// <param name="unitOfWork">Command or dependency data.</param>
/// <param name="audit">Command or dependency data.</param>
public sealed class PublishProductCommandHandler(IProductRepository products, IUnitOfWork unitOfWork, IAuditEventWriter audit) : IRequestHandler<PublishProductCommand, Result>
{
/// <summary>Executes the requested operation.</summary>
/// <param name="request">The command request.</param>
/// <param name="cancellationToken">The operation cancellation token.</param>
/// <returns>The operation result.</returns>
    public async Task<Result> Handle(PublishProductCommand request, CancellationToken cancellationToken)
    {
        var product = await products.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null) return Result.Failure(new Error("Product.NotFound", $"Product '{request.ProductId}' was not found."));
        if (product.Version != request.ExpectedVersion) return Result.Failure(new Error("Product.ConcurrencyConflict", "The Product has changed since it was read."));
        if (product.State != ProductState.Draft) return Result.Failure(new Error("Product.InvalidState", "Only a Draft Product can be published."));
        if (!IsValidAudit(request.Actor, request.Reason)) return Result.Failure(new Error("Audit.InvalidMetadata", "A valid actor and audit reason are required."));

        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            string previous = AuditSnapshotFactory.Serialize(new { State = product.State.ToString(), product.Version });
            product.Publish();
            await audit.WriteAsync(new AuditEventDraft("Product", product.ProductId, "ProductPublished", request.Actor,
                request.Reason, previous, AuditSnapshotFactory.Serialize(new { State = product.State.ToString(), product.Version })), cancellationToken);
            return Result.Success();
        }, cancellationToken);
    }

    private static bool IsValidAudit(AuditActorSnapshot? actor, string reason) =>
        actor is not null && !string.IsNullOrWhiteSpace(actor.ActorType) &&
        !string.IsNullOrWhiteSpace(actor.ActorId) && !string.IsNullOrWhiteSpace(actor.ActorSource) &&
        !string.IsNullOrWhiteSpace(reason);
}
