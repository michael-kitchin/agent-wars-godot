using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Lobby;

/// <summary>Works out the weather icons of the new-game preview.</summary>
/// <remarks>
/// <para>Purpose: The reference's preview draws each strategic hex's weather for the starting month, and draws none when the weather bonus is off. This gives the same icons from the same rule that a match uses, on its first turn.</para>
/// <para>When to use: When the preview's map loads, and when the starting month or the weather option changes.</para>
/// <para>Expected outcome: One overlay with a single icon for each strategic hex, or none when the weather is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PreviewWeather
{
    /// <summary>Lists the icons.</summary>
    /// <remarks>
    /// <para>Purpose: One place for what the preview shows.</para>
    /// <para>When to use: Whenever the map, the month or the weather option changes.</para>
    /// <para>Expected outcome: Overlays in the order of the map's hexes, with no code and no label.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or options.</para>
    /// </remarks>
    /// <param name="map">The preview's map.</param>
    /// <param name="options">The new-game screen's options.</param>
    public static ImmutableArray<HexOverlay> Overlays(GameMap map, LobbyOptions options)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(options);
        if (options.Weather == BonusLevel.Off)
        {
            return [];
        }

        int month = Math.Clamp(options.StartMonth, 1, 12);
        return [.. map.Hexes.Keys.Select(cell => new HexOverlay(cell, [HexTooltipTerrain.WeatherIcon(WeatherRules.StateAt(map, cell, 1, month))], null, null, false))];
    }
}
