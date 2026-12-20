using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Edits;
using AgentWars.Core.Losses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;

namespace AgentWars.Presentation.Panels;

/// <summary>What the Transport tab of the stack callout shows for one hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>readSealiftStackState</c> and the Transport tab: which of the seat's carriers in the hex have rows, their slots (four for a ship, two for an air unit, an armor unit takes two), what may go into each, and when a list or a landing button is off. The rules are the host's: <see cref="TransportHexes"/> for the hex and <see cref="CargoSlots"/> for the slots, so the tab can never offer what the host refuses.</para>
/// <para>When to use: Build one when a callout opens on a hex, from the seat's planning state.</para>
/// <para>Expected outcome: A model, or null when the hex shows no Transport tab: an observer, no carrier with a unit to load, and nobody aboard.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TransportTabModel
{
    /// <summary>The text of the empty choice.</summary>
    public const string NoUnit = "(none)";

    /// <summary>Makes a model from its rows.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> reads the state.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The carrier rows.</param>
    private TransportTabModel(ImmutableArray<TransportRow> rows) => Rows = rows;

    /// <summary>The carriers, ships first and then air units, each in unit order.</summary>
    /// <remarks>
    /// <para>Purpose: One row each.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: At least one row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TransportRow> Rows { get; }

    /// <summary>The units that are aboard a carrier of this hex.</summary>
    /// <remarks>
    /// <para>Purpose: The Select tab lists them but cannot select them.</para>
    /// <para>When to use: By the callout.</para>
    /// <para>Expected outcome: Every unit named in a slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<UnitId> Aboard => Rows.SelectMany(row => row.Slots).Select(slot => slot.Unit).OfType<UnitId>();

    /// <summary>Builds the model of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ships are those of the seat in the hex. An air unit has a row while the seat has infantry there or while it carries someone. A ship's lists are on only where the seat may board, and its landing buttons only where it may unload. An air unit's are always on. With no ship in the hex, only infantry may be chosen.</para>
    /// <para>When to use: When a callout opens, and again after each change.</para>
    /// <para>Expected outcome: The model, or null when the reference shows no Transport tab there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    /// <param name="cell">The hex.</param>
    public static TransportTabModel? Create(GameMap map, MatchState state, SeatId? viewer, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (viewer is not { } seat)
        {
            return null;
        }

        var owner = Owner.Of(seat);
        MatchUnit[] here = [.. state.Units.Where(unit => unit.Owner == owner && unit.Cell == cell)];
        UnitId[] ships = [.. here.Where(unit => unit.Type == UnitType.Naval).Select(unit => unit.Id).OrderBy(id => id.ToString(), StringComparer.Ordinal)];
        bool infantryHere = here.Any(unit => unit.Type == UnitType.Infantry);
        UnitId[] planes = [.. here.Where(unit => unit.Type == UnitType.Air && (infantryHere || here.Any(other => other.Carrier == unit.Id))).Select(unit => unit.Id).OrderBy(id => id.ToString(), StringComparer.Ordinal)];
        UnitId[] land = [.. here.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor && (ships.Length > 0 || unit.Type == UnitType.Infantry))
            .OrderBy(unit => unit.Type == UnitType.Armor ? 0 : 1).ThenBy(unit => unit.Id.ToString(), StringComparer.Ordinal).Select(unit => unit.Id)];
        bool anyAboard = here.Any(unit => unit.Carrier is { } carrier && (ships.Contains(carrier) || planes.Contains(carrier)));
        if (!((ships.Length + planes.Length > 0 && land.Length > 0) || anyAboard))
        {
            return null;
        }

        bool canBoard = TransportHexes.CanBoard(map, state, owner, cell);
        bool canUnload = TransportHexes.CanUnload(map, state, owner, cell);
        string reason = map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water ? BoardingRules.AtSea : BoardingRules.NeedsPort;
        ImmutableArray<TransportRow>.Builder rows = ImmutableArray.CreateBuilder<TransportRow>();
        foreach (UnitId ship in ships)
        {
            rows.Add(RowOf(state, ship, false, land, !canBoard, canUnload, reason));
        }

        foreach (UnitId plane in planes)
        {
            rows.Add(RowOf(state, plane, true, land.Where(id => id.Type == UnitType.Infantry).ToArray(), false, true, reason));
        }

        return new TransportTabModel(rows.ToImmutable());
    }

    /// <summary>Builds the model of a stack's carriers inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's stack of the player's own units, read from the rules' own carrier layout. Ships load only where the battle's hex allows boarding, and unload where the world map allows unloading it (a wetland only unloads), so a ship's landing button shows by the same rule as the slot edit. An air unit can always unload.</para>
    /// <para>When to use: When the callout of a battle's stack opens.</para>
    /// <para>Expected outcome: The model, or null when the stack has no carrier with a unit to load or aboard.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null planning.</para>
    /// </remarks>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="cell">The stack's hex.</param>
    public static TransportTabModel? ForBattle(BattlePlanning planning, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(planning);
        CellCarriers stack = CellCarriers.Of(planning.Battle, planning.Player, cell);
        bool anyAboard = stack.Carriers.Any(row => !row.Cargo.IsEmpty);
        if (stack.Carriers.IsEmpty || (stack.LandOptions.Length == 0 && !anyAboard))
        {
            return null;
        }

        bool canBoard = TransportHexes.CanBoard(planning.Context.Map, planning.Context.State, planning.Player, planning.Battle.Hex);
        bool canUnload = TransportHexes.CanUnload(planning.Context.Map, planning.Context.State, planning.Player, planning.Battle.Hex);
        string reason = planning.Context.Terrain.KindAt(cell) == TerrainKind.Water ? BoardingRules.AtSea : BoardingRules.NeedsPort;
        ImmutableArray<TransportRow>.Builder rows = ImmutableArray.CreateBuilder<TransportRow>();
        foreach ((SubUnit carrier, ImmutableArray<SubUnitId> cargo) in stack.Carriers)
        {
            bool air = carrier.Type == UnitType.Air;
            UnitId[] options = [.. stack.LandOptions.Where(option => !air || option.Type == UnitType.Infantry).Select(option => TacticalLossIds.Encode(option.Id))];
            bool listsOff = !air && !canBoard;
            ImmutableArray<CargoSlot> layout = CargoSlots.Layout(carrier.Type, cargo.Select(TacticalLossIds.Encode));
            ImmutableArray<TransportSlotRow> slots =
            [
                .. layout.Select((slot, index) => new TransportSlotRow(index + 1, slot.Unit, slot.CoveredBy, listsOff || slot.CoveredBy is not null, (air || canUnload) && slot.Unit is not null, slot.CoveredBy is null ? [.. options] : [])),
            ];
            rows.Add(new TransportRow(TacticalLossIds.Encode(carrier.Id), air, slots, listsOff ? reason : null));
        }

        return new TransportTabModel(rows.ToImmutable());
    }

    /// <summary>Makes the edit that a slot's choice asks for.</summary>
    /// <remarks>
    /// <para>Purpose: A choice and a landing button both send the host the same edit, which takes effect at once and never joins the drafts.</para>
    /// <para>When to use: When a choice or a landing button is pressed.</para>
    /// <para>Expected outcome: The edit for the slot, with a null unit to empty it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The carrier's row.</param>
    /// <param name="slot">The slot, from 1.</param>
    /// <param name="unit">The unit to load, or null to empty the slot.</param>
    public static SetCargoSlotEdit EditFor(TransportRow row, int slot, UnitId? unit)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new SetCargoSlotEdit(row.Carrier, slot, unit);
    }

    /// <summary>Builds the row of one carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the cargo out in slots and decides which controls are on.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The planning state.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="isAir">Whether it is an air unit.</param>
    /// <param name="options">The units that may be chosen.</param>
    /// <param name="listsOff">Whether the choice lists are off at the hex.</param>
    /// <param name="debarkAllowed">Whether the seat may unload at the hex.</param>
    /// <param name="reason">Why the lists are off.</param>
    private static TransportRow RowOf(MatchState state, UnitId carrier, bool isAir, UnitId[] options, bool listsOff, bool debarkAllowed, string reason)
    {
        ImmutableArray<CargoSlot> layout = CargoSlots.Layout(carrier.Type, Cargo.Passengers(state, carrier).Select(unit => unit.Id));
        ImmutableArray<TransportSlotRow> slots =
        [
            .. layout.Select((slot, index) => new TransportSlotRow(index + 1, slot.Unit, slot.CoveredBy, listsOff || slot.CoveredBy is not null, debarkAllowed && slot.Unit is not null, slot.CoveredBy is null ? [.. options] : [])),
        ];
        return new TransportRow(carrier, isAir, slots, listsOff ? reason : null);
    }
}
