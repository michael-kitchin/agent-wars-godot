using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>The place caption and the fact chips of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: Ports the caption line and the weather, tech and production chips of the reference's <c>selectionPanel.ts</c>, which read the same sources as the hex tooltip: the naming packs, the match's bonuses and the hex's urban count.</para>
/// <para>When to use: By <see cref="SelectionPanelModel"/> when it has a tooltip context.</para>
/// <para>Expected outcome: Runs for the caption, and zero to three chips.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SelectionPlace
{
    /// <summary>The sign before a production amount.</summary>
    private const string ProductionSign = "⚒︎";

    /// <summary>Gives the caption of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The line that names the place, with its country flags and bold headings, as the hex tooltip names it.</para>
    /// <para>When to use: At the top of the expanded panel.</para>
    /// <para>Expected outcome: The runs, or an empty array for a hex with no caption. A name is never invented.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun> Caption(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Runs(context.Map, cell);
    }

    /// <summary>Gives the caption of a hex from its map.</summary>
    /// <remarks>
    /// <para>Purpose: The same runs as <see cref="Caption"/>, for the build popup and the hire panel, which hold a map and no tooltip context.</para>
    /// <para>When to use: When a model needs the place's flags and headings.</para>
    /// <para>Expected outcome: The runs, or an empty array for a hex with no caption.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun> Runs(GameMap map, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Places.TryGetValue(cell, out HexPlace? place) && place.CaptionText.Length > 0
            ? [.. place.Caption.Select(part => new TipRun(part.Text, part.IsHeading ? TipRunStyle.Bold : TipRunStyle.Plain, part.FlagCode))]
            : [];
    }

    /// <summary>Gives the plain name of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The caption's text without its styling, for the build popup's first line and the Build tab's cards.</para>
    /// <para>When to use: When a line needs a hex's place name.</para>
    /// <para>Expected outcome: The joined text of <see cref="Caption"/>, or null when the hex has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static string? Name(HexTooltipContext context, HexCell cell) =>
        string.Concat(Caption(context, cell).Select(run => run.Text)) is { Length: > 0 } text ? text : null;

    /// <summary>Gives the weather, tech and production chips of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Weather shows while the bonus is on and the viewer has explored the hex. Tech shows while the bonus is on and the printed map has a city there. Production shows an amount above 0, and never on the neutral border.</para>
    /// <para>When to use: Between the terrain chip and the home chip.</para>
    /// <para>Expected outcome: Zero to three chips, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<PanelChip> Facts(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        ImmutableArray<PanelChip>.Builder chips = ImmutableArray.CreateBuilder<PanelChip>();
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        if (bonuses.Weather != BonusLevel.Off && context.IsExplored(cell))
        {
            WeatherState weather = WeatherRules.StateAt(context.Map, cell, context.State.TurnNumber, bonuses.StartMonth);
            chips.Add(new PanelChip("weather", weather.ToString(), HexTooltipTerrain.WeatherIcon(weather)));
        }

        if (!context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return chips.ToImmutable();
        }

        if (bonuses.Tech != BonusLevel.Off && hex.Infrastructure.UrbanCells > 0)
        {
            bool advanced = hex.Infrastructure.UrbanCells >= context.Map.Profile.Rules.AdvancedMinUrbanCells;
            chips.Add(new PanelChip("tech", advanced ? "Advanced" : "Basic", advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic));
        }

        int urban = context.State.Infrastructure.TryGetValue(cell, out HexInfrastructure infrastructure) ? infrastructure.UrbanCells : 0;
        if (urban > 0 && hex.Role != HexRole.NeutralBorder)
        {
            chips.Add(new PanelChip("production", string.Create(CultureInfo.InvariantCulture, $"{ProductionSign}{urban:N0}/turn")));
        }

        return chips.ToImmutable();
    }
}
