using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>The ground colors of the terrain kinds.</summary>
/// <remarks>
/// <para>Purpose: One color for each <see cref="TerrainKind"/>, close to the strategic and battle mockups: saturated green plains, deeper green forest, ochre desert, brown-gray mountains, deep blue water. Ground off the map is gray and darker.</para>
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
    /// <para>Purpose: The reference's base map has a mid blue sea. On the lit, tilted 3D map that blue reads too close to the pale land, so the user asked for a deeper one, still lighter than the explored sea so that the three stay apart.</para>
    /// <para>When to use: For water of the neutral base-map look, in the shader and on the minimap.</para>
    /// <para>Expected outcome: A medium blue whose contrast against <see cref="Unexplored"/> is at least 3 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor UnexploredSea { get; } = RgbColor.FromHex("4478AA");

    /// <summary>The color of explored open water on the main map.</summary>
    /// <remarks>
    /// <para>Purpose: The deep blue that the user accepted for sea that a seat has explored. The shader mixes it into the ground wherever the elevation pack says water.</para>
    /// <para>When to use: For the water of explored hexes.</para>
    /// <para>Expected outcome: Darker than <see cref="UnexploredSea"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ExploredSea { get; } = RgbColor.FromHex("24528A");

    /// <summary>The ground color of a hex that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: The reference fills only explored hexes, so an unexplored hex shows the pale land of its base map. This is that land, a little darker so the 3D light does not wash it out.</para>
    /// <para>When to use: As the ground of an unexplored hex.</para>
    /// <para>Expected outcome: A pale warm gray with no terrain class in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Unexplored { get; } = RgbColor.FromHex("E8E4D8");

    /// <summary>Gives the ground color of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The palette lookup. The map draws sea from the coastline data and not from this color, so the color of Water shows only on land that lies inside a Water hex, such as the coast and ice of Antarctica or a small island. That land is a pale gray-blue, the reference's pale land with its 28 percent blue wash, and not a blue that would read as sea.</para>
    /// <para>When to use: For each hex.</para>
    /// <para>Expected outcome: The color.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    public static RgbColor ColorOf(TerrainKind kind) => kind switch
    {
        TerrainKind.Arctic => RgbColor.FromHex("D4E3F0"),
        TerrainKind.Coastal => RgbColor.FromHex("A3BB86"),
        TerrainKind.Desert => RgbColor.FromHex("DBAE5E"),
        TerrainKind.Forest => RgbColor.FromHex("4C8A43"),
        TerrainKind.Mountain => RgbColor.FromHex("8A7B6A"),
        TerrainKind.Plains => RgbColor.FromHex("86B05A"),
        TerrainKind.Water => RgbColor.FromHex("B6C6D5"),
        TerrainKind.Wetlands => RgbColor.FromHex("62A383"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
