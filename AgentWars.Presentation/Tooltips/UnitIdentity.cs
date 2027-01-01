using System.Collections.Immutable;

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
    /// <summary>Gets the name of the battle sub-unit that the tip is about.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's tip heads with the parent unit, so one line says which of its sub-units the pointer is on, and whose strength the next line is.</para>
    /// <para>When to use: In a battle, with the name that the battle's rows and reports write.</para>
    /// <para>Expected outcome: Null on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? SubUnit { get; init; }

    /// <summary>Gets the unit's strength line.</summary>
    /// <remarks>
    /// <para>Purpose: Hits left and hits, the damage mark, and the repair price of the viewer's own damaged unit.</para>
    /// <para>When to use: With step losses on.</para>
    /// <para>Expected outcome: Null with step losses off. In a battle it is the sub-unit's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrengthLine? Strength { get; init; }

    /// <summary>The lines of the Service section.</summary>
    /// <remarks>
    /// <para>Purpose: The tip ends with what the unit has done.</para>
    /// <para>When to use: Set from <see cref="ServiceSection.Lines"/>.</para>
    /// <para>Expected outcome: Empty when the viewer may not read the record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ImmutableArray<TipRun>> Service { get; init; } = [];
}
