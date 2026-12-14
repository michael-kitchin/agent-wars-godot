using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Briefings.Mercenaries;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Briefings.Operations;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Consultations;

/// <summary>Writes the messages that open a strategic consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildConsultPromptParts</c>, <c>buildConsultMessages</c> and the strategic half of <c>requestOrdersFlow</c> that writes the briefing: the system message, the lead-in and the situation message.</para>
/// <para>When to use: Once at the start of each consultation. It clears the seat's tool-limit mark through the workspace, because the reference reads and clears it while it builds the prompt.</para>
/// <para>Expected outcome: The messages, equal to the reference's character by character for the same state.</para>
/// <para>Exceptions: An argument null exception when an argument is missing.</para>
/// </remarks>
public static class ConsultPrompt
{
    /// <summary>The message that points to the situation.</summary>
    public const string SituationLeadIn = "The current situation is in the next message.";

    /// <summary>Writes the messages.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the system message from the seat's view and the situation message from the briefing, the side sections, the progress, the force sections, the roster and the opening request.</para>
    /// <para>When to use: At the start of a consultation, with the workspace the tools will use.</para>
    /// <para>Expected outcome: The messages, the listed tools and their flags. The workspace no longer holds the tool-limit mark.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="settings">The settings of the consultation.</param>
    public static ConsultMessages Build(ConsultWorkspace workspace, ConsultSettings settings)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(settings);
        GameLog.Debug("Writing the consultation prompt of {0}", workspace.Seat);
        CommanderView view = workspace.View;
        ImmutableArray<string> tools = settings.ToolCalling
            ? ToolGroups.ForConsult(settings.EnabledGroups is { } groups ? ToolGroups.NamesForGroups(groups) : null, settings.UsePrecomputation)
            : [];
        ToolFlags flags = ToolGroups.FlagsFor(tools);
        CampaignPlan? plan = flags.OrdersEnabled ? CampaignObjectiveFlow.PlanFor(view) : null;
        BriefingText briefing = BriefingFormatter.Format(workspace, flags, plan, tools.Contains("get_map"));
        string system = SystemPrompt.Build(new SystemPromptInput(view, tools, settings.StructuredOutputs, true, settings.Messages));
        string situation = HeadingText.WrapLongProseLines(Situation(workspace, flags, plan, briefing));
        ImmutableArray<string> users = settings.JoinSituation ? [$"{SituationLeadIn}\n{situation}"] : [SituationLeadIn, situation];
        return new ConsultMessages(system, users, tools, flags);
    }

    /// <summary>Writes the situation message.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's situationText: the heading, the turn line, a tool-limit warning, the briefing and the sections that follow it, the roster and the opening request.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The text before the long lines are wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="flags">The tool groups of the consultation.</param>
    /// <param name="plan">The campaign plan, or null.</param>
    /// <param name="briefing">The briefing.</param>
    private static string Situation(ConsultWorkspace workspace, ToolFlags flags, CampaignPlan? plan, BriefingText briefing)
    {
        CommanderView view = workspace.View;
        MatchState state = view.State;
        MatchSeat own = state.Seats.First(seat => seat.Id == view.Seat);
        string warning = TakeToolLimitWarning(workspace, flags);
        string date = GameDateLabel.ForTurn(view.Map.Profile.Id, state.TurnNumber, state.Settings.Bonuses.StartMonth);
        string header = $"Current turn: {state.TurnNumber}, date: {date}, phase: {StoredText.Of(state.Phase)}.";
        ImmutableArray<MatchUnit> ownUnits = [.. view.Units.Where(unit => unit.Owner.Seat == view.Seat)];
        var envelope = new EnvelopeGates(ownUnits.Any(unit => unit.Type == UnitType.Air), flags.MemoryEnabled, flags.ProductionEnabled)
        {
            IncludeMissileActions = ownUnits.Any(unit => unit.Type == UnitType.Missile),
            IncludeStandingOrderActions = flags.OrdersEnabled,
        };
        string opening = ConsultationText.Opening(new OpeningMessageGates(flags, envelope, true, briefing.HasBestOptionsTable)
        {
            HasProductionAttention = briefing.HasProductionAttention,
            HasCampaignOrders = briefing.HasCampaignOrders,
            HasOperationOptions = briefing.HasOperationOptions,
        });
        string[] blocks =
        [
            Under(Sides(view)),
            Under(ScenarioProgressSection.Build(view)),
            Under(AirOperationsSection.Build(view)),
            Under(MissileForcesSection.Build(view)),
            Under(MercenariesBriefing.Build(workspace, flags.ProductionEnabled, plan?.Objective.Target)),
            Under(SealiftSection.Build(view)),
        ];
        return $"{HeadingText.TopLevel(SectionHeadings.CurrentSituation)}\n\n{header}\n\n{warning}{briefing.Text}\n\n{string.Concat(blocks)}{HeadingText.Sub(SectionHeadings.UnitRoster)}\n\n{EnemyRoster.Line(view)}\n\n{opening}";
    }

    /// <summary>Writes the side sections: broadcasts and records.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's buildOrdersSideSections for a strategic consultation: Broadcasts, then Side Records, joined by a blank line, with nothing for a part that has no text.</para>
    /// <para>When to use: By Situation.</para>
    /// <para>Expected outcome: The text at the top level, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    private static string Sides(CommanderView view) =>
        string.Join("\n\n", new[] { BroadcastsSection.Build(view.State, view.Seat, 1), SideRecordsSection.Build(view, []) }.OfType<string>());

    /// <summary>Puts a section under the briefing's heading and ends it with a blank line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's underBriefing: shift the headings down one level, and write nothing for an empty section.</para>
    /// <para>When to use: By Situation.</para>
    /// <para>Expected outcome: The shifted section followed by two line feeds, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The section.</param>
    private static string Under(string block) => block.Length == 0 ? string.Empty : $"{HeadingText.ShiftHeadings(block, 1)}\n\n";

    /// <summary>Reads and clears the tool-limit mark of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's getAndClearAiToolLimitExceededLastTurn. The warning shows only when planning or orders are on, but the mark is cleared either way.</para>
    /// <para>When to use: By Situation, once for each consultation.</para>
    /// <para>Expected outcome: The warning text with its blank line, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="flags">The tool groups of the consultation.</param>
    private static string TakeToolLimitWarning(ConsultWorkspace workspace, ToolFlags flags)
    {
        bool exceeded = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.ToolLimitExceeded;
        if (exceeded)
        {
            workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { ToolLimitExceeded = false } }));
        }

        return exceeded && (flags.PlanningEnabled || flags.OrdersEnabled)
            ? $"\n\nWARNING: Last turn's planning reached the tool-call limit ({ConsultSettings.MaxToolRounds} rounds) before you submitted orders. Submit your final orders JSON promptly after gathering the information you need.\n\n\n"
            : string.Empty;
    }
}
