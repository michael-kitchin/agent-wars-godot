using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests that a recording's charts follow the replay's turn.</summary>
/// <remarks>
/// <para>Purpose: The charts over a replay show the turns up to the replay's turn and no later one, and a recording with no chart rows gives an empty snapshot.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayChartsTests
{
    /// <summary>The Western Europe map that the sample recordings are drawn on.</summary>
    /// <remarks>
    /// <para>Purpose: The recording's snapshots and the charts' seats need a real map.</para>
    /// <para>When to use: By <see cref="Recorded"/> and the cases.</para>
    /// <para>Expected outcome: The loaded map, read once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>Makes the payload of one side in a statistics event, in the reference's field names.</summary>
    /// <remarks>
    /// <para>Purpose: Only the hexes vary, so a case can tell the turns apart.</para>
    /// <para>When to use: By <see cref="Recorded"/>.</para>
    /// <para>Expected outcome: An anonymous object that packs to the reference's JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The recorded seat id.</param>
    /// <param name="hexes">The hexes the side holds.</param>
    private static object Side(string seat, int hexes) => new
    {
        seatId = seat,
        @out = false,
        builtUnits = new { infantry = 1, armor = 0, naval = 0, air = 0, missile = 0 },
        mercenaryUnits = new { infantry = 0, armor = 0, naval = 0, air = 0 },
        hexes,
        productionPerTurn = 1,
        storedPoints = 0,
        treasury = 0,
        upkeepPerTurn = 0,
        unitsLost = 0,
        costUsd = 0.0,
    };

    /// <summary>Makes a recording with a snapshot for each turn, and a statistics event for each when asked.</summary>
    /// <remarks>
    /// <para>Purpose: The human's hexes equal the turn, so the cut at a replay turn is visible in the numbers.</para>
    /// <para>When to use: By the cases below, before the recording is written and opened.</para>
    /// <para>Expected outcome: The builder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The number of turns.</param>
    /// <param name="withStatistics">Whether each turn has a statistics event.</param>
    private static RecordingBuilder Recorded(int turns, bool withStatistics)
    {
        var builder = new RecordingBuilder();
        for (int turn = 1; turn <= turns; turn++)
        {
            builder.AddSnapshot(turn, SnapshotFactory.Create(Map, turn));
            if (withStatistics)
            {
                builder.AddRow("side_statistics", "strategic", turn, "public", RecordingBuilder.Pack(new { turnNumber = turn, sides = new[] { Side("human", turn) }, relationships = Array.Empty<object>(), hexesTaken = (object?)null }));
            }
        }

        return builder;
    }

    /// <summary>The snapshot is cut at the replay's turn and follows the slider.</summary>
    /// <remarks>
    /// <para>Purpose: The charts never show a turn the replay has not reached.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Turns up to the asked turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSnapshotFollowsTheReplaysTurn()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(Recorded(4, true).Write(folder.Path, "recording"), CancellationToken.None);
        var charts = new ReplayCharts(recording);
        AgentWars.Core.Views.MatchView view = recording.ReadTurn(0, Map).View;

        Assert.Equal([1, 2], charts.Snapshot(Map, view, 2).Turns.Select(turn => turn.TurnNumber));
        Assert.Equal([1, 2, 3, 4], charts.Snapshot(Map, view, 4).Turns.Select(turn => turn.TurnNumber));
        Assert.Equal(3, view.Seats.Length);
    }

    /// <summary>A recording with no chart rows gives an empty snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog then says that no turns are recorded.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordingWithNoChartRowsGivesAnEmptySnapshot()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(Recorded(2, false).Write(folder.Path, "recording"), CancellationToken.None);

        Assert.True(new ReplayCharts(recording).Snapshot(Map, recording.ReadTurn(0, Map).View, 2).IsEmpty);
    }
}
