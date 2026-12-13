using AgentWars.Core.Combat;
using AgentWars.Core.Seats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Tests boarding inside a turn: when it happens relative to the moves and to missiles and strikes.</summary>
/// <remarks>
/// <para>Purpose: Proves that boarding orders are applied when the turn opens, so a ship takes its new cargo along and a strike that kills the ship kills the cargo with it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BoardingTurnTests
{
    /// <summary>A random source that gives every die its lowest face.</summary>
    /// <remarks>
    /// <para>Purpose: Makes every shot a hit, so a case does not depend on a seed.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Every stream answers 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class LowestFaces : IRandomSources
    {
        /// <summary>Opens a stream that always answers 0.</summary>
        /// <remarks>
        /// <para>Purpose: Implements the source list.</para>
        /// <para>When to use: By the combat code.</para>
        /// <para>Expected outcome: A scripted source.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="stream">The stream.</param>
        public IRandomSource Open(RandomSequence stream) => new ScriptedRandomSource(0.0);
    }

    /// <summary>Finds a coastal hex that touches the sea and one of its water neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: A harbor where a ship can load and sail in one turn.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The harbor and a water hex next to it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static (HexCell Harbor, HexCell Sea) Harbor(CombatScene scene)
    {
        bool IsWater(HexCell cell) => scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        HexCell harbor = scene.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order().First(cell => HexGrid.Disk(cell, 1).Any(IsWater));
        return (harbor, HexGrid.Disk(harbor, 1).First(IsWater));
    }

    /// <summary>Finds a coastal hex that touches the sea and land.</summary>
    /// <remarks>
    /// <para>Purpose: A harbor where a unit can board, and a land hex that it can walk to.</para>
    /// <para>When to use: By the cases that give a unit a move as well as a boarding.</para>
    /// <para>Expected outcome: The harbor, a water hex next to it and a land hex next to it.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static (HexCell Harbor, HexCell Sea, HexCell Land) HarborWithLand(CombatScene scene)
    {
        bool IsWater(HexCell cell) => scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        bool IsLand(HexCell cell) => scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell harbor = scene.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .First(cell => HexGrid.Disk(cell, 1).Any(IsWater) && HexGrid.Disk(cell, 1).Any(other => other != cell && IsLand(other)));
        return (harbor, HexGrid.Disk(harbor, 1).First(IsWater), HexGrid.Disk(harbor, 1).First(other => other != harbor && IsLand(other)));
    }

    /// <summary>A unit boards and sails with its ship on the same turn.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding comes before the moves, so the cargo follows the ship that leaves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship and the infantry end on the water hex and the infantry rides on the ship.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AUnitBoardsAndSailsWithItsShipOnTheSameTurn()
    {
        var scene = new CombatScene(2);
        (HexCell harbor, HexCell sea) = Harbor(scene);
        MatchUnit ship = scene.Place(1, UnitType.Naval, harbor);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, harbor);
        var orders = new List<(Owner Owner, OrderSet Orders)>
        {
            (scene.OwnerOf(1), new OrderSet { Boardings = [new BoardingOrder(infantry.Id, ship.Id)], Moves = [new AgentWars.Core.Movement.UnitMove(ship.Id, sea)] }),
        };

        CombatLedger ledger = TurnCombat.Resolve(scene.Map, scene.State, orders, new SeededRandomSources());

        MatchUnit sailed = ledger.State.Units.First(unit => unit.Id == infantry.Id);
        Assert.Equal((sea, ship.Id), (sailed.Cell, sailed.Carrier));
        Assert.Equal(sea, ledger.State.Units.First(unit => unit.Id == ship.Id).Cell);
    }

    /// <summary>A row that is no longer legal when the turn opens does nothing, and so does a row of Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are checked again at the start of the turn, so a plan that was legal when it was given cannot board a unit that moved away.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit stays ashore.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARowThatIsNoLongerLegalDoesNothing()
    {
        var scene = new CombatScene(2);
        (HexCell harbor, HexCell sea) = Harbor(scene);
        MatchUnit ship = scene.Place(1, UnitType.Naval, harbor);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, scene.Land(3));
        var orders = new List<(Owner Owner, OrderSet Orders)> { (scene.OwnerOf(1), new OrderSet { Boardings = [new BoardingOrder(infantry.Id, ship.Id)], Moves = [new AgentWars.Core.Movement.UnitMove(ship.Id, sea)] }) };

        CombatLedger ledger = TurnCombat.Resolve(scene.Map, scene.State, orders, new SeededRandomSources());

        Assert.Null(ledger.State.Units.First(unit => unit.Id == infantry.Id).Carrier);
    }

    /// <summary>A unit that boards an air carrier destroyed by an air strike on the same turn is lost with it.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding comes before missiles and strikes, so the cargo is lost as cargo of the carrier and not as a defender.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry is gone with the cause that a lost carrier gives.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatBoardsACarrierDestroyedByAStrikeIsLostWithIt()
    {
        var scene = new CombatScene(2);
        HexCell target = scene.Map.FeatureCells.Keys.Order().First(cell => CellFeatures.Count(scene.Map, scene.State, cell) is { UrbanCells: > 0, Airports: > 0 });
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && scene.Map.Hexes.ContainsKey(cell));
        MatchUnit carrier = scene.Place(1, UnitType.Air, target);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, target);
        MatchUnit striker = scene.Place(2, UnitType.Air, from);
        MatchState state = scene.State with
        {
            Infrastructure = scene.State.Infrastructure.SetItem(target, CellFeatures.Count(scene.Map, scene.State, target)).SetItem(from, new HexInfrastructure(1, 1, 1)),
        };
        var orders = new List<(Owner Owner, OrderSet Orders)>
        {
            (scene.OwnerOf(1), new OrderSet { Boardings = [new BoardingOrder(infantry.Id, carrier.Id)] }),
            (scene.OwnerOf(2), new OrderSet { AirStrikes = [new AirStrike(striker.Id, target, StrikeTarget.Units)] }),
        };

        CombatLedger ledger = TurnCombat.Resolve(scene.Map, state, orders, new LowestFaces());

        Assert.DoesNotContain(ledger.State.Units, unit => unit.Id == carrier.Id);
        Assert.Equal(LossCause.CarrierLost, Assert.Single(ledger.Losses, loss => loss.Unit == infantry.Id).Cause);
    }

    /// <summary>A human's unit with a march and a boarding order sails with its ship.</summary>
    /// <remarks>
    /// <para>Purpose: The march was merged before the unit boarded, and a human's unit aboard stays aboard.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit ends on the sea hex with its ship as carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHumansUnitWithAMarchAndABoardingSailsWithItsShip()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        (HexCell harbor, HexCell sea, HexCell inland) = HarborWithLand(scene);
        MatchUnit ship = scene.Place(1, UnitType.Naval, harbor);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, harbor);
        var orders = new List<(Owner Owner, OrderSet Orders)>
        {
            (scene.OwnerOf(1), new OrderSet { Boardings = [new BoardingOrder(infantry.Id, ship.Id)], Moves = [new AgentWars.Core.Movement.UnitMove(ship.Id, sea), new AgentWars.Core.Movement.UnitMove(infantry.Id, inland)] }),
        };

        CombatLedger ledger = TurnCombat.Resolve(scene.Map, scene.State, orders, new SeededRandomSources());

        MatchUnit sailed = ledger.State.Units.First(unit => unit.Id == infantry.Id);
        Assert.Equal((sea, ship.Id), (sailed.Cell, sailed.Carrier));
    }

    /// <summary>An AI's unit with a boarding and a move leaves with its move.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's AI unit boards first and then goes where its move says, off the carrier.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit ends on its destination with no carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAiUnitWithABoardingAndAMoveLeavesWithItsMove()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        (HexCell harbor, HexCell sea, HexCell inland) = HarborWithLand(scene);
        MatchUnit ship = scene.Place(2, UnitType.Naval, harbor);
        MatchUnit infantry = scene.Place(2, UnitType.Infantry, harbor);
        var orders = new List<(Owner Owner, OrderSet Orders)>
        {
            (scene.OwnerOf(2), new OrderSet { Boardings = [new BoardingOrder(infantry.Id, ship.Id)], Moves = [new AgentWars.Core.Movement.UnitMove(infantry.Id, inland)] }),
        };

        CombatLedger ledger = TurnCombat.Resolve(scene.Map, scene.State, orders, new SeededRandomSources());

        MatchUnit ashore = ledger.State.Units.First(unit => unit.Id == infantry.Id);
        Assert.Equal(inland, ashore.Cell);
        Assert.Null(ashore.Carrier);
    }
}
