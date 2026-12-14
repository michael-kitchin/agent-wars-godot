using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Tests the choice of sea routes for a campaign, ported from the reference's tests of the sea rules.</summary>
/// <remarks>
/// <para>Purpose: Proves the required force, the route length, the limits on tested cities and the arrival window.</para>
/// <para>When to use: Part of the campaign tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignSeaRoutesTests
{
    /// <summary>The required force follows the ratio, the minimum and the friendly units near.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's required-force case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8, 18, 2 and 2.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheRequiredForceFollowsTheRatioTheMinimumAndTheFriendlyUnitsNear()
    {
        Assert.Equal(8, CampaignSeaRules.LiftRequiredUnits(5, 0, 0));
        Assert.Equal(18, CampaignSeaRules.LiftRequiredUnits(12, 0, 0));
        Assert.Equal(2, CampaignSeaRules.LiftRequiredUnits(0, 0, 0));
        Assert.Equal(2, CampaignSeaRules.LiftRequiredUnits(5, 0, 20));
    }

    /// <summary>The reinforcer window caps the arrival turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the window case: a route that arrives in 13 turns asks for reinforcers within the window only.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The route is kept, and every question names at most the window.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheWindowCapsTheArrivalTurns()
    {
        Assert.Equal(CampaignSeaConstants.LiftReinforcerWindowTurns, CampaignSeaRules.LiftReinforcerTurns(10));
        Assert.Equal(2, CampaignSeaRules.LiftReinforcerTurns(2));
        var grid = new CampaignFixture();
        List<int> asked = [];
        CampaignSeaRouteInput input = Input(grid, [grid.City("far", 10)]) with
        {
            SailTurns = (_, _) => 10,
            ReinforcersFor = (_, eta) =>
            {
                asked.Add(eta);
                return eta > CampaignSeaConstants.LiftReinforcerWindowTurns ? 99 : 1;
            },
        };

        Assert.True(CampaignSeaRules.ChooseRoutes(input).ContainsKey(grid.Cell("far")));
        Assert.True(asked.Count > 0 && asked.All(turns => turns <= CampaignSeaConstants.LiftReinforcerWindowTurns));
    }

    /// <summary>A sea-only city gets the port steps, the sailing and the penalty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the route-length case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2 + 6 + 4 steps, from the port to the city's landing.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASeaOnlyCityGetsARouteOfPortStepsPlusSailingPlusThePenalty()
    {
        var grid = new CampaignFixture();
        IReadOnlyDictionary<HexCell, CampaignSeaRoute> routes = CampaignSeaRules.ChooseRoutes(Input(grid, [grid.City("far", 10)]));

        Assert.Equal(new CampaignSeaRoute(grid.Cell("far"), grid.Cell("P"), grid.Cell("far-L"), 12), routes[grid.Cell("far")]);
    }

    /// <summary>A city the force can walk to gets no sea route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the walkable-city case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No route.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACityTheForceCanWalkToGetsNoSeaRoute()
    {
        var grid = new CampaignFixture();
        CampaignSeaRouteInput input = Input(grid, [grid.City("near", 10)]) with { ForceLandStepsByCity = grid.Steps(("near", 5)) };

        Assert.Empty(CampaignSeaRules.ChooseRoutes(input));
    }

    /// <summary>A route beyond the reach limit or the lift capacity is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 25 sailing turns and 5 defenders drop the city, and 2 defenders keep it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARouteBeyondTheReachLimitOrTheLiftCapacityIsDropped()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> far = [grid.City("far", 10)];

        Assert.Empty(CampaignSeaRules.ChooseRoutes(Input(grid, far) with { SailTurns = (_, _) => 25 }));
        Assert.Empty(CampaignSeaRules.ChooseRoutes(Input(grid, far) with { DefendersNear = _ => 5 }));
        Assert.Single(CampaignSeaRules.ChooseRoutes(Input(grid, far) with { DefendersNear = _ => 2 }));
    }

    /// <summary>The skipped city gets no route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the skip case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the other city has a route.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheSkippedCityGetsNoRoute()
    {
        var grid = new CampaignFixture();
        CampaignSeaRouteInput input = Input(grid, [grid.City("a", 10), grid.City("b", 10)]) with { Skip = grid.Cell("a") };

        Assert.Equal([grid.Cell("b")], CampaignSeaRules.ChooseRoutes(input).Keys);
    }

    /// <summary>The city that must be tested is measured even when better cities fill the limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the must-test case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The weak city has a route only when it must be tested.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCityThatMustBeTestedIsMeasuredEvenWhenBetterCitiesFillTheLimit()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> cities = [.. Enumerable.Range(0, CampaignSeaConstants.SeaCityTestLimit + 1).Select(index => grid.City($"s{index}", 50)), grid.City("weak", 1)];

        Assert.False(CampaignSeaRules.ChooseRoutes(Input(grid, cities)).ContainsKey(grid.Cell("weak")));
        Assert.True(CampaignSeaRules.ChooseRoutes(Input(grid, cities) with { MustTest = grid.Cell("weak") }).ContainsKey(grid.Cell("weak")));
    }

    /// <summary>No port or too small a capacity gives no routes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no-port case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No route.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoPortOrACapacityBelowTheMinimumGivesNoRoutes()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> far = [grid.City("far", 10)];

        Assert.Empty(CampaignSeaRules.ChooseRoutes(Input(grid, far) with { Ports = [] }));
        Assert.Empty(CampaignSeaRules.ChooseRoutes(Input(grid, far) with { LiftCapacity = 1 }));
    }

    /// <summary>A pact partner's city takes no test slot and is still measured when it must be.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the pact case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the weak city of another holder is tested, unless a partner city must be.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APactPartnerCityTakesNoTestSlotAndIsStillMeasuredWhenItMustBe()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> cities = [.. Enumerable.Range(0, 8).Select(index => grid.City($"p{index}", 50) with { HeldByPactPartner = true }), grid.City("weak", 1)];

        Assert.Equal([grid.Cell("weak")], CampaignSeaRules.ChooseRoutes(Input(grid, cities)).Keys);
        Assert.True(CampaignSeaRules.ChooseRoutes(Input(grid, cities) with { MustTest = grid.Cell("p3") }).ContainsKey(grid.Cell("p3")));
    }

    /// <summary>Builds the input of the route cases.</summary>
    /// <remarks>
    /// <para>Purpose: One port, one landing for each city and a capacity of 4. Every city lands on its own landing hex and sails 6 turns from the port.</para>
    /// <para>When to use: By the route cases.</para>
    /// <para>Expected outcome: An input the cases change with <c>with</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="grid">The named hexes.</param>
    /// <param name="cities">The cities.</param>
    private static CampaignSeaRouteInput Input(CampaignFixture grid, ImmutableArray<CampaignCity> cities) => new()
    {
        Cities = cities,
        ForceLandStepsByCity = new Dictionary<HexCell, int>(),
        Ports = [new CampaignSeaPort(grid.Cell("P"), 2)],
        SailTurns = (_, _) => 6,
        LandingHexes = city => [grid.Cell(grid.Name(city) + "-L")],
        HopDistance = (_, _) => 3,
        DefendersNear = _ => 0,
        ReinforcersFor = (_, _) => 0,
        LiftCapacity = 4,
    };
}
