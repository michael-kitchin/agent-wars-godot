using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Tests route planning on small boards.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's path, turn split, avoidance and refusal cases that fit the port's types.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RoutePlannerTests
{
    /// <summary>A disk of land hexes around the center.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a board with several equally short paths.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 37 hexes of radius 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="traits">The traits of the hexes that have any, by cell.</param>
    private static MovementGround LandDisk(Dictionary<HexCell, HexTraits>? traits = null) =>
        MovementBoard.Create(HexGrid.Disk(MovementBoard.Center, 3).Select(cell => MovementBoard.Land(cell, traits is not null && traits.TryGetValue(cell, out HexTraits found) ? found : default)));

    /// <summary>The cell at the far edge of the disk, three steps from the center.</summary>
    /// <remarks>
    /// <para>Purpose: A destination whose path has four cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A cell three steps from the center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static HexCell Far() => HexGrid.Disk(MovementBoard.Center, 3).First(cell => HexRange.Distance(MovementBoard.Center, cell) == 3);

    /// <summary>A path is cut into turns of the unit's range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the single-step, multi-turn and exact-budget cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three turns for infantry and two for armor over three steps, one for one step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APathIsCutIntoTurnsOfTheUnitsRange()
    {
        MovementGround ground = LandDisk();
        Route infantry = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Infantry, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Route!;
        Route armor = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Armor, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Armor) }).Route!;
        HexCell next = HexGrid.Disk(MovementBoard.Center, 1).First(cell => cell != MovementBoard.Center);
        Route single = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Infantry, MovementBoard.Center, next) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Route!;

        Assert.Equal(4, infantry.Cells.Length);
        Assert.Equal(3, infantry.Turns);
        Assert.Equal(infantry.Cells[1], infantry.NextMove);
        Assert.Equal(2, armor.Turns);
        Assert.Equal(armor.Cells[2], armor.TurnEnds[0]);
        Assert.Equal(Far(), armor.TurnEnds[1]);
        Assert.Equal(1, single.Turns);
        Assert.Equal(next, single.NextMove);
        Assert.Empty(single.Warnings);
    }

    /// <summary>Armor ends a turn on a hex that stops it, and a stop on the origin is exempt.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the armor stop turn cases. The search ignores the stop and only the split into turns uses it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first turn ends on the stop hex instead of one hex later, and with the stop on the origin the turns are those of plain terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorEndsATurnOnAStopHexAndTheOriginIsExempt()
    {
        MovementGround plain = LandDisk();
        ImmutableArray<HexCell> path = RoutePlanner.Plan(plain, new RouteRequest(UnitType.Armor, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Armor) }).Route!.Cells;
        var stopMiddle = new Dictionary<HexCell, HexTraits> { [path[1]] = new HexTraits(true, false, false) };
        Route stopped = RoutePlanner.Plan(LandDisk(stopMiddle), new RouteRequest(UnitType.Armor, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Armor) }).Route!;
        Assert.Equal(path, stopped.Cells);
        Assert.Equal(2, stopped.Turns);
        Assert.Equal(path[1], stopped.TurnEnds[0]);
        Assert.Equal(path[2], RoutePlanner.Plan(plain, new RouteRequest(UnitType.Armor, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Armor) }).Route!.TurnEnds[0]);

        var stopOrigin = new Dictionary<HexCell, HexTraits> { [MovementBoard.Center] = new HexTraits(false, false, true) };
        Assert.Equal(2, RoutePlanner.Plan(LandDisk(stopOrigin), new RouteRequest(UnitType.Armor, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Armor) }).Route!.Turns);
    }

    /// <summary>A unit that is already at its destination has an empty route and a warning.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the single-hex case, with the reference's text.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No cells, no turns, the origin as the next move and the already-there warning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitAlreadyThereGetsAnEmptyRoute()
    {
        Route route = RoutePlanner.Plan(LandDisk(), new RouteRequest(UnitType.Infantry, MovementBoard.Center, MovementBoard.Center) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Route!;
        Assert.Empty(route.Cells);
        Assert.Equal(0, route.Turns);
        Assert.Equal(MovementBoard.Center, route.NextMove);
        Assert.Equal(["Destination resolves to the unit's current hex at map resolution; choose a more distant coordinate to move."], route.Warnings);
    }

    /// <summary>A route goes around avoided hexes, and says so when it cannot.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the blocked-hex cases: an avoided hex on the path is gone around, the destination is never avoided, and a route that cannot avoid is planned again with a warning.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A different path without a warning, the same path when only the destination is avoided, and the warning when every way is blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARouteGoesAroundAvoidedHexesAndWarnsWhenItCannot()
    {
        MovementGround ground = LandDisk();
        var request = new RouteRequest(UnitType.Infantry, MovementBoard.Center, Far()) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) };
        ImmutableArray<HexCell> direct = RoutePlanner.Plan(ground, request).Route!.Cells;

        Route around = RoutePlanner.Plan(ground, request with { Avoided = [direct[1]] }).Route!;
        Assert.DoesNotContain(direct[1], around.Cells);
        Assert.Empty(around.Warnings);

        Assert.Equal(direct, RoutePlanner.Plan(ground, request with { Avoided = [Far()] }).Route!.Cells);

        ImmutableHashSet<HexCell> wall = [.. HexGrid.Disk(MovementBoard.Center, 1).Where(cell => cell != MovementBoard.Center)];
        Route through = RoutePlanner.Plan(ground, request with { Avoided = wall }).Route!;
        Assert.Equal(direct, through.Cells);
        Assert.Equal(["Route passes through enemy-occupied hexes - avoidance was not possible."], through.Warnings);
    }

    /// <summary>A destination without a land mass, or on another one, is refused with a hint.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's no-path hints for land units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The refusal text with the hint for a hex without a land mass and for one on another land mass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALandUnitIsRefusedWithAHint()
    {
        HexCell water = HexGrid.Disk(MovementBoard.Center, 1).First(cell => cell != MovementBoard.Center);
        HexCell island = HexGrid.Disk(MovementBoard.Center, 1).Last();
        MovementGround ground = MovementBoard.Create(
        [
            MovementBoard.Land(MovementBoard.Center),
            MovementBoard.Water(water),
            new StrategicHex(island, TerrainKind.Plains, HexRole.MemberLand, new LandMass(0, [2], []), default),
        ]);

        string? noMass = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Infantry, MovementBoard.Center, water) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Problem;
        string? otherMass = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Infantry, MovementBoard.Center, island) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Problem;

        Assert.Equal("No path exists - destination is impassable for this unit type or unreachable. Destination has no continent or large-island land mass; land units cannot move there.", noMass);
        Assert.Equal("No path exists - destination is impassable for this unit type or unreachable. No path found (destination may be on a different land mass).", otherMass);
    }

    /// <summary>A ship on a seaport leaves by one hex in its first turn, and a ship on land has no route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first-turn egress case and the start refusal.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first turn ends one hex out with the egress warning, a seaport with no open neighbor is refused, and a ship on plain land is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipOnASeaportLeavesByOneHexAndAShipOnLandHasNoRoute()
    {
        HexCell port = MovementBoard.Center;
        ImmutableArray<HexCell> ring = [.. HexGrid.Disk(port, 1).Where(cell => cell != port)];
        HexCell far = HexGrid.Disk(ring[0], 1).First(cell => cell != ring[0] && cell != port && !ring.Contains(cell));
        MovementGround sea = MovementBoard.Create([MovementBoard.Land(port, seaports: 1), MovementBoard.Water(ring[0]), MovementBoard.Water(far)]);
        Route route = RoutePlanner.Plan(sea, new RouteRequest(UnitType.Naval, port, far) { Range = OneTurnMoves.RangeOf(UnitType.Naval) }).Route!;
        Assert.Equal([port, ring[0], far], route.Cells);
        Assert.Equal([ring[0], far], route.TurnEnds);
        Assert.Equal(["Naval unit starts on a seaport land hex; first step is an adjacent water/coastal egress."], route.Warnings);

        MovementGround trapped = MovementBoard.Create([MovementBoard.Land(port, seaports: 1), MovementBoard.Land(ring[0])]);
        Assert.Equal("No path exists - seaport naval units require an adjacent water/coastal hex.", RoutePlanner.Plan(trapped, new RouteRequest(UnitType.Naval, port, ring[0]) { Range = OneTurnMoves.RangeOf(UnitType.Naval) }).Problem);

        MovementGround dry = MovementBoard.Create([MovementBoard.Land(port), MovementBoard.Water(ring[0])]);
        Assert.Equal("No path exists - naval units must start on water/coastal hexes.", RoutePlanner.Plan(dry, new RouteRequest(UnitType.Naval, port, ring[0]) { Range = OneTurnMoves.RangeOf(UnitType.Naval) }).Problem);
    }

    /// <summary>A ship sent to land goes to the nearest water that it can reach.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the redirect case, with its warning, and the already-at-the-redirected-hex text.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The route ends at the water hex nearest to the land hex, with the redirect warning, and a ship already there gets the other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipSentToLandGoesToTheNearestReachableWater()
    {
        HexCell middle = MovementBoard.Center;
        ImmutableArray<HexCell> ring = [.. HexGrid.Disk(middle, 1).Where(cell => cell != middle)];
        HexCell shore = ring[0];
        HexCell ship = ring[3];
        MovementGround ground = MovementBoard.Create([MovementBoard.Water(middle), MovementBoard.Water(ship), MovementBoard.Land(shore)]);

        Route route = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Naval, ship, shore) { Range = OneTurnMoves.RangeOf(UnitType.Naval) }).Route!;
        Route stay = RoutePlanner.Plan(ground, new RouteRequest(UnitType.Naval, middle, shore) { Range = OneTurnMoves.RangeOf(UnitType.Naval) }).Route!;
        Assert.Equal(middle, route.Destination);
        Assert.Equal([ship, middle], route.Cells);
        Assert.Equal(["Destination was land; route is to the nearest reachable water/coastal hex to that position (naval cannot move onto pure land)."], route.Warnings);
        Assert.Empty(stay.Cells);
        Assert.Equal(["Unit is already at the nearest water/coastal hex to that land position; no movement this turn."], stay.Warnings);
    }
}
