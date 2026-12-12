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
    /// <para>Purpose: Gray and darker than any terrain.</para>
    /// <para>When to use: For column 0 of the color table.</para>
    /// <para>Expected outcome: A dark gray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor OffMap { get; } = RgbColor.FromHex("52565C");

    /// <summary>Gives the ground color of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The palette lookup.</para>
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
        TerrainKind.Water => RgbColor.FromHex("2F73B3"),
        TerrainKind.Wetlands => RgbColor.FromHex("62A383"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
