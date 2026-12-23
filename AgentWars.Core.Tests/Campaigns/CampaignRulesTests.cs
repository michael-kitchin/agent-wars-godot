using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Tests of the campaign rules on made-up grids.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of <c>campaignRules.test.ts</c> and <c>campaignLastEnemyTarget.test.ts</c> with the same numbers.</para>
/// <para>When to use: Part of the campaign tests.</para>
/// <para>Expected outcome: Every case gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignRulesTests
{
    /// <summary>Seat 1 of the made-up cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat that owns the units and the campaign in the cases.</para>
    /// <para>When to use: Used where a case needs the seat itself, such as a control table.</para>
    /// <para>Expected outcome: Seat id 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);
    /// <summary>Seat 2 of the made-up cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names an enemy seat for the cases that need an opponent.</para>
    /// <para>When to use: Used where a case needs an enemy's id.</para>
    /// <para>Expected outcome: Seat id 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Two = new(2);
    /// <summary>Seat 3 of the made-up cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names a second enemy seat for the cases with two opponents.</para>
    /// <para>When to use: Used where a case needs a second enemy's id.</para>
    /// <para>Expected outcome: Seat id 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Three = new(3);

    /// <summary>Makes a line of ground units one hop apart.</summary>
    /// <remarks>
    /// <para>Purpose: The threshold and massing cases need a known number of units at known hops from each other.</para>
    /// <para>When to use: Called with the case's grid and the number of units wanted.</para>
    /// <para>Expected outcome: Units <c>a1</c> onward standing on the hexes named <c>0:0</c>, <c>1:0</c> and so on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="grid">The fixture that names the hexes and units.</param>
    /// <param name="count">How many units to make.</param>
    private static CampaignUnit[] Row(CampaignFixture grid, int count) => [.. Enumerable.Range(0, count).Select(index => grid.At($"a{index + 1}", $"{index}:0"))];

    /// <summary>Checks which cities are known.</summary>
    /// <remarks>
    /// <para>Purpose: Explored hexes follow their known controller, and unexplored enemy homes are assumed held.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Two cities with the reference's fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KnownCitiesFollowExploredControlAndAssumeUnexploredHomes()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> cities = CampaignTargetSelection.KnownCities(new KnownCitiesInput(
            new HashSet<SeatId> { Two, Three },
            [new CityRow(grid.Cell("e1"), 10, 8), new CityRow(grid.Cell("e2"), 5, 0), new CityRow(grid.Cell("e3"), 5, 0), new CityRow(grid.Cell("h1"), 20, 12), new CityRow(grid.Cell("u1"), 30, 0), new CityRow(grid.Cell("r0"), 0, 0)],
            new Dictionary<HexCell, SeatId> { [grid.Cell("e1")] = Two, [grid.Cell("e2")] = One, [grid.Cell("r0")] = Two },
            new HashSet<HexCell>(grid.Cells("e1", "e2", "e3", "r0")),
            new Dictionary<HexCell, SeatId> { [grid.Cell("h1")] = Three },
            new HashSet<SeatId>()));
        Assert.Equal(
            [
                new CampaignCity { Cell = grid.Cell("e1"), UrbanCells = 10, Owner = Two, InEnemyHome = false, HeldByHomeSide = false, OwnerNearKnockout = true, KnownFortifiedCount = 8, HeldByPactPartner = false },
                new CampaignCity { Cell = grid.Cell("h1"), UrbanCells = 20, Owner = Three, InEnemyHome = true, HeldByHomeSide = true, OwnerNearKnockout = true, KnownFortifiedCount = 0, HeldByPactPartner = false },
            ],
            cities);
    }

    /// <summary>Checks the target score.</summary>
    /// <remarks>
    /// <para>Purpose: The target favors large enemy-home cities near the force and discounts known fortifications, and a city out of reach is never chosen.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's picks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTargetFavorsLargeNearHomeCitiesAndDiscountsFortifications()
    {
        var grid = new CampaignFixture();
        HexCell? chosen = CampaignTargetSelection.ChooseTarget(
            [grid.City("A", 40, true), grid.City("B", 60), grid.City("C", 40, true, 8), grid.City("D", 100, true)],
            grid.Steps(("A", 4), ("B", 4), ("C", 4), ("D", 13)));
        Assert.Equal(grid.Cell("A"), chosen);
        Assert.Equal(40.0 * 2 / (6 * 1), CampaignTargetSelection.Score(grid.City("A", 40, true), 4));
        Assert.Equal(grid.Cell("X"), CampaignTargetSelection.ChooseTarget([grid.City("X", 20), grid.City("Y", 30)], grid.Steps(("X", 2), ("Y", 4))));
        Assert.Null(CampaignTargetSelection.ChooseTarget([grid.City("far", 100, true)], grid.Steps(("far", 13))));
    }

    /// <summary>Checks the staging hex.</summary>
    /// <remarks>
    /// <para>Purpose: It is the nearest controlled hex at least two steps from the target.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's pick, or none when all are too close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStagingHexIsTheNearestControlledHexTwoStepsFromTheTarget()
    {
        var grid = new CampaignFixture();
        HexCell? chosen = CampaignTargetSelection.ChooseStagingHex(grid.Cells("s1", "s2", "s3", "s4"), grid.Steps(("s1", 1), ("s2", 2), ("s3", 2), ("s4", 5)), grid.Steps(("s1", 0), ("s2", 3), ("s3", 1), ("s4", 2)));
        Assert.Equal(grid.Cell("s3"), chosen);
        Assert.Null(CampaignTargetSelection.ChooseStagingHex(grid.Cells("s1"), grid.Steps(("s1", 1)), grid.Steps(("s1", 0))));
    }

    /// <summary>Checks the phase rules and thresholds.</summary>
    /// <remarks>
    /// <para>Purpose: The phase flips at the threshold and falls back below half of it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's phases and numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePhaseFlipsAtTheThresholdAndFallsBackBelowHalfOfIt()
    {
        var grid = new CampaignFixture();
        HexCell staging = grid.Cell("s");
        Assert.Equal(CampaignPhase.Assault, CampaignRules.NextPhase(CampaignPhase.Assemble, staging, 6, 6));
        Assert.Equal(CampaignPhase.Assemble, CampaignRules.NextPhase(CampaignPhase.Assemble, staging, 5, 6));
        Assert.Equal(CampaignPhase.Assault, CampaignRules.NextPhase(CampaignPhase.Assault, staging, 3, 6));
        Assert.Equal(CampaignPhase.Assemble, CampaignRules.NextPhase(CampaignPhase.Assault, staging, 2, 6));
        Assert.Equal(CampaignPhase.Assault, CampaignRules.NextPhase(CampaignPhase.Assemble, null, 0, 6));
        Assert.Equal((6, 3, 1, 3), (CampaignRules.AssaultThreshold(10), CampaignRules.AssaultThreshold(3), CampaignRules.AssaultThreshold(0), CampaignRules.AssaultThreshold(10, 3)));
        Assert.Equal((3, CampaignRules.AssaultMinUnits), (CampaignRules.AssaultMinUnitsFor(0.5), CampaignRules.AssaultMinUnitsFor(1)));
    }

    /// <summary>Checks the resolution of a stored objective.</summary>
    /// <remarks>
    /// <para>Purpose: A valid target is kept, a lost one is replaced, no ground units mean no campaign, a missing staging hex stays missing, a target far by land is kept, and one past the reach limit is replaced.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's objectives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ResolveKeepsValidTargetsAndReplacesLostOnes()
    {
        var grid = new CampaignFixture();
        HexCell[] ground = grid.Cells("3:0", "4:0", "5:0", "6:0", "7:0", "5:1");
        var stored = new Campaign { Target = grid.Cell("9:9"), Staging = grid.Cell("5:0"), Phase = CampaignPhase.Assemble, Source = CampaignSource.Commander, ChosenTurn = 3 };
        Campaign? Resolve(Campaign? from, CampaignCity[] cities, Dictionary<HexCell, int> land, HexCell[]? units = null) => CampaignObjectiveResolution.Resolve(new ObjectiveResolutionInput
        {
            Stored = from,
            TurnNumber = 12,
            Cities = [.. cities],
            LandStepsFromForce = land,
            ForceLandStepsByCity = land,
            OwnControlledLandHexes = grid.Cells("5:0"),
            LandStepsFromTarget = _ => grid.Steps(("5:0", 3)),
            GroundUnitCells = units ?? ground,
            HopDistance = grid.Hops,
            AssaultMinUnits = CampaignRules.AssaultMinUnits,
            SeaSteps = new Dictionary<HexCell, int>(),
            LiftRunning = false,
            Skip = null,
            LastEnemyHome = null,
        });
        Dictionary<HexCell, int> Reach() => grid.Steps(("9:9", 6), ("5:0", 0), ("8:8", 3));

        Assert.Equal(stored with { Phase = CampaignPhase.Assault }, Resolve(stored, [grid.City("9:9", 10)], Reach()));
        Assert.Equal(
            new Campaign { Target = grid.Cell("8:8"), Staging = grid.Cell("5:0"), Phase = CampaignPhase.Assemble, Source = CampaignSource.Engine, ChosenTurn = 12 },
            Resolve(stored, [grid.City("8:8", 10)], Reach()));
        Assert.Null(Resolve(stored, [grid.City("9:9", 10)], grid.Steps(("9:9", 6)), []));
        Campaign noStaging = stored with { Staging = null, Phase = CampaignPhase.Assault };
        Assert.Equal(noStaging, Resolve(noStaging, [grid.City("9:9", 10)], grid.Steps(("9:9", 6))));
        Campaign? far = Resolve(stored, [grid.City("9:9", 10), grid.City("8:8", 10)], grid.Steps(("9:9", 20), ("5:0", 0), ("8:8", 3)));
        Assert.Equal((grid.Cell("9:9"), CampaignSource.Commander), (far?.Target, far?.Source));
        Campaign? replaced = Resolve(stored, [grid.City("9:9", 10), grid.City("8:8", 10)], grid.Steps(("9:9", 31), ("5:0", 0), ("8:8", 3)));
        Assert.Equal((grid.Cell("8:8"), CampaignSource.Engine), (replaced?.Target, replaced?.Source));
    }

    /// <summary>Checks who follows the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Defenders and units in contact stay out, massed units hold, and the others march.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's plan and orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefendersAndUnitsInContactStayOutAndMassedUnitsHold()
    {
        var grid = new CampaignFixture();
        var objective = new Campaign { Target = grid.Cell("9:0"), Staging = grid.Cell("5:0"), Phase = CampaignPhase.Assemble, Source = CampaignSource.Engine, ChosenTurn = 1 };
        CampaignPlan plan = CampaignRules.BuildPlan(new CampaignPlanInput
        {
            Objective = objective,
            GroundUnits = [grid.At("d1", "0:0"), grid.At("c1", "3:5"), grid.At("h1", "4:0"), grid.At("m1", "8:8"), grid.At("g1", "2:2")],
            OwnHomeHexes = new HashSet<HexCell>(grid.Cells("0:0", "1:0")),
            EnemyUnitCells = grid.Cells("0:2", "3:6"),
            EnemyGroundCells = grid.Cells("0:2", "3:6"),
            LandStepsFromWaypoint = grid.Steps(("0:0", 1), ("3:5", 1), ("4:0", 1), ("2:2", 1)),
            HopDistance = grid.Hops,
        });
        Assert.Equal("d1", string.Join(",", plan.Defenders.Select(grid.UnitName)));
        Assert.Equal((1, false, 1, 5), (plan.HomeThreatCount, plan.HomeDefenseCapped, plan.MassedCount, plan.Threshold));
        Assert.Equal("g1,h1", string.Join(",", plan.CampaignUnits.Select(grid.UnitName).Order()));
        Assert.Equal("h1", string.Join(",", plan.HoldUnits.Select(grid.UnitName)));
        Assert.Equal(grid.Cell("5:0"), plan.Waypoint);
        Assert.Equal(new CampaignOrder(false, grid.Cell("4:0")), CampaignRules.OrderFor(plan, grid.At("h1", "4:0")));
        Assert.Equal(new CampaignOrder(true, grid.Cell("5:0")), CampaignRules.OrderFor(plan, grid.At("g1", "2:2")));
        Assert.Null(CampaignRules.OrderFor(plan, grid.At("d1", "0:0")));
    }

    /// <summary>Checks the home defenders.</summary>
    /// <remarks>
    /// <para>Purpose: They match the enemy ground units near home and never exceed half the force.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's defenders, threat counts and cap flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HomeDefendersMatchTheThreatAndNeverExceedHalfTheForce()
    {
        var grid = new CampaignFixture();
        CampaignUnit[] six = Row(grid, 6);
        HashSet<HexCell> homeRow = [.. grid.Cells("0:0", "1:0", "2:0", "3:0", "4:0", "5:0")];
        (string, int, bool) Run(CampaignUnit[] units, HashSet<HexCell> home, params string[] enemies)
        {
            HomeDefense result = CampaignRules.ChooseHomeDefenders(units, home, grid.Cells(enemies), grid.Hops);
            return (string.Join(",", result.Defenders.Select(grid.UnitName)), result.ThreatCount, result.Capped);
        }

        Assert.Equal(("a1", 1, false), Run(six, homeRow, "0:2"));
        Assert.Equal(("a3,a5,a6", 5, true), Run(six, homeRow, "5:1", "5:1", "4:2", "5:3", "3:3"));
        Assert.Equal(("", 1, true), Run([grid.At("a1", "0:0")], homeRow, "0:1"));
        CampaignUnit[] mixed = [grid.At("a1", "0:0"), grid.At("a2", "1:0"), grid.At("b1", "9:9"), grid.At("b2", "9:8"), grid.At("b3", "9:7"), grid.At("b4", "9:6")];
        Assert.Equal(("a1,a2", 5, false), Run(mixed, [.. grid.Cells("0:0", "1:0")], "0:1", "0:1", "0:1", "0:1", "0:1"));
        CampaignUnit[] five = Row(grid, 5);
        Assert.Equal(("a4,a5", 5, true), Run(five, [.. five.Select(unit => unit.Cell)], "4:1", "4:1", "4:1", "4:1", "4:1"));
    }

    /// <summary>Checks that home units the defense leaves out join the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Enemy air is not a threat, and a home unit that the defense leaves out still stays in a contact fight.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's follower sets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HomeUnitsTheDefenseLeavesOutJoinTheCampaign()
    {
        var grid = new CampaignFixture();
        CampaignUnit[] six = Row(grid, 6);
        HashSet<HexCell> homeRow = [.. six.Select(unit => unit.Cell)];
        Dictionary<HexCell, int> land = homeRow.ToDictionary(cell => cell, _ => 1);
        var objective = new Campaign { Target = grid.Cell("9:0"), Staging = null, Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = 1 };
        CampaignPlan far = CampaignRules.BuildPlan(new CampaignPlanInput { Objective = objective, GroundUnits = [.. six], OwnHomeHexes = homeRow, EnemyUnitCells = grid.Cells("5:1", "5:1", "4:2", "5:3", "3:3", "0:3"), EnemyGroundCells = grid.Cells("5:1", "5:1", "4:2", "5:3", "3:3"), LandStepsFromWaypoint = land, HopDistance = grid.Hops });
        Assert.Equal("a3,a5,a6", string.Join(",", far.Defenders.Select(grid.UnitName)));
        Assert.Equal((5, true), (far.HomeThreatCount, far.HomeDefenseCapped));
        Assert.Equal("a1,a2,a4", string.Join(",", far.CampaignUnits.Select(grid.UnitName).Order()));
        CampaignPlan contact = CampaignRules.BuildPlan(new CampaignPlanInput { Objective = objective, GroundUnits = [.. six], OwnHomeHexes = homeRow, EnemyUnitCells = grid.Cells("0:1"), EnemyGroundCells = grid.Cells("0:1"), LandStepsFromWaypoint = land, HopDistance = grid.Hops });
        Assert.Equal("a1", string.Join(",", contact.Defenders.Select(grid.UnitName)));
        Assert.DoesNotContain(grid.Unit("a2"), contact.CampaignUnits);
        Assert.Contains(grid.Unit("a3"), contact.CampaignUnits);
    }

    /// <summary>Checks when an assembly is ready.</summary>
    /// <remarks>
    /// <para>Purpose: Three massed units are not ready until the threshold is three, and an assault is never ready again.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAssemblyIsReadyOnceTheThresholdStandsNearTheStagingHex()
    {
        var grid = new CampaignFixture();
        var objective = new Campaign { Target = grid.Cell("9:0"), Staging = grid.Cell("5:0"), Phase = CampaignPhase.Assemble, Source = CampaignSource.Engine, ChosenTurn = 1 };
        HexCell[] spread = grid.Cells("5:0", "4:0", "6:0", "0:20", "1:20", "2:20", "3:20", "4:20");
        Assert.False(CampaignRules.AssaultReady(objective, spread, grid.Hops));
        Assert.True(CampaignRules.AssaultReady(objective, spread, grid.Hops, 3));
        HexCell[] massed = grid.Cells("5:0", "4:0", "6:1");
        Assert.True(CampaignRules.AssaultReady(objective, massed, grid.Hops));
        Assert.False(CampaignRules.AssaultReady(objective with { Phase = CampaignPhase.Assault }, massed, grid.Hops));
    }

    /// <summary>Checks the choice against the last enemy.</summary>
    /// <remarks>
    /// <para>Purpose: With no last enemy, or a home city in reach, the usual score decides. Otherwise the city nearest the home wins, ties go to the better score, and a city beyond both reach limits or with no measurable hops is skipped.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's picks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastEnemyChoiceFollowsTheHome()
    {
        var grid = new CampaignFixture();
        ImmutableArray<HexCell>? home = [.. grid.Cells("20:0", "21:0")];
        HexCell? Choose(CampaignCity[] cities, Dictionary<HexCell, int> land, ImmutableArray<HexCell>? homeHexes, Dictionary<HexCell, int>? sea = null, HopDistance? hops = null) =>
            CampaignLastEnemyTarget.Choose(cities, land, sea ?? new Dictionary<HexCell, int>(), homeHexes, hops ?? grid.Hops);

        Assert.Equal(grid.Cell("9:0"), Choose([grid.City("9:0", 50), grid.City("15:0", 5)], grid.Steps(("9:0", 2), ("15:0", 10)), null));
        Assert.Equal(grid.Cell("5:0"), Choose([grid.City("20:0", 5, true), grid.City("5:0", 100)], grid.Steps(("20:0", 11), ("5:0", 1)), home));
        Assert.Equal(grid.Cell("15:0"), Choose([grid.City("20:0", 5, true), grid.City("15:0", 5), grid.City("9:0", 50)], grid.Steps(("15:0", 10), ("9:0", 2)), home));
        Assert.Equal(grid.Cell("15:3"), Choose([grid.City("15:0", 5), grid.City("15:3", 20)], grid.Steps(("15:0", 10), ("15:3", 10)), home));
        CampaignCity[] pair = [grid.City("19:0", 5), grid.City("15:0", 5)];
        Dictionary<HexCell, int> land = grid.Steps(("19:0", CampaignTargetSelection.MaxLandSteps + 1), ("15:0", 10));
        Assert.Equal(grid.Cell("15:0"), Choose(pair, land, home, grid.Steps(("19:0", CampaignSeaConstants.MaxSeaSteps + 1))));
        Assert.Equal(grid.Cell("19:0"), Choose(pair, land, home, grid.Steps(("19:0", CampaignSeaConstants.MaxSeaSteps))));
        Assert.Equal(grid.Cell("15:0"), Choose(pair, grid.Steps(("19:0", 5), ("15:0", 10)), home, null, (from, to) => from == grid.Cell("19:0") ? null : grid.Hops(from, to)));
        Assert.Equal(grid.Cell("9:0"), Choose([grid.City("19:0", 5), grid.City("9:0", 50)], grid.Steps(("19:0", 10), ("9:0", 2)), home, null, (_, _) => null));
        Assert.Null(Choose([grid.City("15:0", 5), grid.City("20:0", 5, true)], [], home));
    }

    /// <summary>Checks when a home city is in reach.</summary>
    /// <remarks>
    /// <para>Purpose: A home city is in reach only when the last-enemy rule is on and the city is within the reach limits.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeCityIsInReachOnlyWhenTheRuleIsOn()
    {
        var grid = new CampaignFixture();
        CampaignCity[] cities = [grid.City("20:0", 5, true), grid.City("15:0", 5)];
        ImmutableArray<HexCell>? home = [.. grid.Cells("20:0", "21:0")];
        Assert.True(CampaignLastEnemyTarget.HomeCityInReach(cities, grid.Steps(("20:0", 11)), new Dictionary<HexCell, int>(), home));
        Assert.False(CampaignLastEnemyTarget.HomeCityInReach(cities, grid.Steps(("15:0", 3)), new Dictionary<HexCell, int>(), home));
        Assert.False(CampaignLastEnemyTarget.HomeCityInReach(cities, grid.Steps(("20:0", 11)), new Dictionary<HexCell, int>(), null));
    }
}
