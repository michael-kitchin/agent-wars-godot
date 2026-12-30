using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>Changes the owner of units between a seat and Neutral.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's two ownership changes, used by desertion, dismissal, rehiring and knockouts.</para>
/// <para>When to use: Whenever a unit leaves a seat or joins one.</para>
/// <para>Expected outcome: A new state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitTransfer
{
    /// <summary>Turns units Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: A unit stops being a mercenary, loses its old standing order, and gets a defend order on its own hex, or a hold fire order if it is a missile. The order's created turn is the current turn, which for a knockout is the turn that just ended.</para>
    /// <para>When to use: For deserters, dismissed mercenaries and the units of a knocked-out seat.</para>
    /// <para>Expected outcome: The state with the units changed. An ID that is not in the match is skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="units">The units to turn Neutral.</param>
    public static MatchState ToNeutral(MatchState state, IEnumerable<UnitId> units)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(units);
        HashSet<UnitId> chosen = [.. units];
        GameLog.Debug("Turning {0} units Neutral", chosen.Count);
        MatchState current = state;
        ImmutableArray<MatchUnit>.Builder changed = ImmutableArray.CreateBuilder<MatchUnit>();
        foreach (MatchUnit unit in state.Units)
        {
            if (!chosen.Contains(unit.Id))
            {
                changed.Add(unit);
                continue;
            }

            changed.Add(unit with { Owner = Owner.Neutral, IsMercenary = false });
            if (unit.Owner.Seat is { } former && unit.Type != UnitType.Missile)
            {
                ServiceRecord record = ServiceLookup.Of(current, unit.Id);
                if (!record.FormerSeats.Contains(former))
                {
                    current = current with { ServiceRecords = current.ServiceRecords.SetItem(unit.Id, record with { FormerSeats = record.FormerSeats.Add(former) }) };
                }
            }
            StandingOrder order = unit.Type == UnitType.Missile
                ? NewUnitOrders.HoldFire(unit.Id, Owner.Neutral, unit.Cell, state.TurnNumber)
                : NewUnitOrders.Defend(unit.Id, Owner.Neutral, unit.Cell, state.TurnNumber);
            current = current with { StandingOrders = current.StandingOrders.SetItem(unit.Id, order) };
        }

        return current with { Units = changed.ToImmutable() };
    }

    /// <summary>Gives a Neutral unit to a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the unit's standing order and the seat's intel about it, gives it the seat's next display number of its type, and makes it a mercenary.</para>
    /// <para>When to use: When a rehire is filled.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the unit is missing, is not Neutral, cannot be hired, has a carrier or holds cargo.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="unit">The Neutral unit.</param>
    /// <param name="seat">The seat that takes it.</param>
    public static MatchState ToSeat(MatchState state, UnitId unit, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Giving {0} to {1}", unit, seat);
        MatchUnit found = state.Units.FirstOrDefault(candidate => candidate.Id == unit) ?? throw new InvalidOperationException("The unit is missing.");
        if (found.Owner != Owner.Neutral || found.Type == UnitType.Missile)
        {
            throw new InvalidOperationException("The unit is not a Neutral unit that can be hired.");
        }

        if (found.Carrier is not null || state.Units.Any(candidate => candidate.Carrier == unit))
        {
            throw new InvalidOperationException("A unit with a carrier or with cargo cannot be hired.");
        }

        MatchSeat taker = state.Seats.First(candidate => candidate.Id == seat);
        (int display, MatchSeat counted) = taker.NextDisplayOrder(found.Type);
        MatchUnit given = found with { Owner = Owner.Of(seat), IsMercenary = true, DisplayOrder = display };
        ServiceRecord record = ServiceLookup.Of(state, unit);
        MatchState next = state with
        {
            ServiceRecords = record.Hire == HireOrigin.Raised ? state.ServiceRecords : state.ServiceRecords.SetItem(unit, record with { Hire = HireOrigin.HiredFromNeutral }),
            StandingOrders = state.StandingOrders.Remove(unit),
            Units = [.. state.Units.Select(candidate => candidate.Id == unit ? given : candidate)],
        };
        return next.WithSeat(seat, _ => counted with { Intel = counted.Intel with { Units = counted.Intel.Units.Remove(unit) } });
    }
}
