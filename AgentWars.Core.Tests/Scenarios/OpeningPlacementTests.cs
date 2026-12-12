using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests the opening placement and the extra unit.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's region seeding, extra unit and placement side cases, and adds the tie and shared home cases.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningPlacementTests
{
    /// <summary>The caps of a small match.</summary>
    /// <remarks>
    /// <para>Purpose: The baseline caps.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 12, 8, 8, 6, 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitCaps Small = UnitCaps.ForSize(GameSize.Small);

    /// <summary>Makes seats for the homes of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Seat n is a human or an AI of home n, in order.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<MatchSeat> SeatsFor(GameMap map, int count) =>
        SeatResolution.Resolve(map, new NewMatchRequest(new MatchSettings(GameSize.Small, new(Core.Outcomes.VictoryRule.LastSideStanding, null), false),
            [.. Enumerable.Range(0, count).Select(index => new SeatRequest(index == 0 ? SeatKind.Human : SeatKind.Ai, $"home{index + 1}"))], 1), 1, new Core.Randomness.SeededRandomSources());

    /// <summary>Counts the units of a type in a plan.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the planned units.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int Count(ImmutableArray<PlannedUnit> plan, UnitType type) => plan.Count(unit => unit.Type == type);

    /// <summary>A standard home gets one infantry, two armor, one naval and an extra air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The sacrifice removes one infantry, and the airport takes the extra unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The counts and the airport hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandardHomeGetsTheBaselineAndAnAirUnit()
    {
        GameMap map = TestMaps.Create();

        ImmutableArray<ImmutableArray<PlannedUnit>> plans = OpeningPlacement.Plan(map, SeatsFor(map, 4), Small);

        Assert.All(plans, plan =>
        {
            Assert.Equal([1, 2, 1, 1], [Count(plan, UnitType.Infantry), Count(plan, UnitType.Armor), Count(plan, UnitType.Naval), Count(plan, UnitType.Air)]);
            Assert.Equal(plan[^1].Cell, plan.Single(unit => unit.Type == UnitType.Naval).Cell);
        });
        Assert.Equal(map.Homes[0].Hexes[0], plans[0].Single(unit => unit.Type == UnitType.Air).Cell);
    }

    /// <summary>Every unit stays inside its seat's home and no hex holds two seats.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the units stay inside their groups case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Units on home hexes only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsStayInsideTheirOwnHomes()
    {
        GameMap map = TestMaps.Create();
        ImmutableArray<MatchSeat> seats = SeatsFor(map, 4);

        ImmutableArray<ImmutableArray<PlannedUnit>> plans = OpeningPlacement.Plan(map, seats, Small);

        for (int index = 0; index < seats.Length; index++)
        {
            Assert.All(plans[index], unit => Assert.Contains(unit.Cell, seats[index].Home.Hexes));
        }
    }

    /// <summary>A home without a naval candidate turns its ship into an armor and an infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the substitution.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two infantry and three armor, less one infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeWithoutSeaGetsLandUnitsInsteadOfAShip()
    {
        GameMap map = TestMaps.WithHomeTerrain(TestMaps.Create(), TerrainKind.Plains);

        ImmutableArray<PlannedUnit> plan = OpeningPlacement.Plan(map, SeatsFor(map, 2), Small)[0];

        Assert.Equal([2, 3, 0], [Count(plan, UnitType.Infantry), Count(plan, UnitType.Armor), Count(plan, UnitType.Naval)]);
    }

    /// <summary>A home without a land candidate turns every land unit into a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the substitution.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Naval units only, less one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeWithoutLandGetsOnlyShips()
    {
        GameMap map = TestMaps.WithHomeTerrain(TestMaps.Create(), TerrainKind.Water);

        ImmutableArray<PlannedUnit> plan = OpeningPlacement.Plan(map, SeatsFor(map, 2), Small)[0];

        Assert.Equal(4, Count(plan, UnitType.Naval));
        Assert.Equal(0, Count(plan, UnitType.Infantry) + Count(plan, UnitType.Armor));
    }

    /// <summary>Units over the cap are dropped from the end of each type.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the trim.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One infantry that the extra unit fills, one armor, and no naval or air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsOverTheCapAreDropped()
    {
        GameMap map = TestMaps.Create();

        ImmutableArray<PlannedUnit> plan = OpeningPlacement.Plan(map, SeatsFor(map, 2), new UnitCaps(1, 1, 0, 0, 0))[0];

        Assert.Equal([1, 1, 0, 0], [Count(plan, UnitType.Infantry), Count(plan, UnitType.Armor), Count(plan, UnitType.Naval), Count(plan, UnitType.Air)]);
    }

    /// <summary>A home of two equally distant hexes puts the lower cell first.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the tie rule, apart from the one hex that the reference ranks first.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The lower of the two cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoEquallyDistantHexesPutTheLowerCellFirst()
    {
        GameMap map = TestMaps.WithHomeTerrain(TestMaps.Create(homes: 2, hexesPerHome: 2), TerrainKind.Plains);

        ImmutableArray<PlannedUnit> plan = OpeningPlacement.Plan(map, SeatsFor(map, 2), Small)[0];

        Assert.Equal(map.Homes[0].Hexes.Min(), plan.First(unit => unit.Type == UnitType.Infantry).Cell);
    }

    /// <summary>A seat that finds only hexes held by another seat is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the throw case, with two seats on one home.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: InvalidOperationException naming the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithOnlyHeldHexesIsRefused()
    {
        GameMap map = TestMaps.Create();
        GameMap shared = map with { Homes = [map.Homes[0], map.Homes[0] with { Id = "twin" }] };
        ImmutableArray<MatchSeat> seats = SeatResolution.Resolve(shared, new NewMatchRequest(
            new MatchSettings(GameSize.Small, new(Core.Outcomes.VictoryRule.LastSideStanding, null), false), [new(SeatKind.Ai, "home1"), new(SeatKind.Ai, "twin")], 1), 1, new Core.Randomness.SeededRandomSources());

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => OpeningPlacement.Plan(shared, seats, Small));

        Assert.Contains("seat2", error.Message, StringComparison.Ordinal);
    }

    /// <summary>The extra unit is air on an airport, then armor, infantry and naval as room runs out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the five extra unit cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first type that fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtraUnitFallsBackThroughTheTypes()
    {
        GameMap map = TestMaps.Create();
        List<SpawnCandidate> home = SpawnCandidate.ForHome(map, map.Homes[0]);
        HashSet<HexCell> used = [];
        PlannedUnit Choose(UnitCaps caps, params PlannedUnit[] planned)
        {
            PlannedUnit? chosen = FlexUnitPlacement.Choose(home, map, used, planned, caps);
            return chosen ?? new PlannedUnit(UnitType.Missile, map.Homes[0].Hexes[0]);
        }

        PlannedUnit[] Filled(UnitType type, int count) => [.. Enumerable.Repeat(new PlannedUnit(type, home[0].Cell), count)];

        Assert.Equal(UnitType.Air, Choose(Small).Type);
        Assert.Equal(UnitType.Armor, Choose(Small with { Air = 0 }).Type);
        Assert.Equal(UnitType.Infantry, Choose(Small with { Air = 0 }, Filled(UnitType.Armor, Small.Armor)).Type);
        Assert.Equal(UnitType.Naval, Choose(Small with { Air = 0 }, [.. Filled(UnitType.Armor, Small.Armor), .. Filled(UnitType.Infantry, Small.Infantry)]).Type);
        Assert.Equal(UnitType.Missile, Choose(new UnitCaps(0, 0, 0, 0, 0)).Type);
    }

    /// <summary>The extra unit takes the first hex that no unit stands on, or the first of all.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the used hex rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A free hex, then the first hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtraUnitPrefersAnUnusedHex()
    {
        GameMap map = TestMaps.WithHomeTerrain(TestMaps.Create(), TerrainKind.Plains);
        List<SpawnCandidate> home = SpawnCandidate.ForHome(map, map.Homes[0]);
        PlannedUnit? first = FlexUnitPlacement.Choose(home, map, new HashSet<HexCell>(), [], Small with { Air = 0 });
        Assert.NotNull(first);

        PlannedUnit? second = FlexUnitPlacement.Choose(home, map, new HashSet<HexCell> { first.Cell }, [], Small with { Air = 0 });
        PlannedUnit? all = FlexUnitPlacement.Choose(home, map, home.Select(candidate => candidate.Cell).ToHashSet(), [], Small with { Air = 0 });

        Assert.NotNull(second);
        Assert.NotEqual(first.Cell, second.Cell);
        Assert.Equal(first.Cell, all?.Cell);
    }
}
