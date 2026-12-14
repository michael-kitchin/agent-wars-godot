using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Units;

/// <summary>Pins the receding rule and the orderless mission rule.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference tests of the standing march receding rule and of Action needed for orderless units.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingOrderRulesTests
{
    /// <summary>An empty set of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for "no unit is held by an operation" and "no unit has an air-strike row" in the calls under test.</para>
    /// <para>When to use: As the argument of the table, mission count and attention flag calls that take a set of IDs.</para>
    /// <para>Expected outcome: A set with no members. It is never changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlySet<string> NoIds = new HashSet<string>();

    /// <summary>Builds the assessment of an infantry unit with one nearby enemy.</summary>
    /// <remarks>
    /// <para>Purpose: The receding rule reads only the unit's order and position and the nearest enemy's position, so the test needs nothing more.</para>
    /// <para>When to use: By <see cref="AnEnRouteDefendStepThatIsFartherFromTheEnemyRecedes"/> to try several orders on the same two hexes.</para>
    /// <para>Expected outcome: An assessment of "opp-inf-1" at the unit's hex, carrying the order, with enemy "hum-1" at the enemy's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The standing order of the unit, or null for none.</param>
    /// <param name="codes">The hex codes of the map.</param>
    /// <param name="unit">The code of the unit's hex.</param>
    /// <param name="enemy">The code of the enemy's hex.</param>
    private static UnitAssessment Infantry(JsonObject? order, MapCodes codes, string unit, string enemy) => new("opp-inf-1", new JsonObject
    {
        ["status"] = "ok",
        ["unit"] = new JsonObject { ["unitId"] = "opp-inf-1", ["type"] = "infantry", ["position"] = unit, ["currentStandingOrder"] = order },
        ["nearbyEnemies"] = new JsonArray(new JsonObject { ["unitId"] = "hum-1", ["position"] = enemy }),
    }, codes);

    /// <summary>A defend or march order whose next step or destination lies farther from the nearest enemy is flagged as receding.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the receding rule on a test map with the unit one hex from the enemy and the step two hexes away.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: An en route defend order with a farther next step recedes. One with no next step does not, a holding defend order does not, and a march to the far hex does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnRouteDefendStepThatIsFartherFromTheEnemyRecedes()
    {
        GameMap map = TestMaps.Create();
        MapCodes codes = MapCodes.For(map);
        HexCell enemy = map.Hexes.Keys.First(cell => map.Hexes.Keys.Count(other => HexRange.Distance(cell, other) == 1) > 1 && map.Hexes.Keys.Any(other => HexRange.Distance(cell, other) == 2));
        HexCell near = map.Hexes.Keys.First(cell => HexRange.Distance(enemy, cell) == 1);
        HexCell far = map.Hexes.Keys.First(cell => HexRange.Distance(enemy, cell) == 2);
        string unit = codes.Code(near);
        string target = codes.Code(enemy);
        Assert.True(StandingMarchReceding.Recedes(Infantry(new JsonObject { ["type"] = "defend", ["status"] = "en_route", ["nextMoveHex"] = codes.Code(far) }, codes, unit, target)));
        Assert.False(StandingMarchReceding.Recedes(Infantry(new JsonObject { ["type"] = "defend", ["status"] = "en_route" }, codes, unit, target)));
        Assert.False(StandingMarchReceding.Recedes(Infantry(new JsonObject { ["type"] = "defend", ["status"] = "holding", ["defendHex"] = unit }, codes, unit, target)));
        Assert.True(StandingMarchReceding.Recedes(Infantry(new JsonObject { ["type"] = "march", ["status"] = "en_route", ["destination"] = codes.Code(far) }, codes, unit, target)));
    }

    /// <summary>A unit with no standing order is marked "yes" in the status table only when it has a suggestion or a one-step move, and is counted for the attention flag the same way.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the orderless mission rule on four hand-made units: one with a suggested destination, one with a one-step move, one with neither, and one with an order in good standing.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The first two rows end in "yes", the third in "no" and the fourth in "no (quiet)". The mission count is 2, or 1 when one unit is held by an operation, and the attention flag reads "2 unit(s) have no standing order and can take a mission this turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleUnitIsOnlyMarkedWhenAMissionCanBeTaken()
    {
        MapCodes codes = MapCodes.For(TestMaps.Create());
        UnitAssessment Idle(string id, JsonObject? order) => new(id, new JsonObject
        {
            ["status"] = "ok",
            ["unit"] = new JsonObject { ["unitId"] = id, ["type"] = "infantry", ["currentStandingOrder"] = order },
            ["nearbyEnemies"] = new JsonArray(),
            ["threats"] = new JsonArray(),
            ["canAttackThisTurn"] = new JsonArray(),
        }, codes);
        var action = new OrderlessAction(new HashSet<string> { "blind" }, new HashSet<string> { "stepper" }, NoIds);
        UnitAssessment[] all = [Idle("blind", null), Idle("stepper", null), Idle("nowhere", null), Idle("busy", new JsonObject { ["type"] = "march", ["status"] = "en_route" })];
        string table = UnitStatusTable.Build(all, true, MatchBonuses.Off, action, NoIds);
        string Row(string id) => table.Split('\n').First(line => line.Contains(id, StringComparison.Ordinal));
        Assert.EndsWith("| yes |", Row("blind"), StringComparison.Ordinal);
        Assert.EndsWith("| yes |", Row("stepper"), StringComparison.Ordinal);
        Assert.EndsWith("| no |", Row("nowhere"), StringComparison.Ordinal);
        Assert.EndsWith("| no (quiet) |", Row("busy"), StringComparison.Ordinal);
        Assert.Equal(2, action.MissionCount(all, NoIds));
        Assert.Equal(1, action.MissionCount(all, new HashSet<string> { "blind" }));
        Assert.Equal("- 2 unit(s) have no standing order and can take a mission this turn. Assign the Suggested Destination when that cell names one, and copy a Best Options move or strike when the table lists that unit.", AttentionFlags.Build(all, true, action, NoIds, NoIds));
    }
}
