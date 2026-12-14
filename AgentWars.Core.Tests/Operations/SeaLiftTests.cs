using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the lift terrain, the sea lift force and the sea operation candidates on a real map.</summary>
/// <remarks>
/// <para>Purpose: Proves, on the Western Europe start, the invariants that the reference's tests prove on small fixtures: the boarding and landing hexes, the sailing turns, the force a port can field and the candidates built from it.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaLiftTests
{
    /// <summary>The match setup of the Western Europe cases, as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map, the two homes, one human and one AI seat, no bonuses and a January start.</para>
    /// <para>When to use: Read by the helper that starts the match.</para>
    /// <para>Expected outcome: The JSON text of that setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Match = """{"mapId":"western_europe","homes":["southern_france","northern_france_belgium"],"kinds":["human","ai"],"levels":["off","off","off","off"],"startMonth":1}""";

    /// <summary>Boarding and landing follow the rules of the transport hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the embark and debark case: a coast is open to both, a plains hex without a port is open to neither, and a ship may stand on a coast and not on plains.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The answers listed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void BoardingAndLandingFollowTheTransportHexes()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        var terrain = AllUnits(map, state, seat);
        HexCell coast = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Coastal).Cell;
        HexCell plains = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Plains && hex.Infrastructure.Seaports == 0).Cell;

        Assert.True(terrain.EmbarkLegal(coast));
        Assert.True(terrain.DebarkLegal(coast));
        Assert.True(terrain.ShipCanEnter(coast));
        Assert.False(terrain.EmbarkLegal(plains));
        Assert.False(terrain.DebarkLegal(plains));
        Assert.False(terrain.ShipCanEnter(plains));
        Assert.False(terrain.EmbarkLegal(HexCell.Parse("8001fffffffffff")));
    }

    /// <summary>A sailing counts the turns of a two-hex ship and a same-hex query costs nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sailing case: a same-hex query is 0 and is not counted, a water route takes its hex distance over two rounded up, and a hex on land is unreachable.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The turns listed, with the route checks counted for the two real searches.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASailingCountsTheTurnsOfATwoHexShip()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        var terrain = AllUnits(map, state, seat);
        (HexCell from, HexCell to) = TwoSeaHexes(map, 4);
        HexCell plains = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Plains && hex.Infrastructure.Seaports == 0).Cell;

        Assert.Equal(0, terrain.SailTurns(from, from));
        Assert.Equal(0, terrain.RouteChecks);
        Assert.Equal(2, terrain.SailTurns(from, to));
        Assert.Equal(1, terrain.RouteChecks);
        Assert.Null(terrain.SailTurns(from, plains));
        Assert.Equal(2, terrain.RouteChecks);
    }

    /// <summary>The arrival measure avoids the units of other sides except at the two ends.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the arrival case: with an enemy on the destination the arrival equals the plain sailing, and with the enemy on a hex that the plain route crosses the arrival is not shorter.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal turns at the ends, and at least the plain turns across a blocked hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheArrivalMeasureAvoidsOtherSidesExceptAtTheEnds()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        (HexCell from, HexCell to) = TwoSeaHexes(map, 6);
        HexCell middle = HexGrid.Disk(from, 1).First(cell => cell != from && map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water);
        MatchState atEnd = WithEnemy(state, seat, to);
        MatchState inTheWay = WithEnemy(state, seat, middle);
        var plain = AllUnits(map, state, seat);
        var ends = AllUnits(map, atEnd, seat);
        var blocked = AllUnits(map, inTheWay, seat);

        Assert.Equal(plain.SailTurns(from, to), ends.ArrivalSailTurns(from, to));
        Assert.Equal(plain.SailTurns(from, to), blocked.SailTurns(from, to));
        Assert.True(blocked.ArrivalSailTurns(from, to) is null || blocked.ArrivalSailTurns(from, to) >= plain.SailTurns(from, to));
        Assert.Equal(plain.SailTurns(middle, to), blocked.ArrivalSailTurns(middle, to));
        Assert.Equal(1, blocked.EnemyUnitsWithin(middle, 0));
        Assert.Equal(0, plain.EnemyUnitsWithin(middle, 0));
    }

    /// <summary>Landing hexes are open to unloading and to ships, and keep the code order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the landing case on every coastal hex of an enemy home.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each landing hex lies within one hex of the city, is open to both and has the code order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void LandingHexesAreOpenToUnloadingAndToShips()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        var terrain = AllUnits(map, state, seat);
        int checkedCities = 0;
        foreach (HexCell city in state.Seats.Where(candidate => candidate.Id != seat).SelectMany(candidate => candidate.Home.Hexes).Take(200))
        {
            ImmutableArray<HexCell> landings = terrain.LandingHexes(city);
            Assert.Equal(landings.Order(), landings);
            Assert.All(landings, landing => Assert.True(terrain.DebarkLegal(landing) && terrain.ShipCanEnter(landing) && HexRange.IsWithin(city, landing, 1)));
            checkedCities += landings.IsEmpty ? 0 : 1;
        }

        Assert.True(checkedCities > 0, "some home hex of the other seat has a landing hex");
    }

    /// <summary>The force and the candidates keep their limits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the force and candidate cases on a staged port: four infantry and a ship stand on a seaport the seat holds, so the force takes two or more of them, the ship carries them, every candidate sails from the port with the units of the force, and the menu holds at most five.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The limits listed, and the same force when a unit is protected.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheForceAndTheCandidatesKeepTheirLimits()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        HexCell port = state.Control.Where(pair => pair.Value.Seat == seat).Select(pair => pair.Key)
            .First(cell => map.Hexes[cell].Infrastructure.Seaports > 0 && map.Hexes[cell].Terrain != TerrainKind.Water);
        MatchState staged = Staged(state, seat, port, 4);
        CommanderView view = CommanderView.For(map, staged, seat);
        var terrain = new LiftTerrain(view, view.State.Units);
        SeaLiftForceInput input = new()
        {
            View = view,
            Terrain = terrain,
            Active = [],
            ProtectedUnitIds = new HashSet<UnitId>(),
            GroundShare = new SeaLiftGroundShare(false, null, false),
        };

        SeaLiftForce? force = SeaOperationCandidates.BuildForce(input);

        Assert.NotNull(force);
        Assert.True(force.Units.Length >= OperationRules.MinGroundUnits);
        Assert.True(force.Ships.Length >= LiftRules.ShipsNeeded(force.Units.Select(unit => unit.Type)));
        Assert.All(force.Units, unit => Assert.Equal(seat, unit.Owner.Seat));
        Assert.Null(SeaOperationCandidates.BuildForce(input with { EligibleUnitIds = new HashSet<UnitId> { force.Units[0].Id } }));
        UnitId stranded = force.Units[0].Id;
        SeaLiftForce? without = SeaOperationCandidates.BuildForce(input with { ProtectedUnitIds = new HashSet<UnitId> { stranded } });
        Assert.True(without is null || !without.Units.Any(unit => unit.Id == stranded));
        Assert.Null(SeaOperationCandidates.BuildForce(input with { ProtectedUnitIds = new HashSet<UnitId>(staged.Units.Where(unit => unit.Owner.Seat == seat && unit.Type == UnitType.Naval).Select(unit => unit.Id)) }));

        ImmutableArray<OperationCandidate> candidates = SeaOperationCandidates.List(new SeaCandidateInput
        {
            View = view,
            Terrain = terrain,
            Active = [],
            ProtectedUnitIds = new HashSet<UnitId>(),
            HasCampaignPlan = false,
        });

        Assert.InRange(candidates.Length, 1, OperationRules.MenuSize);
        Assert.All(candidates, candidate =>
        {
            Assert.Equal(OperationChoiceMethod.Sea, candidate.Method);
            Assert.Equal(force.Port, candidate.Muster);
            Assert.Equal(force.Units.Select(unit => unit.Id), candidate.Units);
            Assert.Equal(force.Ships.Select(ship => ship.Id), candidate.Carriers);
            Assert.Contains(candidate.Landing, terrain.LandingHexes(candidate.Objective));
            Assert.Equal(candidate.Defenders == 0, candidate.Clear);
        });
        Assert.Equal(candidates.Where(candidate => candidate.Clear).Concat(candidates.Where(candidate => !candidate.Clear)), candidates);
        Assert.Single(SeaOperationCandidates.List(new SeaCandidateInput
        {
            View = view,
            Terrain = terrain,
            Active = [],
            ProtectedUnitIds = new HashSet<UnitId>(),
            HasCampaignPlan = false,
            OnlyObjective = candidates[0].Objective,
        }));
    }

    /// <summary>Operations claim their units and ships.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the claimed-units case: units and ships in a running operation are left out of a new force.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No force when the only ship is claimed, and no claimed unit in the force otherwise.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OperationsClaimTheirUnitsAndShips()
    {
        (GameMap map, MatchState state, SeatId seat) = Start();
        HexCell port = state.Control.Where(pair => pair.Value.Seat == seat).Select(pair => pair.Key)
            .First(cell => map.Hexes[cell].Infrastructure.Seaports > 0 && map.Hexes[cell].Terrain != TerrainKind.Water);
        MatchState staged = Staged(state, seat, port, 6);
        CommanderView view = CommanderView.For(map, staged, seat);
        MatchUnit[] ships = [.. staged.Units.Where(unit => unit.Owner.Seat == seat && unit.Type == UnitType.Naval)];
        MatchUnit[] infantry = [.. staged.Units.Where(unit => unit.Owner.Seat == seat && unit.Type == UnitType.Infantry && unit.Cell == port)];
        Operation Claim(IEnumerable<UnitId> units, IEnumerable<UnitId> carriers) => new()
        {
            Id = "opponent-op1",
            Method = OperationMethod.Sea,
            Objective = port,
            Muster = port,
            Units = [.. units],
            Carriers = [.. carriers],
            Phase = OperationPhase.Muster,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };

        SeaLiftForceInput input = new()
        {
            View = view,
            Terrain = new LiftTerrain(view, view.State.Units),
            Active = [],
            ProtectedUnitIds = new HashSet<UnitId>(),
            GroundShare = new SeaLiftGroundShare(false, null, false),
        };

        Assert.Null(SeaOperationCandidates.BuildForce(input with { Active = [Claim([], ships.Select(ship => ship.Id))] }));
        SeaLiftForce? rest = SeaOperationCandidates.BuildForce(input with { Active = [Claim([infantry[0].Id], [])] });
        Assert.True(rest is null || !rest.Units.Any(unit => unit.Id == infantry[0].Id));
    }

    /// <summary>Builds the terrain that reads every unit of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain the sea planning uses.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The terrain of the seat's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that plans.</param>
    private static LiftTerrain AllUnits(GameMap map, MatchState state, SeatId seat) => new(CommanderView.For(map, state, seat), state.Units);

    /// <summary>Builds the start of the Western Europe match.</summary>
    /// <remarks>
    /// <para>Purpose: One state for the cases of this class.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The map, the state and the second seat, which is a commander's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, SeatId Seat) Start()
    {
        (GameMap map, MatchState state) = CombatStates.Start(JsonDocument.Parse(Match).RootElement, 1);
        return (map, state, state.Seats[1].Id);
    }

    /// <summary>Adds a unit of another seat to the match.</summary>
    /// <remarks>
    /// <para>Purpose: Places an enemy where a case needs one.</para>
    /// <para>When to use: By the sailing cases.</para>
    /// <para>Expected outcome: The state with one more infantry unit of the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that plans, which the enemy is not.</param>
    /// <param name="cell">Where the enemy stands.</param>
    private static MatchState WithEnemy(MatchState state, SeatId seat, HexCell cell)
    {
        MatchSeat other = state.Seats.First(candidate => candidate.Id != seat);
        return state with { Units = state.Units.Add(Placed(other, UnitType.Infantry, 900, cell)) };
    }

    /// <summary>Stands infantry and a ship on a port.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a force that can sail: the ship stands on the port, a land seaport that a ship may occupy, and the infantry beside it.</para>
    /// <para>When to use: By the force and candidate cases.</para>
    /// <para>Expected outcome: The state with the added units, and the seat's other ships and infantry moved far from the port are not needed because the cap is the seat's whole count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that sails.</param>
    /// <param name="port">The port.</param>
    /// <param name="infantry">How many infantry units to add.</param>
    private static MatchState Staged(MatchState state, SeatId seat, HexCell port, int infantry)
    {
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat != seat || unit.Type is UnitType.Air or UnitType.Missile)] };
        List<MatchUnit> added = [Placed(own, UnitType.Naval, 900, port)];
        added.AddRange(Enumerable.Range(0, infantry).Select(index => Placed(own, UnitType.Infantry, 901 + index, port)));
        return without with { Units = without.Units.AddRange(added) };
    }

    /// <summary>Makes a unit with a high ordinal that no start unit uses.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the units that the cases add.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The owner.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The unit's ordinal.</param>
    /// <param name="cell">Where it stands.</param>
    private static MatchUnit Placed(MatchSeat seat, UnitType type, int ordinal, HexCell cell) =>
        new(new UnitId(seat.Code, type, ordinal), Owner.Of(seat.Id), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>Finds two water hexes at a hex distance that a ship can sail.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the sailing cases a route over open water.</para>
    /// <para>When to use: By the sailing cases.</para>
    /// <para>Expected outcome: Two water hexes whose straight line is all water, the given number of hexes apart.</para>
    /// <para>Exceptions: Throws when the map has no such pair.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="distance">The hex distance.</param>
    private static (HexCell From, HexCell To) TwoSeaHexes(GameMap map, int distance)
    {
        foreach (HexCell from in map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Water).Select(hex => hex.Cell))
        {
            foreach (HexCell cell in HexGrid.Disk(from, distance))
            {
                if (HexRange.Distance(from, cell) == distance && HexLines.StraightPath(from, cell) is { } line
                    && line.All(step => map.Hexes.TryGetValue(step, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water))
                {
                    return (from, cell);
                }
            }
        }

        throw new InvalidOperationException("The map has no two water hexes that far apart.");
    }
}
