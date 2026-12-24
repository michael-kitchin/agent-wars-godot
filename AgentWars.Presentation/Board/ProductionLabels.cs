using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>Writes the production label of a hex as the reference's overlay does.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>drawStrategicProductionOverlays</c> and <c>productionOverlayHelpers.ts</c>. Without the Production tab or T only the hexes that the viewer holds show a label, even with a capacity of zero. An unexplored hex shows the plain capacity. Another side's hex shows the capacity and a question mark for the turns. The viewer's own hexes show the turns to the next unit, or an infinity sign when the queue cannot build.</para>
/// <para>When to use: By <see cref="HexOverlays"/> for each hex.</para>
/// <para>Expected outcome: A label, or null where the reference draws none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionLabels
{
    /// <summary>The production sign that the reference writes before a capacity.</summary>
    public const string Sign = "\u2692\uFE0E";

    /// <summary>The width of the drawn sign as a share of the label's size.</summary>
    public const double SignShare = 1.1;

    /// <summary>Gives the text after the production sign.</summary>
    /// <remarks>
    /// <para>Purpose: The map draws the sign as its own glyph in its own colors beside the black number, as on a build marker, because a sign drawn black with an edge fills in.</para>
    /// <para>When to use: When a hex's label is drawn.</para>
    /// <para>Expected outcome: The number, such as "14 / 5t", or null for a label that does not start with the sign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label's text.</param>
    public static string? AfterSign(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.StartsWith(Sign, StringComparison.Ordinal) ? text[Sign.Length..] : null;
    }

    /// <summary>Gives where the sign and the number stand, so the two are centered together on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: The sign and the number are drawn as two texts side by side.</para>
    /// <para>When to use: With <see cref="AfterSign"/>.</para>
    /// <para>Expected outcome: Each part's middle as an offset from the label's middle, in the same units as the widths: the sign left of the number with no gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labelPx">The label's size.</param>
    /// <param name="numberWidth">The number's drawn width.</param>
    public static (double Sign, double Number) Centers(double labelPx, double numberWidth)
    {
        double sign = labelPx * SignShare;
        double left = -(sign + numberWidth) / 2.0;
        return (left + (sign / 2.0), left + sign + (numberWidth / 2.0));
    }

    /// <summary>Writes the label of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Other sides' queues are not in the seat's view, so their turns show as a question mark even with fog off. The reference shows them there.</para>
    /// <para>When to use: Once per hex when the overlays are built.</para>
    /// <para>Expected outcome: The label with its text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, state and viewer.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="layers">The layers that are on.</param>
    /// <param name="crowded">Whether the hex has a unit or an airport or seaport glyph.</param>
    public static ProductionLabel? Of(HexTooltipContext context, HexCell cell, InspectionLayers layers, bool crowded)
    {
        ArgumentNullException.ThrowIfNull(context);
        bool explored = context.IsExplored(cell);
        bool held = context.Viewer is { } viewer && context.State.Control.TryGetValue(cell, out Owner controller) && controller == Owner.Of(viewer);
        if ((!explored && !layers.ProductionShown) || (!layers.ProductionShown && !held))
        {
            return null;
        }

        int capacity = Math.Max(0, context.State.Infrastructure.TryGetValue(cell, out HexInfrastructure infrastructure) ? infrastructure.UrbanCells : 0);
        string amount = Sign + capacity.ToString("N0", CultureInfo.InvariantCulture);
        string text = !explored ? amount : held ? OwnText(context, cell, capacity, amount) : amount + " / ?t";
        return new ProductionLabel(text, held && capacity > 0, layers.Held || crowded);
    }

    /// <summary>Writes the text of a hex that the viewer holds.</summary>
    /// <remarks>
    /// <para>Purpose: A hex with no queue shows its capacity alone. A queue that cannot build shows an infinity sign, one with no next item or no capacity shows a question mark, and any other shows the turns until the next unit.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, state and viewer.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="capacity">The hex's production capacity.</param>
    /// <param name="amount">The capacity with its sign.</param>
    private static string OwnText(HexTooltipContext context, HexCell cell, int capacity, string amount)
    {
        MatchState state = context.State;
        HexProduction production = state.Production.GetValueOrDefault(cell) ?? new HexProduction([], 0, null);
        if (production.Queue.IsDefaultOrEmpty || production.Queue.Sum(entry => entry.Count) <= 0)
        {
            return amount;
        }

        SeatId seat = context.Viewer!.Value;
        QueueItem next = production.Queue[0].Item;
        if (!BuildRules.IsBuildable(state, seat, cell)
            || (next == QueueItem.Fortification && Fortifications.FortifiableCells(context.Map, state, cell).Length <= 0))
        {
            return amount + " / \u221et";
        }

        if (capacity <= 0)
        {
            return amount + " / ?t";
        }

        if (BuildRules.UnitTypeOf(next) is { } type && AtCap(state, seat, type))
        {
            return amount + " / \u221et";
        }

        int deficit = Math.Max(0, BuildRules.ItemCost(context.Map.Profile.Rules, next) - Math.Max(0, production.StoredPoints));
        int turns = Math.Max(1, (deficit + capacity - 1) / capacity);
        return amount + " / " + turns.ToString("N0", CultureInfo.InvariantCulture) + "t";
    }

    /// <summary>Tells whether a seat has as many units of a type as its cap allows.</summary>
    /// <remarks>
    /// <para>Purpose: A queue of a type at its cap waits. Hired units do not count toward a cap.</para>
    /// <para>When to use: By <see cref="OwnText"/>.</para>
    /// <para>Expected outcome: True at or over the cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="type">The unit type.</param>
    private static bool AtCap(MatchState state, SeatId seat, UnitType type) =>
        state.Units.Count(unit => unit.Owner.Seat == seat && !unit.IsMercenary && unit.Type == type) >= UnitCaps.ForSize(state.Settings.Size).For(type);
}
