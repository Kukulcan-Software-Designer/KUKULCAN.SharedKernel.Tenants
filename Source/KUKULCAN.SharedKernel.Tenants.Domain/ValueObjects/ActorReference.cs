using KUKULCAN.SharedKernel.Tenants.Domain.Enums;

namespace KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;

/// <summary>Immutable snapshot of an actor identity and its origin.</summary>
public sealed record ActorReference
{
    /// <summary>Gets the actor classification.</summary>
    public ActorType ActorType { get; }
    /// <summary>Gets the stable actor identifier.</summary>
    public string ActorId { get; }
    /// <summary>Gets the identity-origin/system reference.</summary>
    public string ActorSource { get; }
    /// <summary>Gets the optional descriptive snapshot.</summary>
    public string? DisplayReference { get; }

    private ActorReference(ActorType actorType, string actorId, string actorSource, string? displayReference)
    {
        ActorType = actorType;
        ActorId = actorId;
        ActorSource = actorSource;
        DisplayReference = displayReference;
    }

    /// <summary>Creates a validated immutable actor snapshot.</summary>
    public static ActorReference Create(ActorType actorType, string actorId, string actorSource,
        string? displayReference)
    {
        if (!Enum.IsDefined(actorType))
            throw new ArgumentOutOfRangeException(nameof(actorType));
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorSource);
        if (actorId.Length > 256)
            throw new ArgumentOutOfRangeException(nameof(actorId));
        if (actorSource.Length > 128)
            throw new ArgumentOutOfRangeException(nameof(actorSource));
        if (displayReference?.Length > 256)
            throw new ArgumentOutOfRangeException(nameof(displayReference));

        return new ActorReference(actorType, actorId, actorSource, displayReference);
    }
}
