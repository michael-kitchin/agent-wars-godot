using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>The muted ground colors of the terrain kinds.</summary>
/// <remarks>
/// <para>Purpose: One color for each <see cref="TerrainKind"/>, close to the strategic and battle mockups: pale green plains, deeper green forest, tan desert, gray-brown mountains, blue water. Ground off the map is gray and darker.</para>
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
        TerrainKind.Arctic => RgbColor.FromHex("E1E8EB"),
        TerrainKind.Coastal => RgbColor.FromHex("B9C7A6"),
        TerrainKind.Desert => RgbColor.FromHex("D8BC8E"),
        TerrainKind.Forest => RgbColor.FromHex("86A471"),
        TerrainKind.Mountain => RgbColor.FromHex("A9A091"),
        TerrainKind.Plains => RgbColor.FromHex("C4D1A9"),
        TerrainKind.Water => RgbColor.FromHex("7FA7CC"),
        TerrainKind.Wetlands => RgbColor.FromHex("9DB89C"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
