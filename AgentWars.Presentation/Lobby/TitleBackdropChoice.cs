using System.Collections.Immutable;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lobby;

/// <summary>Chooses the map that the title screen shows faintly behind it.</summary>
/// <remarks>
/// <para>Purpose: The backdrop is the preview of the map that the new-game screen would open first, so pressing New game can keep the loaded preview.</para>
/// <para>When to use: When the installed maps are known and the title screen shows.</para>
/// <para>Expected outcome: The last game's map when one is remembered and installed, else the first installed map, else null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TitleBackdropChoice
{
    /// <summary>The faintness of the backdrop: how much of the dark scrim stays over the map, from 0 to 1.</summary>
    public const float ScrimAlpha = 0.88f;

    /// <summary>Picks the map.</summary>
    /// <remarks>
    /// <para>Purpose: One rule that matches <see cref="LobbyModel.Create"/>, which opens on the first map when none is asked for.</para>
    /// <para>When to use: When the title screen shows.</para>
    /// <para>Expected outcome: A map ID or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lastMapId">The map of the last game, or null when none is remembered.</param>
    /// <param name="installed">The installed maps.</param>
    public static string? MapFor(string? lastMapId, ImmutableArray<MapSummary> installed)
    {
        if (installed.IsDefaultOrEmpty)
        {
            return null;
        }

        MapSummary? last = lastMapId is null ? null : installed.FirstOrDefault(map => string.Equals(map.Id, lastMapId, StringComparison.Ordinal));
        return (last ?? installed[0]).Id;
    }
}
