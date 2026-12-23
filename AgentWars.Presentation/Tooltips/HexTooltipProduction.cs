using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Text;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Writes the Production, Fortified and Tech lines of a hex tooltip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's three lines about what a hex makes and how well it is held.</para>
/// <para>When to use: By <see cref="HexTooltip"/>.</para>
/// <para>Expected outcome: A line, or null where the reference leaves it out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexTooltipProduction
{
    /// <summary>The sign before the production amount.</summary>
    private const string ProductionSign = "⚒︎";

    /// <summary>Gives the Production line.</summary>
    /// <remarks>
    /// <para>Purpose: The current urban count per turn, or none when it is zero or the hex is a neutral border.</para>
    /// <para>When to use: For every hex of the strategic map.</para>
    /// <para>Expected outcome: A labeled line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun> Production(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        bool border = context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role == HexRole.NeutralBorder;
        int urban = context.State.Infrastructure.TryGetValue(cell, out HexInfrastructure infrastructure) ? infrastructure.UrbanCells : 0;
        return HexTooltipLine.Labeled("Production", urban > 0 && !border
            ? ProductionSign + urban.ToString("N0", CultureInfo.InvariantCulture) + " / turn"
            : "(none)");
    }

    /// <summary>Gives the Fortified line.</summary>
    /// <remarks>
    /// <para>Purpose: Says how many of the intact city cells are fortified. Fog hides it as it hides a city.</para>
    /// <para>When to use: After the Production line.</para>
    /// <para>Expected outcome: A line such as Fortified: 2 of 5 city cells, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Fortified(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        int fortified = Fortifications.FortifiedCount(context.State, cell);
        if (fortified <= 0 || !context.IsExplored(cell))
        {
            return null;
        }

        int intact = fortified + Fortifications.FortifiableCells(context.Map, context.State, cell).Length;
        string noun = Counted.Word(intact, "city cell", "city cells");
        return HexTooltipLine.Labeled("Fortified", string.Create(CultureInfo.InvariantCulture, $"{fortified} of {intact} {noun}"));
    }

    /// <summary>Gives the Tech line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tier of units that the hex produces, from its printed urban count. Rubble does not change it, and fog does not hide it.</para>
    /// <para>When to use: When the match has the tech bonus.</para>
    /// <para>Expected outcome: A line with the tier's icon and word, or null with the bonus off or no printed city.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Tech(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.State.Settings.Bonuses.Tech == BonusLevel.Off
            || !context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex)
            || hex.Infrastructure.UrbanCells <= 0)
        {
            return null;
        }

        bool advanced = hex.Infrastructure.UrbanCells >= context.Map.Profile.Rules.AdvancedMinUrbanCells;
        return HexTooltipLine.Labeled("Tech", [new TipRun(advanced ? "Advanced" : "Basic", Icon: advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic)]);
    }
}
