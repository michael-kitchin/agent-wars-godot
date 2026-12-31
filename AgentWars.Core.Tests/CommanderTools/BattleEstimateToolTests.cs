using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of estimate_combat in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the eight cases of the reference's <c>combatEstimationTactical</c> tests. The check in the first case that the same call without a battle fails has no port, because the port keeps the strategic and the battle estimate apart.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each probability equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleEstimateToolTests
{
    /// <summary>The tolerance of the probability checks.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>EPS</c>.</para>
    /// <para>When to use: By the probability checks.</para>
    /// <para>Expected outcome: One part in a million million.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Tolerance = 1e-12;

    /// <summary>Runs an estimate.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The answer object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="engagement">ranged or melee</param>
    /// <param name="attackers">The attackers as JSON</param>
    /// <param name="target">The target cell</param>
    private static JsonObject Estimate(BattleView view, string engagement, string attackers, HexCell target) =>
        BattleEstimateTool.Run(JsonNode.Parse($"{{\"engagementType\":\"{engagement}\",\"attackers\":{attackers},\"targetHex\":\"{view.Area.TryCode(target)}\"}}"), view);

    /// <summary>Reads a node at a path of keys and indexes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read an answer without a null-forgiving operator.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The node at the path.</para>
    /// <para>Exceptions: Throws when the path leads nowhere.</para>
    /// </remarks>
    /// <param name="root">The answer</param>
    /// <param name="path">Keys of objects and indexes of arrays</param>
    private static JsonNode At(JsonNode root, params object[] path)
    {
        JsonNode? node = root;
        foreach (object step in path)
        {
            node = step is int index ? node?.AsArray()[index] : node?[(string)step];
        }

        return node ?? throw new InvalidOperationException("The answer holds nothing at " + string.Join('/', path));
    }

    /// <summary>Reads a number of the prediction.</summary>
    /// <remarks>
    /// <para>Purpose: The checks read the same two probabilities.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer</param>
    /// <param name="name">The key under <c>prediction</c></param>
    private static double Number(JsonNode answer, string name) => At(answer, "prediction", name).GetValue<double>();

    /// <summary>Makes the infantry against armor fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Shared set-up of the ranged cases: the AI's infantry on the near cell and the enemy tank on the far cell.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The view, the infantry and the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world</param>
    /// <param name="terrain">The terrain of single cells, by line</param>
    /// <param name="change">A change to the battle</param>
    private static (BattleView View, SubUnit Infantry, ToolLine Line) Duel(BattleWorld world, Func<ToolLine, Dictionary<HexCell, TerrainKind>>? terrain = null, Func<Battle, Battle>? change = null)
    {
        ToolLine line = ToolLine.In(world);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry, BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)], terrain?.Invoke(line), change);
        return (view, infantry, line);
    }

    /// <summary>Fires infantry two cells on plains against armor that returns fire.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry needs a 3 and armor a 10 on plains.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 3/20 to eliminate the tank, 1/2 to lose the infantry, and the tank can return fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryFiresTwoCellsOnPlainsAndArmorReturnsFire()
    {
        (BattleView view, SubUnit infantry, ToolLine line) = Duel(BattleWorld.Start());

        JsonObject result = Estimate(view, "ranged", $"{{\"units\":[\"{infantry.Id}\"]}}", line.Far);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.True(Math.Abs(Number(result, "probabilityDefenderEliminated") - (3.0 / 20)) < Tolerance);
        Assert.True(Math.Abs(Number(result, "probabilityAttackerLosesUnit") - (1.0 / 2)) < Tolerance);
        Assert.True(At(result, "defenderSummary", "canReturnFire").GetValue<bool>());
    }

    /// <summary>With step losses the odds count the hits a sub-unit has left, and without them the answer is as before.</summary>
    /// <param name="engagement">ranged or melee</param>
    [Theory]
    [InlineData("ranged")]
    [InlineData("melee")]
    public void StepLossesCountTheHitsLeftInABattleEstimate(string engagement)
    {
        JsonObject Answer(bool stepLosses, int lost)
        {
            BattleWorld world = BattleWorld.Start();
            world = world with { State = world.State with { Settings = world.State.Settings with { StepLosses = stepLosses } } };
            ToolLine line = ToolLine.In(world);
            SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near);
            SubUnit armor = BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far) with { StepsLost = lost };
            return Estimate(BattleToolFixtures.ViewOf(world, [infantry, armor]), engagement, $"{{\"units\":[\"{infantry.Id}\"]}}", line.Far);
        }

        JsonObject off = Answer(false, 0);
        JsonObject whole = Answer(true, 0);
        JsonObject worn = Answer(true, 2);

        Assert.True(Number(off, "probabilityDefenderEliminated") > 0);
        Assert.Equal(0, Number(whole, "probabilityDefenderEliminated"));
        Assert.Equal(Number(off, "probabilityDefenderEliminated"), Number(worn, "probabilityDefenderEliminated"));
    }

    /// <summary>Lowers untagged armor return fire by three in snow.</summary>
    /// <remarks>
    /// <para>Purpose: Weather at the low level costs armor 3 on ranged attacks, return fire included.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The tank's chance to hit falls from 10/20 to 7/20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SnowAtLowWeatherLowersUntaggedArmorReturnFireByThree()
    {
        (BattleView view, SubUnit infantry, ToolLine line) = Duel(BattleWorld.Start(), null, battle => battle with { Weather = WeatherState.Snow, WeatherLevel = BonusLevel.Low });

        JsonObject result = Estimate(view, "ranged", $"{{\"units\":[\"{infantry.Id}\"]}}", line.Far);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.True(At(result, "defenderSummary", "canReturnFire").GetValue<bool>());
        Assert.True(Math.Abs(Number(result, "probabilityAttackerLosesUnit") - (7.0 / 20)) < Tolerance);
    }

    /// <summary>Lowers the shot to the floor under forest cover and caps armor return fire.</summary>
    /// <remarks>
    /// <para>Purpose: Forest at the target gives cover, and forest on the tank's cell caps its range to 1, so it cannot answer from two cells.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 1/10 to eliminate the tank, no return fire and no chance to lose the infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForestCoverAtTheTargetLowersTheShotToTheFloorAndCapsArmorReturnFire()
    {
        (BattleView view, SubUnit infantry, ToolLine line) = Duel(BattleWorld.Start(), line => new Dictionary<HexCell, TerrainKind> { [line.Far] = TerrainKind.Forest });

        JsonObject result = Estimate(view, "ranged", $"{{\"units\":[\"{infantry.Id}\"]}}", line.Far);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.True(Math.Abs(Number(result, "probabilityDefenderEliminated") - (1.0 / 10)) < Tolerance);
        Assert.False(At(result, "defenderSummary", "canReturnFire").GetValue<bool>());
        Assert.Equal(0, Number(result, "probabilityAttackerLosesUnit"));
    }

    /// <summary>Caps infantry to range one in a forest.</summary>
    /// <remarks>
    /// <para>Purpose: The shot from a forest cell two cells away is out of reach, and the refusal names the battle range.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An error that names battle range 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryInForestIsCappedToRangeOne()
    {
        (BattleView view, SubUnit infantry, ToolLine line) = Duel(BattleWorld.Start(), line => new Dictionary<HexCell, TerrainKind> { [line.Near] = TerrainKind.Forest });

        JsonObject result = Estimate(view, "ranged", $"{{\"units\":[\"{infantry.Id}\"]}}", line.Far);

        Assert.Equal("error", result["status"]?.GetValue<string>());
        Assert.Contains("battle range 1", result["error"]?.GetValue<string>() ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Refuses air attackers, real or assumed.</summary>
    /// <remarks>
    /// <para>Purpose: The battle estimate covers ground and naval attacks only.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An error that names air strikes for the real unit, and an error for the assumed one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirAttackersAreRejectedRealOrAssumed()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit air = BattleWorld.Sub(world.Ai, UnitType.Air, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [air, BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)]);

        JsonObject real = Estimate(view, "ranged", $"{{\"units\":[\"{air.Id}\"]}}", line.Far);
        JsonObject assumed = Estimate(view, "ranged", "{\"assumed\":[{\"type\":\"air\",\"count\":1}]}", line.Far);

        Assert.Equal("error", real["status"]?.GetValue<string>());
        Assert.Contains("air strikes", real["error"]?.GetValue<string>() ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal("error", assumed["status"]?.GetValue<string>());
    }

    /// <summary>Averages both random role cases in melee.</summary>
    /// <remarks>
    /// <para>Purpose: Melee roles are random, so the prediction is the mean of the two cases.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 17/40 to eliminate the defender and 1/4 to lose the attacker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeleePredictionAveragesBothRandomRoleCases()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [armor, BattleWorld.Sub(world.Human, UnitType.Infantry, 2, line.Far)]);

        JsonObject result = Estimate(view, "melee", $"{{\"units\":[\"{armor.Id}\"]}}", line.Far);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.True(Math.Abs(Number(result, "probabilityDefenderEliminated") - (17.0 / 40)) < Tolerance);
        Assert.True(Math.Abs(Number(result, "probabilityAttackerLosesUnit") - (1.0 / 4)) < Tolerance);
    }

    /// <summary>Leaves cargo embarked at sea out of the ranged defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry aboard a ship at sea neither fires nor takes ranged fire.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One defender, and a warning that names the cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoEmbarkedAtSeaIsNotARangedDefender()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near);
        SubUnit ship = BattleWorld.Sub(world.Human, UnitType.Naval, 2, line.Mid);
        SubUnit cargo = BattleWorld.Sub(world.Human, UnitType.Infantry, 3, line.Mid, ship.Id);
        BattleView view = BattleToolFixtures.ViewOf(world, [armor, ship, cargo], new Dictionary<HexCell, TerrainKind> { [line.Mid] = TerrainKind.Water });

        JsonObject result = Estimate(view, "ranged", $"{{\"units\":[\"{armor.Id}\"]}}", line.Mid);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.Equal(1, At(result, "defenderSummary", "totalUnits").GetValue<int>());
        Assert.Contains(At(result, "warnings").AsArray(), warning => warning?.GetValue<string>().Contains(cargo.Id.ToString(), StringComparison.Ordinal) == true);
    }

    /// <summary>Shows the terrain bonus of a defender on its birth terrain.</summary>
    /// <remarks>
    /// <para>Purpose: With only the terrain bonus on, forest-born infantry on a forest cell defends at 9, 2 above its printed 7.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One defender row with a defense value of 9 and an origin bonus of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderOnItsBirthTerrainShowsTheTerrainBonus()
    {
        BattleWorld start = BattleWorld.Start();
        BattleWorld world = start with { State = start.State with { Settings = start.State.Settings with { Bonuses = start.State.Settings.Bonuses with { Origin = BonusLevel.Off, Terrain = BonusLevel.Low } } } };
        ToolLine line = ToolLine.In(world);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near);
        SubUnit infantry = BattleWorld.Sub(world.Human, UnitType.Infantry, 2, line.Far) with { Origin = BattleToolFixtures.Birth(world, TerrainKind.Forest) };
        BattleView view = BattleToolFixtures.ViewOf(world, [armor, infantry], new Dictionary<HexCell, TerrainKind> { [line.Far] = TerrainKind.Forest });

        JsonObject result = Estimate(view, "melee", $"{{\"units\":[\"{armor.Id}\"]}}", line.Far);

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        JsonNode row = At(result, "defenderSummary", "units", 0);
        Assert.Equal(infantry.Id.ToString(), row["unitId"]?.GetValue<string>());
        Assert.Equal(9, row["defenseValue"]?.GetValue<int>());
        Assert.Equal(2, row["originBonus"]?.GetValue<int>());
    }
}
