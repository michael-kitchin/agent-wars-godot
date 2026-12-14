using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The orders that a seat's air operations give for the turn.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>operationTurnOrders</c> and <c>mergeOperationTurnOrders</c>. A carrier in transit flies to the landing, and drops its cargo once it is there.</para>
/// <para>When to use: When the complete orders of a seat that a model leads are gathered.</para>
/// <para>Expected outcome: The ferries and drops of the operations in transit, and the carriers that operations hold, which neither strike nor take other orders that turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationTurnOrders
{
    /// <summary>Gives the transit orders of a seat's air operations.</summary>
    /// <remarks>
    /// <para>Purpose: An operation in transit orders its first carrier to the landing hex, or to drop on the objective once the carrier is on the landing. It gives nothing when the cargo is not all aboard.</para>
    /// <para>When to use: By <see cref="Merge"/>.</para>
    /// <para>Expected outcome: The set of orders, in the order of the operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    public static OperationOrderSet For(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        List<FerryOrder> ferries = [];
        List<AirDropOrder> drops = [];
        HashSet<UnitId> carriers = [];
        foreach (Operation operation in (own?.Memory.Operations ?? []).Where(candidate => candidate.Method == OperationMethod.Air))
        {
            if (operation.Carriers.IsDefaultOrEmpty)
            {
                continue;
            }

            UnitId carrierId = operation.Carriers[0];
            carriers.Add(carrierId);
            MatchUnit? carrier = state.Units.FirstOrDefault(unit => unit.Id == carrierId);
            MatchUnit[] cargo = [.. operation.Units.Select(id => state.Units.FirstOrDefault(unit => unit.Id == id)).OfType<MatchUnit>()];
            if (operation.Phase != OperationPhase.Transit || carrier is null || cargo.Length == 0 || cargo.Any(unit => unit.Carrier != carrierId) || operation.Landing is not { } landing)
            {
                continue;
            }

            if (carrier.Cell == landing)
            {
                drops.Add(new AirDropOrder(carrierId, operation.Objective));
            }
            else
            {
                ferries.Add(new FerryOrder(carrierId, landing));
            }
        }

        return new OperationOrderSet([.. ferries], [.. drops], carriers);
    }

    /// <summary>Adds the transit orders to a seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: Drops the strikes, ferries and drops of every carrier that an air operation holds, then adds the operation's own.</para>
    /// <para>When to use: After the seat's orders are built, before they are cut to the units it owns.</para>
    /// <para>Expected outcome: The orders with the carriers' rows replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The seat's orders.</param>
    /// <param name="extra">The operations' orders.</param>
    public static OrderSet Merge(OrderSet orders, OperationOrderSet extra)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(extra);
        OrderSet own = orders.Normalized();
        return own with
        {
            AirStrikes = [.. own.AirStrikes.Where(row => !extra.Carriers.Contains(row.Unit))],
            Ferries = [.. own.Ferries.Where(row => !extra.Carriers.Contains(row.Unit)), .. extra.Ferries],
            AirDrops = [.. own.AirDrops.Where(row => !extra.Carriers.Contains(row.Unit)), .. extra.Drops],
        };
    }
}

/// <summary>The transit orders of air operations.</summary>
/// <remarks>
/// <para>Purpose: Carries the rows and the carriers that <see cref="OperationTurnOrders.For"/> found.</para>
/// <para>When to use: By <see cref="OperationTurnOrders.Merge"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ferries">The carriers that fly to a landing.</param>
/// <param name="Drops">The carriers that drop on the objective.</param>
/// <param name="Carriers">Every first carrier of an air operation, in transit or not.</param>
public sealed record OperationOrderSet(ImmutableArray<FerryOrder> Ferries, ImmutableArray<AirDropOrder> Drops, IReadOnlySet<UnitId> Carriers)
{
    /// <summary>An empty set.</summary>
    public static OperationOrderSet Empty { get; } = new([], [], ImmutableHashSet<UnitId>.Empty);
}
