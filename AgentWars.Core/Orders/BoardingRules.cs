using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>The rules for putting land units aboard ships and air units.</summary>
/// <remarks>
/// <para>Purpose: Ports the embark rules of the reference, so a cargo slot edit and a boarding order give the same answers.</para>
/// <para>When to use: By <see cref="Edits.CargoEdits"/> and by the checks of boarding orders.</para>
/// <para>Expected outcome: A refusal text, or null when the unit may board.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BoardingRules
{
    /// <summary>The refusal for a unit that is neither infantry nor armor.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for a boarding by a ship, an air unit or a missile.</para>
    /// <para>When to use: When the unit of a boarding order is not a land unit.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OnlyLandUnits = "Only infantry and armor can board a carrier.";

    /// <summary>The refusal for a unit and a carrier on different hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text.</para>
    /// <para>When to use: When the two units of a boarding order do not share a hex.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OtherHex = "A unit can board only a carrier on its own hex.";

    /// <summary>The refusal for an air unit that is offered anything but infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for the air carrier rule.</para>
    /// <para>When to use: When a unit of another type is put in an air unit.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AirTakesInfantry = "An air unit can carry only infantry.";

    /// <summary>The refusal for loading on open water.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for a ship on a water hex with no controlled seaport.</para>
    /// <para>When to use: When boarding is not allowed on a water hex.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AtSea = "Sealift assignments cannot be changed while at sea.";

    /// <summary>The refusal for loading on a land hex with no port.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for a hex that is not a boarding hex.</para>
    /// <para>When to use: When boarding is not allowed on a land hex.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeedsPort = "Embarkation requires a valid port.";

    /// <summary>Tells why a unit may not board a ship on the hex where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="TransportHexes.CanBoard"/> and words the refusal.</para>
    /// <para>When to use: Before a land unit boards a ship.</para>
    /// <para>Expected outcome: Null when boarding is allowed, <see cref="AtSea"/> for a water hex and <see cref="NeedsPort"/> for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit that boards, or the ship, which stands on the same hex.</param>
    internal static string? HexProblem(GameMap map, MatchState state, MatchUnit unit) =>
        TransportHexes.CanBoard(map, state, unit.Owner, unit.Cell) ? null
        : map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water ? AtSea : NeedsPort;

    /// <summary>Checks one boarding order against a state.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the checks of the reference's embark order. A missing unit and a unit of another seat get one text. A row for the carrier that the unit is already on is legal and changes nothing.</para>
    /// <para>When to use: When a plan is given, and again when the turn opens. Rows depend on each other, so check each on the state after the rows before it.</para>
    /// <para>Expected outcome: Null when the unit may board, or the refusal text.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state, with the rows before this one already applied.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, BoardingOrder order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking the boarding of {0} on {1} for {2}", order.Unit, order.Carrier, seat);
        if (OrderTargets.Own(state, seat, order.Unit, out string? refusal) is not { } unit || OrderTargets.Own(state, seat, order.Carrier, out refusal) is not { } carrier)
        {
            return refusal;
        }

        if (unit.Type is not (UnitType.Infantry or UnitType.Armor))
        {
            return OnlyLandUnits;
        }

        if (!CargoSlots.Carries(carrier.Type, unit.Type))
        {
            return carrier.Type == UnitType.Air ? AirTakesInfantry : CargoSlots.CannotCarry;
        }

        if (unit.Cell != carrier.Cell)
        {
            return OtherHex;
        }

        if (carrier.Type == UnitType.Naval && HexProblem(map, state, unit) is { } problem)
        {
            return problem;
        }

        IEnumerable<UnitType> cargo = Cargo.Passengers(state, carrier.Id).Where(aboard => aboard.Id != unit.Id).Select(aboard => aboard.Type).Append(unit.Type);
        return CargoSlots.Fits(carrier.Type, cargo) ? null : CargoSlots.FullReason(carrier.Type);
    }

    /// <summary>Puts a unit on its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The state change of a legal boarding order. A march of the unit is not cancelled here, because a human's march and boarding on one turn is settled by the move rules.</para>
    /// <para>When to use: After <see cref="Check"/> found nothing.</para>
    /// <para>Expected outcome: The state with the unit's carrier set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="order">The order.</param>
    internal static MatchState Board(MatchState state, BoardingOrder order) =>
        state with { Units = [.. state.Units.Select(unit => unit.Id == order.Unit ? unit with { Carrier = order.Carrier } : unit)] };

    /// <summary>Applies the legal rows of a seat in the order given.</summary>
    /// <remarks>
    /// <para>Purpose: The first row may fill the last slot and one row may free a slot by moving a unit to another carrier, so each row is checked on the state after the rows before it. A row that is no longer legal does nothing.</para>
    /// <para>When to use: When the turn opens, for each seat in turn.</para>
    /// <para>Expected outcome: The state with the boardings done. A seat that gave boarding rows gets one info line with the number done and the number dropped, because a model's rows are first checked here and a dropped one would otherwise leave no trace.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat that gave the orders.</param>
    /// <param name="orders">The rows, in the order sent.</param>
    internal static MatchState Apply(GameMap map, MatchState state, SeatId seat, ImmutableArray<BoardingOrder> orders)
    {
        if (orders.IsDefaultOrEmpty)
        {
            return state;
        }

        MatchState current = state;
        int boarded = 0;
        foreach (BoardingOrder order in orders)
        {
            if (Check(map, current, seat, order) is null)
            {
                current = Board(current, order);
                boarded++;
            }
        }

        GameLog.Info("Boardings of {0} on turn {1}: {2} boarded, {3} dropped", seat, state.TurnNumber, boarded, orders.Length - boarded);
        return current;
    }
}
