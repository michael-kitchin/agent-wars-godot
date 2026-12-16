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

    /// <summary>Lists the land sub-units that ride on any of the given carriers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>embarkedLandIdsForCarriers</c>. A carrier that is lost takes its cargo with it.</para>
    /// <para>When to use: When a naval or air sub-unit is removed.</para>
    /// <para>Expected outcome: The ids in unit order. Empty when there are no carriers.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The sub-units of the battle.</param>
    /// <param name="carriers">The carriers' ids.</param>
    public static ImmutableArray<SubUnitId> AboardAny(IEnumerable<SubUnit> units, IReadOnlyCollection<SubUnitId> carriers)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(carriers);
        return carriers.Count == 0 ? [] : [.. units.Where(unit => unit.EmbarkedOn is { } carrier && carriers.Contains(carrier)).Select(unit => unit.Id)];
    }
}
