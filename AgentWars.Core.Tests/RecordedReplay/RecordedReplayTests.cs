using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.RecordedReplay;

/// <summary>Compares both recorded matches with what the port reads, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: Rebuilds a recording file from the committed extract, opens it, reads every turn, and compares the units with their owners and hexes, the territory, the damage and the fortifications with the tables that the file's own state frames hold. A dropped row cannot pass, because every comparison runs in both directions.</para>
/// <para>When to use: Part of the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedReplayTests
{
    /// <summary>The sight lines that the animations into turns 3 to 14 of the match with fog hold.</summary>
    /// <remarks>
    /// <para>Purpose: The numbers measured from the user's recording and the reference's own result lists.</para>
    /// <para>When to use: By <see cref="SightLinesFollowTheFile"/>.</para>
    /// <para>Expected outcome: Twelve counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] FogOnSights = [5, 1, 15, 23, 28, 11, 58, 47, 62, 104, 68, 102];

    /// <summary>The global map, which both matches were played on.</summary>
    /// <remarks>
    /// <para>Purpose: Loads it once for all tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Lazy<GameMap> Global = new(() => GameMapLoader.Load(PackFolder.Root(), "global"));

    /// <summary>Opens a match and reads every turn.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tests of one match.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The turns, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    private static List<RecordingTurn> Read(string name)
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write(name, folder.Path), CancellationToken.None);
        recording.CheckMap(Global.Value);
        return [.. Enumerable.Range(0, recording.Turns.Length).Select(index => recording.ReadTurn(index, Global.Value))];
    }

    /// <summary>Maps the file's seat IDs to owners for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The expected tables name owners by the Electron game's text.</para>
    /// <para>When to use: By the comparisons.</para>
    /// <para>Expected outcome: A function from the text to the owner, with <c>neutral</c> as Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines of the match.</param>
    /// <param name="turn">The turn.</param>
    private static Func<string, Owner> Owners(IReadOnlyList<GoldenCase> lines, int turn)
    {
        JsonElement view = ReplayExtract.First(lines, "view", turn);
        Dictionary<string, SeatId> seats = view.GetProperty("seats").EnumerateArray()
            .ToDictionary(seat => seat.GetProperty("seatId").GetString()!, seat => new SeatId(seat.GetProperty("seatOrder").GetInt32()), StringComparer.Ordinal);
        return text => text == "neutral" ? Owner.Neutral : Owner.Of(seats[text]);
    }

    /// <summary>Units, territory, damage and fortifications match the file's own tables on every turn.</summary>
    /// <remarks>
    /// <para>Purpose: The main check of the reader against the file's state frames, which are independent of the snapshots.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Exact equality in both directions on every turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void EveryTurnMatchesTheFilesOwnTables(string name)
    {
        IReadOnlyList<GoldenCase> lines = ReplayExtract.Lines(name);
        List<RecordingTurn> turns = Read(name);

        foreach (RecordingTurn turn in turns)
        {
            JsonElement expected = ReplayExtract.First(lines, "expected", turn.TurnNumber);
            ReplayComparison.CompareTurn(
                turn,
                new ExpectedTables(
                    [.. expected.GetProperty("units").EnumerateArray().Select(row => (row[0].GetString()!, row[1].GetString()!, row[2].GetString()!))],
                    [.. expected.GetProperty("control").EnumerateArray().Select(row => (row[0].GetString()!, row[1].GetString()!))],
                    [.. expected.GetProperty("infrastructure").EnumerateArray().Select(row => (row[0].GetString()!, row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32(), row[4].GetInt32()))]),
                Owners(lines, turn.TurnNumber),
                Global.Value);
        }
    }

    /// <summary>Every turn after the first has a playback, and the sight lines follow the file.</summary>
    /// <remarks>
    /// <para>Purpose: The animation into each turn needs its result, and the match with fog holds sight lines.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A playback on every turn but the first, none of its sight lines in the match with no fog, and the measured counts in the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightLinesFollowTheFile()
    {
        List<RecordingTurn> off = Read("fog-off");
        List<RecordingTurn> on = Read("fog-on");

        Assert.Null(off[0].Playback);
        Assert.All(off.Skip(1), turn => Assert.NotNull(turn.Playback));
        Assert.All(off, turn => Assert.Empty(turn.Sights));
        Assert.All(on.Skip(1), turn => Assert.NotNull(turn.Playback));
        Assert.Equal(FogOnSights, on.Skip(2).Select(turn => turn.Sights.Length));
        Assert.Empty(on[1].Sights);
    }

    /// <summary>A seat that goes out stays out from the next turn on.</summary>
    /// <remarks>
    /// <para>Purpose: The third AI seat of the match without fog goes out on turn 12.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No knockout up to turn 12 and one from turn 13 on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutShowsFromTheNextTurn()
    {
        List<RecordingTurn> turns = Read("fog-off");

        foreach (RecordingTurn turn in turns)
        {
            SeatSummary third = turn.View.Seats.Single(seat => seat.Id == new SeatId(3));
            Assert.Equal(turn.TurnNumber >= 13, third.Knockout is not null);
        }
    }

    /// <summary>Every removed unit has a loss, and every unit that changes its hex has a move or a flight.</summary>
    /// <remarks>
    /// <para>Purpose: The playback must explain every change that the two boards show. A launched missile is no loss, and a unit that appears is not a change of hex.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No unit is left unexplained.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void ThePlaybackExplainsEveryChange(string name)
    {
        IReadOnlyList<GoldenCase> lines = ReplayExtract.Lines(name);
        List<RecordingTurn> turns = Read(name);
        var problems = new List<string>();
        foreach (RecordingTurn turn in turns.Where(turn => turn.Playback is not null))
        {
            JsonElement result = lines.Last(line => line.Text(0) == "resolution" && line.Number(1) == turn.TurnNumber - 1).Answer;
            problems.AddRange(ReplayComparison.Unexplained(
                turn,
                result.GetProperty("removedUnits").EnumerateArray().Select(row => row.GetProperty("id").GetString()!),
                result.GetProperty("missileLaunches").EnumerateArray().Select(row => row.GetProperty("unitId").GetString()!).ToHashSet(StringComparer.Ordinal)));
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}
