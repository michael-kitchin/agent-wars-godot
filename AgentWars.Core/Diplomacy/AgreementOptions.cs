namespace AgentWars.Core.Diplomacy;

/// <summary>The allowance of each kind of agreement in a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the choices that the match options make for the five kinds.</para>
/// <para>When to use: In <see cref="DiplomacySettings.Agreements"/>.</para>
/// <para>Expected outcome: An immutable value with one allowance for each kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NonAggression">How freely non-aggression may be used.</param>
/// <param name="CeasefireInPlace">How freely ceasefire in place may be used.</param>
/// <param name="NoEntryZone">How freely no-entry zone may be used.</param>
/// <param name="JointAction">How freely joint action may be used.</param>
/// <param name="InformationSharing">How freely information sharing may be used.</param>
public sealed record AgreementOptions(AgreementAllowance NonAggression, AgreementAllowance CeasefireInPlace, AgreementAllowance NoEntryZone, AgreementAllowance JointAction, AgreementAllowance InformationSharing)
{
    /// <summary>The options of a new match.</summary>
    /// <remarks>
    /// <para>Purpose: A match that sets nothing allows every kind with every other side but one.</para>
    /// <para>When to use: When a match starts and when a request names no allowance.</para>
    /// <para>Expected outcome: Every kind is <see cref="AgreementAllowance.Limited"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static AgreementOptions Default { get; } = All(AgreementAllowance.Limited);

    /// <summary>Makes options that give every kind one allowance.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the default, the unlimited fallback and test cases.</para>
    /// <para>When to use: When all five kinds share a value.</para>
    /// <para>Expected outcome: Options with the allowance in every place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="allowance">The allowance.</param>
    public static AgreementOptions All(AgreementAllowance allowance) => new(allowance, allowance, allowance, allowance, allowance);

    /// <summary>Returns the allowance of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: Lets code that loops over the kinds read the options.</para>
    /// <para>When to use: When a cap or a gate depends on one kind.</para>
    /// <para>Expected outcome: The allowance of the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    public AgreementAllowance For(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => NonAggression,
        AgreementKind.CeasefireInPlace => CeasefireInPlace,
        AgreementKind.NoEntryZone => NoEntryZone,
        AgreementKind.JointAction => JointAction,
        AgreementKind.InformationSharing => InformationSharing,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
    };

    /// <summary>Returns these options with one kind changed.</summary>
    /// <remarks>
    /// <para>Purpose: Changes one choice without touching the others.</para>
    /// <para>When to use: When a request or a test sets a single kind.</para>
    /// <para>Expected outcome: A copy with the allowance of the kind replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="allowance">The new allowance.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    public AgreementOptions With(AgreementKind kind, AgreementAllowance allowance) => kind switch
    {
        AgreementKind.NonAggression => this with { NonAggression = allowance },
        AgreementKind.CeasefireInPlace => this with { CeasefireInPlace = allowance },
        AgreementKind.NoEntryZone => this with { NoEntryZone = allowance },
        AgreementKind.JointAction => this with { JointAction = allowance },
        AgreementKind.InformationSharing => this with { InformationSharing = allowance },
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
    };
}
