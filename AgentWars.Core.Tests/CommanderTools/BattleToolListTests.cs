using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the tools and the tool text of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the battle cases of the reference's tests of the tool groups and of the battle tool prompt text.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: A battle offers the six tools that have a battle form, and its prompt text names only tools that it offers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleToolListTests
{
    /// <summary>The tools a battle offers when every group is on.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tools that the prompt text of a battle may cite.</para>
    /// <para>When to use: Read by the tests of the prompt text.</para>
    /// <para>Expected outcome: Four tool names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] BattleTools = ["plan_route", "check_distance", "assess_unit", "estimate_combat"];

    /// <summary>Keeps the tools of every group that a battle can use.</summary>
    /// <remarks>
    /// <para>Purpose: A battle drops the memory, orders and production groups and assess_hex, and keeps the rest in order.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Six tool names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleKeepsTheToolsOfEveryEnabledGroup()
    {
        Assert.Equal(
            ["assess_unit", "check_distance", "estimate_combat", "get_map", "plan_route", "rules"],
            ToolGroups.ForBattle(ToolGroups.AllNames()).Order(StringComparer.Ordinal));
    }

    /// <summary>Honors a group that the match switched off.</summary>
    /// <remarks>
    /// <para>Purpose: A battle offers only the planning tools when only planning is on.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Four tool names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleHonorsTheSwitchedOffGroups()
    {
        ImmutableArray<string> planning = ToolGroups.NamesForGroups(["planning"]);

        Assert.Equal(["check_distance", "get_map", "plan_route", "rules"], ToolGroups.ForBattle(planning).Order(StringComparer.Ordinal));
        Assert.Equal(["check_distance", "get_map", "plan_route", "rules"], ToolGroups.ForConsult(planning, true, true).Order(StringComparer.Ordinal));
    }

    /// <summary>Drops the tools of the strategic turn from a battle consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The consultation list for a battle holds no memory, order or production tool and no assess_hex, with or without the host's briefing.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: With no briefing the assessment and estimation tools stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleConsultationListsOnlyBattleTools()
    {
        Assert.Equal(
            ["assess_unit", "check_distance", "estimate_combat", "get_map", "plan_route", "rules"],
            ToolGroups.ForConsult(null, false, true).Order(StringComparer.Ordinal));
        Assert.Equal(["check_distance", "get_map", "plan_route", "rules"], ToolGroups.ForConsult(null, true, true).Order(StringComparer.Ordinal));
        Assert.Contains("memory_read", ToolGroups.ForConsult(null, true));
    }

    /// <summary>Names the assessment and estimation tools in the guidance when they are on.</summary>
    /// <remarks>
    /// <para>Purpose: The guidance of a battle says assess_unit is optional and one sub-unit per parent is enough, and never names assess_hex.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The strategic wording is absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGuidanceNamesTheBattleToolsAndNeverAssessHex()
    {
        string guidance = ToolsText.UsageGuidance(ToolGroups.FlagsFor(BattleTools), true, true);

        Assert.Contains("assess_unit is optional", guidance, StringComparison.Ordinal);
        Assert.Contains("one sub-unit per parent", guidance, StringComparison.Ordinal);
        Assert.DoesNotContain("results will be identical", guidance, StringComparison.Ordinal);
        Assert.DoesNotContain("estimate_combat before any", guidance, StringComparison.Ordinal);
        Assert.DoesNotContain("assess_hex", guidance, StringComparison.Ordinal);
    }

    /// <summary>Names neither tool when only planning is on.</summary>
    /// <remarks>
    /// <para>Purpose: The guidance cites a tool only when the battle offers it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No assess_unit and no estimate_combat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGuidanceNamesNeitherToolWhenOnlyPlanningIsOn()
    {
        string guidance = ToolsText.UsageGuidance(ToolGroups.FlagsFor(["plan_route", "check_distance"]), true, true);

        Assert.DoesNotContain("assess_unit", guidance, StringComparison.Ordinal);
        Assert.DoesNotContain("estimate_combat", guidance, StringComparison.Ordinal);
    }

    /// <summary>Leaves plan_route out of the introduction when planning is off.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's introduction names the routing tool only when it is offered.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Neither plan_route nor the routing tool is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheIntroductionOmitsPlanRouteWhenPlanningIsOff()
    {
        ToolFlags flags = ToolGroups.FlagsFor(["assess_unit", "estimate_combat"]);

        string intro = ToolsText.Intro(flags, true, true, true);

        Assert.DoesNotContain("plan_route", intro, StringComparison.Ordinal);
        Assert.DoesNotContain("routing tool", intro, StringComparison.Ordinal);
        Assert.Contains("sub-unit", intro, StringComparison.Ordinal);
    }

    /// <summary>Uses the battle lines in the tool list and keeps the shared lines elsewhere.</summary>
    /// <remarks>
    /// <para>Purpose: Battle tools follow battle rules, so assess_unit and estimate_combat say so, and a strategic list keeps its wording.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle lines differ from the shared ones, and the others are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheToolListUsesTheBattleLinesAndTheStrategicListKeepsItsOwn()
    {
        Assert.StartsWith("assess_unit(unitId, radius?) - Battle briefing on one sub-unit", ToolPromptLines.For("assess_unit", false, false, true), StringComparison.Ordinal);
        Assert.Contains("Does not cover air strikes", ToolPromptLines.For("estimate_combat", false, false, true), StringComparison.Ordinal);
        Assert.Contains("Best Options already gives Odds", ToolPromptLines.For("estimate_combat", false, false, true), StringComparison.Ordinal);
        Assert.Contains("one of your units", ToolPromptLines.For("assess_unit", false, false), StringComparison.Ordinal);
        Assert.Equal(ToolPromptLines.For("plan_route", true, false), ToolPromptLines.For("plan_route", true, true, true));
    }
}
