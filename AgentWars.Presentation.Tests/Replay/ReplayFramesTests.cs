using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the frames that a recording turns into.</summary>
/// <remarks>
/// <para>Purpose: Checks, on both recorded matches rebuilt from the committed extract, that each animation starts from the turn before and ends on the turn it leads to, that no script throws, and that the lengths of the stages agree with the Electron game's.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayFramesTests
{
    /// <summary>The global map, which both matches were played on.</summary>
    private static readonly Lazy<GameMap> Global = new(() => GameMapLoader.Load(PackFolder.Root(), "global"));

    /// <summary>Opens a recording of the extract and reads each of its frames.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tests of one match.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The recording and its frames, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    private static (MatchRecording Recording, List<ReplayFrame> Frames) Frames(string name)
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write(name, folder.Path), CancellationToken.None);
        recording.CheckMap(Global.Value);
        var frames = new ReplayFrames(recording, Global.Value);
        return (recording, [.. Enumerable.Range(0, frames.Steps.Length).Select(frames.Read)]);
    }

    /// <summary>Lists the units of a board with their owners and hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A board is compared by what stands where.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: One entry for each unit, ordered by ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    private static string[] Described(IEnumerable<BoardUnit> units) => [.. units.Select(unit => $"{unit.Id}|{unit.Owner}|{unit.Cell}").Order(StringComparer.Ordinal)];

    /// <summary>Lists the units that a moment draws.</summary>
    /// <remarks>
    /// <para>Purpose: Resting units and movers together.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The units with their owners and hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moment">The moment.</param>
    private static string[] Described(PlaybackMoment moment) => Described(moment.Piles.SelectMany(pile => pile.Units).Concat(moment.Movers.Select(mover => mover.Unit)));

    /// <summary>An animation starts from the turn before and ends on the turn it leads to.</summary>
    /// <remarks>
    /// <para>Purpose: At time 0 the units are those of the board the animation starts from, which is the newest snapshot of the turn before, and at its end they are exactly the units of the board it leads to, with the same hexes and owners.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal units on every turn of both matches, and a script on every turn after the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void AnimationsStartAndEndOnTheBoards(string name)
    {
        (_, List<ReplayFrame> frames) = Frames(name);

        Assert.Null(frames[0].Script);
        Assert.Null(frames[0].StartBoard);
        List<string> problems = [];
        foreach (ReplayFrame frame in frames.Skip(1))
        {
            Assert.NotNull(frame.Script);
            if (!Described(frame.Script.At(0)).SequenceEqual(Described(frame.StartBoard!.Piles.SelectMany(pile => pile.Units))))
            {
                problems.Add($"turn {frame.TurnNumber}: start");
            }

            if (!Described(frame.Script.At(frame.Script.TotalMs)).SequenceEqual(Described(frame.Board.Piles.SelectMany(pile => pile.Units))))
            {
                problems.Add($"turn {frame.TurnNumber}: end");
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>No script throws at 50 points spread over its length.</summary>
    /// <remarks>
    /// <para>Purpose: A row that does not fit must be skipped and never throw.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every moment is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void NoScriptThrows(string name)
    {
        (_, List<ReplayFrame> frames) = Frames(name);

        foreach (PlaybackScript script in frames.Select(frame => frame.Script).OfType<PlaybackScript>())
        {
            for (int point = 0; point <= 50; point++)
            {
                Assert.NotNull(script.At(script.TotalMs * point / 50));
            }
        }
    }

    /// <summary>The stages of every animation agree with the ones the Electron game works out from the same lists.</summary>
    /// <remarks>
    /// <para>Purpose: A replay filmed beside Electron must run at its pace. The expected starts come from the extract's hex lists, as <c>resolutionPlaybackPlan.ts</c> and <c>getResolutionPlaybackPhase</c> do.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same start of every stage on every turn, with the two ranged stages worked out by the corrected rule. The turns where the reference would have played an empty ranged casualty stage for another fight are listed: turns 3, 4 and 6 of fog-off and 3, 4 and 5 of fog-on, and the combat stage never differs because a turn with melee always has ranged fire too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void StagesAgreeWithElectron(string name)
    {
        IReadOnlyList<AgentWars.Core.Tests.Support.GoldenCase> lines = ReplayExtract.Lines(name);
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write(name, folder.Path), CancellationToken.None);
        List<string> differences = [];
        List<string> extra = [];
        double compared = 0;
        for (int step = 1; step < recording.Turns.Length; step++)
        {
            RecordingTurn turn = recording.ReadTurn(step, Global.Value);
            JsonElement result = lines.Last(line => line.Text(0) == "resolution" && line.Number(1) == turn.TurnNumber - 1).Answer;
            double[] electron = ElectronStages.Of(result).Starts;
            (bool extraCombat, bool extraCasualty) = ElectronStages.ExtraStages(result);
            extra.AddRange(new[] { (extraCombat, "combat"), (extraCasualty, "casualty") }.Where(stage => stage.Item1).Select(stage => $"turn {turn.TurnNumber} {stage.Item2}"));
            var phase = new PlaybackPhase(turn.Playback!, new PlaybackExtras(turn.Sights, turn.LostHexes));
            double[] port =
            [
                0, phase.AirOutboundStart, phase.AirCombatStart, phase.AirCasualtyStart, phase.AirReturnStart, phase.RangedCombatStart,
                phase.RangedCasualtyStart, phase.MovementStart, phase.MeleeCombatStart, phase.MeleeCasualtyStart, phase.TotalMs,
            ];
            compared += electron[^1];
            for (int stage = 0; stage < port.Length; stage++)
            {
                if (port[stage] != electron[stage])
                {
                    differences.Add($"turn {turn.TurnNumber} {ElectronStages.Names[stage]}: port {port[stage]}, electron {electron[stage]}");
                }
            }
        }

        Assert.Empty(differences);
        Assert.Equal(name == "fog-off" ? ["turn 3 casualty", "turn 4 casualty", "turn 6 casualty"] : ["turn 3 casualty", "turn 4 casualty", "turn 5 casualty"], extra);
        Assert.True(compared > 5_000, "The comparison must have looked at real stages.");
    }

    /// <summary>A unit that glides follows the path that the file recorded.</summary>
    /// <remarks>
    /// <para>Purpose: A move over the 180 degree meridian of the global map keeps the hexes in order, so the layer that draws it handles it as it does in a live match.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every mover that the script draws in the middle of the movement stage has the recorded path, and some do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlidingUnitsFollowTheirRecordedPaths()
    {
        (MatchRecording recording, List<ReplayFrame> frames) = Frames("fog-off");
        int checkedMovers = 0;
        for (int step = 1; step < frames.Count; step++)
        {
            RecordingTurn turn = recording.ReadTurn(step, Global.Value);
            PlaybackScript script = frames[step].Script!;
            var phase = new PlaybackPhase(turn.Playback!, new PlaybackExtras(turn.Sights, turn.LostHexes));
            PlaybackMoment moment = script.At((phase.MovementStart + phase.MovementEnd) / 2);
            foreach (PlaybackUnit mover in moment.Movers.Where(mover => mover.Path.Length > 1))
            {
                PlaybackMove? move = turn.Playback!.Moves.FirstOrDefault(row => row.Unit == mover.Unit.Id);
                if (move is { Path.Length: > 1 })
                {
                    Assert.Equal(move.Path, mover.Path);
                    checkedMovers++;
                }
            }
        }

        Assert.True(checkedMovers > 10);
    }

    /// <summary>The cache gives the same frame for a step that was read last.</summary>
    /// <remarks>
    /// <para>Purpose: Stepping back and forth must not build a turn twice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same object for a repeated read, and a new one after eight others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastEightFramesAreKept()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write("fog-off", folder.Path), CancellationToken.None);
        var frames = new ReplayFrames(recording, Global.Value);
        ReplayFrame first = frames.Read(1);
        Assert.Same(first, frames.Read(1));
        foreach (int step in new[] { 2, 3, 4, 5, 6, 7, 8, 9 })
        {
            frames.Read(step);
        }

        Assert.NotSame(first, frames.Read(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => frames.Read(99));
    }

    /// <summary>A recording's battles are steps of their own, and each beat's frame carries its battle.</summary>
    /// <remarks>
    /// <para>Purpose: The client draws a recorded battle with the same parts as a match's.</para>
    /// <para>When to use: Run it after a change to how a recording's frames are made.</para>
    /// <para>Expected outcome: Battle parts on the beats, the fought-out battle's end on the next step, and the turn before played once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleIsPartOfTheTimeline()
    {
        using var folder = new TemporaryFolder();
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");
        var sample = new BattleSample(map);
        MatchRecording recording = MatchRecording.Open(sample.Build().Write(folder.Path), CancellationToken.None).WithBattles(map, CancellationToken.None);
        var frames = new ReplayFrames(recording, map);

        List<ReplayFrame> all = [.. Enumerable.Range(0, frames.Steps.Length).Select(frames.Read)];

        Assert.Equal(recording.Steps, frames.Steps);
        Assert.Equal([false, true, true, false, true, true, false], all.Select(frame => frame.Battle is not null));
        Assert.Equal([false, true, false, false, false, false, true], all.Select(frame => frame.PlaysTurn));
        Assert.Equal([false, false, false, true, false, false, false], all.Select(frame => frame.BattleEnd is not null));
        Assert.NotNull(all[2].Battle!.Before);
        Assert.NotNull(all[2].Battle!.Playback);
        Assert.Null(all[1].Battle!.Before);
    }

    /// <summary>A step that cannot be read fails alone.</summary>
    /// <remarks>
    /// <para>Purpose: The client says so and stays where it is.</para>
    /// <para>When to use: Run it after a change to how a recording's frames are made.</para>
    /// <para>Expected outcome: The damaged turn's read faults and its neighbours read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStepThatCannotBeReadFailsAlone()
    {
        using var folder = new TemporaryFolder();
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");
        RecordingBuilder builder = new BattleSample(map).Build()
            .AddRow("view_snapshot", "strategic", 4, "engine", new byte[] { 1, 2, 3 })
            .AddSnapshot(5, SnapshotFactory.Create(map, 5));
        MatchRecording recording = MatchRecording.Open(builder.Write(folder.Path), CancellationToken.None).WithBattles(map, CancellationToken.None);
        var frames = new ReplayFrames(recording, map);
        int damaged = frames.Steps.IndexOf(new TimelineStep(4, null, 0));

        await Assert.ThrowsAsync<RecordingException>(() => frames.ReadAsync(damaged, TestContext.Current.CancellationToken));
        Assert.Equal(3, (await frames.ReadAsync(damaged - 1, TestContext.Current.CancellationToken)).TurnNumber);
        Assert.NotNull((await frames.ReadAsync(damaged - 2, TestContext.Current.CancellationToken)).Battle);
    }
}
