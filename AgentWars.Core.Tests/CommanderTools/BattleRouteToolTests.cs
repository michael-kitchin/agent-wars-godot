using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of plan_route and check_distance in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>tacticalPathfinding</c> tests.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each answer equals the reference's. The case that checks the strategic planner on a battle's plan state has no port, because the port keeps the two planners apart.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleRouteToolTests
{
    /// <summary>Runs a call and returns the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The answer object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">True for plan_route, false for check_distance</param>
    /// <param name="view">The battle view</param>
    /// <param name="json">The arguments</param>
    private static JsonObject Call(bool plan, BattleView view, string json) =>
        plan ? BattleRouteTool.PlanRoute(JsonNode.Parse(json), view) : BattleRouteTool.CheckDistance(JsonNode.Parse(json), view);

    /// <summary>Plans a route to an adjacent enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Regression for the bug where every battle destination was refused.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Status ok, the order goes to the enemy's cell and the cell is reachable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanRouteToAnAdjacentEnemyIsOk()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [armor, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, line.Mid)]);

        JsonObject result = Call(true, view, $"{{\"unitId\":\"{armor.Id}\",\"destination\":\"{view.Area.TryCode(line.Mid)}\"}}");

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.Equal(view.Area.TryCode(line.Mid), result["orderToHexCode"]?.GetValue<string>());
        Assert.True(result["reachable"]?.GetValue<bool>());
    }

    /// <summary>Checks the distance between adjacent cells.</summary>
    /// <remarks>
    /// <para>Purpose: The estimate the model reads before it plans a route.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Reachable, with a hex distance of at least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CheckDistanceBetweenAdjacentCellsIsOk()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        BattleView view = BattleToolFixtures.ViewOf(world, [BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near)]);

        JsonObject result = Call(false, view, $"{{\"from\":\"{view.Area.TryCode(line.Near)}\",\"to\":\"{view.Area.TryCode(line.Mid)}\",\"unitType\":\"armor\"}}");

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.True(result["reachable"]?.GetValue<bool>());
        Assert.True(result["hexDistance"]?.GetValue<int>() >= 1);
    }

    /// <summary>Takes the weather tags from the mover on the start cell.</summary>
    /// <remarks>
    /// <para>Purpose: Two plains cells in high snow take two beats for an untagged tank and one for a snow-tagged tank, and a tagged enemy tank on the same cell does not change the answer for the AI's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 2, 1 and 2 beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CheckDistanceUsesTheTagsOfTheStartCell()
    {
        BattleWorld start = BattleWorld.Start();
        HexCell snowy = start.Map.Hexes.Keys.First();
        HexCell plain = start.Map.Hexes.Keys.Last();
        BattleWorld world = start with { Map = start.Map with { Weather = new Dictionary<HexCell, ImmutableArray<WeatherMonth>> { [snowy] = [.. Enumerable.Repeat(new WeatherMonth(WeatherState.Snow, false), 12)] }.ToFrozenDictionary() } };
        ToolLine line = ToolLine.In(world);

        int? Beats(HexCell? birth, bool taggedHumanFirst)
        {
            SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near) with { Origin = birth is { } cell ? new UnitOrigin(cell, null, TerrainKind.Plains, false) : new UnitOrigin(plain, null, TerrainKind.Plains, false) };
            SubUnit human = BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Near) with { Origin = new UnitOrigin(snowy, null, TerrainKind.Plains, false) };
            BattleView view = BattleToolFixtures.ViewOf(world, taggedHumanFirst ? [human, armor] : [armor], null, battle => battle with { Weather = WeatherState.Snow, WeatherLevel = BonusLevel.High });
            JsonObject result = Call(false, view, $"{{\"from\":\"{view.Area.TryCode(line.Near)}\",\"to\":\"{view.Area.TryCode(line.Far)}\",\"unitType\":\"armor\"}}");
            Assert.Equal("ok", result["status"]?.GetValue<string>());
            return result["estimatedTurns"]?.GetValue<int>();
        }

        Assert.Equal(2, Beats(null, false));
        Assert.Equal(1, Beats(snowy, false));
        Assert.Equal(2, Beats(null, true));
    }

    /// <summary>Keeps a wetlands destination for a wetlands-born ship.</summary>
    /// <remarks>
    /// <para>Purpose: The naval redirect to the nearest navigable cell must not hide a terrain bonus stop.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A wetlands-born ship keeps the wetlands cell and reaches it in one beat. A plains-born ship is sent back to its own water cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CheckDistanceKeepsTheTerrainBonusWetlands()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);

        (BattleView View, JsonObject Result) Check(TerrainKind birth)
        {
            SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 1, line.Near) with { Origin = BattleToolFixtures.Birth(world, birth) };
            BattleView view = BattleToolFixtures.ViewOf(world, [ship], new Dictionary<HexCell, TerrainKind> { [line.Near] = TerrainKind.Water, [line.Mid] = TerrainKind.Wetlands }, battle => battle with { TerrainBonus = true });
            return (view, Call(false, view, $"{{\"from\":\"{view.Area.TryCode(line.Near)}\",\"to\":\"{view.Area.TryCode(line.Mid)}\",\"unitType\":\"naval\"}}"));
        }

        (BattleView wetView, JsonObject wet) = Check(TerrainKind.Wetlands);
        (BattleView plainView, JsonObject plains) = Check(TerrainKind.Plains);

        Assert.Equal("ok", wet["status"]?.GetValue<string>());
        Assert.Equal(wetView.Area.TryCode(line.Mid), wet["toHexCode"]?.GetValue<string>());
        Assert.True(wet["reachable"]?.GetValue<bool>());
        Assert.Equal(1, wet["estimatedTurns"]?.GetValue<int>());
        Assert.Equal(plainView.Area.TryCode(line.Near), plains["toHexCode"]?.GetValue<string>());
    }

    /// <summary>Refuses to plan a route for an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the strategic tool, which sends air to air strikes.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An error that names air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanRouteRefusesAirUnits()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit air = BattleWorld.Sub(world.Ai, UnitType.Air, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [air, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, line.Mid)]);

        JsonObject result = Call(true, view, $"{{\"unitId\":\"{air.Id}\",\"destination\":\"{view.Area.TryCode(line.Mid)}\"}}");

        Assert.Equal("error", result["status"]?.GetValue<string>());
        Assert.Contains("air", result["error"]?.GetValue<string>() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Refuses to plan a route for embarked cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Best Options, which offers no march row to an embarked unit.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An error that names embarking.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanRouteRefusesEmbarkedCargo()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 1, line.Near);
        SubUnit cargo = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near, ship.Id);
        BattleView view = BattleToolFixtures.ViewOf(world, [ship, cargo, BattleWorld.Sub(world.Human, UnitType.Infantry, 2, line.Mid)]);

        JsonObject result = Call(true, view, $"{{\"unitId\":\"{cargo.Id}\",\"destination\":\"{view.Area.TryCode(line.Mid)}\"}}");

        Assert.Equal("error", result["status"]?.GetValue<string>());
        Assert.Contains("embark", result["error"]?.GetValue<string>() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
