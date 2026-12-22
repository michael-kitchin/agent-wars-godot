using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Relations;

namespace AgentWars.Godot.Play;

/// <summary>The data that the charts dialog draws, kept for a played match.</summary>
/// <remarks>
/// <para>Purpose: Holds what the host has sent for the charts (statistics and relations) and the seats, viewer and turn of the latest view shown, so that <see cref="PlayedMatch"/> only passes updates on.</para>
/// <para>When to use: One for a played match.</para>
/// <para>Expected outcome: An empty snapshot until the first statistics arrive.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchCharts
{
    private StatisticsRecord _statistics = StatisticsRecord.Empty;

    private ImmutableArray<ChartSeat> _seats = [];

    private SeatId? _viewer;

    private int _shownTurn = 1;

    /// <summary>The agreements, stances and postures of the AI commanders that the host has sent.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the charts find the data in the client.</para>
    /// <para>When to use: When a chart is built.</para>
    /// <para>Expected outcome: The records so far, empty until the host sends the first part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationsRecord Relations { get; private set; } = RelationsRecord.Empty;

    /// <summary>The seat that looks at the latest view shown, or null for an observer.</summary>
    /// <remarks>
    /// <para>Purpose: The charts dialog marks the viewer's own line.</para>
    /// <para>When to use: When the dialog asks.</para>
    /// <para>Expected outcome: The viewer of the latest view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Viewer => _viewer;

    /// <summary>Takes a statistics or relations update.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the update to the record that it belongs to.</para>
    /// <para>When to use: When the host's update arrives.</para>
    /// <para>Expected outcome: True when the update was one of these, so the charts need to be marked as changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Take(ClientUpdate update)
    {
        switch (update)
        {
            case RelationsArrived relations:
                Relations = Relations.Apply(relations.IsRestart, relations.Records);
                return true;
            case StatisticsArrived statistics:
                _statistics = _statistics.Apply(statistics.IsRestart, statistics.Records);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Notes the view that is shown now.</summary>
    /// <remarks>
    /// <para>Purpose: The snapshot names the seats and marks the turn of the view on screen.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: The seats, viewer and turn are those of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view shown.</param>
    /// <param name="viewer">The player's seat, or null for an observer.</param>
    public void OnView(GameMap map, MatchView view, SeatId? viewer)
    {
        _seats = [.. view.Seats.Select(seat => ChartSeat.From(map, seat))];
        _shownTurn = view.TurnNumber;
        _viewer = viewer;
    }

    /// <summary>Gets the turn of the latest view.</summary>
    /// <remarks>
    /// <para>Purpose: The Save dialog names its suggestion after the turn that is shown.</para>
    /// <para>When to use: When a file name is suggested.</para>
    /// <para>Expected outcome: The turn of the latest view, 1 before the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ShownTurn => _shownTurn;

    /// <summary>Builds the snapshot that the charts dialog shows.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the statistics, the relations and the seats of the latest view.</para>
    /// <para>When to use: When the dialog opens or refreshes.</para>
    /// <para>Expected outcome: An empty snapshot until the first statistics arrive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartsSnapshot Now()
    {
        ChartsSnapshot snapshot = ChartsSnapshotBuilder.Build(_seats, _statistics, Relations, _shownTurn);
        return ReplayTurn?.Invoke() is { } turn ? ChartsTurnCap.Cap(snapshot, turn) : snapshot;
    }

    /// <summary>Gets or sets what gives the turn that replay shows, or null while it shows none.</summary>
    /// <remarks>
    /// <para>Purpose: While replay is on, the charts show the match as it stood on that turn, as they do over a recording.</para>
    /// <para>When to use: Set once by the match screen.</para>
    /// <para>Expected outcome: <see cref="Now"/> leaves out every turn, agreement, decision and attack after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<int?>? ReplayTurn { get; set; }
}
