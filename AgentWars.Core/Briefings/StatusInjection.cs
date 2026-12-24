using System.Collections.Immutable;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Briefings.Mercenaries;
using AgentWars.Core.Briefings.Operations;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Briefings.Production;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.State;

namespace AgentWars.Core.Briefings;

/// <summary>The texts that a briefing takes from what the seat has stored.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>StatusInjectionTexts</c> and <c>buildStatusInjectionTexts</c> of <c>requestOrdersInjection.ts</c> for a strategic consultation: the memory, standing orders, production, campaign, posture and operation texts, and the attention bullets that follow the unit flags.</para>
/// <para>When to use: Built once for each consultation, after the unit parts, because the standing order text reads which units an operation holds and which have a suggestion.</para>
/// <para>Expected outcome: Empty texts for the parts whose tool group is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record StatusInjection
{
    /// <summary>The strategic memory section of the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the commander of the notes it stored on earlier turns.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which places it near the end of the briefing.</para>
    /// <para>Expected outcome: The section text; empty when the memory tools are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string MemoryText { get; init; }

    /// <summary>The standing order status section of the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the commander which units have standing orders, which an operation holds and which have a suggestion.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which places it after the memory section.</para>
    /// <para>Expected outcome: The section text; empty when the order tools are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StandingOrderText { get; init; }

    /// <summary>The production section of the briefing with the hexes behind its attention bullets.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the production text and the idle and paused hexes that the production bullets name.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which writes the text or the empty production section and the idle and paused bullets.</para>
    /// <para>Expected outcome: The briefing of the seat's production; empty text and no hexes when the production tools are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ProductionBriefing Production { get; init; }

    /// <summary>The campaign objective section of the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander the objective of the campaign plan.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>.</para>
    /// <para>Expected outcome: The section text; empty when the order tools are off or there is no campaign plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CampaignText { get; init; }

    /// <summary>The posture and operations sections of the briefing, joined.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat's posture, its active operations and the operations it could start.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>.</para>
    /// <para>Expected outcome: The posture section, a blank line and the operations section, or either alone when the other is empty; empty when the order tools are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OperationsText { get; init; }

    /// <summary>Whether the briefing offers at least one operation to start.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the consultation that the operations tools have something to choose from.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which copies it into the <see cref="BriefingText"/>.</para>
    /// <para>Expected outcome: True when the operation candidates of the seat are not empty; false when there are none or the order tools are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasOperationOptions { get; init; }

    /// <summary>The attention bullet that asks for new standing orders for the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Points the commander at the units that the campaign needs to give a new order.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which adds it to the attention flags and records whether it was there.</para>
    /// <para>Expected outcome: The bullet without its marker; null when no unit needs a new campaign order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? CampaignAttention { get; init; }

    /// <summary>The attention bullets that follow the unit flags, outside their cap of five.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the posture, missile launch, mercenary, treasury run-out and hoard warnings to the attention flags.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="BriefingFormatter.Format"/>, which appends them in order after the production and campaign bullets.</para>
    /// <para>Expected outcome: Only the bullets that apply, in that order; empty when none applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> AdditionalAttention { get; init; }

    /// <summary>Builds the texts.</summary>
    /// <remarks>
    /// <para>Purpose: Follows <c>buildStatusInjectionTexts</c> step by step, so each text appears only when its tool group is on.</para>
    /// <para>When to use: By the briefing, once for each consultation.</para>
    /// <para>Expected outcome: The injection.</para>
    /// <para>Exceptions: An argument null exception when the workspace or the units are missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="flags">The tool groups of the consultation.</param>
    /// <param name="plan">The campaign plan, or null when orders are off.</param>
    /// <param name="units">The unit parts of the briefing.</param>
    public static StatusInjection For(ConsultWorkspace workspace, ToolFlags flags, CampaignPlan? plan, UnitBriefing units)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(units);
        CommanderView view = workspace.View;
        MatchSeat own = view.State.Seats.First(seat => seat.Id == view.Seat);
        int turn = view.State.TurnNumber;
        string memoryText = flags.MemoryEnabled ? StrategicMemorySection.Build(own.Memory, turn) : string.Empty;
        string standingOrderText = flags.OrdersEnabled ? StandingOrderStatusSection.Build(workspace, plan, units.Held, units.Suggestions) : string.Empty;
        string campaignText = flags.OrdersEnabled && plan is not null ? CampaignObjectiveSection.Build(view, plan) : string.Empty;
        ImmutableArray<OperationCandidate> offered = flags.OrdersEnabled
            ? OperationCandidates.ForSeat(new OperationCandidateRequest { View = view, Active = own.Memory.Operations, IncludeLand = true })
            : [];
        string options = offered.IsEmpty ? string.Empty : OperationsSection.OptionsSection(view, offered);
        string note = flags.OrdersEnabled && own.Memory.OperationNote is { } stored && stored.Turn == turn - 1 ? stored.Text : string.Empty;
        string operationsBody = flags.OrdersEnabled ? OperationsSection.Build(view, own.Memory.Operations, options, note, plan) : string.Empty;
        PostureFitReport? report = flags.OrdersEnabled ? PostureFit.Report(view) : null;
        StoredPosture? posture = flags.OrdersEnabled ? own.Memory.Posture : null;
        string postureText = flags.OrdersEnabled ? PostureSection.Build(posture, turn, true, PostureFit.Lines(report)) : string.Empty;
        string? postureAttention = PostureFit.AttentionBullet(
            report,
            plan is null ? null : CampaignObjectiveSection.HolderOf(view, plan.Objective.Target),
            posture?.Posture ?? Postures.Default,
            posture is not null,
            PostureSection.HoldUntilTurn(posture, turn));
        string operationsText = postureText.Length == 0 ? operationsBody : operationsBody.Length == 0 ? postureText : $"{postureText}\n\n{operationsBody}";
        int campaignRows = flags.OrdersEnabled && plan is not null ? CampaignOrderRows.Build(workspace, plan).Count : 0;
        ProductionBriefing production = flags.ProductionEnabled ? ProductionBriefing.For(workspace) : new ProductionBriefing(string.Empty, [], []);
        TreasuryForecast forecast = TreasuryForecast.For(workspace.Map, view.State, view.Seat);
        string? runOut = flags.ProductionEnabled ? forecast.RunOutAttention() : null;
        string? hoard = flags.ProductionEnabled ? forecast.HoardAttention(view.State, view.Seat) : null;
        string? raise = flags.ProductionEnabled && runOut is null ? MercenaryRaiseAttention.Build(workspace, plan?.Objective.Target).Text : null;
        return new StatusInjection
        {
            MemoryText = memoryText,
            StandingOrderText = standingOrderText,
            Production = production,
            CampaignText = campaignText,
            OperationsText = operationsText,
            HasOperationOptions = !offered.IsEmpty,
            CampaignAttention = CampaignBullet(campaignRows),
            AdditionalAttention = [.. new[] { postureAttention, MissileForcesSection.LaunchAttention(view), raise, runOut, hoard }.OfType<string>()],
        };
    }

    /// <summary>Writes the campaign attention bullet.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatCampaignAttentionBullet.</para>
    /// <para>When to use: By For.</para>
    /// <para>Expected outcome: The bullet without its marker, or null when no unit needs a new order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of campaign order rows.</param>
    public static string? CampaignBullet(int count) => count <= 0
        ? null
        : $"Campaign: {(count == 1 ? "1 unit needs" : $"{count} units need")} a new standing order. Copy each Campaign Orders row into an assign_order entry.";
}
