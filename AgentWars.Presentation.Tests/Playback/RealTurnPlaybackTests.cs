using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Plays real turns and checks the script's two ends.</summary>
/// <remarks>
/// <para>Purpose: The script must start from the board before and end on the board after, for every seat, whatever the turn held.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class RealTurnPlaybackTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public RealTurnPlaybackTests(MapFixture maps) => _maps = maps;

    /// <summary>Lists what a board draws, as comparable values.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the script's piles with a board.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: Sorted tuples of unit, hex, owner and carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piles">The piles.</param>
    private static List<string> Flatten(IEnumerable<UnitPile> piles) =>
        [.. piles.SelectMany(pile => pile.Units).Select(unit => $"{unit.Id}|{unit.Cell}|{unit.Owner.Seat?.Number}|{unit.Carrier}").Order(StringComparer.Ordinal)];

    /// <summary>Several turns of a fogged three-sided match play from the board before to the board after.</summary>
    /// <remarks>
    /// <para>Purpose: At time 0 the script shows the board before and at its end the board after, for each seat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal boards at both ends of every playback that has content, and at least one that does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScriptsStartAndEndOnTheBoards()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        var random = new SeededRandomSources();
        int withContent = 0;
        for (int turn = 0; turn < 8 && state.Seats.Count(seat => seat.IsActive) > 1; turn++)
        {
            Dictionary<SeatId, OrderSet> orders = [];
            foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
            {
                CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat.Id), map);
                state = plan.Edits.Aggregate(state, (edited, edit) => SeatEdits.Apply(map, edited, seat.Id, edit).State);
                orders[seat.Id] = plan.Orders;
            }

            Dictionary<SeatId, MapBoard> before = state.Seats.Where(seat => seat.IsActive).ToDictionary(seat => seat.Id, seat => MapBoard.Create(map, MatchViewProjection.For(map, state, seat.Id), seat.Id));
            TurnResult result = StrategicTurn.Resolve(state, map, orders, random);
            foreach (SeatPlayback row in result.Playbacks)
            {
                MapBoard after = MapBoard.Create(map, MatchViewProjection.For(map, result.State, row.Seat), row.Seat);
                var script = PlaybackScript.Create(before[row.Seat], after, row.Playback);
                withContent += EndsOnTheBoards(script, before[row.Seat], after) ? 1 : 0;
            }

            state = result.State;
        }

        Assert.True(withContent > 0);
    }

    /// <summary>A turn with a boarding, a landing and a Neutral transport plays from board to board for each viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Scripted commanders use no transports, so the orders are given here: a human's infantry boards a ship that sails, an AI's unit goes ashore by its move, and a loaded Neutral ship sails by itself.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both ends of every script equal the boards, who is aboard included. The human's ship travels without a coin for its cargo, and an observer of every side sees the AI's unit travel by itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithTransportsStartsAndEndsOnTheBoards()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        bool IsWater(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        bool IsLand(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell[] harbors = [.. map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .Where(cell => HexGrid.Disk(cell, 1).Any(IsWater) && HexGrid.Disk(cell, 1).Any(other => other != cell && IsLand(other)))];
        HexCell harbor = harbors[0];
        HexCell beach = harbors[^1];
        HexCell sea = HexGrid.Disk(harbor, 1).First(IsWater);
        HexCell offshore = HexGrid.Disk(harbors[harbors.Length / 2], 1).First(IsWater);
        HexCell shore = HexGrid.Disk(beach, 1).First(other => other != beach && IsLand(other));
        Owner human = Owner.Of(new SeatId(1));
        Owner ai = Owner.Of(new SeatId(2));
        MatchUnit Placed(Owner owner, int side, UnitType type, int number, HexCell cell, UnitId? carrier = null) =>
            new(new UnitId(opening.Seats[side].Code, type, number), owner, cell, opening.Units[0].Origin, number) { Carrier = carrier };
        MatchUnit ship = Placed(human, 0, UnitType.Naval, 90, harbor);
        MatchUnit boarder = Placed(human, 0, UnitType.Infantry, 90, harbor);
        MatchUnit landingShip = Placed(ai, 1, UnitType.Naval, 90, beach);
        MatchUnit lander = Placed(ai, 1, UnitType.Infantry, 90, beach, landingShip.Id);
        MatchUnit drifter = Placed(Owner.Neutral, 1, UnitType.Naval, 91, offshore);
        MatchUnit refugee = Placed(Owner.Neutral, 1, UnitType.Infantry, 91, offshore, drifter.Id);
        MatchState state = opening with { Units = [ship, boarder, landingShip, lander, drifter, refugee] };
        Dictionary<SeatId, OrderSet> orders = new()
        {
            [new SeatId(1)] = new OrderSet { Boardings = [new BoardingOrder(boarder.Id, ship.Id)], Moves = [new UnitMove(ship.Id, sea)] },
            [new SeatId(2)] = new OrderSet { Moves = [new UnitMove(lander.Id, shore)] },
        };

        TurnResult result = StrategicTurn.Resolve(state, map, orders, new SeededRandomSources());

        MapBoard BoardOf(MatchState at, SeatId? viewer) => MapBoard.Create(map, viewer is { } seat ? MatchViewProjection.For(map, at, seat) : AllSidesView.For(map, at), viewer);
        HashSet<UnitId> MoversOf(SeatId? viewer)
        {
            TurnPlayback playback = viewer is null ? result.FullPlayback! : result.Playbacks.Single(row => row.Seat == viewer).Playback;
            var script = PlaybackScript.Create(BoardOf(state, viewer), BoardOf(result.State, viewer), playback);
            Assert.True(EndsOnTheBoards(script, BoardOf(state, viewer), BoardOf(result.State, viewer)));
            var phase = new PlaybackPhase(playback);
            return [.. script.At((phase.MovementStart + phase.MovementEnd) / 2).Movers.Select(unit => unit.Unit.Id)];
        }

        HashSet<UnitId> seenByHuman = MoversOf(new SeatId(1));
        Assert.Contains(ship.Id, seenByHuman);
        Assert.DoesNotContain(boarder.Id, seenByHuman);
        Assert.Contains(lander.Id, MoversOf(new SeatId(2)));
        HashSet<UnitId> seenByAll = MoversOf(null);
        Assert.Subset(seenByAll, new HashSet<UnitId> { ship.Id, lander.Id, drifter.Id });
        Assert.DoesNotContain(boarder.Id, seenByAll);
        Assert.DoesNotContain(refugee.Id, seenByAll);
    }

    /// <summary>Checks that a script starts on one board and ends on another.</summary>
    /// <remarks>
    /// <para>Purpose: The rule that both tests of this class check.</para>
    /// <para>When to use: For each viewer of a resolved turn.</para>
    /// <para>Expected outcome: False for a script with nothing to show, whose end is not compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The script.</param>
    /// <param name="before">The board before the turn.</param>
    /// <param name="after">The board after it.</param>
    private static bool EndsOnTheBoards(PlaybackScript script, MapBoard before, MapBoard after)
    {
        PlaybackMoment start = script.At(0);
        Assert.Equal(Flatten(before.Piles), Flatten(start.Piles.Concat(start.Movers.Select(unit => new UnitPile(unit.Unit.Cell, [unit.Unit])))));
        if (!script.HasContent)
        {
            return false;
        }

        PlaybackMoment end = script.At(script.TotalMs);
        Assert.Equal(Flatten(after.Piles), Flatten(end.Piles));
        Assert.Empty(end.Movers);
        return true;
    }
}
