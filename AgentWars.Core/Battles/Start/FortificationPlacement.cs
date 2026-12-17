using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Start;

/// <summary>Where fortified cells hold the defender's sub-units at the opening, and who owns them.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalFortificationOwners.ts</c> and <c>tacticalFortificationPlacement.ts</c>. A fortified cell belongs to whoever controls its strategic hex, and no other side may be placed on it. The defender's sub-units take the fortified cells first.</para>
/// <para>When to use: By <see cref="BattleStart"/>, and when the owners are refreshed during a battle.</para>
/// <para>Expected outcome: Pure functions of the map and the match state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FortificationPlacement
{
    /// <summary>Gives the owner of each fortified cell of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTacticalFortificationOwnerRecord</c>. A cell whose hex nobody controls has no owner.</para>
    /// <para>When to use: When a battle starts and after each beat.</para>
    /// <para>Expected outcome: The owner of every fortified cell of the footprint whose hex is controlled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="footprint">The cells of the battle area.</param>
    public static ImmutableSortedDictionary<HexCell, Owner> Owners(GameMap map, MatchState state, IEnumerable<HexCell> footprint)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(footprint);
        ImmutableSortedDictionary<HexCell, Owner>.Builder owners = ImmutableSortedDictionary.CreateBuilder<HexCell, Owner>();
        foreach (HexCell cell in footprint)
        {
            HexCell hex = map.Profile.Resolutions.StrategicParentCell(cell);
            if (state.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified) && fortified.Contains(cell) && state.Control.TryGetValue(hex, out Owner owner))
            {
                owners[cell] = owner;
            }
        }

        GameLog.Trace("Found {0} fortified cells in the footprint", owners.Count);
        return owners.ToImmutable();
    }

    /// <summary>Lists the cells that an owner has fortified, in the order of the opening cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>fortifiedCellsForOwner</c>.</para>
    /// <para>When to use: For the defender at the opening.</para>
    /// <para>Expected outcome: The fortified cells of the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ordered">The ordered core cells.</param>
    /// <param name="owners">The owner of each fortified cell.</param>
    /// <param name="owner">The owner.</param>
    public static List<HexCell> CellsOf(IEnumerable<HexCell> ordered, IReadOnlyDictionary<HexCell, Owner> owners, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        ArgumentNullException.ThrowIfNull(owners);
        return [.. ordered.Where(cell => owners.TryGetValue(cell, out Owner holder) && holder == owner)];
    }

    /// <summary>Tells whether a side may be placed on a cell, given the fortified cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>placementPassableForSide</c>: a fortified cell is open to its owner only, and the unit's own rule must allow the cell too.</para>
    /// <para>When to use: For every candidate cell at the opening.</para>
    /// <para>Expected outcome: True when the cell is free of other sides' fortifications and the unit's rule allows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="side">The side that places.</param>
    /// <param name="owners">The owner of each fortified cell.</param>
    /// <param name="basePassable">The unit's own rule.</param>
    public static bool Passable(HexCell cell, Owner side, IReadOnlyDictionary<HexCell, Owner> owners, Func<HexCell, bool> basePassable)
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(basePassable);
        return (!owners.TryGetValue(cell, out Owner holder) || holder == side) && basePassable(cell);
    }

    /// <summary>Puts the missiles first, then the defender's parents, then the others.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>orderParentsForFortifiedPlacement</c>, so that the defender gets the fortified cells before the attacker.</para>
    /// <para>When to use: When the defender has a fortified cell in the core.</para>
    /// <para>Expected outcome: The parents, each group in its own order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parents">The units in the hex.</param>
    /// <param name="defender">The defending side.</param>
    public static List<MatchUnit> OrderParents(IReadOnlyList<MatchUnit> parents, Owner defender)
    {
        ArgumentNullException.ThrowIfNull(parents);
        return
        [
            .. parents.Where(parent => parent.Id.Type == UnitType.Missile),
            .. parents.Where(parent => parent.Id.Type != UnitType.Missile && parent.Owner == defender),
            .. parents.Where(parent => parent.Id.Type != UnitType.Missile && parent.Owner != defender),
        ];
    }

    /// <summary>Takes the first fortified cell that the defender has not held yet and may stand on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>takeFortifiedCellForDefender</c>.</para>
    /// <para>When to use: Before the ordinary walk, for each sub-unit of the defender.</para>
    /// <para>Expected outcome: The cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The defender's fortified cells.</param>
    /// <param name="held">The fortified cells the defender already holds.</param>
    /// <param name="passable">Whether the unit may stand on a cell.</param>
    /// <param name="claims">The side that holds each cell taken so far.</param>
    /// <param name="side">The defender.</param>
    public static HexCell? TakeFor(IEnumerable<HexCell> cells, IReadOnlySet<HexCell> held, Func<HexCell, bool> passable, Dictionary<HexCell, Owner> claims, Owner side)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(passable);
        foreach (HexCell cell in cells)
        {
            if (!held.Contains(cell) && passable(cell) && OpeningCells.Claim(claims, cell, side))
            {
                return cell;
            }
        }

        return null;
    }
}
