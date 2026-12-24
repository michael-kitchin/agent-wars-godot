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
public sealed record UnitBriefing
{
    /// <summary>The assessment of each of the seat's own units.</summary>
    /// <remarks>
    /// <para>Purpose: Is the shared ground of the narrative, the status table and the attention flags.</para>
    /// <para>When to use: Set by <see cref="For"/> from <see cref="UnitAssessments"/>; read by <see cref="BriefingFormatter.Format"/>, which counts them in the number of assessed items.</para>
    /// <para>Expected outcome: One assessment for each own unit; empty when the seat has no unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitAssessment> Assessments { get; init; }

    /// <summary>The ids of the units that an active operation holds.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps held units out of the orderless list and marks them in the narrative, the flags and the standing order section.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="StatusInjection.For"/> for the standing order section.</para>
    /// <para>Expected outcome: Stored unit ids; empty when standing orders are off or no operation holds a unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<string> Held { get; init; }

    /// <summary>The action sets of the units that have no standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the status table and the attention flags tell which orderless units have a suggestion, a one-step move or an air strike.</para>
    /// <para>When to use: Set by <see cref="For"/>, which passes the same value to the status table and the attention flags; no later reader takes it from the record.</para>
    /// <para>Expected outcome: The sets of unit ids; null when standing orders are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OrderlessAction? Orderless { get; init; }

    /// <summary>The suggested standing order of each orderless unit, by unit id.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the standing order section print a ready order for a unit that has none.</para>
    /// <para>When to use: Set by <see cref="For"/>; read by <see cref="StatusInjection.For"/> for the standing order section.</para>
    /// <para>Expected outcome: One suggestion for each unit that has one; empty when standing orders are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<string, OrderlessSuggestion> Suggestions { get; init; }

    /// <summary>The ids of the units that have an air-strike row among their options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the status table and the attention flags point at units that could strike this turn.</para>
    /// <para>When to use: Set by <see cref="For"/>, which passes the same set to the status table and the attention flags; no later reader takes it from the record.</para>
    /// <para>Expected outcome: Stored unit ids; empty when no unit has an air-strike row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<string> AirStrikeUnitIds { get; init; }

    /// <summary>The opening paragraph of the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Sums up the seat's forces and situation before the tables.</para>
    /// <para>When to use: Set by <see cref="For"/> from <see cref="StrategicNarrative"/>; read by <see cref="BriefingFormatter.Format"/>, which places it under the briefing heading.</para>
    /// <para>Expected outcome: The paragraph text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Narrative { get; init; }

    /// <summary>The table of the seat's units with their status and threats.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each unit's place, strength, order and danger to the commander.</para>
    /// <para>When to use: Set by <see cref="For"/> from <see cref="UnitStatusTable"/>; read by <see cref="BriefingFormatter.Format"/>, which places it under its heading.</para>
    /// <para>Expected outcome: The table text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StatusTable { get; init; }

    /// <summary>The attention bullets about the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: Points the commander at the units that need an order or face a threat.</para>
    /// <para>When to use: Set by <see cref="For"/> from <see cref="AttentionFlags"/>; read by <see cref="BriefingFormatter.Format"/>, which appends the production, campaign and other bullets to it.</para>
    /// <para>Expected outcome: The bullets joined by line feeds; the text <c>None.</c> when no unit needs attention.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string AttentionBullets { get; init; }

    /// <summary>The table of the seat's active callbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the commander of the callbacks it set on earlier turns.</para>
    /// <para>When to use: Set by <see cref="For"/> from <see cref="ActiveCallbacksSection"/>; read by <see cref="BriefingFormatter.Format"/>, which places it last, under its heading.</para>
    /// <para>Expected outcome: The table text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ActiveCallbacks { get; init; }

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

        return new UnitBriefing
        {
            Assessments = assessments,
            Held = held,
            Orderless = orderless,
            Suggestions = suggestions,
            AirStrikeUnitIds = airStrikes,
            Narrative = StrategicNarrative.Build(view, assessments, standingOrdersActive, held),
            StatusTable = UnitStatusTable.Build(assessments, standingOrdersActive, view.State.Settings.Bonuses, orderless, airStrikes),
            AttentionBullets = AttentionFlags.Build(assessments, standingOrdersActive, orderless, airStrikes, held),
            ActiveCallbacks = ActiveCallbacksSection.Build(own.Memory.Callbacks, view.Codes),
        };
    }
}
