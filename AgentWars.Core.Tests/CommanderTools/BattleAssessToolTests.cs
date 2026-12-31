using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of assess_unit and assess_hex in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the five cases of the reference's <c>tacticalAssessUnit</c> tests.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each answer equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleAssessToolTests
{
    /// <summary>Makes the reference's line fixture: AI infantry, AI armor and an enemy tank, one cell apart.</summary>
    /// <remarks>
    /// <para>Purpose: Shared set-up of the happy cases.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The view, the infantry's id and the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world</param>
    /// <param name="terrain">The terrain of single cells</param>
    private static (BattleView View, SubUnit Infantry, ToolLine Line) Fixture(BattleWorld world, Func<ToolLine, Dictionary<HexCell, TerrainKind>>? terrain = null)
    {
        ToolLine line = ToolLine.In(world);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry, BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Mid), BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)], terrain?.Invoke(line));
        return (view, infantry, line);
    }

    /// <summary>With step losses every row about a sub-unit gives its hits left and hits, and with them off none does.</summary>
    /// <param name="stepLosses">Whether step losses are on.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RowsGiveTheHitsLeft(bool stepLosses)
    {
        BattleWorld world = BattleWorld.Start();
        world = world with { State = world.State with { Settings = world.State.Settings with { StepLosses = stepLosses } } };
        ToolLine line = ToolLine.In(world);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near) with { StepsLost = 1 };
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry, BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Mid), BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)]);

        JsonObject answer = Assess(view, $"{{\"unitId\":\"{infantry.Id}\"}}");

        JsonNode[] rows = [At(answer, "unit"), At(answer, "nearbyFriendlies", 0), At(answer, "nearbyEnemies", 0)];
        Assert.All(rows, row => Assert.Equal(stepLosses, row["hitsLeft"] is not null));
        if (stepLosses)
        {
            Assert.Equal((1, 2), (At(answer, "unit", "hitsLeft").GetValue<int>(), At(answer, "unit", "hits").GetValue<int>()));
            Assert.Equal(3, At(answer, "nearbyEnemies", 0, "hitsLeft").GetValue<int>());
        }
    }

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

    /// <summary>Runs assess_unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The answer object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="json">The arguments</param>
    private static JsonObject Assess(BattleView view, string json) => BattleAssessTool.Run(JsonNode.Parse(json), view);

    /// <summary>Reports fire, contact and beats for the nearest enemy.</summary>
    /// <remarks>
    /// <para>Purpose: The enemy tank two cells away is in range both ways, can enter the cell this beat and is one beat from the infantry.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's numbers, a critical threat, a ranged attack and one friendly at distance 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReportsFireContactAndBeatsForTheNearestEnemy()
    {
        (BattleView view, SubUnit infantry, _) = Fixture(BattleWorld.Start());

        JsonObject result = Assess(view, $"{{\"unitId\":\"{infantry.Id}\"}}");

        Assert.Equal("ok", result["status"]?.GetValue<string>());
        Assert.Equal(2, result["unit"]?["movementPointsThisBeat"]?.GetValue<int>());
        Assert.Equal(2, result["unit"]?["rangedRangeThisBeat"]?.GetValue<int>());
        Assert.Single(At(result, "nearbyEnemies").AsArray());
        JsonObject enemy = At(result, "nearbyEnemies", 0).AsObject();
        Assert.Equal(2, enemy["hexDistance"]?.GetValue<int>());
        Assert.True(enemy["inRangedRange"]?.GetValue<bool>());
        Assert.True(enemy["inEnemyRangedRange"]?.GetValue<bool>());
        Assert.True(enemy["canEnterCellThisBeat"]?.GetValue<bool>());
        Assert.Equal(1, enemy["estimatedBeatsToReach"]?.GetValue<int>());
        Assert.Equal(1, enemy["estimatedBeatsToReachYou"]?.GetValue<int>());
        Assert.Equal("critical", At(result, "threats", 0, "severity").GetValue<string>());
        Assert.Equal("ranged", At(result, "canAttackThisBeat", 0, "attackType").GetValue<string>());
        Assert.Single(At(result, "nearbyFriendlies").AsArray());
        JsonObject friend = At(result, "nearbyFriendlies", 0).AsObject();
        Assert.Equal(1, friend["hexDistance"]?.GetValue<int>());
    }

    /// <summary>Caps infantry range at one in a forest.</summary>
    /// <remarks>
    /// <para>Purpose: Forest on the shooter's cell caps infantry and armor to range 1, so the enemy two cells away is out of reach.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A range of 1 and no attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForestCapsInfantryRangeToOne()
    {
        (BattleView view, SubUnit infantry, _) = Fixture(BattleWorld.Start(), line => new Dictionary<HexCell, TerrainKind> { [line.Near] = TerrainKind.Forest });

        JsonObject result = Assess(view, $"{{\"unitId\":\"{infantry.Id}\"}}");

        Assert.Equal(1, result["unit"]?["rangedRangeThisBeat"]?.GetValue<int>());
        Assert.Equal("none", At(result, "canAttackThisBeat", 0, "attackType").GetValue<string>());
    }

    /// <summary>Limits the units reported to the radius.</summary>
    /// <remarks>
    /// <para>Purpose: A radius of 1 leaves out the enemy two cells away.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No enemies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RadiusLimitsTheUnitsReported()
    {
        (BattleView view, SubUnit infantry, _) = Fixture(BattleWorld.Start());

        JsonObject result = Assess(view, $"{{\"unitId\":\"{infantry.Id}\",\"radius\":1}}");

        Assert.Empty(At(result, "nearbyEnemies").AsArray());
    }

    /// <summary>Reports the terrain bonus on a matching cell.</summary>
    /// <remarks>
    /// <para>Purpose: With only the terrain bonus on, forest-born infantry on a forest cell gets it, and the answer names the birth terrain and no birth origin.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Sources <c>terrain</c>, birth terrain <c>forest</c> and no <c>birthOrigin</c> key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReportsTheTerrainBonusOnAMatchingCell()
    {
        BattleWorld start = BattleWorld.Start();
        BattleWorld world = start with { State = start.State with { Settings = start.State.Settings with { Bonuses = start.State.Settings.Bonuses with { Origin = BonusLevel.Off, Terrain = BonusLevel.Low } } } };
        ToolLine line = ToolLine.In(world);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near) with { Origin = BattleToolFixtures.Birth(world, TerrainKind.Forest) };
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry, BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)], new Dictionary<HexCell, TerrainKind> { [line.Near] = TerrainKind.Forest });

        JsonObject unit = At(Assess(view, $"{{\"unitId\":\"{infantry.Id}\"}}"), "unit").AsObject();

        Assert.Equal(["terrain"], At(unit, "originBonusHere").AsArray().Select(source => source?.GetValue<string>()));
        Assert.Equal("forest", unit["birthTerrain"]?.GetValue<string>());
        Assert.False(unit.ContainsKey("birthOrigin"));
    }

    /// <summary>Gives the essential errors.</summary>
    /// <remarks>
    /// <para>Purpose: An unknown unit is an error, and assess_hex is not offered in a battle.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An error status for the unknown unit, and the reference's sentence for assess_hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GivesTheEssentialErrors()
    {
        (BattleView view, _, ToolLine line) = Fixture(BattleWorld.Start());
        var workspace = new ConsultWorkspace(view.Context.Map, view.Context.State with { Battle = view.Battle }, view.Seat);

        string hex = ToolRunner.Run(workspace, new HashSet<string>(["assess_hex"], StringComparer.Ordinal), "assess_hex", $"{{\"position\":\"{view.Area.TryCode(line.Far)}\"}}");

        Assert.Equal("error", Assess(view, "{\"unitId\":\"missing\"}")["status"]?.GetValue<string>());
        Assert.Equal("{\"status\":\"error\",\"error\":\"assess_hex is not available during tactical battles.\"}", hex);
    }
}
