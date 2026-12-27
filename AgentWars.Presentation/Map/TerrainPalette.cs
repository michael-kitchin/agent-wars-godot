using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>The ground colors of the terrain kinds.</summary>
/// <remarks>
/// <para>Purpose: One color for each <see cref="TerrainKind"/>, close to the strategic and battle mockups: saturated green plains, deeper green forest, ochre desert, brown-gray mountains, deep blue water. Ground off the map is gray and darker. Each color is the mean of its class's material on flat ground (see <see cref="TerrainMaterials"/>), chosen by the user's rebalance of the palette, so the legend's chips and the minimap still match the map.</para>
/// <para>When to use: When building the looks of a map.</para>
/// <para>Expected outcome: A color for every kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainPalette
{
    /// <summary>The ground color off the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's base map goes on beyond the hexes, so the ground there is the same neutral land as an unexplored hex.</para>
    /// <para>When to use: For column 0 of the color table.</para>
    /// <para>Expected outcome: The same color as <see cref="Unexplored"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor OffMap => Unexplored;

    /// <summary>The color of open water and inland water that the seat has not explored, and of the sea off the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's base map has a mid blue sea. On the lit, tilted 3D map that blue read too close to the pale land of the time, so the user asked for a deeper one, still lighter than the explored sea so that the three stay apart.</para>
    /// <para>When to use: For water of the neutral base-map look, in the shader and on the minimap.</para>
    /// <para>Expected outcome: A dark blue whose contrast against <see cref="Unexplored"/> is at least 2 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor UnexploredSea => MapPaletteChoice.Process.Palette.UnexploredSea;

    /// <summary>The color of explored open water on the main map.</summary>
    /// <remarks>
    /// <para>Purpose: The deep navy that the user chose for sea that a seat has explored, so that dark seat colors and the home dashes show on it. The shader mixes it into the ground wherever the elevation pack says water.</para>
    /// <para>When to use: For the water of explored hexes.</para>
    /// <para>Expected outcome: Darker than <see cref="UnexploredSea"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ExploredSea => MapPaletteChoice.Process.Palette.ExploredSea;

    /// <summary>The ground color of a hex that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: The reference fills only explored hexes, so an unexplored hex shows the pale land of its base map. A pale land read as snow once the map drew weather, so this is a gray, which the terrain shader covers with fine dots.</para>
    /// <para>When to use: As the ground of an unexplored hex.</para>
    /// <para>Expected outcome: A gray with no terrain class in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Unexplored => MapPaletteChoice.Process.Palette.UnexploredLand;

    /// <summary>The latitude, north or south, from which land in a Water hex counts as polar ice.</summary>
    /// <remarks>
    /// <para>Purpose: Land inside a Water-class hex is a coast in the tropics and ice at the poles, and the class alone cannot tell them apart.</para>
    /// <para>When to use: By <see cref="GroundOf"/>.</para>
    /// <para>Expected outcome: 58 degrees, which keeps Antarctica, southern Greenland's sea ice and Svalbard pale and every coast below it green.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double PolarLatitude = 58.0;

    /// <summary>Gives the ground color of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The sea is drawn from the coastline data, so the Water class's own color shows only on land inside a Water hex. That land takes the Coastal color in the tropics and temperate zones and the pale ice color poleward of <see cref="PolarLatitude"/>.</para>
    /// <para>When to use: For each hex of the map, instead of <see cref="ColorOf"/> alone.</para>
    /// <para>Expected outcome: The color of the terrain kind, except for Water hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="kind">The hex's terrain kind.</param>
    public static RgbColor GroundOf(HexCell cell, TerrainKind kind) => ColorOf(MaterialKindOf(cell, kind));

    /// <summary>Gives the ground color of one hex in a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The form that tests use, so a palette can be checked without choosing it for the program.</para>
    /// <para>When to use: By tests, and by <see cref="GroundOf(HexCell, TerrainKind)"/> in effect.</para>
    /// <para>Expected outcome: The color of the terrain kind in that palette, except for Water hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="kind">The hex's terrain kind.</param>
    public static RgbColor GroundOf(MapPalette palette, HexCell cell, TerrainKind kind) => ColorOf(palette, MaterialKindOf(cell, kind));

    /// <summary>Gives the class whose color and material a hex's ground has.</summary>
    /// <remarks>
    /// <para>Purpose: Land inside a Water hex takes the Coastal class in the tropics and temperate zones, and keeps Water poleward of <see cref="PolarLatitude"/>. <see cref="GroundOf"/> and the cell texture's material code both follow this.</para>
    /// <para>When to use: For each hex of the map.</para>
    /// <para>Expected outcome: The terrain kind, except for Water hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="kind">The hex's terrain kind.</param>
    public static TerrainKind MaterialKindOf(HexCell cell, TerrainKind kind) =>
        kind == TerrainKind.Water && Math.Abs(HexGrid.Center(cell).Latitude) < PolarLatitude ? TerrainKind.Coastal : kind;

    /// <summary>Gives the ground color of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The palette lookup. The map draws sea from the coastline data and not from this color, so the color of Water shows only on land that lies inside a Water hex, such as the coast and ice of Antarctica or a small island. That land is a pale gray-blue, a little darker than the reference's pale land so that the relief shows, and not a blue that would read as sea. Use <see cref="GroundOf"/> for a hex.</para>
    /// <para>When to use: For each hex.</para>
    /// <para>Expected outcome: The color.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    public static RgbColor ColorOf(TerrainKind kind) => ColorOf(MapPaletteChoice.Process.Palette, kind);

    /// <summary>Gives the ground color of a terrain kind in a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The form that tests use, so a palette can be checked without choosing it for the program.</para>
    /// <para>When to use: By tests, and by <see cref="ColorOf(TerrainKind)"/> with the palette in force.</para>
    /// <para>Expected outcome: The palette's color.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    /// <param name="kind">The terrain kind.</param>
    public static RgbColor ColorOf(MapPalette palette, TerrainKind kind)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.ColorOf(kind);
    }
}
