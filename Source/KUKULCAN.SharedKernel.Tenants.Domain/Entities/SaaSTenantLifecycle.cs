using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Domain.Entities;

/// <summary>Stores the lifecycle state that exists only for a central SaaS Tenant.</summary>
public sealed class SaaSTenantLifecycle
{
    /// <summary>Gets the tenant identifier and one-to-one foreign key.</summary>
    public Guid TenantId { get; }

    /// <summary>Gets the immutable profile discriminator used to enforce the SaaS-only relationship.</summary>
    public TenantProfile Profile { get; }

    /// <summary>Gets the current SaaS lifecycle state.</summary>
    public TenantLifecycleState State { get; private set; }

    /// <summary>Gets the latest suspension identity, retained to bind reactivation to its exact cause.</summary>
    public Guid? LatestSuspensionId { get; private set; }

    /// <summary>Gets the immutable record for the latest suspension.</summary>
    public TenantSuspension? LatestSuspension { get; private set; }

    /// <summary>Gets the optimistic concurrency version.</summary>
    public int Version { get; private set; }

    private SaaSTenantLifecycle(Guid tenantId)
    {
        TenantId = tenantId;
        Profile = TenantProfile.SaaS;
        State = TenantLifecycleState.PendingActivation;
        Version = 1;
    }

    /// <summary>Creates the SaaS lifecycle record for a central SaaS Tenant.</summary>
    internal static SaaSTenantLifecycle Create(Tenant tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        if (tenant.Profile != TenantProfile.SaaS)
            throw new InvalidOperationException("Only a SaaS Tenant can have a SaaS lifecycle record.");

        return new SaaSTenantLifecycle(tenant.TenantId);
    }

    /// <summary>Activates a pending SaaS Tenant through its initial activation workflow.</summary>
    public void Activate()
    {
        EnsureState(TenantLifecycleState.PendingActivation,
            "Only a pending SaaS Tenant can be activated through the initial activation workflow.");

        State = TenantLifecycleState.Active;
        IncrementVersion();
    }

    /// <summary>Suspends an active SaaS Tenant and binds the transition to its immutable suspension record.</summary>
    internal void Suspend(TenantSuspension suspension)
    {
        ArgumentNullException.ThrowIfNull(suspension);
        EnsureState(TenantLifecycleState.Active, "Only an active SaaS Tenant can be suspended.");
        if (suspension.TenantId != TenantId)
            throw new InvalidOperationException("The suspension belongs to a different Tenant.");
        if (LatestSuspensionId == suspension.SuspensionId)
            throw new InvalidOperationException("A suspension identity cannot be reused.");

        LatestSuspensionId = suspension.SuspensionId;
        LatestSuspension = suspension;
        State = TenantLifecycleState.Suspended;
        IncrementVersion();
    }

    /// <summary>Reactivates only through an authorized request bound to the latest specific suspension.</summary>
    internal void Reactivate(TenantReactivationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureState(TenantLifecycleState.Suspended, "Only a suspended SaaS Tenant can be reactivated.");
        if (request.TenantId != TenantId || request.SuspensionId != LatestSuspensionId)
            throw new InvalidOperationException("The reactivation request does not address the current Tenant suspension.");
        if (request.State != ReactivationRequestState.Authorized)
            throw new InvalidOperationException("Only an explicitly authorized reactivation request can change Tenant state.");

        State = TenantLifecycleState.Active;
        IncrementVersion();
    }

    /// <summary>Archives a pending, active or suspended SaaS Tenant.</summary>
    public void Archive()
    {
        if (State == TenantLifecycleState.Archived)
            throw new InvalidOperationException("An archived SaaS Tenant is terminal.");

        State = TenantLifecycleState.Archived;
        IncrementVersion();
    }

    private void EnsureState(TenantLifecycleState expected, string message)
    {
        if (State != expected)
            throw new InvalidOperationException(message);
    }

    private void IncrementVersion() => Version = checked(Version + 1);
}
