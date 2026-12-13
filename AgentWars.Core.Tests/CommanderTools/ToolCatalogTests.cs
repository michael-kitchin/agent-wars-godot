using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the tool list and the tool runner.</summary>
/// <remarks>
/// <para>Purpose: Proves that the tools a model is offered and the answers it gets are the reference's, and ports the tests of the tool groups.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: Every exported request offers the same tools and every exported call has the same answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ToolCatalogTests
{
    /// <summary>Compares the tool list of the first request of every consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The tools follow from the enabled groups and from whether the briefing is precomputed.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 113 consultations offer tools, and each list is the reference's as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOfferedToolListIsTheReferences()
    {
        int offered = 0;
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(ExportedAi.Match(name)))
            {
                JsonNode? request = JsonNode.Parse(ExportedAi.Text(step.Json.GetProperty("request")));
                if (request?["tools"] is not JsonArray wanted)
                {
                    continue;
                }

                offered++;
                string[] groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
                ImmutableArray<string> enabled = ToolGroups.ForConsult(ToolGroups.NamesForGroups(groups), step.Json.GetProperty("usePrecomputation").GetBoolean());
                string mine = ReferenceJson.Write(ToolCatalog.Definitions(enabled));
                if (!string.Equals(mine, ReferenceJson.Write(wanted), StringComparison.Ordinal))
                {
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()}: wanted [{ReferenceJson.Write(wanted)[..200]}] got [{mine[..Math.Min(200, mine.Length)]}]");
                }
            }
        }

        Assert.Equal(113, offered);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(2)));
    }

    /// <summary>Runs every exported call through the tool runner.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the text of each answer with the reference's, with the calls of a consultation run in order on one workspace.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 931 calls and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedCallRunsToTheReferencesAnswer()
    {
        HashSet<string> all = [.. ToolGroups.AllNames()];
        List<string> differences = ExportedToolRunner.Differences(all, (workspace, call) => ToolRunner.Run(workspace, all, call.Name, call.Arguments), out int calls);
        Assert.Equal(931, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Checks the refusals of the tool runner.</summary>
    /// <remarks>
    /// <para>Purpose: A tool that is not enabled, arguments that are not JSON and a hex code that is not on the map get the reference's answers.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The disabled text, a usage error for an empty object, and the hex error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRunnerRefusesWhatTheReferenceRefuses()
    {
        var workspace = ExportedWorkspace.First("europe");
        HashSet<string> planning = ["get_map", "assess_unit"];
        Assert.Equal("{\"status\":\"error\",\"error\":\"Tool rules is disabled.\"}", ToolRunner.Run(workspace, planning, "rules", "{}"));
        Assert.Equal("{\"status\":\"error\",\"error\":\"Tool nonsense is disabled.\"}", ToolRunner.Run(workspace, planning, "nonsense", "{}"));
        Assert.Equal("{\"status\":\"error\",\"error\":\"assess_unit requires unitId (string)\"}", ToolRunner.Run(workspace, planning, "assess_unit", "not json"));
        Assert.Equal("{\"status\":\"error\",\"error\":\"assess_unit requires unitId (string)\"}", ToolRunner.Run(workspace, planning, "assess_unit", string.Empty));
        Assert.Equal("{\"status\":\"error\",\"error\":\"Invalid briefing hex code in tool arguments.\"}", ToolRunner.Run(workspace, planning, "get_map", "{\"center\":\"ZZ\"}"));
    }

    /// <summary>Checks which groups hold which tools.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>openRouterToolGroups.test.ts</c>, strategic cases: the production group holds the mercenary tools, and a consultation with only planning keeps its map and rules.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The tool names of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupsHoldTheReferencesTools()
    {
        ToolGroup production = Assert.Single(ToolGroups.Registry, group => group.Id == "production");
        Assert.Contains("query_mercenaries", production.ToolNames);
        Assert.Contains("hire_mercenaries", production.ToolNames);
        ImmutableArray<string> planning = ToolGroups.NamesForGroups(["planning"]);
        Assert.Equal(["check_distance", "get_map", "plan_route", "rules"], ToolGroups.ForConsult(planning, true).Order(StringComparer.Ordinal));
    }
}
