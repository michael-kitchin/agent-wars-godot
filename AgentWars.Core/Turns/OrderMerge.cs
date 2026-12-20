using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Merges the explicit orders of the seats with the orders their standing orders give.</summary>
/// <remarks>
/// <para>Purpose: Goes through the active seats in seat order and then Neutral. Each owner's standing orders are followed from the same positions, an explicit row replaces the generated row of the same unit in its place, and other explicit rows follow in text order of their units. So the order in which a client lists its orders changes nothing.</para>
/// <para>When to use: By <see cref="StrategicTurn.Resolve"/>, before the turn is resolved.</para>
/// <para>Expected outcome: One order set for each owner in resolution order, and the state with the standing orders' progress. A strike beats a drop, and a drop beats a ferry, for the same unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderMerge
{
    /// <summary>Merges the orders of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Rows of units that the seat does not own are dropped. A generated strike goes away when the unit has an explicit ferry or drop.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The state after the standing orders were followed, and the sets in resolution order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match, resolving.</param>
    /// <param name="explicitOrders">The explicit orders of each seat. A seat that sent none has no entry.</param>
    public static (MatchState State, List<(Owner Owner, OrderSet Orders)> Orders) Merge(GameMap map, MatchState state, IReadOnlyDictionary<SeatId, OrderSet> explicitOrders) =>
        Merge(map, state, explicitOrders, ImmutableHashSet<SeatId>.Empty);

    /// <summary>Merges the orders of one turn when some seats send their complete orders.</summary>
    /// <remarks>
    /// <para>Purpose: The orders of a seat that a model leads already hold what its standing orders give, and its standing orders were followed when they were gathered. So they are neither followed nor merged again, and their rows keep their order, because the dice are rolled in that order. Every other owner takes the path of the overload without complete seats.</para>
    /// <para>When to use: By <see cref="StrategicTurn.Resolve(MatchState, GameMap, IReadOnlyDictionary{SeatId, OrderSet}, IRandomSources, IReadOnlySet{SeatId})"/>.</para>
    /// <para>Expected outcome: The sets in resolution order. A complete seat with no entry has an empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match, resolving.</param>
    /// <param name="explicitOrders">The explicit orders of each seat, complete for the seats in <paramref name="completeSeats"/>.</param>
    /// <param name="completeSeats">The seats whose orders are complete.</param>
    public static (MatchState State, List<(Owner Owner, OrderSet Orders)> Orders) Merge(GameMap map, MatchState state, IReadOnlyDictionary<SeatId, OrderSet> explicitOrders, IReadOnlySet<SeatId> completeSeats)
    {
        GameLog.Debug("Merging the orders of {0} seats", explicitOrders.Count);
        MatchState current = state;
        List<(Owner Owner, OrderSet Orders)> sets = [];
        foreach (Owner owner in state.Seats.Where(seat => seat.IsActive).Select(seat => Owner.Of(seat.Id)).Append(Owner.Neutral))
        {
            if (owner.Seat is { } complete && completeSeats.Contains(complete))
            {
                sets.Add((owner, explicitOrders.TryGetValue(complete, out OrderSet? whole) ? whole.Normalized() : OrderSet.Empty));
                continue;
            }

            // The reference builds Neutral's orders only while Neutral has a unit, so a stale row of a unit that left Neutral stays.
            GeneratedOrders generated = owner == Owner.Neutral && !current.Units.Any(unit => unit.Owner == Owner.Neutral)
                ? new GeneratedOrders(current, OrderSet.Empty)
                : StandingOrderActions.Generate(map, current, owner);
            current = generated.State;
            OrderSet explicitSet = owner.Seat is { } seat && explicitOrders.TryGetValue(seat, out OrderSet? sent) ? sent.Normalized() : OrderSet.Empty;
            HashSet<UnitId> owned = [.. current.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Id)];
            ImmutableArray<FerryOrder> ferries = Ordered(explicitSet.Ferries, row => row.Unit, owned);
            ImmutableArray<AirDropOrder> drops = Ordered(explicitSet.AirDrops, row => row.Unit, owned);
            HashSet<UnitId> carried = [.. ferries.Select(row => row.Unit), .. drops.Select(row => row.Unit)];
            sets.Add((owner, new OrderSet
            {
                Boardings = [.. explicitSet.Boardings.Where(row => owned.Contains(row.Unit) && owned.Contains(row.Carrier)).Reverse().DistinctBy(row => row.Unit).Reverse()],
                Moves = Replace([.. generated.Orders.Moves], explicitSet.Moves, row => row.Unit, owned),
                RangedAttacks = Replace([.. generated.Orders.RangedAttacks], explicitSet.RangedAttacks, row => row.Unit, owned),
                AirStrikes = Replace([.. generated.Orders.AirStrikes.Where(strike => !carried.Contains(strike.Unit))], explicitSet.AirStrikes, row => row.Unit, owned),
                Ferries = ferries,
                AirDrops = drops,
                MissileLaunches = Ordered(explicitSet.MissileLaunches, row => row.Unit, owned),
            }));
        }

        return (current, Precedence(sets));
    }

    /// <summary>Lets an explicit row replace the generated row of its unit.</summary>
    /// <remarks>
    /// <para>Purpose: A replaced row keeps its place. The other explicit rows follow in text order of their units, and the last row of a unit wins.</para>
    /// <para>When to use: For the rows that standing orders also give.</para>
    /// <para>Expected outcome: The merged rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of row.</typeparam>
    /// <param name="generated">The generated rows.</param>
    /// <param name="sent">The explicit rows.</param>
    /// <param name="unitOf">Gives the unit of a row.</param>
    /// <param name="owned">The units of the owner.</param>
    private static ImmutableArray<T> Replace<T>(List<T> generated, ImmutableArray<T> sent, Func<T, UnitId> unitOf, HashSet<UnitId> owned)
    {
        ImmutableArray<T> explicitRows = Ordered(sent, unitOf, owned);
        Dictionary<UnitId, T> byUnit = explicitRows.ToDictionary(unitOf);
        HashSet<UnitId> placed = [];
        List<T> merged = [];
        foreach (T row in generated)
        {
            UnitId unit = unitOf(row);
            merged.Add(byUnit.TryGetValue(unit, out T? replacement) ? replacement : row);
            placed.Add(unit);
        }

        merged.AddRange(explicitRows.Where(row => !placed.Contains(unitOf(row))));
        return [.. merged];
    }

    /// <summary>Keeps the rows of the owner's units, one for each unit, in text order of the units.</summary>
    /// <remarks>
    /// <para>Purpose: The order of a client's list must not change the dice.</para>
    /// <para>When to use: For explicit rows.</para>
    /// <para>Expected outcome: The last row of each owned unit, sorted by the unit's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of row.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <param name="unitOf">Gives the unit of a row.</param>
    /// <param name="owned">The units of the owner.</param>
    private static ImmutableArray<T> Ordered<T>(ImmutableArray<T> rows, Func<T, UnitId> unitOf, HashSet<UnitId> owned) =>
        [.. rows.Where(row => owned.Contains(unitOf(row))).GroupBy(unitOf).Select(group => group.Last()).OrderBy(row => unitOf(row).ToString(), StringComparer.Ordinal)];

    /// <summary>Applies the precedence of a strike over a drop, and of a drop over a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: A unit does one of these a turn. The reference keeps the strongest silently.</para>
    /// <para>When to use: After every owner's set is built.</para>
    /// <para>Expected outcome: Sets without a drop for a striking unit and without a ferry for a striking or dropping unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sets">The sets in resolution order.</param>
    private static List<(Owner Owner, OrderSet Orders)> Precedence(List<(Owner Owner, OrderSet Orders)> sets)
    {
        HashSet<UnitId> strikes = [.. sets.SelectMany(row => row.Orders.AirStrikes.Select(strike => strike.Unit))];
        List<(Owner Owner, OrderSet Orders)> withoutDrops = [.. sets.Select(row => (row.Owner, row.Orders with { AirDrops = [.. row.Orders.AirDrops.Where(drop => !strikes.Contains(drop.Unit))] }))];
        HashSet<UnitId> busy = [.. strikes, .. withoutDrops.SelectMany(row => row.Orders.AirDrops.Select(drop => drop.Unit))];
        return [.. withoutDrops.Select(row => (row.Owner, row.Orders with { Ferries = [.. row.Orders.Ferries.Where(ferry => !busy.Contains(ferry.Unit))] }))];
    }
}
