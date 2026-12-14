using AgentWars.Core.Combat;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests that a recorded result becomes the playback of the turn.</summary>
/// <remarks>
/// <para>Purpose: Proves each row of the mapping table and each rule that the table does not show: owners of moves, units lost outside the four lists, launched missiles, marches that were not made, cargo, and results that cannot be read.</para>
/// <para>When to use: Part of the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ResolutionPlaybacksTests
{
    /// <summary>The map that every test records on.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the real Western Europe once.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>Gives a hex of the map by its place in a home.</summary>
    /// <remarks>
    /// <para>Purpose: The tests name hexes as home and place.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The H3 text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="home">The home, from 0.</param>
    /// <param name="place">The place in the home, from 0.</param>
    private static string Hex(int home, int place) => Map.Homes[home].Hexes[place].ToString();

    /// <summary>Makes a unit row for a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the air units, missiles and cargo that the factory does not make.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A unit row, aboard a carrier when one is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    /// <param name="player">The owner text.</param>
    /// <param name="cell">The hex text.</param>
    /// <param name="carrier">The carrier's ID, or null.</param>
    private static Dictionary<string, object?> Unit(string id, string player, string cell, string? carrier = null) => new()
    {
        ["id"] = id,
        ["player"] = player,
        ["unitType"] = "air",
        ["h3Index"] = cell,
        ["displayOrder"] = 9,
        ["embarkedOnCarrierUnitId"] = carrier,
        ["origin"] = new Dictionary<string, object?> { ["birthCountryCode"] = "FR" },
    };

    /// <summary>Gets the units list of a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test add or remove units.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The live list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    private static List<object> Units(Dictionary<string, object?> snapshot) => (List<object>)snapshot["units"]!;

    /// <summary>Removes the units with the given IDs from a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: The units that a result removes are missing in the snapshot after it.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The units are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="ids">The IDs.</param>
    private static void Remove(Dictionary<string, object?> snapshot, params string[] ids) =>
        Units(snapshot).RemoveAll(unit => ids.Contains((string)((Dictionary<string, object?>)unit)["id"]!));

    /// <summary>Moves a unit in a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Puts units where a result leaves them.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The unit stands on the hex, aboard the carrier when one is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="id">The unit.</param>
    /// <param name="cell">The new hex.</param>
    /// <param name="carrier">The carrier, or null for none.</param>
    private static void Place(Dictionary<string, object?> snapshot, string id, string cell, string? carrier = null)
    {
        var unit = (Dictionary<string, object?>)Units(snapshot).Single(row => (string)((Dictionary<string, object?>)row)["id"]! == id);
        unit["h3Index"] = cell;
        unit["embarkedOnCarrierUnitId"] = carrier;
    }

    /// <summary>Records two turns with a result between them and reads the second.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens every test.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The second turn, whose playback leads into it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">Changes the snapshot of turn 1.</param>
    /// <param name="after">Changes the snapshot of turn 2.</param>
    /// <param name="result">The result members, or null for no result.</param>
    private static RecordingTurn Turn(Action<Dictionary<string, object?>>? before, Action<Dictionary<string, object?>>? after, Dictionary<string, object?>? result)
    {
        using var folder = new TemporaryFolder();
        Dictionary<string, object?> first = SnapshotFactory.Create(Map, 1);
        Dictionary<string, object?> second = SnapshotFactory.Create(Map, 2);
        before?.Invoke(first);
        after?.Invoke(second);
        var builder = new RecordingBuilder().AddSnapshot(1, first);
        if (result is not null)
        {
            builder.AddResult(1, result);
        }

        string path = builder.AddSnapshot(2, second).Write(folder.Path);
        return MatchRecording.Open(path, CancellationToken.None).ReadTurn(1, Map);
    }

    /// <summary>Makes one move row.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the results.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A move row, with a player when one is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="from">The start hex.</param>
    /// <param name="to">The end hex.</param>
    /// <param name="player">The owner text, or null.</param>
    private static Dictionary<string, object?> Move(string unit, string from, string to, string? player = null)
    {
        var row = new Dictionary<string, object?> { ["unitId"] = unit, ["fromH3Index"] = from, ["toH3Index"] = to };
        if (player is not null)
        {
            row["player"] = player;
        }

        return row;
    }

    /// <summary>Makes one removed-unit row.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the results.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A row with the ID, owner and hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit.</param>
    /// <param name="player">The owner text.</param>
    /// <param name="cell">The hex.</param>
    private static Dictionary<string, object?> Gone(string id, string player, string cell) => new() { ["id"] = id, ["player"] = player, ["h3Index"] = cell };

    /// <summary>Every row of the mapping table is read.</summary>
    /// <remarks>
    /// <para>Purpose: Checks launches, flights, shots, moves, losses, dice, sight lines and lost hexes.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each list holds what the result says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRowOfTheTableIsRead()
    {
        string home0 = Hex(0, 0);
        string home1 = Hex(1, 0);
        string home2 = Hex(2, 0);
        RecordingTurn turn = Turn(
            first =>
            {
                Units(first).Add(Unit("a1-a1", "opponent", home1));
                Units(first).Add(Unit("a1-i3", "opponent", home1, "a1-a1"));
                Units(first).Add(Unit("a2-m1", "opponent2", home2));
                Units(first).Add(Unit("a2-a1", "opponent2", home2));
            },
            second => Units(second).Add(Unit("a1-a1", "opponent", home1)),
            new Dictionary<string, object?>
            {
                ["missileLaunches"] = new List<object> { new Dictionary<string, object?> { ["unitId"] = "a2-m1", ["player"] = "opponent2", ["fromH3Index"] = home2, ["targetH3Index"] = home0 } },
                ["airStrikeMoves"] = new List<object> { new Dictionary<string, object?> { ["unitId"] = "a1-a1", ["player"] = "opponent", ["fromH3Index"] = home1, ["targetH3Index"] = home0, ["returnsToBase"] = true } },
                ["airDropMoves"] = new List<object> { new Dictionary<string, object?> { ["unitId"] = "a2-a1", ["player"] = "opponent2", ["fromH3Index"] = home2, ["targetH3Index"] = home1, ["returnsToBase"] = false, ["infantryUnitIds"] = new List<string> { "a2-i1" } } },
                ["rangedResolutionShotLines"] = new List<object>
                {
                    new Dictionary<string, object?> { ["fromH3Index"] = home1, ["toH3Index"] = home0, ["lineStyle"] = "ranged" },
                    new Dictionary<string, object?> { ["fromH3Index"] = home1, ["toH3Index"] = home0, ["lineStyle"] = "airStrike" },
                    new Dictionary<string, object?> { ["fromH3Index"] = home2, ["toH3Index"] = home0, ["lineStyle"] = "airStrike" },
                },
                ["humanMoves"] = new List<object> { Move("h1-i1", home0, Hex(0, 1)) },
                ["aiMoves"] = new List<object> { Move("a1-i1", home1, Hex(1, 1), "opponent") },
                ["airStrikeDiceRolls"] = new List<object>
                {
                    new Dictionary<string, object?> { ["kind"] = "infrastructureCounterFire", ["player"] = null, ["unitType"] = null, ["anchorH3Index"] = home0, ["face"] = 2, ["threshold"] = 5, ["infrastructureType"] = "urban" },
                    new Dictionary<string, object?> { ["kind"] = "antiAir", ["player"] = "human", ["unitType"] = "armor", ["anchorH3Index"] = home0, ["face"] = 6, ["threshold"] = 4 },
                },
                ["rangedDiceRolls"] = new List<object> { new Dictionary<string, object?> { ["kind"] = "returnFire", ["player"] = "opponent", ["unitType"] = "naval", ["anchorH3Index"] = home1, ["face"] = 1, ["threshold"] = 3 } },
                ["meleeDiceRolls"] = new List<object> { new Dictionary<string, object?> { ["kind"] = "meleeAttack", ["player"] = "opponent", ["unitType"] = "infantry", ["anchorH3Index"] = home1, ["face"] = 3, ["threshold"] = 3 } },
                ["sightCues"] = new List<object> { new Dictionary<string, object?> { ["seatId"] = "opponent2", ["fromH3Index"] = home2, ["toH3Index"] = home1, ["isNewContact"] = true } },
                ["controlLossLightningHexes"] = new List<string> { Hex(0, 2) },
            });

        TurnPlayback playback = turn.Playback!;
        Assert.Equal(1, playback.TurnNumber);
        PlaybackLaunch launch = Assert.Single(playback.Launches);
        Assert.Equal(new PlaybackLaunch(Owner.Of(new SeatId(3)), Map.Homes[2].Hexes[0], Map.Homes[0].Hexes[0]), launch);
        Assert.Equal(2, playback.Flights.Length);
        Assert.Equal(new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Air, 1), playback.Flights[0].Unit);
        Assert.True(playback.Flights[0].Returns);
        Assert.Equal([UnitId.TryParse("a1-i3")!.Value], playback.Flights[0].Aboard);
        Assert.Empty(playback.Flights[0].Landed);
        Assert.Equal([UnitId.TryParse("a2-i1")!.Value], playback.Flights[1].Landed);
        Assert.Equal(2, playback.Shots.Length);
        Assert.False(playback.Shots[0].FromAir);
        Assert.True(playback.Shots[1].FromAir);
        Assert.All(playback.Shots, shot => Assert.Null(shot.Owner));
        Assert.Equal(["h1-i1", "a1-i1"], playback.Moves.Select(move => move.Unit.ToString()));
        Assert.Equal(Owner.Of(new SeatId(1)), playback.Moves[0].Owner);
        Assert.Equal([DieRollKind.CounterFire, DieRollKind.AntiAir], playback.AirDice.Select(die => die.Kind));
        Assert.Equal(StrikeTarget.Urban, playback.AirDice[0].Defense);
        Assert.Null(playback.AirDice[0].Unit);
        Assert.Null(playback.AirDice[0].Owner);
        Assert.Equal(UnitType.Armor, playback.AirDice[1].Unit);
        Assert.Equal(DieRollKind.ReturnFire, playback.RangedDice[0].Kind);
        Assert.Equal(DieRollKind.Melee, playback.MeleeDice[0].Kind);
        Assert.Equal(3, playback.MeleeDice[0].Threshold);
        SightBeam beam = Assert.Single(turn.Sights);
        Assert.Equal(new SightBeam(new SeatId(3), Map.Homes[2].Hexes[0], Map.Homes[1].Hexes[0], true), beam);
        Assert.Equal([Map.Homes[0].Hexes[2]], turn.LostHexes);
    }

    /// <summary>A move without a player takes its owner from the unit.</summary>
    /// <remarks>
    /// <para>Purpose: The cargo of another side is listed with the human moves, so that list says nothing about the owner. A unit that is in neither snapshot belongs to the seat <c>human</c>.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The owner of the unit in the snapshots, then the human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveWithoutAPlayerTakesTheUnitsOwner()
    {
        RecordingTurn turn = Turn(
            null,
            null,
            new Dictionary<string, object?>
            {
                ["humanMoves"] = new List<object> { Move("a1-i1", Hex(1, 0), Hex(1, 1)), Move("a2-i9", Hex(2, 0), Hex(2, 1)) },
            });

        Assert.Equal(Owner.Of(new SeatId(2)), turn.Playback!.Moves[0].Owner);
        Assert.Equal(Owner.Of(new SeatId(1)), turn.Playback.Moves[1].Owner);
    }

    /// <summary>Cargo travels inside its carrier, and a unit that goes ashore glides alone.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the carrier rules of the plan.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Cargo that stays aboard gets a move with the carrier set, a unit that goes ashore has none, and a lost unit takes the carrier of before only on the same march.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoTravelsWithItsCarrier()
    {
        string from = Hex(1, 0);
        string to = Hex(1, 1);
        RecordingTurn aboard = Turn(
            null,
            second =>
            {
                Place(second, "a1-n1", to);
                Place(second, "a1-i2", to, "a1-n1");
            },
            new Dictionary<string, object?> { ["aiMoves"] = new List<object> { Move("a1-n1", from, to, "opponent") } });
        PlaybackMove ship = aboard.Playback!.Moves.Single(move => move.Unit.ToString() == "a1-n1");
        PlaybackMove cargo = aboard.Playback.Moves.Single(move => move.Unit.ToString() == "a1-i2");

        Assert.Null(ship.Carrier);
        Assert.Equal(ship.Unit, cargo.Carrier);
        Assert.Equal((ship.From, ship.To), (cargo.From, cargo.To));

        RecordingTurn ashore = Turn(
            null,
            second =>
            {
                Place(second, "a1-n1", to);
                Place(second, "a1-i2", to);
            },
            new Dictionary<string, object?> { ["aiMoves"] = new List<object> { Move("a1-n1", from, to, "opponent"), Move("a1-i2", from, to, "opponent") } });
        Assert.All(ashore.Playback!.Moves, move => Assert.Null(move.Carrier));
        Assert.Equal(2, ashore.Playback.Moves.Length);
    }

    /// <summary>Units that only the list of all removed units names get a stage.</summary>
    /// <remarks>
    /// <para>Purpose: Cargo lost with its ship takes the ship's stage, and any other unit takes the melee stage. A launched missile gets no loss.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The stages named, and no loss for the missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsOutsideTheFourListsGetAStage()
    {
        string home1 = Hex(1, 0);
        string home2 = Hex(2, 0);
        RecordingTurn turn = Turn(
            first =>
            {
                Units(first).Add(Unit("a2-a1", "opponent2", home2));
                Units(first).Add(Unit("a2-m1", "opponent2", home2));
            },
            second => Remove(second, "a1-n1", "a1-i2"),
            new Dictionary<string, object?>
            {
                ["missileLaunches"] = new List<object> { new Dictionary<string, object?> { ["unitId"] = "a2-m1", ["player"] = "opponent2", ["fromH3Index"] = home2, ["targetH3Index"] = home1 } },
                ["airStrikeRemovedUnits"] = new List<object> { Gone("a1-n1", "opponent", home1) },
                ["removedUnits"] = new List<object> { Gone("a1-i2", "opponent", home1), Gone("a1-n1", "opponent", home1), Gone("a2-a1", "opponent2", home2), Gone("a2-m1", "opponent2", home2) },
            });

        Dictionary<string, PlaybackStage> stages = turn.Playback!.Losses.ToDictionary(loss => loss.Unit.ToString(), loss => loss.Stage);

        Assert.Equal(PlaybackStage.Air, stages["a1-n1"]);
        Assert.Equal(PlaybackStage.Air, stages["a1-i2"]);
        Assert.Equal(PlaybackStage.Melee, stages["a2-a1"]);
        Assert.False(stages.ContainsKey("a2-m1"));
    }

    /// <summary>A march that the unit did not live to make is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Copies <c>marchPlayedForUnit</c>.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No march for a unit lost before movement, and for a melee loss only when it died on the destination and not on the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchThatWasNotMadeIsLeftOut()
    {
        string start = Hex(1, 0);
        string end = Hex(1, 1);
        RecordingTurn turn = Turn(
            first =>
            {
                Units(first).Add(Unit("a1-i3", "opponent", start));
                Units(first).Add(Unit("a1-i4", "opponent", start));
                Units(first).Add(Unit("a1-i5", "opponent", start));
            },
            second => Remove(second, "a1-i1", "a1-i3", "a1-i4"),
            new Dictionary<string, object?>
            {
                ["rangedRemovedUnits"] = new List<object> { Gone("a1-i1", "opponent", start) },
                ["meleeRemovedUnits"] = new List<object> { Gone("a1-i3", "opponent", end), Gone("a1-i4", "opponent", start) },
                ["aiMoves"] = new List<object>
                {
                    Move("a1-i1", start, end, "opponent"),
                    Move("a1-i3", start, end, "opponent"),
                    Move("a1-i4", start, end, "opponent"),
                    Move("a1-i5", start, end, "opponent"),
                },
            });

        Assert.Equal(["a1-i3", "a1-i5"], turn.Playback!.Moves.Select(move => move.Unit.ToString()).Order(StringComparer.Ordinal));
    }

    /// <summary>The newest readable result is used, and an unreadable or foreign one is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Electron takes the newest result that it can read. A result of kind tactical is ignored.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The last good result, and null when none is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnreadableResultsAreSkipped()
    {
        using var folder = new TemporaryFolder();
        string foreign = new HexDifferentMap().Hex;
        string path = new RecordingBuilder()
            .AddSnapshot(1, SnapshotFactory.Create(Map, 1))
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object> { Move("h1-i1", Hex(0, 0), Hex(0, 1)) } })
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object> { Move("h1-i1", Hex(0, 0), foreign) } })
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object> { Move("zzz", Hex(0, 0), Hex(0, 1)) } })
            .AddResult(1, new Dictionary<string, object?> { ["removedUnits"] = new List<object?> { null } })
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object> { Move("h1-i1", Hex(0, 0), Hex(0, 2)) } }, kind: "tactical")
            .AddSnapshot(2, SnapshotFactory.Create(Map, 2))
            .Write(folder.Path);

        RecordingTurn turn = MatchRecording.Open(path, CancellationToken.None).ReadTurn(1, Map);

        Assert.Equal(Map.Homes[0].Hexes[1], Assert.Single(turn.Playback!.Moves).To);

        string none = new RecordingBuilder()
            .AddSnapshot(1, SnapshotFactory.Create(Map, 1))
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object> { Move("h1-i1", Hex(0, 0), foreign) } })
            .AddSnapshot(2, SnapshotFactory.Create(Map, 2))
            .Write(folder.Path, "none");
        RecordingTurn without = MatchRecording.Open(none, CancellationToken.None).ReadTurn(1, Map);
        Assert.Null(without.Playback);
        Assert.Empty(without.Sights);
        Assert.NotNull(without.ViewBefore);
    }

    /// <summary>The first step and a turn with no result have no playback.</summary>
    /// <remarks>
    /// <para>Purpose: The turn itself can still be shown.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Null playbacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoResultMeansNoPlayback()
    {
        Assert.Null(Turn(null, null, null).Playback);
        using var folder = new TemporaryFolder();
        string path = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map, 1)).AddResult(1, new Dictionary<string, object?>()).Write(folder.Path);
        Assert.Null(MatchRecording.Open(path, CancellationToken.None).ReadTurn(0, Map).Playback);
    }

    /// <summary>A turn after a battle starts its animation from the newest snapshot of the turn before.</summary>
    /// <remarks>
    /// <para>Purpose: Units lost in the battle are gone when the animation starts.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The view before has one unit fewer than the first snapshot of its turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleTurnStartsFromItsNewestSnapshot()
    {
        using var folder = new TemporaryFolder();
        Dictionary<string, object?> newest = SnapshotFactory.Create(Map, 1);
        Remove(newest, "a1-i1");
        string path = new RecordingBuilder()
            .AddSnapshot(1, SnapshotFactory.Create(Map, 1))
            .AddSnapshot(1, newest)
            .AddResult(1, new Dictionary<string, object?> { ["humanMoves"] = new List<object>() })
            .AddSnapshot(2, SnapshotFactory.Create(Map, 2))
            .Write(folder.Path);

        MatchRecording recording = MatchRecording.Open(path, CancellationToken.None);

        Assert.Equal(recording.ReadTurn(0, Map).View.OtherUnits.Length - 1, recording.ReadTurn(1, Map).ViewBefore!.OtherUnits.Length);
    }

    /// <summary>A hex of another map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a hex that Western Europe lacks.</para>
    /// <para>When to use: By <see cref="UnreadableResultsAreSkipped"/>.</para>
    /// <para>Expected outcome: The first home hex of the Caribbean.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class HexDifferentMap
    {
        /// <summary>Gets the hex text.</summary>
        /// <remarks>
        /// <para>Purpose: The foreign hex.</para>
        /// <para>When to use: By the test.</para>
        /// <para>Expected outcome: An H3 text that Western Europe lacks.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public string Hex { get; } = GameMapLoader.Load(PackFolder.Root(), "caribbean").Homes[0].Hexes[0].ToString();
    }
}
