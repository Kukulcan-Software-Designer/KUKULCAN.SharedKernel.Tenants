using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

/// <summary>Delegates verified identity, representation and operation-specific KUKULCAN permissions.</summary>
public interface IReactivationAuthorizationService
{
    /// <summary>Verifies that the human actor is an accredited Tenant legal representative or authorized KUKULCAN requester.</summary>
    Task<bool> CanSubmitAsync(Guid tenantId, ActorReference actor, CancellationToken cancellationToken = default);
    /// <summary>Verifies the operation-specific authority to suspend this SaaS Tenant.</summary>
    Task<bool> CanSuspendAsync(Guid tenantId, ActorReference actor, CancellationToken cancellationToken = default);
    /// <summary>Verifies the operation-specific KUKULCAN review permission.</summary>
    Task<bool> CanReviewAsync(ActorReference actor, CancellationToken cancellationToken = default);
    /// <summary>Verifies the operation-specific KUKULCAN authorization permission.</summary>
    Task<bool> CanAuthorizeAsync(ActorReference actor, CancellationToken cancellationToken = default);
    /// <summary>Verifies that the caller is the central Tenants execution service.</summary>
    Task<bool> CanExecuteAsync(ActorReference actor, CancellationToken cancellationToken = default);
}
