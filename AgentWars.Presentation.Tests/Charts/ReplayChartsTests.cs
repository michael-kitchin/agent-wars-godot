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
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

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
