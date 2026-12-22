using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Turns;
using AgentWars.Host.Recording;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>Writes the events of a resolved turn and of a resolved beat to the match recorder.</summary>
/// <remarks>
/// <para>Purpose: Keeps what the turn cycle records apart from what it decides, so the cycle stays small enough to hold the clocks.</para>
/// <para>When to use: By <see cref="TurnCycle"/> right after a turn or a beat resolved.</para>
/// <para>Expected outcome: The same events as before, keyed to the step that resolved.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnRecording
{
    /// <summary>Records a beat that was resolved: what each party ordered, the resolution with its dice and, when the beat ended the battle, the end.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the events of a beat under the beat's own step key. A refused beat records nothing.</para>
    /// <para>When to use: Right after <see cref="BattleRunner.ResolveBeat"/>.</para>
    /// <para>Expected outcome: One <c>tactical_orders_committed</c> for each party, one <c>tactical_resolution</c>, and one <c>battle_ended</c> when the beat ended the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorder">The recorder of the match.</param>
    /// <param name="key">The beat's step key, read before the beat was resolved.</param>
    /// <param name="plans">What each party committed, read before the beat was resolved.</param>
    /// <param name="step">The beat's result.</param>
    public static void Beat(MatchRecorder recorder, StepKey key, ImmutableArray<(SeatId Seat, BeatOrders Orders)> plans, BeatStep step)
    {
        if (step.Result is not { } result)
        {
            return;
        }

        foreach ((SeatId seat, BeatOrders orders) in plans)
        {
            recorder.Add(key, RecordTypes.TacticalOrdersCommitted, seat, orders);
        }

        recorder.Add(key, RecordTypes.TacticalResolution, null, step.Playback ?? throw new InvalidOperationException("A resolved beat has a playback."));
        if (step.End is { } end && key.Battle is { } battle)
        {
            recorder.Add(key, RecordTypes.BattleEnded, null, new BattleEndedFacts(battle, result.Battle.EndReason, end.Destroyed, ResolvedBeat.WinnerOf(result.Battle)));
            recorder.MarkEnded(battle);
        }
    }

    /// <summary>Records the resolved turn: what each seat ordered, the resolution with its dice and what each seat was shown.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the events of the turn at the head of the step that is about to be written, before any battle that the turn started.</para>
    /// <para>When to use: In the turn cycle's completion of a turn, before the commitments are replaced.</para>
    /// <para>Expected outcome: Events keyed to the turn that resolved. A match that its victory rule ended also gets <c>match_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorder">The recorder of the match.</param>
    /// <param name="match">The match whose last result is recorded.</param>
    /// <param name="resolvedTurn">The number of the turn that resolved.</param>
    /// <param name="committed">What each seat committed.</param>
    public static void Turn(MatchRecorder recorder, HostedMatch match, int resolvedTurn, IReadOnlyDictionary<SeatId, OrderSet> committed)
    {
        var step = new StepKey(resolvedTurn, null, 0);
        List<MatchRecord> events = [];
        foreach ((SeatId seat, OrderSet orders) in committed.OrderBy(pair => pair.Key.Number))
        {
            events.Add(new MatchRecord(step, RecordTypes.OrdersCommitted, seat, orders));
        }

        if (match.LastResult is { } result)
        {
            events.Add(new MatchRecord(step, RecordTypes.StrategicResolution, null, new StrategicResolutionFacts(result.FullPlayback, result.Reports, result.SpentMissiles)));
            foreach (SeatPlayback own in result.Playbacks)
            {
                events.Add(new MatchRecord(step, RecordTypes.SeatPlayback, own.Seat, new SeatPlaybackFacts(own.Playback, result.Reports.FirstOrDefault(report => report.Seat == own.Seat))));
            }
        }

        foreach (IGrouping<SeatId, AgentWars.Core.Recordings.SightBeam> lines in match.LastSights.GroupBy(beam => beam.Seat).OrderBy(group => group.Key.Number))
        {
            events.Add(new MatchRecord(step, RecordTypes.SightCues, lines.Key, new SightCuesFacts([.. lines])));
        }

        for (int index = events.Count - 1; index >= 0; index--)
        {
            recorder.Add(events[index].Step, events[index].Type, events[index].Seat, events[index].Payload, first: true);
        }

        if (match.IsEnded && match.State.Result is { } ended)
        {
            recorder.Add(StepKey.Of(match.State), RecordTypes.MatchEnded, null, new MatchEndedFacts(ended, [.. match.State.Seats.Select(seat => new EndedSeat(seat.Id, seat.Place, seat.Tally))]));
        }
    }
}
