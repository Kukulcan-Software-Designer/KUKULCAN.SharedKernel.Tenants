namespace KUKULCAN.SharedKernel.Tenants.Domain.Enums;

/// <summary>Classifies the origin of an immutable actor identity snapshot.</summary>
public enum ActorType
{
    /// <summary>A human identity supplied by an approved identity provider.</summary>
    Human = 1,
    /// <summary>An authenticated service identity.</summary>
    Service = 2,
    /// <summary>An internal system process identity.</summary>
    System = 3
}
