using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Timelines;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests how a recording's battles are read and put among its turns.</summary>
/// <remarks>
/// <para>Purpose: A recording must play in the order that was on screen.</para>
/// <para>When to use: Run it after a change to how battles are read.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedBattleTests
{
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    private static readonly HexCell First = Map.Homes[0].Hexes[0];

    private static readonly HexCell Second = Map.Homes[1].Hexes[0];

    private static MatchRecording BothKinds(TemporaryFolder folder, out BattleFactory ready, out BattleFactory marker)
    {
        var sample = new BattleSample(Map);
        (ready, marker) = (sample.Ready, sample.Marker);
        return Open(folder, sample.Build());
    }

    private static MatchRecording Open(TemporaryFolder folder, RecordingBuilder builder) =>
        MatchRecording.Open(builder.Write(folder.Path, Guid.NewGuid().ToString("N")), CancellationToken.None).WithBattles(Map, TestContext.Current.CancellationToken);

    private static TimelineStep Turn(int turn) => new(turn, null, 0);

    /// <summary>A battle picked after Ready comes before its turn, one from a marker after it, and a fought-out battle's last frame is no beat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order of the steps.</para>
    /// <para>When to use: Run it after a change to the order.</para>
    /// <para>Expected outcome: Seven steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattlesStandWhereTheyWereOnScreen()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = BothKinds(folder, out BattleFactory ready, out BattleFactory marker);

        Assert.Equal(
            [Turn(1), new(2, ready.Id, 1), new(2, ready.Id, 2), Turn(2), new(2, marker.Id, 1), new(2, marker.Id, 2), Turn(3)],
            recording.Steps);
    }

    /// <summary>A turn's step shows the map before the battle that follows it, and the turn before plays once, on the way into the first step of its turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves what the steps show.</para>
    /// <para>When to use: Run it after a change to how a step is read.</para>
    /// <para>Expected outcome: The turn step shows the snapshot between the battles, and the fought-out battle's end comes with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachStepShowsItsOwnMapAndBattle()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = BothKinds(folder, out BattleFactory ready, out BattleFactory marker);

        RecordingStep opening = recording.ReadStep(new TimelineStep(2, ready.Id, 1), Map);
        RecordingStep turn = recording.ReadStep(Turn(2), Map);
        RecordingStep second = recording.ReadStep(new TimelineStep(2, marker.Id, 2), Map);
        RecordingStep after = recording.ReadStep(Turn(3), Map);

        Assert.True(opening.PlaysTurn);
        Assert.NotNull(opening.Turn.Playback);
        Assert.NotNull(opening.Battle);
        Assert.Null(opening.Battle.ViewBefore);
        Assert.False(turn.PlaysTurn);
        Assert.Equal(6, turn.Turn.View.OtherUnits.Length);
        Assert.NotNull(turn.BattleEnd);
        Assert.Single(turn.BattleEnd.View.Units);
        Assert.Null(turn.Battle);
        Assert.NotNull(second.Battle?.Playback);
        Assert.Single(second.Battle.Playback.LeadMoves);
        Assert.Single(second.Battle.Playback.OpposingMoves);
        Assert.Equal(Second, second.Battle.Playback.Infrastructure.Single().Hex);
        Assert.All(second.Battle.View.Units, unit => Assert.Equal(0, unit.StepsLost));
        Assert.Null(after.BattleEnd);
        Assert.True(after.PlaysTurn);
    }

    /// <summary>Between two AI sides every move is the other side's in the file, and the owners tell them apart.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the split of the moves.</para>
    /// <para>When to use: Run it after a change to the playback conversion.</para>
    /// <para>Expected outcome: One move for each side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMovesOfTwoAiSidesAreSplitByOwner()
    {
        using var folder = new TemporaryFolder();
        var battle = new BattleFactory(Map, Second, 1, "tb-ai-1") { Lead = "opponent", Opposing = "opponent2" };
        var builder = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map, 1));
        battle.Result(battle.Frame(builder, 1, WithOwners(battle)), 1);
        battle.Frame(builder, 2, WithOwners(battle, 2));
        MatchRecording recording = Open(folder, builder);

        RecordingStep step = recording.ReadStep(new TimelineStep(1, battle.Id, 2), Map);

        Assert.Equal(Owner.Of(new SeatId(2)), step.Battle!.View.Lead);
        Assert.Equal("h1-i1-s1", step.Battle.Playback!.LeadMoves.Single().Unit.ToString());
        Assert.Equal("a1-i1-s1", step.Battle.Playback.OpposingMoves.Single().Unit.ToString());
    }

    private static Dictionary<string, object?> WithOwners(BattleFactory battle, int beat = 1) => battle.Snapshot(beat, session =>
    {
        var units = (List<object>)session["subUnits"]!;
        ((Dictionary<string, object?>)units[1])["player"] = battle.Opposing;
    });
}
