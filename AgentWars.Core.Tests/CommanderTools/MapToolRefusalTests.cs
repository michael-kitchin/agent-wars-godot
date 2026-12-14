using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the refusals and edge cases of the map and route tools.</summary>
/// <remarks>
/// <para>Purpose: The exported calls hold only a few bad arguments, so the rarer refusals are checked here against the reference's code.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: Each refusal has the reference's text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapToolRefusalTests
{
    /// <summary>Makes the workspace of the first exported consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tools a real map, state and view.</para>
    /// <para>When to use: By each test.</para>
    /// <para>Expected outcome: A fresh workspace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ConsultWorkspace Workspace() => ExportedWorkspace.First("europe");

    /// <summary>Calls a tool with arguments written as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By each test.</para>
    /// <para>Expected outcome: The answer's error text, or null for an answer that is not an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tool">The tool.</param>
    /// <param name="arguments">The arguments as JSON text.</param>
    /// <param name="workspace">The workspace.</param>
    private static string? Error(Func<JsonNode?, ConsultWorkspace, JsonObject> tool, string arguments, ConsultWorkspace workspace) =>
        tool(JsonNode.Parse(arguments), workspace) is { } answer && answer["status"]?.GetValue<string>() == "error" ? answer["error"]?.GetValue<string>() : null;

    /// <summary>Checks the radius and center refusals of get_map.</summary>
    /// <remarks>
    /// <para>Purpose: The radius is checked before the center, a null radius is refused and a radius of 0 draws one hex.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GetMapRefusesABadRadiusBeforeABadCenter()
    {
        ConsultWorkspace workspace = Workspace();
        string code = workspace.View.Codes.Code(workspace.View.Units[0].Cell);
        const string radius = "radius must be an integer from 0 to 8.";
        Assert.Equal(radius, Error(MapTool.Run, "{\"center\":\"" + code + "\",\"radius\":9}", workspace));
        Assert.Equal(radius, Error(MapTool.Run, "{\"center\":\"" + code + "\",\"radius\":-1}", workspace));
        Assert.Equal(radius, Error(MapTool.Run, "{\"center\":\"" + code + "\",\"radius\":1.5}", workspace));
        Assert.Equal(radius, Error(MapTool.Run, "{\"center\":\"" + code + "\",\"radius\":null}", workspace));
        Assert.Equal(radius, Error(MapTool.Run, "{\"center\":\"" + code + "\",\"radius\":\"2\"}", workspace));
        Assert.Equal(radius, Error(MapTool.Run, "{\"radius\":9}", workspace));
        Assert.Equal("That cell is not on the map.", Error(MapTool.Run, "{}", workspace));
        Assert.Equal("That cell is not on the map.", Error(MapTool.Run, "{\"center\":\"abc\"}", workspace));
        Assert.Equal("That cell is not on the map.", Error(MapTool.Run, "[1,2]", workspace));
        JsonObject single = MapTool.Run(JsonNode.Parse("{\"center\":\"" + code + "\",\"radius\":0}"), workspace);
        Assert.Equal(1, single["cellCount"]?.GetValue<int>());
        Assert.Equal(0, single["radius"]?.GetValue<int>());
    }

    /// <summary>Checks the argument refusals of plan_route.</summary>
    /// <remarks>
    /// <para>Purpose: The unit is checked first, an air unit needs a code, a missile never moves and an unseen unit is not found.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanRouteRefusesBadArguments()
    {
        ConsultWorkspace workspace = Workspace();
        string code = workspace.View.Codes.Code(workspace.View.Units[0].Cell);
        const string needs = "plan_route requires destination as a two-character briefing hex code from the operational map (see Available Tools schema); arguments are decoded before routing.";
        MatchUnit own = workspace.View.Units.First(unit => unit.Owner.Seat == workspace.Seat && unit.Type == UnitType.Infantry);
        Assert.Equal("plan_route requires unitId (string)", Error(RouteTool.Run, "{\"destination\":\"" + code + "\"}", workspace));
        Assert.Equal("plan_route requires unitId (string)", Error(RouteTool.Run, "{\"unitId\":4}", workspace));
        Assert.Equal(needs, Error(RouteTool.Run, "{\"unitId\":\"" + own.Id + "\"}", workspace));
        Assert.Equal(needs, Error(RouteTool.Run, "{\"unitId\":\"" + own.Id + "\",\"destination\":[1,2]}", workspace));
        Assert.Equal("Unit not found: zz-i9", Error(RouteTool.Run, "{\"unitId\":\"zz-i9\",\"destination\":\"" + code + "\"}", workspace));
        MatchUnit? air = workspace.View.Units.FirstOrDefault(unit => unit.Owner.Seat == workspace.Seat && unit.Type == UnitType.Air);
        if (air is not null)
        {
            Assert.Equal(needs, Error(RouteTool.Run, "{\"unitId\":\"" + air.Id + "\"}", workspace));
        }
    }

    /// <summary>Checks the maxTurns option of plan_route.</summary>
    /// <remarks>
    /// <para>Purpose: A limit below the turns of the route cuts it, and a limit of 0 leaves no turn. A text limit counts as a number.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The truncated answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanRouteCutsALongRouteAtMaxTurns()
    {
        ConsultWorkspace workspace = Workspace();
        MatchUnit infantry = workspace.View.Units.First(unit => unit.Owner.Seat == workspace.Seat && unit.Type == UnitType.Infantry);
        string Call(string destination, string options) => "{\"unitId\":\"" + infantry.Id + "\",\"destination\":\"" + destination + "\",\"options\":" + options + "}";
        string? destination = null;
        foreach (AgentWars.Core.Geometry.HexCell cell in workspace.Map.Hexes.Keys.OrderByDescending(candidate => AgentWars.Core.Geometry.HexRange.Distance(infantry.Cell, candidate) ?? 0).Take(400))
        {
            string code = workspace.View.Codes.Code(cell);
            if (RouteTool.Run(JsonNode.Parse(Call(code, "{\"avoidEnemies\":false}")), workspace) is { } found && found["status"]?.GetValue<string>() == "ok" && found["turnsRequired"]?.GetValue<int>() >= 2)
            {
                destination = code;
                break;
            }
        }

        Assert.NotNull(destination);
        JsonObject cut = RouteTool.Run(JsonNode.Parse(Call(destination, "{\"avoidEnemies\":false,\"maxTurns\":1}")), workspace);
        Assert.Equal(1, cut["path"]?.AsArray().Count);
        Assert.Equal(false, cut["reachable"]?.GetValue<bool>());
        Assert.Equal("Route truncated at maxTurns limit - destination not reached in 1 turns", cut["warnings"]?.AsArray().Last()?.GetValue<string>());
        JsonObject none = RouteTool.Run(JsonNode.Parse(Call(destination, "{\"avoidEnemies\":false,\"maxTurns\":\"0\"}")), workspace);
        Assert.Empty(none["path"]?.AsArray() ?? []);
        Assert.Equal(0, none["hexDistance"]?.GetValue<int>());
        Assert.Equal(workspace.View.Codes.Code(infantry.Cell), none["orderToHexCode"]?.GetValue<string>());
        Assert.Equal("0", none["turnsRequired"]?.GetValue<string>());
    }

    /// <summary>Checks the argument refusals of check_distance.</summary>
    /// <remarks>
    /// <para>Purpose: A call needs both hexes as codes and a unit type text.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CheckDistanceRefusesBadArguments()
    {
        ConsultWorkspace workspace = Workspace();
        string code = workspace.View.Codes.Code(workspace.View.Units[0].Cell);
        const string needs = "check_distance requires from, to, and unitType. from and to must each be a two-character briefing hex code (decoded to map cells before this tool runs).";
        Assert.Equal(needs, Error(DistanceTool.Run, "{\"from\":\"" + code + "\",\"to\":\"" + code + "\"}", workspace));
        Assert.Equal(needs, Error(DistanceTool.Run, "{\"from\":\"" + code + "\",\"unitType\":\"armor\"}", workspace));
        Assert.Equal(needs, Error(DistanceTool.Run, "{\"from\":\"" + code + "\",\"to\":3,\"unitType\":\"armor\"}", workspace));
        JsonObject same = DistanceTool.Run(JsonNode.Parse("{\"from\":\"" + code + "\",\"to\":\"" + code + "\",\"unitType\":\"infantry\"}"), workspace);
        Assert.Equal(0, same["hexDistance"]?.GetValue<int>());
        Assert.Equal(true, same["reachable"]?.GetValue<bool>());
        JsonObject missile = DistanceTool.Run(JsonNode.Parse("{\"from\":\"" + code + "\",\"to\":\"" + code + "\",\"unitType\":\"missile\"}"), workspace);
        Assert.Equal(0, missile["estimatedTurns"]?.GetValue<int>());
    }

    /// <summary>Checks tool arguments that name a key twice or hold half of a character.</summary>
    /// <remarks>
    /// <para>Purpose: The model writes the arguments. Such a text made .NET throw, which failed the whole consultation.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The last value counts, and a bad text gets an error answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArgumentsThatDotNetRefusesToReadStillGetAnAnswer()
    {
        ConsultWorkspace workspace = Workspace();
        string code = workspace.View.Codes.Code(workspace.View.Units[0].Cell);
        HashSet<string> enabled = ["get_map"];

        string repeated = ToolRunner.Run(workspace, enabled, "get_map", "{\"center\":\"" + code + "\",\"radius\":9,\"radius\":0}");
        string half = ToolRunner.Run(workspace, enabled, "get_map", "{\"center\":\"\\ud83d\",\"radius\":0}");

        Assert.Equal(1, JsonNode.Parse(repeated)!["cellCount"]?.GetValue<int>());
        Assert.Equal("error", JsonNode.Parse(half)!["status"]?.GetValue<string>());
    }
}
