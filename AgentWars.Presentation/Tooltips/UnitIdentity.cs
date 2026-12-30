namespace AgentWars.Presentation.Tooltips;

/// <summary>The lines above the Bonuses of a unit's tip.</summary>
/// <remarks>
/// <para>Purpose: A flag's tip also names the unit, its date of birth and its mercenary upkeep.</para>
/// <para>When to use: Give it to <see cref="BonusesTip.Describe"/>.</para>
/// <para>Expected outcome: An immutable value. An empty or null part leaves its line out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The unit's display name.</param>
/// <param name="Formed">The date the unit was formed, as the game's calendar writes it, or null.</param>
/// <param name="Mercenary">What follows "Mercenary:", or null.</param>
public sealed record UnitIdentity(string Name, string? Formed, string? Mercenary)
{
    /// <summary>Gets the unit's strength line.</summary>
    /// <remarks>
    /// <para>Purpose: Hits left and hits, the damage mark, and the repair price of the viewer's own damaged unit.</para>
    /// <para>When to use: With step losses on.</para>
    /// <para>Expected outcome: Null with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrengthLine? Strength { get; init; }
}
