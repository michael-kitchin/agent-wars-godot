using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Battles.Entry;

/// <summary>The widths of the Tactical Battles list.</summary>
/// <remarks>
/// <para>Purpose: The reference's list is a wide panel with a table of fixed columns (<c>.melee-intercept-frame</c> and its <c>colgroup</c>), not a narrow column, so that the hex tip and the two parties are easy to read.</para>
/// <para>When to use: Whenever the list opens or the visible map changes its width.</para>
/// <para>Expected outcome: A panel of at most 655 px that leaves 12 px on each side of the area, and columns that add up to the table's width.</para>
/// <para>Exceptions: A tiny area gives widths of 0, never negative ones.</para>
/// </remarks>
/// <param name="Panel">The width of the whole panel.</param>
/// <param name="Table">The width of the table inside the panel's padding and the table's own border.</param>
/// <param name="Radio">The width of the radio column.</param>
/// <param name="Hex">The width of the hex column, which takes what the others leave.</param>
/// <param name="Yours">The width of the column of the player's units.</param>
/// <param name="Enemy">The width of the column of the enemy.</param>
public sealed record BattleListLayout(double Panel, double Table, double Radio, double Hex, double Yours, double Enemy)
{
    /// <summary>The widest the panel gets, in pixels.</summary>
    public const double MostPanelWidth = 655;

    /// <summary>The room kept free on each side of the panel, in pixels.</summary>
    public const double AreaMargin = 12;

    /// <summary>The width of the radio column, in pixels (2.75 rem).</summary>
    public const double RadioWidth = 44;

    /// <summary>The share of the table that each party's column takes.</summary>
    public const double PartyShare = 0.2;

    /// <summary>Gives the layout for an area.</summary>
    /// <param name="areaWidth">The width of the visible map.</param>
    public static BattleListLayout Of(double areaWidth)
    {
        double panel = Math.Max(0, Math.Min(MostPanelWidth, (double.IsNaN(areaWidth) ? 0 : areaWidth) - (2 * AreaMargin)));
        double table = Math.Max(0, panel - (2 * ChromeMetrics.FrameInset) - 2);
        double radio = Math.Min(RadioWidth, table);
        double party = Math.Max(0, Math.Min(table - radio, table * PartyShare));
        double hex = Math.Max(0, table - radio - (2 * party));
        return new BattleListLayout(panel, table, radio, hex, party, party);
    }
}
