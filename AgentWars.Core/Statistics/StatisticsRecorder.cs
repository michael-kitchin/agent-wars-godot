using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Statistics;

/// <summary>Records every side's numbers at the match start and after each resolved turn.</summary>
/// <remarks>
/// <para>Purpose: A pure function of the history and the states. It draws no random number and changes nothing in the game. Units lost and hexes taken compare the new state with the state of the last record, as the reference does, so a mercenary dismissed during planning counts as a loss.</para>
/// <para>When to use: <see cref="Opened"/> when a match starts, <see cref="Resolved"/> after a turn resolves.</para>
/// <para>Expected outcome: The same step recorded twice leaves the history as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StatisticsRecorder
{
    /// <summary>Records the opening turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the charts their first column.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: A record for each seat with the state's turn, no cost, null losses and no hexes taken.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="history">The history so far.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state at the start.</param>
    /// <returns>The new history.</returns>
    public static StatisticsHistory Opened(StatisticsHistory history, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Recording the opening statistics of turn {0}", state.TurnNumber);
        return SideStatisticsReader.Read(map, state, state.TurnNumber, static _ => 0).Aggregate(history, (result, entry) => result.Put(entry));
    }

    /// <summary>Records a turn that resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Records each side's numbers after the resolution, with its losses and captures when the earlier state is known.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: With no previous state, the losses stay null and no captures are recorded. Neutral never loses or takes.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="history">The history so far.</param>
    /// <param name="map">The map.</param>
    /// <param name="step">The states and the cost reader.</param>
    /// <returns>The new history.</returns>
    public static StatisticsHistory Resolved(StatisticsHistory history, GameMap map, StatisticsStep step)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(step);
        IReadOnlyList<SideStatistics> sides = SideStatisticsReader.Read(map, step.After, step.Turn, step.CostOf);
        Dictionary<SeatId, int>? lost = step.Previous is { } previous ? Lost(previous, step.After, step.SpentMissiles) : null;
        StatisticsHistory result = sides.Aggregate(history, (current, entry) => current.Put(lost is null ? entry : entry with { UnitsLost = lost.GetValueOrDefault(entry.Seat) }));
        if (step.Previous is { } earlier)
        {
            result = Taken(earlier, step.After, step.Turn).Aggregate(result, (current, entry) => current.Put(entry));
        }

        GameLog.Debug("Recorded the statistics of turn {0} for {1} sides", step.Turn, sides.Count);
        return result;
    }

    /// <summary>Counts the units each seat had and no longer has.</summary>
    /// <remarks>
    /// <para>Purpose: Ports unitsLostBySeat. A unit that changed owner counts for its old owner, and a spent missile counts for no one.</para>
    /// <para>When to use: By <see cref="Resolved"/>.</para>
    /// <para>Expected outcome: A count for every seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Dictionary<SeatId, int> Lost(MatchState previous, MatchState after, IReadOnlySet<UnitId> spent)
    {
        Dictionary<SeatId, int> lost = after.Seats.ToDictionary(seat => seat.Id, _ => 0);
        Dictionary<UnitId, Owner> now = after.Units.ToDictionary(unit => unit.Id, unit => unit.Owner);
        foreach (MatchUnit unit in previous.Units)
        {
            bool present = now.TryGetValue(unit.Id, out Owner owner);
            if ((present && owner == unit.Owner) || (!present && spent.Contains(unit.Id)))
            {
                continue;
            }

            if (unit.Owner.Seat is { } seat && lost.TryGetValue(seat, out int count))
            {
                lost[seat] = count + 1;
            }
        }

        return lost;
    }

    /// <summary>Lists the hexes that one seat took from another.</summary>
    /// <remarks>
    /// <para>Purpose: Ports hexesTakenBetween. A hex that fell to no one, or came from or went to Neutral, is not a capture.</para>
    /// <para>When to use: By <see cref="Resolved"/>.</para>
    /// <para>Expected outcome: One record for each ordered pair of different seats with a count above 0, in taker then loser order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<HexesTaken> Taken(MatchState previous, MatchState after, int turn)
    {
        HashSet<SeatId> seats = [.. after.Seats.Select(seat => seat.Id)];
        SortedDictionary<(int, int), int> counts = [];
        foreach ((var cell, Owner loser) in previous.Control)
        {
            if (loser.Seat is not { } from || !after.Control.TryGetValue(cell, out Owner taker) || taker.Seat is not { } by || by == from || !seats.Contains(by) || !seats.Contains(from))
            {
                continue;
            }

            (int, int) key = (by.Number, from.Number);
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }

        return counts.Select(pair => new HexesTaken(turn, new SeatId(pair.Key.Item1), new SeatId(pair.Key.Item2), pair.Value));
    }
}
