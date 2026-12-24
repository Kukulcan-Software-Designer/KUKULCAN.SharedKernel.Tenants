namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Approved principal causes for a SaaS Tenant suspension.</summary>
public enum TenantSuspensionCause
{
    /// <summary>Identifies a breach of the Tenant contract.</summary>
    ContractBreach = 1,
    /// <summary>Identifies overdue or unpaid contractual amounts.</summary>
    NonPayment = 2,
    /// <summary>Identifies confirmed or suspected fraudulent activity.</summary>
    Fraud = 3,
    /// <summary>Identifies a security risk requiring suspension.</summary>
    SecurityRisk = 4,
    /// <summary>Identifies a suspension required by law or competent authority.</summary>
    LegalRequirement = 5,
    /// <summary>Identifies a breach of applicable regulatory obligations.</summary>
    RegulatoryBreach = 6,
    /// <summary>Identifies another documented suspension cause.</summary>
    Other = 7
}
