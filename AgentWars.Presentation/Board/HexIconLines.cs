using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>Chooses the weather and tech icons of a hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>inspectionStatusIconsForHex</c>. The tech icon shows when tech icons are on, the match awards a tech tier and the hex was printed with a city, whether the viewer has explored it or not. The weather icon shows when the Weather tab is on and the match applies weather, whether the viewer has explored the hex or not. That departs from the reference, which leaves it off an unexplored hex: weather follows from the map and the month, so it tells nothing hidden.</para>
/// <para>When to use: By <see cref="HexOverlays"/> for each hex.</para>
/// <para>Expected outcome: No icon, one icon, or the tech icon and then the weather icon.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexIconLines
{
    /// <summary>Lists the icons of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Low and High bonuses use the same icons. The tier of the tech icon comes from the hex's printed urban count and the map's cut.</para>
    /// <para>When to use: Once per hex when the overlays are built.</para>
    /// <para>Expected outcome: Up to two icons, tech first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, state and viewer.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="layers">The layers that are on.</param>
    public static ImmutableArray<TipIcon> Of(HexTooltipContext context, HexCell cell, InspectionLayers layers)
    {
        ArgumentNullException.ThrowIfNull(context);
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        ImmutableArray<TipIcon>.Builder icons = ImmutableArray.CreateBuilder<TipIcon>();
        if (layers.TechShown && bonuses.Tech != BonusLevel.Off && context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Infrastructure.UrbanCells > 0)
        {
            icons.Add(hex.Infrastructure.UrbanCells >= context.Map.Profile.Rules.AdvancedMinUrbanCells ? TipIcon.TechAdvanced : TipIcon.TechBasic);
        }

        if (layers.WeatherShown && bonuses.Weather != BonusLevel.Off)
        {
            icons.Add(HexTooltipTerrain.WeatherIcon(ShownWeather.At(context.Map, bonuses, context.State.TurnNumber, cell)));
        }

        return icons.ToImmutable();
    }
}
