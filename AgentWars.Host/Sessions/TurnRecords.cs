using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Host.Sessions;

/// <summary>What the host needs to record one resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Keeps the call to <see cref="TurnRecords.Resolved"/> short.</para>
/// <para>When to use: By <see cref="HostedMatch"/> after a turn resolves.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Before">The state before the turn resolved.</param>
/// <param name="After">The state after it.</param>
/// <param name="Playback">The turn's playback, which lists the missile launches, or null.</param>
/// <param name="SpentMissiles">The missiles that were launched in the turn.</param>
internal sealed record TurnRecordStep(MatchState Before, MatchState After, TurnPlayback? Playback, ImmutableArray<UnitId> SpentMissiles);

/// <summary>Records the relations and the side statistics of a hosted match.</summary>
/// <remarks>
/// <para>Purpose: Keeps the recording out of <see cref="HostedMatch"/>. It remembers the state of its last statistics record, as the reference remembers each turn's ownership, so units lost and hexes taken compare with it and not with the start of the resolution. A mercenary that a plan dismisses during planning is then a loss.</para>
/// <para>When to use: One for each hosted match.</para>
/// <para>Expected outcome: The records go into the states it returns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnRecords
{
    /// <summary>The state of the last statistics record.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison for the next record.</para>
    /// <para>When to use: By <see cref="Resolved"/>.</para>
    /// <para>Expected outcome: Null until this instance records, so a match made from a state that already has statistics has null losses at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState? _last;

    /// <summary>Reads what a seat's model has cost so far.</summary>
    /// <remarks>
    /// <para>Purpose: The statistics record each seat's cost. Only the client's own match has a board of commanders, so the console records 0.</para>
    /// <para>When to use: Set once, by the session.</para>
    /// <para>Expected outcome: 0 for every seat until set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SeatId, double> CostOf { get; set; } = static _ => 0;

    /// <summary>Records the opening of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the charts their first column of statistics and the AI sides their opening postures.</para>
    /// <para>When to use: When a hosted match is made.</para>
    /// <para>Expected outcome: The state with its records. A state that already has statistics was read back, so it is left alone and nothing is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The opening state.</param>
    /// <returns>The state to play from.</returns>
    public MatchState Opened(GameMap map, MatchState state)
    {
        if (state.Statistics.Count > 0)
        {
            return state;
        }

        _last = state with { Relations = RelationsRecorder.Opened(state.Relations, state), Statistics = StatisticsRecorder.Opened(state.Statistics, map, state) };
        return _last;
    }

    /// <summary>Records a turn that resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Records the relations of the turn and the statistics of the next turn's frame.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The state after the turn with both records, which is remembered for the next comparison.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="step">The states, the playback and the spent missiles.</param>
    /// <returns>The state to play from.</returns>
    public MatchState Resolved(GameMap map, TurnRecordStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        HashSet<UnitId> spent = [.. step.SpentMissiles.IsDefault ? [] : step.SpentMissiles];
        _last = step.After with
        {
            Relations = RelationsRecorder.Resolved(step.After.Relations, step.Before, step.After, step.Playback),
            Statistics = StatisticsRecorder.Resolved(step.After.Statistics, map, new StatisticsStep(_last, step.Before.TurnNumber + 1, step.After, spent, CostOf)),
        };
        return _last;
    }
}
