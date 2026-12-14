using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the assess_unit and assess_hex tools.</summary>
/// <remarks>
/// <para>Purpose: Proves that the assessments equal the reference's, with fog of war and without it.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: All exported answers are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AssessToolTests
{
    /// <summary>Replays every exported call of assess_unit.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 11 calls and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedUnitAssessmentIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal) { ["assess_unit"] = AssessUnitTool.Run };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(11, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(2)));
    }

    /// <summary>Replays every exported call of assess_hex.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 15 calls and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedHexAssessmentIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal) { ["assess_hex"] = AssessHexTool.Run };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(15, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(2)));
    }

    /// <summary>Replays every exported call of estimate_combat.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 11 calls and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedCombatEstimateIsTheReferences()
    {
        Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools = new(StringComparer.Ordinal) { ["estimate_combat"] = EstimateCombatTool.Run };
        List<string> differences = ExportedToolRunner.Differences(tools, out int calls);
        Assert.Equal(11, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(2)));
    }

    /// <summary>Checks the refusals of the assessment tools.</summary>
    /// <remarks>
    /// <para>Purpose: A call without a unit ID, with an unknown unit, or with a position that is not a code gets the reference's text.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The three error texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadAssessmentCallsGetTheReferencesErrors()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        Assert.Equal("assess_unit requires unitId (string)", AssessUnitTool.Run(JsonNode.Parse("{}"), workspace)["error"]?.GetValue<string>());
        Assert.Equal("assess_unit requires unitId (string)", AssessUnitTool.Run(JsonNode.Parse("{\"unitId\":\"\"}"), workspace)["error"]?.GetValue<string>());
        Assert.Equal("Unit not found: x9-i9", AssessUnitTool.Run(JsonNode.Parse("{\"unitId\":\"x9-i9\"}"), workspace)["error"]?.GetValue<string>());
        Assert.Equal("assess_hex requires position as a briefing hex code (decoded to a map cell before this tool runs).", AssessHexTool.Run(JsonNode.Parse("{\"position\":\"nowhere\"}"), workspace)["error"]?.GetValue<string>());
    }
}
