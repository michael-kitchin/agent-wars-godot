using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests that a recorded turn becomes a view of every side.</summary>
/// <remarks>
/// <para>Purpose: Proves the table of members, the checks that make a turn damaged, the map refusals and that no refusal repeats a text of the file.</para>
/// <para>When to use: Part of the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchRecordingTests
{
    /// <summary>The map that every test records on.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the real Western Europe once.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>Writes a recording of the given turns and opens it.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens every test.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The open recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder to write into.</param>
    /// <param name="change">Changes the snapshot of the last turn before it is written.</param>
    /// <param name="turns">How many turns to record.</param>
    private static MatchRecording Record(TemporaryFolder folder, Action<Dictionary<string, object?>>? change = null, int turns = 2)
    {
        var builder = new RecordingBuilder();
        for (int turn = 1; turn <= turns; turn++)
        {
            Dictionary<string, object?> snapshot = SnapshotFactory.Create(Map, turn);
            if (turn == turns)
            {
                change?.Invoke(snapshot);
            }

            builder.AddSnapshot(turn, snapshot);
        }

        return MatchRecording.Open(builder.Write(folder.Path, Guid.NewGuid().ToString("N")), CancellationToken.None);
    }

    /// <summary>Reads a damaged turn and returns the problem.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the problem and that the sentence is the fixed one.</para>
    /// <para>When to use: By the tests of damage.</para>
    /// <para>Expected outcome: The problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">The damage to the last snapshot.</param>
    private static RecordingProblem ProblemOf(Action<Dictionary<string, object?>> change)
    {
        using var folder = new TemporaryFolder();
        RecordingException exception = Assert.Throws<RecordingException>(() => Record(folder, change).ReadTurn(1, Map));
        Assert.Equal(exception.Problem == RecordingProblem.MapDiffers ? RecordingMessages.MapDiffers("western_europe") : RecordingMessages.For(exception.Problem), exception.Message);
        return exception.Problem;
    }

    /// <summary>Reads the list that a snapshot member holds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change one row.</para>
    /// <para>When to use: By the tests of damage.</para>
    /// <para>Expected outcome: The list of the member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="member">The member's name.</param>
    private static List<object> Rows(Dictionary<string, object?> snapshot, string member) => (List<object>)snapshot[member]!;

    /// <summary>A good recording gives each member of the view.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the table of the plan: map, turn, settings, seats, controllers, fortifications, damage and units.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Values that the factory wrote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewHoldsEachMember()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder);

        RecordingTurn turn = recording.ReadTurn(1, Map);
        MatchView view = turn.View;

        Assert.Equal(ImmutableArray.Create(1, 2), recording.Turns);
        Assert.Equal("western_europe", view.MapId);
        Assert.Equal(2, view.TurnNumber);
        Assert.Equal(MatchPhase.Planning, view.Phase);
        Assert.Null(view.Result);
        Assert.Equal(GameSize.Medium, view.Settings.Size);
        Assert.Equal(new MatchBonuses(BonusLevel.Low, BonusLevel.High, BonusLevel.Off, BonusLevel.Low, 3), view.Settings.Bonuses);
        Assert.Equal(["h1", "a1", "a2"], view.Seats.Select(seat => seat.Code.ToString()));
        Assert.Equal([new SeatId(1), new SeatId(2), new SeatId(3)], view.Seats.Select(seat => seat.Id));
        Assert.Equal(Map.Homes[1].Id, view.Seats[1].HomeId);
        Assert.Equal("Player", view.Seats[0].Nickname);
        Assert.Null(view.Seats[1].Nickname);
        Assert.Equal(new SeatId(1), view.Seat);
        Assert.Equal(5, view.OtherUnits.Length);
        Assert.Equal("US-TX", view.OtherUnits[0].OriginCode);
        Assert.Equal("CA", view.OtherUnits[3].OriginCode);
        Assert.Null(view.OtherUnits[4].OriginCode);
        Assert.Equal(Map.Homes.Take(3).Sum(home => home.Hexes.Length), view.Controllers.Length);
        Assert.Equal(Owner.Of(new SeatId(2)), view.Controllers.First(row => row.Cell == Map.Homes[1].Hexes[0]).Owner);
        Assert.Equal(3, view.Fortifications.Length);
        Assert.All(view.Fortifications, row => Assert.Equal(2, row.Count));
        Assert.Equal(3, view.Damage.Length);
        Assert.Empty(view.Own.Units);
        Assert.Empty(view.HexSightings);
        Assert.NotNull(turn.ViewBefore);
        Assert.Equal(1, turn.ViewBefore.TurnNumber);
        Assert.Null(recording.ReadTurn(0, Map).ViewBefore);
    }

    /// <summary>A file whose folder and name hold spaces, a plus, percent, accents and quotes opens.</summary>
    /// <remarks>
    /// <para>Purpose: The picker hands the reader whatever path the system dialog returns, so the path must never be read as a URI or a connection string.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The recording opens and its first turn reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APathWithSpacesPlusAccentsAndSymbolsOpens()
    {
        using var folder = new TemporaryFolder();
        string odd = Path.Combine(folder.Path, "Mes parties + d'été %20 #1");
        Directory.CreateDirectory(odd);
        string path = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map, 1)).Write(odd, "Récap + a b%c;d=e 'f' #2");

        MatchRecording recording = MatchRecording.Open(path, CancellationToken.None);

        Assert.Equal(1, recording.ReadTurn(0, Map).TurnNumber);
    }

    /// <summary>A turn with two snapshots shows the first, and the last turn shows the newest.</summary>
    /// <remarks>
    /// <para>Purpose: Checks which snapshot a step shows and which one an animation starts from.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Turn 1 shows its first snapshot, the view before turn 2 is the newest of turn 1, and turn 2 shows its newest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleTurnHasTwoSnapshots()
    {
        using var folder = new TemporaryFolder();
        Dictionary<string, object?> first = SnapshotFactory.Create(Map, 1);
        Dictionary<string, object?> newest = SnapshotFactory.Create(Map, 1);
        Rows(newest, "units").RemoveAt(0);
        Dictionary<string, object?> last = SnapshotFactory.Create(Map, 2);
        Rows(last, "units").RemoveAt(1);
        Dictionary<string, object?> lastNewest = SnapshotFactory.Create(Map, 2);
        Rows(lastNewest, "units").RemoveRange(0, 2);
        string path = new RecordingBuilder().AddSnapshot(1, first).AddSnapshot(1, newest).AddSnapshot(2, last).AddSnapshot(2, lastNewest).Write(folder.Path);

        MatchRecording recording = MatchRecording.Open(path, CancellationToken.None);

        Assert.Equal(5, recording.ReadTurn(0, Map).View.OtherUnits.Length);
        Assert.Equal(3, recording.ReadTurn(1, Map).View.OtherUnits.Length);
        Assert.Equal(4, recording.ReadTurn(1, Map).ViewBefore!.OtherUnits.Length);
    }

    /// <summary>A finished match has a result, and a match without a winner has none named.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the phase and the result.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Ended with a winner, and ended without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchHasAResult()
    {
        using var folder = new TemporaryFolder();
        MatchRecording won = Record(folder, snapshot =>
        {
            snapshot["gameOver"] = true;
            snapshot["winner"] = "opponent";
            snapshot["gameEndReason"] = "last_side_standing";
        });
        MatchView wonView = won.ReadTurn(1, Map).View;
        MatchRecording tied = Record(folder, snapshot =>
        {
            snapshot["gameOver"] = true;
            snapshot["winner"] = string.Empty;
            snapshot["gameEndReason"] = "mutual_elimination";
        });
        MatchView tiedView = tied.ReadTurn(1, Map).View;

        Assert.Equal(MatchPhase.Ended, wonView.Phase);
        Assert.Equal(new MatchResult(GameEndReason.LastSideStanding, new SeatId(2)), wonView.Result);
        Assert.Equal(new MatchResult(GameEndReason.MutualElimination, null), tiedView.Result);
    }

    /// <summary>A seat that is out shows how, and a turn limit gives city counts.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the knockout and the city counts.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The knockout turn, seat and reasons, and one count for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatCanBeOutAndTheLimitGivesCityCounts()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, snapshot =>
        {
            var seat = (Dictionary<string, object?>)Rows(snapshot, "seats")[2];
            seat["outTurn"] = 2;
            seat["outBy"] = "opponent";
            seat["outReasons"] = new List<string> { "home_control" };
            seat["place"] = 3;
            snapshot["victory"] = new Dictionary<string, object?> { ["rule"] = "most_city_hexes_at_turn_limit", ["turnLimit"] = 20 };
        });

        MatchView view = recording.ReadTurn(1, Map).View;

        SeatKnockout knockout = view.Seats[2].Knockout!;
        Assert.Equal(2, knockout.Turn);
        Assert.Equal(new SeatId(2), knockout.By);
        Assert.Equal([SeatOutReason.HomeControl], knockout.Reasons);
        Assert.Equal(3, view.Seats[2].Place);
        Assert.Null(view.Seats[0].Knockout);
        Assert.Equal(3, view.CityCounts!.Value.Length);
        Assert.Equal(20, view.Settings.Victory.TurnLimit);
    }

    /// <summary>The recording's own sight cue option is read, and a missing one is on.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the reference's reading, so the replay's options show what the match was played with.</para>
    /// <para>When to use: Run it after a change to the snapshot.</para>
    /// <para>Expected outcome: Off only for a recorded false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The recorded value, or null when the snapshot has none.</param>
    /// <param name="expected">The option of the view.</param>
    [Theory]
    [InlineData(null, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void TheSightCueOptionIsTheRecordingsOwn(bool? recorded, bool expected)
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, snapshot =>
        {
            if (recorded is { } value)
            {
                snapshot["sightCues"] = value;
            }
        });

        Assert.Equal(expected, recording.ReadTurn(1, Map).View.Settings.SightCues);
    }

    /// <summary>A missing map ID is the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the Electron game's default.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <c>global</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingMapIsTheGlobalMap()
    {
        using var folder = new TemporaryFolder();
        Assert.Equal("global", Record(folder, snapshot => snapshot.Remove("gameMap")).MapId);
    }

    /// <summary>A map that the port does not know is refused without its name.</summary>
    /// <remarks>
    /// <para>Purpose: A map ID such as <c>../x</c> is never shown, logged or used.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.MapNotInstalled"/> and the plain sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownMapIsRefused()
    {
        using var folder = new TemporaryFolder();
        RecordingException exception = Assert.Throws<RecordingException>(() => Record(folder, snapshot => snapshot["gameMap"] = new Dictionary<string, object?> { ["id"] = "../x" }));

        Assert.Equal(RecordingProblem.MapNotInstalled, exception.Problem);
        Assert.Equal("This recording needs a map that is not installed.", exception.Message);
        Assert.DoesNotContain("x", exception.Message.Replace("text", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    /// <summary>A map that is installed but does not fit the recording is refused with its name.</summary>
    /// <remarks>
    /// <para>Purpose: Checks <c>CheckMap</c> and the map names.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A sentence with the port's name of the map, for a hex, a unit and a home that the map lacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMapThatDoesNotFitIsRefused()
    {
        string foreignHex = GameMapLoader.Load(PackFolder.Root(), "caribbean").Homes[0].Hexes[0].ToString();
        void Differs(Action<Dictionary<string, object?>> change)
        {
            using var folder = new TemporaryFolder();
            MatchRecording recording = Record(folder, change);
            RecordingException exception = Assert.Throws<RecordingException>(() => recording.CheckMap(Map));
            Assert.Equal(RecordingProblem.MapDiffers, exception.Problem);
            Assert.Equal("This recording does not fit the installed map Western Europe.", exception.Message);
        }

        Differs(snapshot => ((Dictionary<string, object?>)Rows(snapshot, "strategicControl")[0])["h3Index"] = foreignHex);
        Differs(snapshot => ((Dictionary<string, object?>)Rows(snapshot, "units")[0])["h3Index"] = foreignHex);
        Differs(snapshot => ((Dictionary<string, object?>)Rows(snapshot, "seats")[0])["homeRegion"] = "nowhere");
    }

    /// <summary>Every map of the catalog has a name.</summary>
    /// <remarks>
    /// <para>Purpose: The sentences name the map by the port's own table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A name for each of the 24 IDs, and no other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMapHasAName()
    {
        Assert.Equal(MapCatalog.Ids.Order(StringComparer.Ordinal), RecordingMessages.MapNames.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("This recording needs the map Caribbean, which is not installed.", RecordingMessages.MapNotInstalled("caribbean"));
        Assert.Equal("This recording needs a map that is not installed.", RecordingMessages.MapNotInstalled("nope"));
    }

    /// <summary>Each kind of damage makes the turn damaged.</summary>
    /// <remarks>
    /// <para>Purpose: Checks every refusal that the plan lists, so no later dictionary or the drawing can fail on them.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.Damaged"/> for each, with the fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryKindOfDamageIsRefused()
    {
        Action<Dictionary<string, object?>>[] damage =
        [
            snapshot => Rows(snapshot, "seats").RemoveRange(1, 2),
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "seats")[1])["seatOrder"] = 7,
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "seats")[1])["seatOrder"] = 1,
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "seats")[1])["seatId"] = "human",
            snapshot => Rows(snapshot, "units").Add(Rows(snapshot, "units")[0]),
            snapshot => Rows(snapshot, "strategicControl").Add(Rows(snapshot, "strategicControl")[0]),
            snapshot => Rows(snapshot, "strategicInfrastructure").Add(Rows(snapshot, "strategicInfrastructure")[0]),
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "strategicInfrastructure")[0])["airportCount"] = -1,
            snapshot => snapshot["startMonth"] = 13,
            snapshot => snapshot["turnNumber"] = 5,
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "units")[0])["id"] = "not a unit",
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "units")[0])["h3Index"] = "zz",
            snapshot => ((Dictionary<string, object?>)Rows(snapshot, "units")[0])["player"] = "somebody",
            snapshot => snapshot["gameSize"] = "enormous",
            snapshot => snapshot["units"] = Enumerable.Repeat<object>(Rows(snapshot, "units")[0], 20_001).ToList(),
        ];

        foreach (Action<Dictionary<string, object?>> change in damage)
        {
            Assert.Equal(RecordingProblem.Damaged, ProblemOf(change));
        }

        Assert.Equal(RecordingProblem.MapDiffers, ProblemOf(snapshot => snapshot["gameMap"] = new Dictionary<string, object?> { ["id"] = "caribbean" }));
    }

    /// <summary>A list with an empty entry makes the turn damaged and never throws anything else.</summary>
    /// <remarks>
    /// <para>Purpose: A hostile file can hold <c>null</c> in any list, and the player must see the fixed sentence for it, not a crash of the reader.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.Damaged"/> for each list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="member">The list of the snapshot that gets the empty entry.</param>
    [Theory]
    [InlineData("seats")]
    [InlineData("units")]
    [InlineData("strategicControl")]
    [InlineData("strategicInfrastructure")]
    public void AnEmptyEntryInAListIsRefused(string member) =>
        Assert.Equal(RecordingProblem.Damaged, ProblemOf(snapshot => Rows(snapshot, member).Insert(0, null!)));

    /// <summary>A nickname is cleaned, and no refusal quotes the file.</summary>
    /// <remarks>
    /// <para>Purpose: Control characters, markup and 10,000 letters must not reach the screen as they are, and a refusal holds no text of the file.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A nickname of at most 16 characters with no control character or markup character.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NicknamesAreCleaned()
    {
        using var folder = new TemporaryFolder();
        foreach (string nickname in new[] { "Ann\u0007<b>Bold</b>\n", new string('x', 10_000), "[color=red]Hi[/color]" })
        {
            MatchRecording recording = Record(folder, snapshot => ((Dictionary<string, object?>)Rows(snapshot, "seats")[0])["nickname"] = nickname);
            string? shown = recording.ReadTurn(1, Map).View.Seats[0].Nickname;
            Assert.True(shown is null || shown.Length <= Nicknames.MaxLength);
            Assert.DoesNotContain('<', shown ?? string.Empty);
            Assert.DoesNotContain('[', shown ?? string.Empty);
            Assert.DoesNotContain('\u0007', shown ?? string.Empty);
        }

        RecordingException exception = Assert.Throws<RecordingException>(() => Record(folder, snapshot =>
        {
            ((Dictionary<string, object?>)Rows(snapshot, "seats")[0])["nickname"] = "SecretNickname";
            snapshot["gameSize"] = "enormous";
        }).ReadTurn(1, Map));
        Assert.DoesNotContain("SecretNickname", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("enormous", exception.Message, StringComparison.Ordinal);
    }
}
