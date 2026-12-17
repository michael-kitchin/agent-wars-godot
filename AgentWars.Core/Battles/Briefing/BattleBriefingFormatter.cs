using System.Collections.Immutable;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Writes the Commander's Briefing of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatTacticalBriefing</c>: the briefing's sections that apply in a battle, from the unit status to the active callbacks, without the standing orders, production and memory sections.</para>
/// <para>When to use: Once for each battle consultation, in the situation message.</para>
/// <para>Expected outcome: The briefing text with its heading marks and blank lines as the reference writes them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleBriefingFormatter
{
    /// <summary>Writes the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the sections in the reference's order: narrative, unit status, attention flags, operational map with Best Options, recent beat notes and active callbacks.</para>
    /// <para>When to use: By the battle consultation prompt.</para>
    /// <para>Expected outcome: The briefing text.</para>
    /// <para>Exceptions: An invalid operation exception when the workspace holds no battle for its seat.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace, which holds the battle view.</param>
    /// <param name="notes">The notes the seat wrote in earlier beats of this battle.</param>
    /// <param name="mentionGetMap">True to tell the model that get_map shows more.</param>
    public static string Format(ConsultWorkspace workspace, IEnumerable<BattleBeatNote> notes, bool mentionGetMap)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(notes);
        BattleView view = workspace.Battle ?? throw new InvalidOperationException("The consultation is not in a battle.");
        GameLog.Debug("Writing the briefing of {0} in battle {1}", view.Seat, view.Battle.Id);
        ImmutableArray<UnitAssessment> assessments = BattleAssessments.For(view, workspace.View.Codes);
        MatchBonuses bonuses = view.Context.State.Settings.Bonuses;
        IReadOnlySet<string> none = new HashSet<string>(StringComparer.Ordinal);
        List<string> sections =
        [
            $"{HeadingText.TopLevel(SectionHeadings.CommandersBriefing)}\n\n",
            BattleAssessments.Narrative(view, assessments),
            Heading(SectionHeadings.UnitStatusAndThreats),
            UnitStatusTable.Build(assessments, false, bonuses, null, none, true),
            Heading(SectionHeadings.AttentionFlags),
            AttentionFlags.Build(assessments, false, null, none, none, true),
            Heading(SectionHeadings.OperationalMap),
            BattleOperationalMap.Build(view, BattleOptionRows.Collect(view), mentionGetMap),
        ];
        string recent = BattleRecentNotes.Build(view, notes).Trim();
        if (recent.Length > 0)
        {
            sections.Add($"\n\n{recent}");
        }

        MatchSeat own = view.Context.State.Seats.First(seat => seat.Id == view.Seat);
        sections.Add(Heading(SectionHeadings.ActiveCallbacks));
        sections.Add(ActiveCallbacksSection.Build(own.Memory.Callbacks, cell => view.Area.TryCode(cell)));
        return string.Concat(sections);
    }

    /// <summary>Writes a second-level heading the way the reference's helper does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's markdownHeading2: two line feeds before the heading and two after.</para>
    /// <para>When to use: By <see cref="Format"/>.</para>
    /// <para>Expected outcome: The heading text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    private static string Heading(string title) => $"\n\n{HeadingText.Sub(title)}\n\n";
}
