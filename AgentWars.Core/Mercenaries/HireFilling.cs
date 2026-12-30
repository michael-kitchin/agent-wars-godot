using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>A hire order with the seat that placed it.</summary>
/// <remarks>
/// <para>Purpose: Lets a list hold the orders of all seats.</para>
/// <para>When to use: In the input of <see cref="HireFilling.FillOrdered"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that placed the order.</param>
/// <param name="Order">The order.</param>
public readonly record struct SeatHireOrder(SeatId Seat, HireOrder Order);

/// <summary>What the hires did for one seat.</summary>
/// <remarks>
/// <para>Purpose: Tells the seat how many units it got and how many orders were refunded in full.</para>
/// <para>When to use: In the result of <see cref="HireFilling"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Hired">The units that were raised or rehired.</param>
/// <param name="Unfilled">The orders that filled no unit.</param>
public sealed record SeatHires(SeatId Seat, int Hired, int Unfilled)
{
    /// <summary>The reserved credits that went back to the seat because orders were not filled in full.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat what its refused hires gave back.</para>
    /// <para>When to use: In a turn report.</para>
    /// <para>Expected outcome: Zero when every order was filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Refunded { get; init; }
}

/// <summary>The result of filling the hire orders.</summary>
/// <remarks>
/// <para>Purpose: Holds the new state and one entry for each seat that placed an order that was filled or not.</para>
/// <para>When to use: As the result of <see cref="HireFilling"/>.</para>
/// <para>Expected outcome: An immutable value. Every seat's hire orders are empty in the state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the hires.</param>
/// <param name="Seats">The entries, in seat order.</param>
public sealed record HireOutcome(MatchState State, ImmutableArray<SeatHires> Seats);

