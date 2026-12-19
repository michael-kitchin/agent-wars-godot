using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Briefings.Production;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;

namespace AgentWars.Core.Briefings;

/// <summary>Writes the strategic Commander's Briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatBriefing</c> of <c>briefingFormatter.ts</c>: the map-first briefing that opens the situation message, from the unit status to the active callbacks.</para>
/// <para>When to use: Once for each strategic consultation, before the sections that follow the briefing.</para>
/// <para>Expected outcome: The briefing text in the reference's order, with its heading marks and blank lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BriefingFormatter
{
    /// <summary>Writes the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the sections in the reference's order. A part whose text is empty is left out, with the blank lines the reference writes around it.</para>
    /// <para>When to use: By the consultation prompt.</para>
    /// <para>Expected outcome: The briefing, and the facts the opening message asks for.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="flags">The tool groups of the consultation.</param>
    /// <param name="plan">The campaign plan, or null when orders are off.</param>
    /// <param name="mentionGetMap">Whether the get_map tool is listed.</param>
    public static BriefingText Format(ConsultWorkspace workspace, ToolFlags flags, CampaignPlan? plan, bool mentionGetMap)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        CommanderView view = workspace.View;
        UnitBriefing units = UnitBriefing.For(workspace, plan, OptionRows.Collect(ActionIndex.For(view), plan), flags.OrdersEnabled);
        StatusInjection injection = StatusInjection.For(workspace, flags, plan, units);
        string attention = units.AttentionBullets;
        string?[] bullets =
        [
            flags.ProductionEnabled ? ProductionAttention.Bullet(injection.Production.IdleHexes) : null,
            flags.ProductionEnabled ? PausedProduction.SeeAlso(injection.Production.PausedHexes) : null,
            injection.CampaignAttention,
            .. injection.AdditionalAttention,
        ];
        attention = bullets.Aggregate(attention, ProductionAttention.Append);
        List<string> sections =
        [
            $"{HeadingText.TopLevel(SectionHeadings.CommandersBriefing)}\n\n",
            units.Narrative,
            Heading(SectionHeadings.UnitStatusAndThreats),
            units.StatusTable,
            Heading(SectionHeadings.AttentionFlags),
            attention,
        ];
        var odds = new BestOptionsOdds(workspace);
        Add(sections, BestOptionsTable.Section(view, plan, mentionGetMap, odds.Resolve));
        Add(sections, Shift(injection.CampaignText));
        Add(sections, Shift(injection.OperationsText));
        string supplemental = SupplementalHexSection.Build(workspace);
        if (supplemental.Trim().Length > 0)
        {
            sections.Add($"\n\n{supplemental}");
        }

        Add(sections, RecentTurnNotesSection.Build(view, view.BattleRows));
        if (injection.Production.Text.Trim().Length > 0)
        {
            Add(sections, Shift(injection.Production.Text));
        }
        else if (flags.ProductionEnabled)
        {
            Add(sections, Shift(ProductionBriefing.EmptySection()));
        }

        Add(sections, Shift(injection.MemoryText));
        Add(sections, Shift(injection.StandingOrderText));
        sections.Add(Heading(SectionHeadings.ActiveCallbacks));
        sections.Add(units.ActiveCallbacks);
        string text = string.Concat(sections);
        return new BriefingText(
            text,
            text.Contains($"### {SectionHeadings.BestOptionsThisTurn}", StringComparison.Ordinal),
            flags.ProductionEnabled && ProductionAttention.Bullet(injection.Production.IdleHexes) is not null,
            injection.CampaignAttention is not null,
            injection.HasOperationOptions)
        {
            Assessed = units.Assessments.Length + view.Units.Where(unit => unit.Owner != Owner.Of(workspace.Seat)).Select(unit => unit.Cell).Distinct().Count(),
        };
    }

    /// <summary>Writes a second-level heading the way the reference's helper does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's markdownHeading2: two line feeds before the heading and two after.</para>
    /// <para>When to use: By Format.</para>
    /// <para>Expected outcome: The heading text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    private static string Heading(string title) => $"\n\n{HeadingText.Sub(title)}\n\n";

    /// <summary>Shifts a section down one heading level and trims it.</summary>
    /// <remarks>
    /// <para>Purpose: Sections written at the top level sit under the briefing's heading.</para>
    /// <para>When to use: By Format.</para>
    /// <para>Expected outcome: The shifted text, or an empty text for a blank section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="section">The section.</param>
    private static string Shift(string section) => section.Trim().Length == 0 ? string.Empty : HeadingText.ShiftHeadings(section.Trim(), 1);

    /// <summary>Adds a section after two line feeds, or leaves it out when it is blank.</summary>
    /// <remarks>
    /// <para>Purpose: The reference pushes <c>'\n\n' + section</c> only for a section with text.</para>
    /// <para>When to use: By Format.</para>
    /// <para>Expected outcome: The list is longer by one entry when the section has text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sections">The parts so far.</param>
    /// <param name="section">The section.</param>
    private static void Add(List<string> sections, string section)
    {
        if (section.Trim().Length > 0)
        {
            sections.Add($"\n\n{section.Trim()}");
        }
    }
}
