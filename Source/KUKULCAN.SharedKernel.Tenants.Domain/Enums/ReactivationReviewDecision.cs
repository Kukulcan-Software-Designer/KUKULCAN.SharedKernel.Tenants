namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Possible outcomes of the independent KUKULCAN reactivation review.</summary>
public enum ReactivationReviewDecision
{
    /// <summary>The reviewer approves proceeding to independent authorization.</summary>
    Approved = 1,
    /// <summary>The reviewer requires additional evidence or clarification.</summary>
    RequiresInformation = 2,
    /// <summary>The reviewer determines that the request cannot be executed.</summary>
    NotExecutable = 3
}
