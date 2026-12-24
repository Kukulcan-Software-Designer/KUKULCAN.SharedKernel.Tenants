namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Classifies evidence required by a Tenant reactivation procedure.</summary>
public enum ReactivationEvidenceType
{
    /// <summary>References the evidence supporting the original suspension.</summary>
    SuspensionBasis = 1,
    /// <summary>References evidence that the original suspension cause has been resolved.</summary>
    CauseResolution = 2,
    /// <summary>References the completed investigation of the critical incident.</summary>
    IncidentInvestigation = 3,
    /// <summary>References the completed technical remediation.</summary>
    TechnicalRemediation = 4,
    /// <summary>References the completed isolation and security verification.</summary>
    IsolationSecurityVerification = 5,
    /// <summary>References additional supporting evidence.</summary>
    Other = 6
}
