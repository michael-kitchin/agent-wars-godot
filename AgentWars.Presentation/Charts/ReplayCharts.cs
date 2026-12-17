using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Views;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>The charts of an Electron recording, cut at the replay's turn.</summary>
/// <remarks>
/// <para>Purpose: Joins the facts that a recording holds with the seats of the turn on screen, and cuts the result at that turn, so the charts follow the replay's slider. Every side is shown, as a recording of a finished match has nothing hidden.</para>
/// <para>When to use: One for each opened recording, asked for a snapshot each time the charts open or the replay moves.</para>
/// <para>Expected outcome: The statistics, stances, postures and agreements of the turns up to the replay's turn. A recording with no chart rows gives an empty snapshot, which the dialog words as "No turns have been recorded yet."</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayCharts
{
    /// <summary>The recording's side statistics, applied once as a client record.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every snapshot reuse the same record instead of applying the history again.</para>
    /// <para>When to use: By <see cref="Snapshot"/>.</para>
    /// <para>Expected outcome: Every recorded statistic, uncut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StatisticsRecord _statistics;

    /// <summary>The recording's stances, postures and agreements, applied once as a client record.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every snapshot reuse the same record instead of applying the history again.</para>
    /// <para>When to use: By <see cref="Snapshot"/>.</para>
    /// <para>Expected outcome: Every recorded relation fact, uncut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly RelationsRecord _relations;

    /// <summary>The turns whose recorded events hold no valid list of postures.</summary>
    /// <remarks>
    /// <para>Purpose: Those turns read "not recorded" in the posture strip.</para>
    /// <para>When to use: Passed to the snapshot builder.</para>
    /// <para>Expected outcome: The statistic turns, as the recording's charts give them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableHashSet<int> _withoutPostures;

    /// <summary>The last turn of the recording.</summary>
    /// <remarks>
    /// <para>Purpose: The snapshot builder needs the match's last turn, and a recording has no live one.</para>
    /// <para>When to use: Passed to the snapshot builder before the cut at the replay's turn.</para>
    /// <para>Expected outcome: The recording's last turn, or 1 for a recording with no turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _lastTurn;

    /// <summary>Builds the charts of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the recording's histories once, as a client applies a host's parts.</para>
    /// <para>When to use: When the recording opens on the replay screen.</para>
    /// <para>Expected outcome: Ready to cut.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null recording.</para>
    /// </remarks>
    /// <param name="recording">The recording.</param>
    public ReplayCharts(MatchRecording recording)
    {
        ArgumentNullException.ThrowIfNull(recording);
        RecordingCharts charts = recording.Charts;
        _statistics = StatisticsRecord.Empty.Apply(true, charts.Statistics);
        _relations = RelationsRecord.Empty.Apply(true, charts.Relations);
        _withoutPostures = charts.TurnsWithoutPostures;
        _lastTurn = recording.Turns.IsDefaultOrEmpty ? 1 : recording.Turns[^1];
    }

    /// <summary>Builds the snapshot of one replay turn.</summary>
    /// <remarks>
    /// <para>Purpose: The seats of the turn on screen, with the statistics and relations cut at that turn.</para>
    /// <para>When to use: When the charts open and each time the replay shows another turn.</para>
    /// <para>Expected outcome: No turn after <paramref name="turn"/>, and a knockout after it is not yet shown.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The recording's map.</param>
    /// <param name="view">The view of the turn on screen.</param>
    /// <param name="turn">The replay's turn.</param>
    /// <returns>The snapshot.</returns>
    public ChartsSnapshot Snapshot(GameMap map, MatchView view, int turn)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<ChartSeat> seats = [.. view.Seats.Select(seat => ChartSeat.From(map, seat))];
        return ChartsTurnCap.Cap(ChartsSnapshotBuilder.Build(seats, _statistics, _relations, _lastTurn, _withoutPostures), turn);
    }
}
