namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>Authoritative verification outcome for the suspension cause and every submitted evidence reference.</summary>
public sealed record ReactivationEvidenceVerification(bool IsCauseResolved, bool AreEvidenceReferencesValid)
{
    /// <summary>Indicates whether the original cause is resolved and all evidence references are valid.</summary>
    public bool IsValid => IsCauseResolved && AreEvidenceReferencesValid;
}
