using MediatR;
using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Common;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.CreateProduct;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="Code">Command or dependency data.</param>
/// <param name="Name">Command or dependency data.</param>
/// <param name="Description">Command or dependency data.</param>
/// <param name="Actor">Command or dependency data.</param>
/// <param name="Reason">Command or dependency data.</param>
public sealed record CreateProductCommand(string Code, string Name, string? Description, AuditActorSnapshot Actor, string Reason) : IRequest<Result<Guid>>;

/// <summary>Represents an Application command or service contract.</summary>
/// <param name="products">Command or dependency data.</param>
/// <param name="unitOfWork">Command or dependency data.</param>
/// <param name="audit">Command or dependency data.</param>
public sealed class CreateProductCommandHandler(IProductRepository products, IUnitOfWork unitOfWork, IAuditEventWriter audit) : IRequestHandler<CreateProductCommand, Result<Guid>>
{
/// <summary>Executes the requested operation.</summary>
/// <param name="request">The command request.</param>
/// <param name="cancellationToken">The operation cancellation token.</param>
/// <returns>The operation result.</returns>
    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        ProductCode code;
        try { code = ProductCode.Create(request.Code); }
        catch (ArgumentException ex) { return Result<Guid>.Failure(new Error("Product.InvalidCode", ex.Message)); }

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<Guid>.Failure(new Error("Product.InvalidName", "Product name is required."));
        if (!IsValidActor(request.Actor) || string.IsNullOrWhiteSpace(request.Reason))
            return Result<Guid>.Failure(new Error("Audit.InvalidMetadata", "A valid actor and audit reason are required."));

        Product product = Product.Create(Guid.CreateVersion7(), code, request.Name, request.Description);
        return await TransactionalCommandHandler.ExecuteAsync(unitOfWork, async () =>
        {
            if (await products.ExistsByCodeAsync(code.Value, cancellationToken))
                return Result<Guid>.Failure(new Error("Product.DuplicateCode", $"Product code '{code.Value}' already exists."));
            await products.AddAsync(product, cancellationToken);
            await audit.WriteAsync(new AuditEventDraft("Product", product.ProductId, "ProductCreated",
                request.Actor, request.Reason, "{}",
                AuditSnapshotFactory.Serialize(new { ProductCode = product.ProductCode.Value, product.Name, product.Description, State = product.State.ToString() })),
                cancellationToken);
            return Result<Guid>.Success(product.ProductId);
        }, cancellationToken);
    }

    private static bool IsValidActor(AuditActorSnapshot? actor) =>
        actor is not null && !string.IsNullOrWhiteSpace(actor.ActorType) &&
        !string.IsNullOrWhiteSpace(actor.ActorId) && !string.IsNullOrWhiteSpace(actor.ActorSource);
}
