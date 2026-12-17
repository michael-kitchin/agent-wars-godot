using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The carriers of one side on one cell of a battle, with what they carry.</summary>
/// <remarks>
/// <para>Purpose: The data of the reference's <c>buildTacticalSealiftStackStateFromSnapshot</c> that a slot edit reads: the carriers, the land units that may board and the cargo of each carrier in slot order.</para>
/// <para>When to use: To edit a slot, and by a client that shows the stack once battles have a screen.</para>
/// <para>Expected outcome: Ships first in id order, then air units that hold or could take infantry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell of the stack.</param>
/// <param name="Carriers">The carriers in order, each with its cargo in slot order.</param>
/// <param name="LandOptions">The land units that may be picked, armor first and then by id.</param>
public sealed record CellCarriers(HexCell Cell, ImmutableArray<(SubUnit Carrier, ImmutableArray<SubUnitId> Cargo)> Carriers, ImmutableArray<SubUnit> LandOptions)
{
    /// <summary>Reads the stack of a side on a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's stack state from a snapshot.</para>
    /// <para>When to use: Before a slot edit and after it.</para>
    /// <para>Expected outcome: A stack with no carriers when the side has none on the cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null battle.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="side">The side whose stack is read.</param>
    /// <param name="cell">The cell.</param>
    public static CellCarriers Of(Battle battle, Owner side, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Trace("Reading the stack of {0} on {1}", side, cell);
        List<SubUnit> at = [.. battle.SubUnits.Where(unit => unit.Cell == cell && unit.Owner == side)];
        List<SubUnit> ships = [.. at.Where(unit => unit.Type == UnitType.Naval).OrderBy(unit => unit.Id.ToString(), ReferenceOrder.Comparer)];
        bool infantryHere = at.Any(unit => unit.Type == UnitType.Infantry);
        List<SubUnit> aircraft = [.. at.Where(unit => unit.Type == UnitType.Air && (infantryHere || at.Any(land => land.Type == UnitType.Infantry && land.EmbarkedOn == unit.Id))).OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal)];
        List<SubUnit> land = [.. at.Where(unit => EnterLand(unit.Type))];
        IEnumerable<SubUnit> visible = ships.Count > 0 ? land : land.Where(unit => unit.Type == UnitType.Infantry);
        ImmutableArray<SubUnit> options = [.. visible.OrderBy(unit => unit.Type == UnitType.Armor ? 0 : 1).ThenBy(unit => unit.Id.ToString(), ReferenceOrder.Comparer)];
        List<SubUnit> carriers = [.. ships, .. aircraft];
        Dictionary<SubUnitId, List<SubUnitId>> assigned = carriers.ToDictionary(carrier => carrier.Id, _ => new List<SubUnitId>());
        foreach (SubUnit unit in land.Where(unit => unit.EmbarkedOn is { } carrier && at.Any(row => row.Id == carrier && row.Type is UnitType.Naval or UnitType.Air)))
        {
            assigned[unit.EmbarkedOn ?? unit.Id].Add(unit.Id);
        }

        return new CellCarriers(cell, Normalize(carriers, assigned, options.ToDictionary(unit => unit.Id, unit => unit.Type)), options);
    }

    /// <summary>Lays out the cargo of each carrier and drops units that appear twice or are not land options.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>normalizeCarrierCargo</c>.</para>
    /// <para>When to use: By <see cref="Of"/> and by a slot edit.</para>
    /// <para>Expected outcome: Cargo in slot order, armor first, then by id, with the units that do not fit left out.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="carriers">The carriers in order.</param>
    /// <param name="cargo">The cargo of each carrier.</param>
    /// <param name="types">The types of the land options.</param>
    public static ImmutableArray<(SubUnit Carrier, ImmutableArray<SubUnitId> Cargo)> Normalize(IReadOnlyList<SubUnit> carriers, IReadOnlyDictionary<SubUnitId, List<SubUnitId>> cargo, IReadOnlyDictionary<SubUnitId, UnitType> types)
    {
        ArgumentNullException.ThrowIfNull(carriers);
        ArgumentNullException.ThrowIfNull(cargo);
        ArgumentNullException.ThrowIfNull(types);
        HashSet<SubUnitId> seen = [];
        List<(SubUnit, ImmutableArray<SubUnitId>)> rows = [];
        foreach (SubUnit carrier in carriers)
        {
            List<SubUnitId> kept = [.. cargo.GetValueOrDefault(carrier.Id, []).Where(id => types.ContainsKey(id) && seen.Add(id))];
            rows.Add((carrier, Layout(carrier.Type, kept, types)));
        }

        return [.. rows];
    }

    /// <summary>Puts cargo in the slots of a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>layoutCargoSlots</c> for sub-units. Armor goes first and takes two slots.</para>
    /// <para>When to use: By <see cref="Normalize"/> and a slot edit.</para>
    /// <para>Expected outcome: The ids that fit, in slot order. A cargo that the carrier cannot carry, or that no longer fits, is left out.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="carrier">The type of the carrier.</param>
    /// <param name="cargo">The cargo.</param>
    /// <param name="types">The types of the cargo.</param>
    public static ImmutableArray<SubUnitId> Layout(UnitType carrier, IEnumerable<SubUnitId> cargo, IReadOnlyDictionary<SubUnitId, UnitType> types)
    {
        ArgumentNullException.ThrowIfNull(cargo);
        ArgumentNullException.ThrowIfNull(types);
        IEnumerable<SubUnitId> carried = cargo.Where(id => CargoSlots.Carries(carrier, types[id]));
        IEnumerable<SubUnitId> ordered = carried.Where(id => types[id] == UnitType.Armor).OrderBy(id => id.ToString(), StringComparer.Ordinal)
            .Concat(carried.Where(id => types[id] != UnitType.Armor).OrderBy(id => id.ToString(), StringComparer.Ordinal));
        List<SubUnitId> placed = [];
        int next = 0;
        foreach (SubUnitId id in ordered)
        {
            int cost = CargoSlots.SlotsUsed([types[id]]);
            if (next + cost > CargoSlots.CountOf(carrier))
            {
                continue;
            }

            placed.Add(id);
            next += cost;
        }

        return [.. placed];
    }

    /// <summary>Tells whether a type is a land unit that can board.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isLandUnitType</c>.</para>
    /// <para>When to use: When listing the land options.</para>
    /// <para>Expected outcome: True for infantry and armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static bool EnterLand(UnitType type) => type is UnitType.Infantry or UnitType.Armor;
}
