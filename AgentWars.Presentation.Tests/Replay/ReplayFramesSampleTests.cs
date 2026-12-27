using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the frames of a small recording made by the test builder.</summary>
/// <remarks>
/// <para>Purpose: Checks the rules of a frame that the two real matches cannot show: a battle turn with two snapshots, a human seat, and the colors of the seats.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayFramesSampleTests
{
    /// <summary>The map of the small recording.</summary>
    private static readonly Lazy<GameMap> Map = new(() => GameMapLoader.Load(PackFolder.Root(), "western_europe"));

    /// <summary>Counts the units of a board.</summary>
    /// <remarks>
    /// <para>Purpose: A board is compared by how many units it holds.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="start">Whether to count the start board and not the board of the turn.</param>
    private static int UnitCount(ReplayFrame frame, bool start) => (start ? frame.StartBoard! : frame.Board).Piles.Sum(pile => pile.Units.Length);

    /// <summary>After a battle turn the animation starts without the units that the battle removed.</summary>
    /// <remarks>
    /// <para>Purpose: Turn 1 has two snapshots, and the second lacks one unit that the battle removed. Nothing animates the battle, so the animation into turn 2 starts from the second snapshot.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Turn 1 shows five units, and the animation into turn 2 starts with four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleTurnStartsTheNextAnimationWithoutItsLosses()
    {
        using var folder = new TemporaryFolder();
        Dictionary<string, object?> first = SnapshotFactory.Create(Map.Value, 1);
        Dictionary<string, object?> newest = SnapshotFactory.Create(Map.Value, 1);
        ((List<object>)newest["units"]!).RemoveAt(0);
        Dictionary<string, object?> second = SnapshotFactory.Create(Map.Value, 2);
        ((List<object>)second["units"]!).RemoveAt(1);
        string path = new RecordingBuilder().AddSnapshot(1, first).AddSnapshot(1, newest).AddSnapshot(2, second)
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object>() }).Write(folder.Path);
        var frames = new ReplayFrames(MatchRecording.Open(path, CancellationToken.None), Map.Value);

        Assert.Equal(5, UnitCount(frames.Read(0), false));
        Assert.Equal(4, UnitCount(frames.Read(1), true));
    }

    /// <summary>An AI side and Neutral are mirrored, a human is not, and each seat has the color of its number.</summary>
    /// <remarks>
    /// <para>Purpose: The board reads the seat kinds from the view, and the seat order is the port's seat number.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The human seat is not mirrored, the two AI seats and Neutral are, and the seats are numbered 1 to 3 with distinct colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeatsAreMirroredByKindAndColoredByNumber()
    {
        using var folder = new TemporaryFolder();
        string path = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map.Value, 1)).Write(folder.Path);
        ReplayFrame frame = new ReplayFrames(MatchRecording.Open(path, CancellationToken.None), Map.Value).Read(0);

        Assert.False(frame.Board.IsMirrored(Owner.Of(new SeatId(1))));
        Assert.True(frame.Board.IsMirrored(Owner.Of(new SeatId(2))));
        Assert.True(frame.Board.IsMirrored(Owner.Of(new SeatId(3))));
        Assert.True(frame.Board.IsMirrored(Owner.Neutral));
        Assert.Equal([1, 2, 3], frame.View.Seats.Select(seat => seat.Id.Number));
        Assert.Equal(3, frame.View.Seats.Select(seat => SeatPalettes.Of(seat.Id).Map).Distinct().Count());
    }

    /// <summary>The result and the top bar of a finished recording name the last turn played, and the replay counts its positions as before.</summary>
    /// <remarks>
    /// <para>Purpose: Electron stores the turn number the way the host does: moved on after the last resolution. So a recorded match that ran 4 turns ends on position 5, and its result and top bar read "Turn 4", while the replay panel keeps counting the 5 positions of the file.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The date line and the top bar's turn say 4, and the panel reads "Turn 5 of 5" on the last position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedRecordingNamesTheLastTurnItPlayed()
    {
        using var folder = new TemporaryFolder();
        var builder = new RecordingBuilder();
        for (int turn = 1; turn <= 5; turn++)
        {
            Dictionary<string, object?> snapshot = SnapshotFactory.Create(Map.Value, turn);
            if (turn == 5)
            {
                snapshot["gameOver"] = true;
                snapshot["winner"] = "opponent";
                snapshot["gameEndReason"] = "turn_limit";
            }

            builder.AddSnapshot(turn, snapshot);
        }

        ReplayFrames frames = new(MatchRecording.Open(builder.Write(folder.Path), CancellationToken.None), Map.Value);
        ReplayFrame last = frames.Read(4);

        MatchResultText result = MatchResults.Build(Map.Value, last.View, null, []);
        TopBarModel bar = TopBarModel.Create(Map.Value, last.View, [], null, null);

        Assert.Equal(5, last.View.TurnNumber);
        Assert.StartsWith("Turn 4 · ", result.DateLine, StringComparison.Ordinal);
        Assert.StartsWith("Turn 4 · ", bar.Turn, StringComparison.Ordinal);
        Assert.Equal("Replay · Turn 5 of 5", ReplayPanelModel.Of(new ReplayPosition(5, 4, false, false), [1, 2, 3, 4, 5], false).Label);
    }
}
