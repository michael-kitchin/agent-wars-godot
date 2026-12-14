using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Checks the coaching, tool and scenario texts that the exports do not reach.</summary>
/// <remarks>
/// <para>Purpose: Covers the branches that no exported consultation takes: other doctrines, a seat out of the match, a prompt with no briefing.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The texts follow their gates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CoachingTextTests
{
    /// <summary>Checks the three doctrine blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's doctrine cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each doctrine names its objective and its extra line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachDoctrineNamesItsObjective()
    {
        string aggressive = DoctrineText.Strategic(Doctrine.Aggressive, true);
        Assert.StartsWith("- Your doctrine is aggressive:\n    (1) Advance on the campaign target from the first turn", aggressive, StringComparison.Ordinal);
        Assert.EndsWith("(4) Keep only enough force at home to stop a raid from taking it.", aggressive, StringComparison.Ordinal);
        string cautious = DoctrineText.Strategic(Doctrine.Cautious, false);
        Assert.Contains("send the rest toward the nearest enemy home region.", cautious, StringComparison.Ordinal);
        Assert.EndsWith("(4) Strike enemy cities, airports, and seaports from range before you commit ground units.", cautious, StringComparison.Ordinal);
        string balanced = DoctrineText.Strategic(Doctrine.Balanced, true);
        Assert.Contains("(1) Advance on the campaign target while your home cities are safe.", balanced, StringComparison.Ordinal);
        Assert.EndsWith("Production the enemy loses is force it cannot bring.", balanced, StringComparison.Ordinal);
    }

    /// <summary>Checks the posture and operation rules against their gates.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the campaign wording.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The campaign wording appears only with a campaign, and the launch paragraphs only with commands.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRuleBlocksFollowTheirGates()
    {
        string withCampaign = PostureRuleText.Build(true);
        string without = PostureRuleText.Build(false);
        Assert.Contains("leans production, operations, and the campaign the same way", withCampaign, StringComparison.Ordinal);
        Assert.Contains("Which posture fits depends on how you can reach the enemy", withCampaign, StringComparison.Ordinal);
        Assert.Contains("leans production and operations the same way", without, StringComparison.Ordinal);
        Assert.DoesNotContain("Which posture fits", without, StringComparison.Ordinal);
        Assert.EndsWith("not from how those campaigns went.", without, StringComparison.Ordinal);
        string commands = OperationRuleText.Build(true, true);
        Assert.Contains("Operation Options lists up to 5 operations", commands, StringComparison.Ordinal);
        Assert.Contains("A campaign lift is the campaign's own sea operation.", commands, StringComparison.Ordinal);
        string quiet = OperationRuleText.Build(false, false);
        Assert.DoesNotContain("Operation Options lists", quiet, StringComparison.Ordinal);
        Assert.DoesNotContain("A campaign lift is the campaign's own", quiet, StringComparison.Ordinal);
        Assert.Contains("at least 75% of its ground units", quiet, StringComparison.Ordinal);
        Assert.Contains("You may instead launch a land row", CampaignRuleText.Build(true), StringComparison.Ordinal);
        Assert.DoesNotContain("You may instead launch a land row", CampaignRuleText.Build(false), StringComparison.Ordinal);
    }

    /// <summary>Checks the Sides table for a seat that is out and for Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the branches that need a knocked out side.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat is first, the out seat says since when, and the notes follow their flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSidesTablePutsTheSeatFirst()
    {
        SideCode one = new(SeatKind.Ai, 1);
        SideCode two = new(SeatKind.Ai, 2);
        ImmutableArray<SidesPromptSeat> seats = [new(one, "Alpha", null), new(two, "Beta", 7)];
        string table = SidesBlock.Build(two, seats, true, true);
        string[] lines = table.Split('\n');
        Assert.Equal("## Sides", lines[0]);
        Assert.Equal("| Beta (you) | a2 | Beta | Out since turn 7; its units are now neutral |", lines[4]);
        Assert.Equal("| Alpha | a1 | Alpha | Active |", lines[5]);
        Assert.StartsWith("| Neutral | (keeps the prefix of the side it came from) | none | Garrisons hold", lines[6], StringComparison.Ordinal);
        Assert.Equal(MercenaryRuleText.IdPrefixNote, lines[^1]);
        Assert.Equal(string.Empty, SidesBlock.Build(one, [], true, true));
        Assert.DoesNotContain("Neutral", SidesBlock.Build(one, seats, false, false), StringComparison.Ordinal);
    }

    /// <summary>Checks the tool groups and the flags they set.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's group cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A briefing drops the assessment and estimation tools, and the flags follow the names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheToolGroupsSetTheFlags()
    {
        ImmutableArray<string> all = ToolGroups.AllNames();
        Assert.Equal(13, all.Length);
        ImmutableArray<string> brief = ToolGroups.ForConsult(null, true);
        Assert.DoesNotContain("assess_unit", brief);
        Assert.DoesNotContain("estimate_combat", brief);
        Assert.Contains("plan_route", brief);
        Assert.Equal(all, ToolGroups.ForConsult(null, false));
        Assert.Equal(["plan_route", "check_distance", "get_map", "rules", "memory_read"], ToolGroups.NamesForGroups(["memory", "planning"]).Where(name => name != "unknown"));
        ToolFlags none = ToolGroups.FlagsFor([]);
        Assert.True(none.FallbackMovementEnabled);
        Assert.False(none.ProductionEnabled);
        ToolFlags only = ToolGroups.FlagsFor(["query_orders", "hire_mercenaries"]);
        Assert.True(only.OrdersEnabled);
        Assert.False(only.ProductionEnabled);
        Assert.False(only.FallbackMovementEnabled);
        Assert.Equal(13, ToolPromptLines.Order.Length);
        Assert.Throws<ArgumentException>(() => ToolPromptLines.For("nope", false, false));
        Assert.DoesNotContain("naval units", ToolPromptLines.For("plan_route", false, false), StringComparison.Ordinal);
        Assert.EndsWith(ToolPromptLines.AirPlanRouteSuffix, ToolPromptLines.For("plan_route", true, true), StringComparison.Ordinal);
    }

    /// <summary>Checks the tools text of a prompt with no briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the branches that the exports never reach, because the host always writes a briefing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each branch gives the reference's wording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePromptWithoutABriefingTeachesTheTools()
    {
        ToolFlags full = ToolGroups.FlagsFor(null);
        Assert.StartsWith("Use these tools to plan movement and assess the battlefield before submitting orders.", ToolsText.Intro(full, false, true), StringComparison.Ordinal);
        Assert.Contains("Memory: use memory_read as needed", ToolsText.Intro(full, false, true), StringComparison.Ordinal);
        Assert.Equal("Use only the tools listed below. Do not call tools that are not in the list.\n", ToolsText.Intro(ToolGroups.FlagsFor([]), true, false));
        string guidance = ToolsText.UsageGuidance(full, false);
        Assert.Contains("- Start by reviewing your standing order statuses", guidance, StringComparison.Ordinal);
        Assert.Contains("- Use plan_route to understand multi-turn moves before issuing orders.", guidance, StringComparison.Ordinal);
        Assert.StartsWith("\n\n## How to Use These Tools Effectively\n\n", guidance, StringComparison.Ordinal);
        Assert.Contains("exact orderToHexCode from that unit's plan_route result", ToolsText.MovementInstruction(full, false), StringComparison.Ordinal);
        ToolFlags orders = ToolGroups.FlagsFor(["query_orders"]);
        Assert.Contains("You have no movement planning tools", ToolsText.MovementInstruction(orders, true), StringComparison.Ordinal);
        Assert.Contains("Without planning/standing-order tools", ToolsText.MovementInstruction(ToolGroups.FlagsFor(["memory_read"]), true), StringComparison.Ordinal);
    }

    /// <summary>Checks the win condition texts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the share and the turn limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The share rounds as JavaScript rounds, and the limit sentence follows the rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWinConditionNamesTheShareAndTheLimit()
    {
        Assert.Equal(90, ScenarioGoalText.SharePercent(0.9));
        Assert.Equal(63, ScenarioGoalText.SharePercent(0.625));
        Assert.Contains("(at least 80% of its original urban cells)", ScenarioGoalText.RegionalWinPathsBullet(0.8), StringComparison.Ordinal);
        string limited = ScenarioGoalText.WinConditionReminder(new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30));
        Assert.Contains("The match ends after turn 30.", limited, StringComparison.Ordinal);
        Assert.DoesNotContain("The match ends after turn", ScenarioGoalText.WinConditionReminder(new VictorySettings(VictoryRule.LastSideStanding, null)), StringComparison.Ordinal);
        string objective = ScenarioGoalText.ScenarioObjective("Alpha", ["Beta", "Gamma"], null);
        Assert.Contains("- Enemy home regions: Beta, Gamma", objective, StringComparison.Ordinal);
        Assert.Contains("(1) Other sides and Neutral together holding every hex of the enemy home region, OR", objective, StringComparison.Ordinal);
    }
}
