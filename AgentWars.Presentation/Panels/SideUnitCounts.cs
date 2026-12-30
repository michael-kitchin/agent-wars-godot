using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>The units of one side by type, for the tip of its chip.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideUnitCounts.ts</c>: one row for each type the side has, cheapest first, and the total. Mercenaries count under their type.</para>
/// <para>When to use: When a side chip's tip is made.</para>
/// <para>Expected outcome: Rows and a total. A type with none is left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The rows, cheapest type first.</param>
public sealed record SideUnitCounts(ImmutableArray<SideUnitCountRow> Rows)
{
    /// <summary>Compares two counts by their rows.</summary>
    /// <remarks>
    /// <para>Purpose: The top bar redraws only when something changed, so equal counts must compare equal.</para>
    /// <para>When to use: When two models of the top bar are compared.</para>
    /// <para>Expected outcome: True when the rows are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other counts.</param>
    public bool Equals(SideUnitCounts? other) => other is not null && Rows.SequenceEqual(other.Rows);

    /// <summary>Gives a hash of the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Goes with <see cref="Equals(SideUnitCounts?)"/>.</para>
    /// <para>When to use: When the counts are a key.</para>
    /// <para>Expected outcome: Equal counts give equal hashes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override int GetHashCode() => Rows.Aggregate(0, (hash, row) => HashCode.Combine(hash, row));

    /// <summary>All the units of the side.</summary>
    public int Total => Rows.Sum(row => row.Count);

    /// <summary>The tip: a line for each row, then a bold Total.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a mini token before each line. Here each line has the type's picture instead of a coin in the side's colors.</para>
    /// <para>When to use: In the chip's tip.</para>
    /// <para>Expected outcome: Lines such as "10 Infantry", then "Total: 12" with the word Total in bold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TipText Tip => TipText.Of([.. Rows.Select(row => ImmutableArray.Create(new TipRun($"{row.Count} {row.Label}", Icon: TipIcons.ForType(row.Type)))), [new TipRun("Total:", TipRunStyle.Bold), new TipRun($" {Total}")]]);

    /// <summary>The tip text: a line for each row, then the total.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a mini token before each line and a bold total. Here the lines are plain.</para>
    /// <para>When to use: In the chip's tip.</para>
    /// <para>Expected outcome: "10 Infantry", then more lines, then "Total: 12".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Text => string.Join('\n', [.. Rows.Select(row => $"{row.Count} {row.Label}"), $"Total: {Total}"]);

    /// <summary>Counts what a view shows of a side's units.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's own chip counts its own units, and an observer's chip for an AI side counts the units of that side that the view holds.</para>
    /// <para>When to use: When the model of the top bar is made.</para>
    /// <para>Expected outcome: The counts, cheapest type first, ties in the reference's type order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, for the unit prices.</param>
    /// <param name="view">The view.</param>
    /// <param name="seat">The side.</param>
    public static SideUnitCounts Of(GameMap map, MatchView view, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        UnitType[] types = [.. (seat == view.Seat ? view.Own.Units.Select(unit => unit.Id.Type) : []), .. view.OtherUnits.Where(unit => unit.Owner.Seat == seat).Select(unit => unit.Id.Type)];
        UnitType[] order = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];
        return new([.. order
            .Select(type => new SideUnitCountRow(type, LossEntries.Label(type), types.Count(candidate => candidate == type)))
            .Where(row => row.Count > 0)
            .OrderBy(row => BuildRules.UnitCost(map.Profile.Rules, view.Settings, row.Type))]);
    }
}
