using AgentWars.Core.Logging;

namespace AgentWars.Core.Terrain;

/// <summary>The frozen lower-case names of the terrain kinds.</summary>
/// <remarks>
/// <para>Purpose: Gives the names that the reference and the golden files use.</para>
/// <para>When to use: When text must name a kind.</para>
/// <para>Expected outcome: The same text as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainKindNames
{
    /// <summary>Gives the frozen name of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a kind to its lower-case name.</para>
    /// <para>When to use: When writing a golden comparison or a prompt.</para>
    /// <para>Expected outcome: The name, such as <c>plains</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The kind is not one of the eight.</exception>
    /// <param name="kind">The terrain kind.</param>
    public static string Of(TerrainKind kind)
    {
        GameLog.Trace("Naming terrain kind {0}", kind);
        return kind switch
        {
            TerrainKind.Arctic => "arctic",
            TerrainKind.Coastal => "coastal",
            TerrainKind.Desert => "desert",
            TerrainKind.Forest => "forest",
            TerrainKind.Mountain => "mountain",
            TerrainKind.Plains => "plains",
            TerrainKind.Water => "water",
            TerrainKind.Wetlands => "wetlands",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a terrain kind."),
        };
    }
}
