using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Checks the tools that read the commander's tables and the two that change them.</summary>
/// <remarks>
/// <para>Purpose: Compares the answers of memory_read, query_orders, query_production, set_build_queue, query_mercenaries and hire_mercenaries with the reference's.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: Every exported answer is equal as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultToolTests
{
    /// <summary>Runs every exported call of the six tools in the order of its consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the six tools.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Every answer is equal, once the database's row numbers are masked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedAnswerIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal)
        {
            ["memory_read"] = MemoryTool.Run,
            ["query_orders"] = OrdersTool.Run,
            ["query_production"] = ProductionTools.QueryProduction,
            ["set_build_queue"] = ProductionTools.SetBuildQueue,
            ["query_mercenaries"] = MercenaryTools.QueryMercenaries,
            ["hire_mercenaries"] = MercenaryTools.HireMercenaries,
        };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(91 + 92 + 79 + 85 + 87 + 92, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }
}
