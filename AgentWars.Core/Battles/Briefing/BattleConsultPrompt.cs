using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Talk;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Writes the messages that open a battle consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical half of the reference's <c>buildConsultPromptParts</c> and <c>buildConsultMessages</c>: the system message, the lead-in and the situation message with the battle's briefing.</para>
/// <para>When to use: Once at the start of each battle consultation, on a workspace that holds the battle.</para>
/// <para>Expected outcome: The messages, equal to the reference's character by character for the same battle.</para>
/// <para>Exceptions: An argument null exception when an argument is missing, and an invalid operation exception when the workspace holds no battle.</para>
/// </remarks>
public static class BattleConsultPrompt
{
    /// <summary>Writes the messages.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the system message from the seat's view of the battle, and the situation message from the header, the beats left, the briefing, the Messages section, the air and ship sections, the roster and the opening request.</para>
    /// <para>When to use: At the start of a battle consultation.</para>
    /// <para>Expected outcome: The messages, the listed tools and their flags. A battle consultation never uses precomputation and never asks for agreement decisions.</para>
    /// <para>Exceptions: An invalid operation exception when the workspace holds no battle.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="settings">The settings of the consultation.</param>
    public static ConsultMessages Build(ConsultWorkspace workspace, ConsultSettings settings)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(settings);
        BattleView view = workspace.Battle ?? throw new InvalidOperationException("The consultation is not in a battle.");
        GameLog.Debug("Writing the battle consultation prompt of {0} in battle {1}", view.Seat, view.Battle.Id);
        MatchState state = view.Context.State;
        bool exitAllowed = BattleExitRule.MayOffer(state, view.Battle, view.Own);
        ImmutableArray<string> tools = settings.ToolCalling
            ? ToolGroups.ForConsult(settings.EnabledGroups is { } groups ? ToolGroups.NamesForGroups(groups) : null, false, true)
            : [];
        ToolFlags flags = ToolGroups.FlagsFor(tools);
        BattleConsultInput input = settings.Battle ?? BattleConsultInput.None;
        string briefing = BattleBriefingFormatter.Format(workspace, input.Notes, tools.Contains("get_map"));
        string system = BattleSystemPrompt.Build(new BattleSystemPromptInput(workspace, tools, settings.StructuredOutputs, exitAllowed, settings.Messages, BattleTalk.Wording(state, view.Battle)));
        OrdersSideSections.Result sides = OrdersSideSections.Build(workspace.View, settings.Messages, view.Battle);
        string situation = HeadingText.WrapLongProseLines(Situation(workspace, view, flags, briefing, sides.Text, exitAllowed));
        ImmutableArray<string> users = settings.JoinSituation ? [$"{ConsultPrompt.SituationLeadIn}\n{situation}"] : [ConsultPrompt.SituationLeadIn, situation];
        return new ConsultMessages(system, users, tools, flags) { ShownMessageIds = sides.ShownMessageIds, AgreementDecisions = false };
    }

    /// <summary>Writes the situation message.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's situationText for a battle: the heading, the turn and beat line, the beats left, the tool-limit warning, the briefing and the sections that follow it, the roster and the opening request.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The text before the long lines are wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="flags">The tool groups of the consultation.</param>
    /// <param name="briefing">The briefing text.</param>
    /// <param name="sides">The Messages section, or null.</param>
    /// <param name="exitAllowed">Whether the commander may leave the battle.</param>
    private static string Situation(ConsultWorkspace workspace, BattleView view, ToolFlags flags, string briefing, string? sides, bool exitAllowed)
    {
        MatchState state = view.Context.State;
        string date = GameDateLabel.ForTurn(workspace.View.Map.Profile.Id, state.TurnNumber, state.Settings.Bonuses.StartMonth);
        string header = string.Create(CultureInfo.InvariantCulture, $"Strategic turn: {state.TurnNumber}, date: {date}, tactical beat: {view.Battle.Beat}, phase: {StoredText.Of(state.Phase)}.");
        int? left = exitAllowed ? AiOnlyBeatLimit.BeatsLeft(view.Battle.Beat, state.Settings.Battles.BeatLimit) : null;
        string beats = left is { } count ? $"{AiOnlyBeatLimit.LeftPrompt(count)}\n\n" : string.Empty;
        string warning = ConsultPrompt.TakeToolLimitWarning(workspace, flags);
        ImmutableArray<SubUnit> own = [.. view.Battle.SubUnits.Where(unit => unit.Owner == view.Own)];
        var envelope = new EnvelopeGates(own.Any(unit => unit.Type == UnitType.Air), false, false) { Battle = true, IncludeExitBattle = exitAllowed };
        string opening = ConsultationText.Opening(new OpeningMessageGates(flags, envelope, true, briefing.Contains(SectionHeadings.BestOptionsThisTurn, StringComparison.Ordinal)));
        string[] blocks = [Under(sides ?? string.Empty), Under(BattleSituationSections.AirOperations(view)), Under(BattleSituationSections.Sealift(view))];
        return $"{HeadingText.TopLevel(SectionHeadings.CurrentSituation)}\n\n{header}\n\n{beats}{warning}{briefing}\n\n{string.Concat(blocks)}{HeadingText.Sub(SectionHeadings.UnitRoster)}\n\n{BattleSituationSections.EnemyRoster(view)}\n\n{opening}";
    }

    /// <summary>Puts a section under the briefing's heading.</summary>
    /// <remarks>
    /// <para>Purpose: Shifts the headings down one level and ends the section with a blank line, or writes nothing for an empty section.</para>
    /// <para>When to use: By Situation.</para>
    /// <para>Expected outcome: The shifted section followed by two line feeds, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The section.</param>
    private static string Under(string block) => block.Length == 0 ? string.Empty : $"{HeadingText.ShiftHeadings(block, 1)}\n\n";
}
