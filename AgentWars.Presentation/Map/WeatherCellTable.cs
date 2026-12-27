using AgentWars.Core.Bonuses;

namespace AgentWars.Presentation.Map;

/// <summary>Lays out each cell's weather as the row of bytes that the terrain reads.</summary>
/// <remarks>
/// <para>Purpose: The terrain looks up the weather by cell number, so the ground treatment stops at the hex border and hexes of one weather join with no seam.</para>
/// <para>When to use: When the weather of a map changes.</para>
/// <para>Expected outcome: One RGBA texel for each cell number, with column 0 for off the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherCellTable
{
    /// <summary>Encodes the weather of each cell.</summary>
    /// <remarks>
    /// <para>Purpose: Red is 255 for rain, green for snow and blue for heat.</para>
    /// <para>When to use: Before uploading the row.</para>
    /// <para>Expected outcome: <c>(cells + 1) * 4</c> bytes, all zero off the map and with an alpha of 255 on it.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the list is null.</para>
    /// </remarks>
    /// <param name="byCell">The weather of each cell, in cell number order.</param>
    public static byte[] Encode(IReadOnlyList<WeatherState> byCell)
    {
        ArgumentNullException.ThrowIfNull(byCell);
        byte[] bytes = new byte[(byCell.Count + 1) * 4];
        for (int index = 0; index < byCell.Count; index++)
        {
            int at = (index + 1) * 4;
            bytes[at] = Share(byCell[index] == WeatherState.Rain);
            bytes[at + 1] = Share(byCell[index] == WeatherState.Snow);
            bytes[at + 2] = Share(byCell[index] == WeatherState.Heat);
            bytes[at + 3] = byte.MaxValue;
        }

        return bytes;
    }

    /// <summary>Gives a channel's byte.</summary>
    /// <param name="holds">Whether the channel's weather holds.</param>
    private static byte Share(bool holds) => holds ? byte.MaxValue : (byte)0;
}
