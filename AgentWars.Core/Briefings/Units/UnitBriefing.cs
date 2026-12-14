using System.Collections.Immutable;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Units;

/// <summary>The parts of the briefing that describe the seat's own units.</summary>
/// <remarks>
/// <para>Purpose: Gathers what the narrative, the status table, the attention flags and the callbacks table share: the assessments, the held units, the orderless units and the units with an air-strike row.</para>
/// <para>When to use: Once for each briefing, built by <see cref="For"/>.</para>
/// <para>Expected outcome: An immutable value with the finished texts and the facts that later sections reuse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Assessments">The unit assessments.</param>
/// <param name="Held">The IDs of the units that an operation holds, which is none when standing orders are off.</param>
/// <param name="Orderless">The orderless action sets, or null when standing orders are off.</param>
/// <param name="Suggestions">The suggested standing orders by unit ID.</param>
/// <param name="AirStrikeUnitIds">The units with an air-strike row.</param>
/// <param name="Narrative">The opening paragraph.</param>
/// <param name="StatusTable">The unit status table.</param>
/// <param name="AttentionBullets">The unit attention bullets, or the text <c>None.</c>.</param>
/// <param name="ActiveCallbacks">The active callbacks table.</param>
public sealed record UnitBriefing(
    ImmutableArray<UnitAssessment> Assessments,
    IReadOnlySet<string> Held,
    OrderlessAction? Orderless,
    IReadOnlyDictionary<string, OrderlessSuggestion> Suggestions,
    IReadOnlySet<string> AirStrikeUnitIds,
    string Narrative,
    string StatusTable,
    string AttentionBullets,
    string ActiveCallbacks)
{
    /// <summary>Builds the unit parts of the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Follows <c>formatBriefing</c>: assess the units, find the orderless ones, ask the options for the strike rows, then write each text.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: The unit briefing.</para>
    /// <para>Exceptions: An argument null exception when the workspace is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="plan">The campaign plan, or null when standing orders are off.</param>
    /// <param name="rows">The merged option rows of the seat.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    public static UnitBriefing For(ConsultWorkspace workspace, CampaignPlan? plan, ImmutableArray<OptionTableRow> rows, bool standingOrdersActive)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        CommanderView view = workspace.View;
        ImmutableArray<UnitAssessment> assessments = UnitAssessments.For(workspace);
        MatchSeat own = workspace.State.Seats.First(candidate => candidate.Id == workspace.Seat);
        HashSet<string> held = standingOrdersActive ? [.. OperationForce.ForceIds(own.Memory.Operations).Select(StoredText.Of)] : [];
        OrderlessAction? orderless = null;
        IReadOnlyDictionary<string, OrderlessSuggestion> suggestions = new Dictionary<string, OrderlessSuggestion>();
        IReadOnlySet<string> airStrikes = OrderlessSuggestions.AirStrikeUnitIds(rows);
        if (standingOrdersActive)
        {
            List<UnitId> orderlessIds = [.. assessments.Where(a => a.Order is null && !held.Contains(a.UnitId)).Select(a => UnitId.TryParse(a.UnitId)).OfType<UnitId>()];
            (OrderlessAction action, IReadOnlyDictionary<string, OrderlessSuggestion> found) = OrderlessSuggestions.Collect(view, rows, plan, orderlessIds);
            orderless = action;
            suggestions = found;
            airStrikes = action.AirStrikeUnitIds;
        }

        return new UnitBriefing(
            assessments,
            held,
            orderless,
            suggestions,
            airStrikes,
            StrategicNarrative.Build(view, assessments, standingOrdersActive, held),
            UnitStatusTable.Build(assessments, standingOrdersActive, view.State.Settings.Bonuses, orderless, airStrikes),
            AttentionFlags.Build(assessments, standingOrdersActive, orderless, airStrikes, held),
            ActiveCallbacksSection.Build(own.Memory.Callbacks, view.Codes));
    }
}