/// <summary>Fills the hire orders at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Raises units and rehires Neutral ones in a random order that depends on the seed, so no seat gains by placing first. Each order is checked against the state that the orders before it left behind, and an order that cannot be filled gets its reserved credits back.</para>
/// <para>When to use: Once a turn, after payroll.</para>
/// <para>Expected outcome: The new state with every hire order deleted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireFilling
{
    /// <summary>Fills all orders of the seats that are still in.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the orders by seat order and then number, which does not depend on timing, and shuffles them from the end with the hire seed.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="placed">The orders in the order they were placed across seats, which replay tests take from a recording, or null to sort by seat and number.</param>
    public static HireOutcome Fill(GameMap map, MatchState state, IRandomSources random, IReadOnlyList<SeatHireOrder>? placed = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Filling the hire orders of turn {0}", state.TurnNumber);
        IReadOnlyList<SeatHireOrder> sorted = placed is null
            ?
            [
                .. state.Seats.Where(seat => seat.IsActive).SelectMany(seat => seat.HireOrders.OrderBy(order => order.Number).Select(order => new SeatHireOrder(seat.Id, order))),
            ]
            : [.. placed.Where(order => state.Seats.First(seat => seat.Id == order.Seat).IsActive)];
        return FillOrdered(map, state, Payroll.Shuffle(sorted, ShuffleSeed(state), random));
    }

    /// <summary>Fills a list of orders in the order given.</summary>
    /// <remarks>
    /// <para>Purpose: The core of the fill. Skips the orders of a seat that is out without a refund, fills each other order, and deletes every order of every seat at the end.</para>
    /// <para>When to use: By <see cref="Fill"/>, and by tests that pass the order of the reference.</para>
    /// <para>Expected outcome: The outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="orders">The orders, in the order to fill them.</param>
    public static HireOutcome FillOrdered(GameMap map, MatchState state, IReadOnlyList<SeatHireOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Filling {0} hire orders", orders.Count);
        MatchState current = state;
        Dictionary<SeatId, int> hired = [];
        Dictionary<SeatId, int> unfilled = [];
        Dictionary<HexCell, int> used = [];
        Dictionary<SeatId, int> refunded = [];
        foreach ((SeatId seat, HireOrder order) in orders)
        {
            if (!current.Seats.First(candidate => candidate.Id == seat).IsActive)
            {
                continue;
            }

            (MatchState next, int filled) = order.Kind == HireKind.Raise ? Raise(map, current, seat, order, used) : Rehire(map, current, seat, order);
            (current, int back) = Refund(next, seat, order, filled);
            refunded[seat] = refunded.GetValueOrDefault(seat) + back;
            if (filled > 0)
            {
                hired[seat] = hired.GetValueOrDefault(seat) + filled;
            }
            else
            {
                unfilled[seat] = unfilled.GetValueOrDefault(seat) + 1;
            }
        }

        current = current with { Seats = [.. current.Seats.Select(seat => seat with { HireOrders = [] })] };
        ImmutableArray<SeatHires> report = [.. current.Seats.Where(seat => hired.ContainsKey(seat.Id) || unfilled.ContainsKey(seat.Id)).Select(seat => new SeatHires(seat.Id, hired.GetValueOrDefault(seat.Id), unfilled.GetValueOrDefault(seat.Id)) { Refunded = refunded.GetValueOrDefault(seat.Id) })];
        return new HireOutcome(current, report);
    }

    /// <summary>Gives the hash that seeds the order of the hires.</summary>
    /// <remarks>
    /// <para>Purpose: The reference seeds the shuffle with the game seed, the turn and the word hire.</para>
    /// <para>When to use: By <see cref="Fill"/> and by tests that shuffle the reference's list.</para>
    /// <para>Expected outcome: A 32-bit hash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    internal static uint ShuffleSeed(MatchState state) => StableHash.Of($"{state.Seed}|{state.TurnNumber}|hire");

    /// <summary>Fills a raise order.</summary>
    /// <remarks>
    /// <para>Purpose: Raises as many units as the hex's capacity allows after the seats before this one, and as the reserved credits cover.</para>
    /// <para>When to use: By <see cref="FillOrdered"/>.</para>
    /// <para>Expected outcome: The new state and the number of units raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that ordered.</param>
    /// <param name="order">The order.</param>
    /// <param name="used">The production cost raised in each hex this turn.</param>
    private static (MatchState State, int Filled) Raise(GameMap map, MatchState state, SeatId seat, HireOrder order, Dictionary<HexCell, int> used)
    {
        if (!HireRules.ExploredOrHome(state, seat, order.Cell) || HireRules.Evaluate(map, state, seat, order.Cell, null) is not { Blocked: null, RaiseBlocked: null } hire)
        {
            return (state, 0);
        }

        if (!hire.RaiseOptions.Any(row => row.Type == order.Type))
        {
            return (state, 0);
        }

        RaiseOption option = hire.RaiseOptions.First(row => row.Type == order.Type);
        int room = Math.Max(0, (hire.Capacity - used.GetValueOrDefault(order.Cell)) / option.UnitCost);
        int credits = state.Seats.First(candidate => candidate.Id == seat).Credits;
        int count = order.ReservedCredits > 0 ? Math.Min(order.Count, room) : Math.Min(order.Count, Math.Min(room, option.Fee > 0 ? Math.Max(0, credits / option.Fee) : 0));
        if (count <= 0)
        {
            return (state, 0);
        }

        MatchState current = state;
        for (int index = 0; index < count; index++)
        {
            MatchSeat owner = current.Seats.First(candidate => candidate.Id == seat);
            (UnitId id, int display, MatchSeat counted) = owner.NextUnit(order.Type);
            var unit = new MatchUnit(id, Owner.Of(seat), order.Cell, BirthOriginSelection.Select(map, order.Cell, current.Seed, id, current.Rubble), display) { FormedTurn = current.TurnNumber + 1, IsMercenary = true };
            current = current.WithSeat(seat, _ => counted) with { Units = current.Units.Add(unit) };
            if (order.Type != UnitType.Missile)
            {
                current = current with { ServiceRecords = current.ServiceRecords.SetItem(id, new ServiceRecord { Hire = HireOrigin.Raised }) };
            }
        }

        used[order.Cell] = used.GetValueOrDefault(order.Cell) + (count * option.UnitCost);
        return (order.ReservedCredits == 0 ? current.WithSeat(seat, own => own with { Credits = own.Credits - (count * option.Fee) }) : current, count);
    }

    /// <summary>Fills a rehire order.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the hex where the Neutral unit stands now, explored or not, and gives the unit to the seat.</para>
    /// <para>When to use: By <see cref="FillOrdered"/>.</para>
    /// <para>Expected outcome: The new state and 1 when the unit was hired, otherwise 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that ordered.</param>
    /// <param name="order">The order.</param>
    private static (MatchState State, int Filled) Rehire(GameMap map, MatchState state, SeatId seat, HireOrder order)
    {
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == order.NeutralUnit);
        if (unit is null || HireRules.Evaluate(map, state, seat, unit.Cell, null) is not { Blocked: null } hire || !hire.Rehires.Any(row => row.Unit == unit.Id))
        {
            return (state, 0);
        }

        RehireCandidate candidate = hire.Rehires.First(row => row.Unit == unit.Id);
        int credits = state.Seats.First(own => own.Id == seat).Credits;
        if (order.ReservedCredits == 0 && candidate.Fee > credits)
        {
            return (state, 0);
        }

        MatchState next = UnitTransfer.ToSeat(state, unit.Id, seat);
        return (order.ReservedCredits == 0 ? next.WithSeat(seat, own => own with { Credits = own.Credits - candidate.Fee }) : next, 1);
    }

    /// <summary>Gives back the credits of units that were not hired.</summary>
    /// <remarks>
    /// <para>Purpose: The reserved credits divided by the count, rounded down, for each unit that was not hired.</para>
    /// <para>When to use: After each order.</para>
    /// <para>Expected outcome: The state with the refund added to the seat's credits, and the refund.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that ordered.</param>
    /// <param name="order">The order.</param>
    /// <param name="filled">The units that were hired.</param>
    private static (MatchState State, int Amount) Refund(MatchState state, SeatId seat, HireOrder order, int filled)
    {
        if (order.ReservedCredits <= 0 || filled >= order.Count)
        {
            return (state, 0);
        }

        int refund = (order.Count - filled) * (order.ReservedCredits / order.Count);
        return refund <= 0 ? (state, 0) : (state.WithSeat(seat, own => own with { Credits = own.Credits + refund }), refund);
    }
}
