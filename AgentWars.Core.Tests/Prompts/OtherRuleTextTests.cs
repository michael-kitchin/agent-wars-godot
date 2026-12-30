using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Checks the air, fortification, mercenary and heading texts of a prompt.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of those small modules.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: Every wording equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OtherRuleTextTests
{
    /// <summary>Builds gates for the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same starting point.</para>
    /// <para>When to use: Called by the tests.</para>
    /// <para>Expected outcome: Gates with every optional clause off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RuleTextGates Gates() => new(MapCatalog.Global.Rules, MatchBonuses.Off) { Settings = PlainSettings.Off, MapId = MapCatalog.GlobalId };

    /// <summary>Checks the air rule.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the paragraph count, the capacity or the drop rule.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Five paragraphs, two infantry carried, a drop that loses everything aboard, and nothing without air units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAirRuleHasFiveParagraphsAndCarriesTwoInfantry()
    {
        string[] paragraphs = AirRuleText.Build(Gates() with { HasAirUnits = true }).Split("\n\n");
        Assert.Equal(5, paragraphs.Length);
        Assert.StartsWith("An air unit ferries any distance", paragraphs[0], StringComparison.Ordinal);
        Assert.Contains("Each hop is at most 4 hexes, or 2 into snow when the unit lacks the snow tag.", paragraphs[0], StringComparison.Ordinal);
        Assert.StartsWith("It carries up to 2 infantry units. embark with that air unit's id in navalUnitId loads one infantry unit on the same hex; give one embark row per unit.", paragraphs[2], StringComparison.Ordinal);
        Assert.StartsWith("airDrops lands every infantry unit aboard on a land hex within 3 of the current airport", paragraphs[3], StringComparison.Ordinal);
        Assert.Contains("if they do, all of that infantry is lost.", paragraphs[3], StringComparison.Ordinal);
        Assert.Equal(string.Empty, AirRuleText.Build(Gates()));
    }

    /// <summary>Checks the fortification rule and its production part.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the gate or the price.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The rule prints unless it is gated off, and the part names the global cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFortificationRuleAndItsProductionPartKeepTheirWording()
    {
        Assert.StartsWith("Fortifications: a hex's controller may fortify its intact city cells through production", FortificationRuleText.Build(Gates()), StringComparison.Ordinal);
        Assert.Null(FortificationRuleText.Build(Gates() with { IncludeFortificationRule = false }));
        Assert.Equal("fortification cost 20 per city cell (queue unitType \"fortification\", one cell per item)", FortificationRuleText.ProductionPart(Gates()));
    }

    /// <summary>Checks the credits and mercenary texts.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to a price, an upkeep or a sentence.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The global prices and the five-paragraph rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMercenaryAndCreditsTextsKeepTheirWording()
    {
        Assert.Contains("costs 20 production points and adds 20 credits", MercenaryRuleText.CreditsProductionPart(Gates()), StringComparison.Ordinal);
        string rule = MercenaryRuleText.Full(PlainSettings.Off);
        Assert.Contains("infantry 5 (Advanced 10), armor 10 (20), naval 25 (50), air 15 (30)", rule, StringComparison.Ordinal);
        string[] parts = rule.Split("\n\n");
        Assert.Equal(5, parts.Length);
        Assert.All(parts, part => Assert.DoesNotContain('\n', part));
        Assert.StartsWith("To fire a mercenary, add a dismiss_mercenary row to productionOrders. It turns Neutral at once", parts[3], StringComparison.Ordinal);
        Assert.StartsWith("A fired unit left alone in a cell takes the cell for Neutral", parts[4], StringComparison.Ordinal);
        Assert.Equal(
            "To hire, add {\"action\":\"raise_mercenaries\",\"hex\":\"<code>\",\"unitType\":\"infantry\",\"count\":1} or {\"action\":\"rehire_mercenary\",\"unitId\":\"<id>\"} rows to productionOrders. To fire a mercenary, add {\"action\":\"dismiss_mercenary\",\"unitId\":\"<id>\"}.",
            MercenaryRuleText.EnvelopeRowsSentence);
        Assert.Equal(
            "Queue more credits, and do not raise or rehire mercenaries this turn. Firing a mercenary you can spare also stops its upkeep.",
            MercenaryRuleText.FundsWarningAction);
        Assert.Equal(
            "A credits row adds 20 credits for each 20 production points it spends, and it stops when its count runs out. For steady income, give it a larger count, unless the Mercenaries section says your credits are more than you need. A city makes one production point per city cell each turn, so a count of 10 in a city with 20 city cells lasts about 10 turns.",
            MercenaryRuleText.CreditsCountGuidance(Gates()));
        Assert.Equal(
            "Treasury: 50 credits. Mercenary upkeep: 7 credits per turn for 1 mercenary. Hire orders already taken from the treasury this turn: 0 credits.",
            MercenaryRuleText.FundsLine(50, 7, 1, 0));
    }

    /// <summary>Checks the heading helpers.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the heading spelling, the shift or the wrap.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: One hash level for a helper, clamped shifts that skip fences, and wrapped long prose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHeadingHelpersKeepTheirBehavior()
    {
        Assert.Equal("# Rules", HeadingText.TopLevel("Rules"));
        Assert.Equal("## Rules", HeadingText.Sub("Rules"));
        Assert.Equal("## A\n```\n# B\n```\n###### C\n###### D", HeadingText.ShiftHeadings("# A\n```\n# B\n```\n##### C\n###### D", 1));
        Assert.Equal("# A\n# B", HeadingText.ShiftHeadings("## A\n# B", -1));
        string longLine = string.Join(' ', Enumerable.Repeat("One sentence that is quite long indeed.", 40));
        string wrapped = HeadingText.WrapLongProseLines(longLine, 300);
        Assert.All(wrapped.Split('\n'), row => Assert.True(row.Length <= 300));
        Assert.Equal(longLine, wrapped.Replace('\n', ' '));
        string table = "| " + new string('x', 800) + " |";
        Assert.Equal(table, HeadingText.WrapLongProseLines(table));
        Assert.Equal("- " + string.Join(' ', Enumerable.Repeat("Word.", 5)), HeadingText.WrapLongProseLines("- " + string.Join(' ', Enumerable.Repeat("Word.", 5)), 700));
    }

    /// <summary>Checks that the titles equal the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a typo in a title.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: A few known titles have their exact text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTitlesMatchTheReference()
    {
        Assert.Equal("Commander's Briefing", SectionHeadings.CommandersBriefing);
        Assert.Equal("Your Strategic Memory", SectionHeadings.StrategicMemory);
        Assert.Equal("Active Operations", SectionHeadings.Operations);
        Assert.Equal("Scenario Objective (Required)", SectionHeadings.ScenarioObjective);
        Assert.Equal("How to Use These Tools Effectively", SectionHeadings.ToolUsageGuidance);
        Assert.Equal("Rule Lookup", SubsectionHeadings.RuleLookup);
        Assert.Equal("Side Records", SideSectionHeadings.SideRecords);
    }
}
