using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Keeps the land units aboard a carrier on the carrier's cell.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>syncEmbarkedLandToNavalHex</c>. A land unit aboard a ship or an air unit has no cell of its own, so every move of a carrier moves its cargo.</para>
/// <para>When to use: After the sub-units of a battle have moved, been ferried or placed.</para>
/// <para>Expected outcome: A pure function of the list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EmbarkedCargo
{
    /// <summary>Moves each embarked land unit to the cell of its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A unit whose carrier is missing, or is neither a ship nor an air unit, stays where it is.</para>
    /// <para>When to use: After a move.</para>
    /// <para>Expected outcome: The same sub-units in the same order, with the cargo's cells updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The sub-units of a battle.</param>
    public static ImmutableArray<SubUnit> Sync(ImmutableArray<SubUnit> units) =>
        [.. units.Select(unit => unit.EmbarkedOn is { } carrierId && units.FirstOrDefault(candidate => candidate.Id == carrierId) is { Type: UnitType.Naval or UnitType.Air } carrier ? unit with { Cell = carrier.Cell } : unit)];
}
