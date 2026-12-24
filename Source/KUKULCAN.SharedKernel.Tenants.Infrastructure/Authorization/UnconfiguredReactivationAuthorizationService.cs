using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Authorization;

/// <summary>Fail-closed default until the HostAuth/Auth permission adapter is explicitly configured.</summary>
internal sealed class UnconfiguredReactivationAuthorizationService : IReactivationAuthorizationService
{
    /// <inheritdoc />
    public Task<bool> CanSubmitAsync(Guid tenantId, ActorReference actor, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> CanSuspendAsync(Guid tenantId, ActorReference actor, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> CanReviewAsync(ActorReference actor, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> CanAuthorizeAsync(ActorReference actor, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> CanExecuteAsync(ActorReference actor, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
