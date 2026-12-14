namespace AgentWars.Core.Diplomacy;

/// <summary>The most partners a side may hold each kind of agreement with.</summary>
/// <remarks>
/// <para>Purpose: Holds the caps that follow from the match options and the number of sides still in the match.</para>
/// <para>When to use: From <see cref="AgreementCapRules.Caps"/>.</para>
/// <para>Expected outcome: An immutable value with one count for each kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NonAggression">The cap of non-aggression.</param>
/// <param name="CeasefireInPlace">The cap of ceasefire in place.</param>
/// <param name="NoEntryZone">The cap of no-entry zone.</param>
/// <param name="JointAction">The cap of joint action.</param>
/// <param name="InformationSharing">The cap of information sharing.</param>
public sealed record AgreementCaps(int NonAggression, int CeasefireInPlace, int NoEntryZone, int JointAction, int InformationSharing)
{
    /// <summary>Returns the cap of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: Lets code that loops over the kinds read the caps.</para>
    /// <para>When to use: When a limit depends on one kind.</para>
    /// <para>Expected outcome: The cap of the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    public int For(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => NonAggression,
        AgreementKind.CeasefireInPlace => CeasefireInPlace,
        AgreementKind.NoEntryZone => NoEntryZone,
        AgreementKind.JointAction => JointAction,
        AgreementKind.InformationSharing => InformationSharing,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
    };
}
