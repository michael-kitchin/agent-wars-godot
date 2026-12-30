using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>How a unit's steps turn into a battle's sub-units, and back.</summary>
/// <remarks>
/// <para>Purpose: The only place the sub-unit counts of damaged units appear, so that a battle's start, its end and its offers agree.</para>
/// <para>When to use: When a battle places sub-units, ends, or is offered.</para>
/// <para>Expected outcome: With step losses off, a parent brings the count of its type.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleStrength
{
    /// <summary>The sub-units a parent brings to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged parent brings fewer.</para>
    /// <para>When to use: To place a battle or size an offer.</para>
    /// <para>Expected outcome: The count for the parent's hits left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="parent">The strategic unit.</param>
    public static int SubUnits(MatchSettings settings, MatchUnit parent)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(parent);
        return settings.StepLosses ? Count(parent.Type, UnitStrength.HitsLeft(settings, parent)) : BattleRanges.SubUnitCount(parent.Type);
    }

    /// <summary>The hits a parent has left after a battle it survived.</summary>
    /// <remarks>
    /// <para>Purpose: The largest hits left, no more than it entered with, whose count one level down is still exceeded by the sub-units not lost. Sub-units that found no room were never lost.</para>
    /// <para>When to use: When a battle ends, for each parent with a survivor.</para>
    /// <para>Expected outcome: At least 1, and what it entered with when every placed sub-unit survived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="enteredHitsLeft">The hits left when the battle started.</param>
    /// <param name="placed">The sub-units the parent placed.</param>
    /// <param name="survivors">The sub-units it has left.</param>
    public static int HitsLeftAfter(MatchSettings settings, UnitType type, int enteredHitsLeft, int placed, int survivors)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (survivors >= placed)
        {
            return enteredHitsLeft;
        }

        int notLost = Count(type, enteredHitsLeft) - (placed - survivors);
        int left = enteredHitsLeft;
        while (left > 1 && notLost <= Count(type, left - 1))
        {
            left--;
        }

        return left;
    }

    /// <summary>The sub-units of a unit type at a number of hits left.</summary>
    /// <remarks>
    /// <para>Purpose: The table of the rule.</para>
    /// <para>When to use: By <see cref="SubUnits"/> and <see cref="HitsLeftAfter"/>.</para>
    /// <para>Expected outcome: 0 for no hits left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="hitsLeft">The hits left.</param>
    public static int Count(UnitType type, int hitsLeft) => hitsLeft <= 0 ? 0 : (type, hitsLeft) switch
    {
        (UnitType.Infantry, 1) => 4,
        (UnitType.Armor or UnitType.Naval, 1) => 2,
        (UnitType.Armor or UnitType.Naval, 2) => 3,
        (UnitType.Air, 1) => 2,
        _ => BattleRanges.SubUnitCount(type),
    };
}
