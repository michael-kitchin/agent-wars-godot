using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the get_map tool.</summary>
/// <remarks>
/// <para>Purpose: Proves that the drawings and refusals equal the reference's.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: All exported answers are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapToolTests
{
    /// <summary>Replays every exported call of get_map.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 92 calls and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedAnswerIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal) { ["get_map"] = MapTool.Run };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(92, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Replays every exported call of plan_route and check_distance.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 87 calls of each tool and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedRouteAndDistanceAnswerIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal) { ["plan_route"] = RouteTool.Run, ["check_distance"] = DistanceTool.Run };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(87 + 87, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }
}
