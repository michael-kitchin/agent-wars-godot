using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Edits;

/// <summary>Changes one cargo slot of a carrier at once.</summary>
/// <remarks>
/// <para>Purpose: Ports the slot edit of the reference. Picking a unit replaces the slot's occupant and takes the unit off any other carrier. An empty choice unloads the slot.</para>
/// <para>When to use: By <see cref="SeatEdits"/> while a seat plans.</para>
/// <para>Expected outcome: A new state, or a refusal text. A refusal never shows more than the seat's own view: a missing unit, an enemy's unit and a unit on another hex get one text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CargoEdits
{
    /// <summary>The refusal for a carrier that the seat does not have on that stack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text.</para>
    /// <para>When to use: For a missing, foreign or non-carrying carrier.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CarrierNotHere = "Selected naval unit is not in this stack.";

    /// <summary>The refusal for an unload on a hex that is not a landing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text.</para>
    /// <para>When to use: When a slot is emptied where unloading is not allowed.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CannotUnloadHere = "Debark is not available at this location.";

    /// <summary>The refusal for a land unit that cannot be loaded.</summary>
    /// <remarks>
    /// <para>Purpose: One text for a missing unit, a foreign unit, a unit on another hex and a unit that is not infantry or armor.</para>
    /// <para>When to use: When the chosen unit fails any of those checks.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnitNotHere = "Selected land unit is not available for this stack.";

    /// <summary>The refusal for the second slot of an armor unit.</summary>
    /// <remarks>
    /// <para>Purpose: Armor fills two slots, and its second one cannot be picked on its own.</para>
    /// <para>When to use: When the edit names a covered slot.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SlotCovered = "That slot is filled by the armor in the slot before it.";

    /// <summary>Puts a unit in a slot, or empties it.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the edit in the order of the reference, which decides the text that a seat gets, and then moves the unit.</para>
    /// <para>When to use: When a seat edits a slot during planning.</para>
    /// <para>Expected outcome: The changed state, or a refusal. Loading cancels the unit's march and no other standing order. Unloading cancels nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="edit">The carrier, the slot number from 1, and the unit to put there, or null to unload.</param>
    public static StateChange SetSlot(GameMap map, MatchState state, SeatId seat, (UnitId Carrier, int Slot, UnitId? Unit) edit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("{0} sets slot {1} of {2} to {3}", seat, edit.Slot, edit.Carrier, edit.Unit);
        var owner = Owner.Of(seat);
        MatchUnit? carrier = state.Units.FirstOrDefault(unit => unit.Id == edit.Carrier && unit.Owner == owner);
        if (carrier is null || CargoSlots.CountOf(carrier.Type) == 0 || (carrier.Type == UnitType.Air && !HasInfantry(state, carrier)))
        {
            return StateChange.Refused(CarrierNotHere);
        }

        if (HexProblem(map, state, carrier, edit.Unit) is { } hexProblem)
        {
            return StateChange.Refused(hexProblem);
        }

        if (edit.Unit is { } wanted)
        {
            if (carrier.Type == UnitType.Air && wanted.Type != UnitType.Infantry)
            {
                return StateChange.Refused(BoardingRules.AirTakesInfantry);
            }

            if (wanted.Type is not (UnitType.Infantry or UnitType.Armor) || !state.Units.Any(unit => unit.Id == wanted && unit.Owner == owner && unit.Cell == carrier.Cell))
            {
                return StateChange.Refused(UnitNotHere);
            }
        }

        ImmutableArray<CargoSlot> slots = CargoSlots.Layout(carrier.Type, Cargo.Passengers(state, carrier.Id).Select(unit => unit.Id));
        if (edit.Slot < 1 || edit.Slot > slots.Length)
        {
            return StateChange.Refused(string.Create(CultureInfo.InvariantCulture, $"That carrier has only {slots.Length} cargo slots."));
        }

        CargoSlot slot = slots[edit.Slot - 1];
        if (slot.CoveredBy is not null)
        {
            return StateChange.Refused(SlotCovered);
        }

        UnitId[] cargo = [.. slots.Select(row => row.Unit).OfType<UnitId>().Where(unit => unit != slot.Unit && unit != edit.Unit)];
        if (edit.Unit is { } boarding && !CargoSlots.Fits(carrier.Type, cargo.Append(boarding).Select(unit => unit.Type)))
        {
            return StateChange.Refused(CargoSlots.FullReason(carrier.Type));
        }

        return StateChange.Applied(Changed(state, carrier.Id, slot.Unit, edit.Unit));
    }

    /// <summary>Tells whether an air unit has infantry on its hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows an air unit in a slot edit only where infantry of its owner stands with it.</para>
    /// <para>When to use: By <see cref="SetSlot"/>.</para>
    /// <para>Expected outcome: True when such infantry exists, aboard or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="carrier">The air unit.</param>
    private static bool HasInfantry(MatchState state, MatchUnit carrier) =>
        state.Units.Any(unit => unit.Type == UnitType.Infantry && unit.Owner == carrier.Owner && unit.Cell == carrier.Cell);

    /// <summary>Checks the hex of the carrier for the edit.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit loads anywhere. An unload needs a landing hex and a load needs a boarding hex.</para>
    /// <para>When to use: By <see cref="SetSlot"/>, before the unit is checked.</para>
    /// <para>Expected outcome: Null, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="unit">The unit to load, or null to unload.</param>
    private static string? HexProblem(GameMap map, MatchState state, MatchUnit carrier, UnitId? unit)
    {
        if (carrier.Type == UnitType.Air)
        {
            return null;
        }

        if (unit is null)
        {
            return TransportHexes.CanUnload(map, state, carrier.Owner, carrier.Cell) ? null : CannotUnloadHere;
        }

        return BoardingRules.HexProblem(map, state, carrier);
    }

    /// <summary>Moves the cargo in the state.</summary>
    /// <remarks>
    /// <para>Purpose: The leaving unit goes ashore, the boarding unit takes the carrier and loses its march.</para>
    /// <para>When to use: By <see cref="SetSlot"/> when every check has passed.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="carrier">The carrier's ID.</param>
    /// <param name="leaving">The unit that leaves the slot, or null.</param>
    /// <param name="boarding">The unit that takes the slot, or null.</param>
    private static MatchState Changed(MatchState state, UnitId carrier, UnitId? leaving, UnitId? boarding)
    {
        MatchState changed = state with
        {
            Units = [.. state.Units.Select(unit => unit.Id == boarding ? unit with { Carrier = carrier } : unit.Id == leaving ? unit with { Carrier = null } : unit)],
        };
        return boarding is { } aboard && changed.StandingOrders.TryGetValue(aboard, out StandingOrder? order) && order.Type == StandingOrderType.March
            ? changed with { StandingOrders = changed.StandingOrders.Remove(aboard) }
            : changed;
    }
}
