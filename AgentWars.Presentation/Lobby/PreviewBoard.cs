using AgentWars.Core.Terrain;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Lobby;

/// <summary>The looks of the map preview in the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: The preview shows the terrain of the whole map, each chosen home outlined, and a quiet fill in its side's color. It shows no units, hex codes or labels.</para>
/// <para>When to use: When the preview's map has loaded, and when a home or a side changes. Only the looks change, never the terrain.</para>
/// <para>Expected outcome: One look for each cell, in the order of the cells it is given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PreviewBoard
{
    /// <summary>How much of a side's color is mixed into the ground of its home, out of 100.</summary>
    private const int FillPercent = 22;

    /// <summary>Makes the looks of the preview.</summary>
    /// <remarks>
    /// <para>Purpose: Colors each cell by its terrain and, for the hexes of a chosen home, mixes in the side's color and gives it a border of that color.</para>
    /// <para>When to use: Whenever the rows change.</para>
    /// <para>Expected outcome: Cells of a home that no row holds look like plain terrain. Two rows never hold the same home, so no shared home needs another mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cells">The cells of the drawn surface, in its order.</param>
    /// <param name="rows">The side rows of the new-game screen.</param>
    /// <returns>One look for each cell.</returns>
    public static ImmutableArray<CellLook> Looks(GameMap map, ImmutableArray<HexCell> cells, ImmutableArray<LobbyRow> rows)
    {
        var held = new Dictionary<HexCell, RgbColor>();
        foreach (LobbyRow row in rows)
        {
            HomeRegion? home = row.HomeId is null ? null : map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, row.HomeId, StringComparison.Ordinal));
            if (home is null)
            {
                continue;
            }

            RgbColor side = SeatPalettes.Of(new SeatId(row.Number)).Map;
            foreach (HexCell cell in home.Hexes)
            {
                held[cell] = side;
            }
        }

        return [.. cells.Select(cell =>
        {
            RgbColor ground = map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? TerrainPalette.ColorOf(hex.Terrain) : TerrainPalette.OffMap;
            TerrainKind? terrain = hex?.Terrain;
            if (!held.TryGetValue(cell, out RgbColor color))
            {
                return new CellLook { Ground = ground, Side = default, HasBorder = false, Explored = true, Selected = false, Terrain = terrain };
            }

            return new CellLook { Ground = Mix(ground, color), Side = color, HasBorder = true, Explored = true, Selected = false, Terrain = terrain };
        })];
    }

    /// <summary>Mixes a side's color quietly into a ground color.</summary>
    /// <remarks>
    /// <para>Purpose: The fill must tell the homes apart and leave the terrain readable.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: Each channel moves 22 percent of the way to the side's color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The terrain's color.</param>
    /// <param name="side">The side's color.</param>
    /// <returns>The mixed color.</returns>
    private static RgbColor Mix(RgbColor ground, RgbColor side) =>
        new(Channel(ground.R, side.R), Channel(ground.G, side.G), Channel(ground.B, side.B));

    /// <summary>Moves one channel part of the way.</summary>
    /// <remarks>
    /// <para>Purpose: Integer arithmetic keeps the result the same on every machine.</para>
    /// <para>When to use: By <see cref="Mix"/>.</para>
    /// <para>Expected outcome: A value between the two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The ground's channel.</param>
    /// <param name="to">The side's channel.</param>
    /// <returns>The mixed channel.</returns>
    private static byte Channel(byte from, byte to) => (byte)(from + ((to - from) * FillPercent / 100));
}
