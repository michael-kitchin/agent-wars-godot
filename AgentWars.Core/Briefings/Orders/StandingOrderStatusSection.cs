using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Orders;

/// <summary>Writes the table of the seat's standing orders and the units that have none.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>getInjectionText</c> of <c>standingOrdersInjectionText.ts</c>: the orders with their next moves, the orderless units with a suggested destination and, with a campaign, the units whose order the campaign changes.</para>
/// <para>When to use: Once for each briefing when the orders group is on.</para>
/// <para>Expected outcome: Text that starts with a first level heading, which the briefing shifts down one level.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingOrderStatusSection
{
    /// <summary>The text for an empty table cell.</summary>
    /// <remarks>
    /// <para>Purpose: Fills a cell that has no value, and the whole row of a table that has no rows.</para>
    /// <para>When to use: Wherever this section writes a table or a suggested destination.</para>
    /// <para>Expected outcome: An em dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Dash = "—";

    /// <summary>The column headers of the standing orders table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the eight columns that <see cref="Row"/> fills, from unit ID to attention.</para>
    /// <para>When to use: By <see cref="Build"/> when it writes the table of orders.</para>
    /// <para>Expected outcome: Eight header texts in column order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] OrderHeaders = ["Unit ID", "Unit Type", "Order Type", "Destination / Target", "Status", "Next Move", "Turns Remaining", "Attention"];

    /// <summary>Writes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the stored orders in the order of their unit IDs as text. Units held by an operation are left out of the orderless table.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text without a final line feed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="plan">The campaign plan, or null.</param>
    /// <param name="held">The units held by an operation.</param>
    /// <param name="suggestions">The suggested standing orders by unit ID.</param>
    public static string Build(ConsultWorkspace workspace, CampaignPlan? plan, IReadOnlySet<string> held, IReadOnlyDictionary<string, OrderlessSuggestion> suggestions)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(suggestions);
        CommanderView view = workspace.View;
        Owner own = Owner.Of(workspace.Seat);
        MatchUnit[] mine = [.. view.Units.Where(unit => unit.Owner == own)];
        HexCell[] enemies = [.. view.Units.Where(unit => unit.Owner != own).Select(unit => unit.Cell)];
        StandingOrder[] orders = [.. workspace.State.StandingOrders.Values.Where(order => order.Owner == own).OrderBy(order => StoredText.Of(order.Unit), StringComparer.Ordinal)];
        List<string> lines = [HeadingText.TopLevel(SectionHeadings.StandingOrderStatus), string.Empty];
        List<IReadOnlyList<object?>> rows = [.. orders.Select(order => (mine.FirstOrDefault(unit => unit.Id == order.Unit), order)).Where(pair => pair.Item1 is not null).Select(pair => Row(view, pair.Item1!, pair.order, enemies))];
        lines.AddRange(MarkdownTables.Lines(OrderHeaders, rows, [Dash, Dash, Dash, Dash, Dash, Dash, Dash, Dash]));
        lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.UnitsWithoutStandingOrders), string.Empty]);
        HashSet<UnitId> ordered = [.. orders.Select(order => order.Unit)];
        List<IReadOnlyList<object?>> orderless = [.. mine.Where(unit => !ordered.Contains(unit.Id) && !held.Contains(StoredText.Of(unit.Id))).Select(unit => (IReadOnlyList<object?>)[StoredText.Of(unit.Id), StoredText.Of(unit.Type), Suggested(view, suggestions.TryGetValue(StoredText.Of(unit.Id), out OrderlessSuggestion found) ? found : null)])];
        lines.AddRange(MarkdownTables.Lines(["Unit ID", "Unit Type", "Suggested Destination"], mine.Length == 0 ? [] : orderless, [Dash, Dash, Dash]));
        if (plan is not null)
        {
            lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.CampaignOrders), string.Empty]);
            lines.AddRange(MarkdownTables.Lines(["Unit ID", "Unit Type", "Current Order", "Campaign Order"], [.. CampaignOrderRows.Build(workspace, plan).Select(row => (IReadOnlyList<object?>)[row.UnitId, row.UnitType, row.CurrentOrder, row.CampaignOrder])], [Dash, Dash, Dash, Dash]));
        }

        return string.Join('\n', lines);
    }

    /// <summary>Writes the suggested destination cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>suggestedDestinationCell</c>: the hex code, with the word defend before it for a defend order.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The cell text, or a dash for no suggestion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="suggestion">The suggestion, or null.</param>
    private static string Suggested(CommanderView view, OrderlessSuggestion? suggestion) =>
        suggestion is not { } found ? Dash : found.March ? OrderCodes.Of(view.Codes, found.Destination) : $"defend {OrderCodes.Of(view.Codes, found.Destination)}";

    /// <summary>Writes one order's row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>toStandingOrderPromptRow</c>: the destination, the status, the next move with the turns left, and whether the order needs attention.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The eight cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="unit">The unit that holds the order.</param>
    /// <param name="order">The order.</param>
    /// <param name="enemies">The hexes of the observed enemies.</param>
    private static IReadOnlyList<object?> Row(CommanderView view, MatchUnit unit, StandingOrder order, HexCell[] enemies)
    {
        string status = StoredText.Of(order.Status);
        string destination = order.Type switch
        {
            StandingOrderType.March or StandingOrderType.Defend when order.Target is { } target => OrderCodes.Of(view.Codes, target),
            StandingOrderType.Pursue when order.TargetUnit is { } chased => StoredText.Of(chased),
            _ => Dash,
        };
        string next = Dash;
        object turns = Dash;
        if (order.TurnsRemaining > 0 && order.NextMove is { } step)
        {
            next = OrderCodes.Of(view.Codes, step);
            turns = order.TurnsRemaining;
        }
        else if (status is "en_route" or "closing")
        {
            next = order.NextMove is { } pending ? OrderCodes.Of(view.Codes, pending) : "pending route refresh";
            turns = "pending";
        }

        bool attention = UnitRules.WarningStatuses.Contains(status) || Recedes(unit, order, status, enemies);
        return [StoredText.Of(unit.Id), StoredText.Of(unit.Type), StoredText.Of(order.Type).ToUpperInvariant(), destination, status, next, turns, attention ? "yes" : "no"];
    }

    /// <summary>Reports whether the order's next step is farther from the nearest enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>standingOrderRowRecedesFromEnemy</c>: it judges march, pursue and en-route defend orders of units that are not air units, by the next step or else the destination.</para>
    /// <para>When to use: By <see cref="Row"/>.</para>
    /// <para>Expected outcome: True when the step is farther by the hop distance with a path fallback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="order">The order.</param>
    /// <param name="status">The order's status text.</param>
    /// <param name="enemies">The hexes of the observed enemies.</param>
    private static bool Recedes(MatchUnit unit, StandingOrder order, string status, HexCell[] enemies)
    {
        if (unit.Type == UnitType.Air || order.Type is not (StandingOrderType.March or StandingOrderType.Pursue or StandingOrderType.Defend) || order.Type == StandingOrderType.Defend && status != "en_route")
        {
            return false;
        }

        HexCell? nearest = null;
        int nearestDistance = int.MaxValue;
        foreach (HexCell enemy in enemies)
        {
            if (HexRange.Distance(unit.Cell, enemy) is { } distance && distance < nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }

        HexCell? step = order.NextMove ?? (order.Type == StandingOrderType.Defend ? null : order.Type == StandingOrderType.March ? order.Target : null);
        return nearest is { } enemyCell && step is { } stepCell && HexRange.Distance(stepCell, enemyCell) is { } there && there > nearestDistance;
    }
}
