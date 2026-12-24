namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Administrative request states; these are independent from Tenant lifecycle states.</summary>
public enum ReactivationRequestState
{
    /// <summary>The request is waiting for required evidence or clarification.</summary>
    PendingInformation = 1,
    /// <summary>The request has sufficient evidence and awaits KUKULCAN review.</summary>
    PendingReview = 2,
    /// <summary>The review approved the request and it awaits independent authorization.</summary>
    PendingAuthorization = 3,
    /// <summary>An independent KUKULCAN actor authorized execution.</summary>
    Authorized = 4,
    /// <summary>The independent authorizer rejected the request.</summary>
    Rejected = 5,
    /// <summary>The request was withdrawn before execution.</summary>
    Withdrawn = 6,
    /// <summary>A review or fresh blocker check determined that execution cannot proceed.</summary>
    NotExecutable = 7,
    /// <summary>The Tenant reactivation was successfully executed.</summary>
    Executed = 8
}
