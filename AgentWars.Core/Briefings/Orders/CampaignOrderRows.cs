using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Orders;

/// <summary>One unit whose standing order the campaign would change.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CampaignOrderRow</c>: the order the unit has and the order the campaign wants.</para>
/// <para>When to use: Read by the Campaign Orders table and counted by the attention flags.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The unit's ID.</param>
/// <param name="UnitType">The unit's type name.</param>
/// <param name="CurrentOrder">The current order, such as <c>patrol</c> or <c>march CF</c>.</param>
/// <param name="CampaignOrder">The campaign's order, such as <c>march CF</c>.</param>
public sealed record CampaignOrderRow(string UnitId, string UnitType, string CurrentOrder, string CampaignOrder);

/// <summary>Finds the units whose standing orders differ from the campaign's.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildCampaignOrderRows</c>: for each stored order, the campaign order of its unit, or the recall of a home defender that marches on the objective.</para>
/// <para>When to use: When standing orders are on and a campaign plan exists.</para>
/// <para>Expected outcome: The rows, in the order of the unit IDs as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignOrderRows
{
    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Skips units whose stored order already matches the campaign's.</para>
    /// <para>When to use: By the standing order section and the attention flags.</para>
    /// <para>Expected outcome: The rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="plan">The campaign plan.</param>
    public static IReadOnlyList<CampaignOrderRow> Build(ConsultWorkspace workspace, CampaignPlan plan)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(plan);
        Owner own = Owner.Of(workspace.Seat);
        List<CampaignOrderRow> rows = [];
        foreach (StandingOrder order in workspace.State.StandingOrders.Values.Where(order => order.Owner == own).OrderBy(order => StoredText.Of(order.Unit), StringComparer.Ordinal))
        {
            MatchUnit? unit = workspace.State.Units.FirstOrDefault(candidate => candidate.Id == order.Unit);
            if (unit is null)
            {
                continue;
            }

            HexCell? stored = order.Type is StandingOrderType.March or StandingOrderType.Defend ? order.Target : null;
            CampaignOrder? wanted = CampaignRules.OrderFor(plan, new CampaignUnit(unit.Id, unit.Cell)) ?? HomeDefenderRecall(plan, unit, order, stored);
            if (wanted is not { } desired || order.Type == (desired.March ? StandingOrderType.March : StandingOrderType.Defend) && stored == desired.Destination)
            {
                continue;
            }

            string current = stored is { } cell ? $" {OrderCodes.Of(workspace.View.Codes, cell)}" : order.Type == StandingOrderType.Pursue && order.TargetUnit is { } target ? $" {StoredText.Of(target)}" : string.Empty;
            rows.Add(new CampaignOrderRow(StoredText.Of(unit.Id), StoredText.Of(unit.Type), $"{StoredText.Of(order.Type)}{current}", $"{(desired.March ? "march" : "defend")} {OrderCodes.Of(workspace.View.Codes, desired.Destination)}"));
        }

        return rows;
    }

    /// <summary>Recalls a home defender that is marching on the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>homeDefenderRecallOrder</c>: a defender whose march goes to the target or the staging hex is told to defend where it stands.</para>
    /// <para>When to use: By <see cref="Build"/> when the unit has no campaign order.</para>
    /// <para>Expected outcome: A defend order at the unit's hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The campaign plan.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="order">The unit's stored order.</param>
    /// <param name="stored">The stored destination, or null.</param>
    private static CampaignOrder? HomeDefenderRecall(CampaignPlan plan, MatchUnit unit, StandingOrder order, HexCell? stored) =>
        order.Type == StandingOrderType.March && stored is { } hex && (hex == plan.Objective.Target || hex == plan.Objective.Staging) && plan.Defenders.Contains(unit.Id)
            ? new CampaignOrder(false, unit.Cell)
            : null;
}
