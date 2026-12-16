using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>Writes the hex each unit stood in before it moved.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>rememberStrategicHexBeforeMove</c>. A unit whose hex changed gets an entry that holds the hex it left, and an entry stays until the unit moves again.</para>
/// <para>When to use: After a stage of the turn that can move units: the march, an air ferry and cargo that follows its carrier.</para>
/// <para>Expected outcome: A pure function of the two states.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PreviousHexMemory
{
    /// <summary>Remembers the hex of every unit that is in another hex than before.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the units of the two states by id, so that every way of moving is covered by one rule. A unit that is new, or that stayed, changes nothing.</para>
    /// <para>When to use: After a stage that moved units.</para>
    /// <para>Expected outcome: The later state, with the entries of the units that moved written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The state before the stage.</param>
    /// <param name="after">The state after it.</param>
    public static MatchState Record(MatchState before, MatchState after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        Dictionary<UnitId, HexCell> cells = before.Units.ToDictionary(unit => unit.Id, unit => unit.Cell);
        ImmutableSortedDictionary<UnitId, HexCell>.Builder memory = after.PreviousHexes.ToBuilder();
        foreach (MatchUnit unit in after.Units)
        {
            if (cells.TryGetValue(unit.Id, out HexCell was) && was != unit.Cell)
            {
                memory[unit.Id] = was;
            }
        }

        return after with { PreviousHexes = memory.ToImmutable() };
    }
}
