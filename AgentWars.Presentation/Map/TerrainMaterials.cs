using System.Collections.Immutable;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>The ground materials of the terrain classes, and the codes that the shader reads.</summary>
/// <remarks>
/// <para>Purpose: Each class's material, its code for the cell texture's alpha, and the scales for a world that wraps. A material is the user's rebalance of the palette: it visibly varies the ground's color around the class's mean, which stays the palette color on flat ground, so the legend's chips, the minimap and every chip that reads the palette still match the map. Arctic keeps a plain roughness and no specular, because a sheen over every pixel would also move flat snow toward the unexplored land.</para>
/// <para>When to use: When the terrain is built, when the cell colors are encoded, and by the contrast checks.</para>
/// <para>Expected outcome: Eight materials with the codes 1 to 8, and 0 for none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainMaterials
{
    /// <summary>The classes in the order of their codes. The code is one plus the place here, and never the enum's number.</summary>
    private static readonly ImmutableArray<TerrainKind> Order =
        [TerrainKind.Arctic, TerrainKind.Coastal, TerrainKind.Desert, TerrainKind.Forest, TerrainKind.Mountain, TerrainKind.Plains, TerrainKind.Water, TerrainKind.Wetlands];

    /// <summary>The number of tiles of a pattern's noise across one feature size.</summary>
    public const double TileToScale = 5.0;

    /// <summary>Gives the material of a class.</summary>
    /// <remarks>
    /// <para>Purpose: The table of the plan's materials.</para>
    /// <para>When to use: When the terrain is built.</para>
    /// <para>Expected outcome: A material for each of the eight classes.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a class.</para>
    /// </remarks>
    /// <param name="kind">The class.</param>
    public static TerrainMaterial Of(TerrainKind kind) => Of(MapPaletteChoice.Process.Palette, kind);

    /// <summary>Gives the material of a class in a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The pattern and the scale belong to the class and never change. The strength, how far the pattern darkens and lightens the mean color, comes from the palette.</para>
    /// <para>When to use: By tests, and by <see cref="Of(TerrainKind)"/> with the palette in force.</para>
    /// <para>Expected outcome: A material for each of the eight classes.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a class.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    /// <param name="kind">The class.</param>
    public static TerrainMaterial Of(MapPalette palette, TerrainKind kind)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return kind switch
        {
            TerrainKind.Arctic => new TerrainMaterial(GroundPattern.Snow, palette.StrengthOf(kind), 6.0),
            TerrainKind.Coastal => new TerrainMaterial(GroundPattern.Mottle, palette.StrengthOf(kind), 2.0),
            TerrainKind.Desert => new TerrainMaterial(GroundPattern.Streaks, palette.StrengthOf(kind), 3.0),
            TerrainKind.Forest => new TerrainMaterial(GroundPattern.Mottle, palette.StrengthOf(kind), 1.2),
            TerrainKind.Mountain => new TerrainMaterial(GroundPattern.Rock, palette.StrengthOf(kind), 1.5),
            TerrainKind.Plains => new TerrainMaterial(GroundPattern.Patches, palette.StrengthOf(kind), 4.0),
            TerrainKind.Water => new TerrainMaterial(GroundPattern.Mottle, palette.StrengthOf(kind), 3.0),
            TerrainKind.Wetlands => new TerrainMaterial(GroundPattern.Patches, palette.StrengthOf(kind), 2.5),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    /// <summary>Gives the code of a class for the cell texture.</summary>
    /// <remarks>
    /// <para>Purpose: The ground row's alpha holds it. 0 means no material: an unexplored hex, the ground off the map, and while T hides the fill.</para>
    /// <para>When to use: When the cell colors are encoded.</para>
    /// <para>Expected outcome: 0 for null, otherwise one plus the class's place in a fixed array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The class, or null.</param>
    public static byte CodeOf(TerrainKind? kind) => kind is TerrainKind found ? (byte)(Order.IndexOf(found) + 1) : (byte)0;

    /// <summary>The materials in the order of their codes, from code 1.</summary>
    /// <remarks>
    /// <para>Purpose: The shader's arrays are filled from this list, with index 0 unused.</para>
    /// <para>When to use: When the terrain is built.</para>
    /// <para>Expected outcome: Eight materials.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<TerrainMaterial> All => [.. Order.Select(kind => Of(kind))];

    /// <summary>The classes in the order of their codes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller pair each material with its class.</para>
    /// <para>When to use: By the contrast checks and the tests.</para>
    /// <para>Expected outcome: Eight classes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<TerrainKind> Kinds => Order;

    /// <summary>How many times longer a pattern's tile is along the east-west axis than along the other.</summary>
    /// <remarks>
    /// <para>Purpose: The streaks are the noise stretched four to one, east to west.</para>
    /// <para>When to use: By <see cref="XPeriodOf"/>.</para>
    /// <para>Expected outcome: 4 for streaks and 1 for every other pattern.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pattern">The pattern.</param>
    public static double StretchOf(GroundPattern pattern) => pattern == GroundPattern.Streaks ? 4.0 : 1.0;

    /// <summary>Gives the length of one noise tile along the east-west axis for a material.</summary>
    /// <remarks>
    /// <para>Purpose: The stretch times <see cref="PeriodOf"/>'s length, rounded on its own so that the world's width holds a whole number of them on a world that wraps.</para>
    /// <para>When to use: When the terrain is built.</para>
    /// <para>Expected outcome: A positive length in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    /// <param name="worldWidth">The world's width.</param>
    /// <param name="wraps">Whether the world wraps east and west.</param>
    public static double XPeriodOf(TerrainMaterial material, double worldWidth, bool wraps)
    {
        ArgumentNullException.ThrowIfNull(material);
        return PeriodOf(material with { Scale = material.Scale * StretchOf(material.Pattern) }, worldWidth, wraps);
    }

    /// <summary>Gives the length of one noise tile for a material.</summary>
    /// <remarks>
    /// <para>Purpose: Five times the feature size. On a world that wraps, the period is rounded to the world's width divided by a whole number, so the pattern does not show a seam at 180 degrees. A read at half the period fits too.</para>
    /// <para>When to use: When the terrain is built.</para>
    /// <para>Expected outcome: A positive length in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    /// <param name="worldWidth">The world's width.</param>
    /// <param name="wraps">Whether the world wraps east and west.</param>
    public static double PeriodOf(TerrainMaterial material, double worldWidth, bool wraps)
    {
        ArgumentNullException.ThrowIfNull(material);
        double period = material.Scale * TileToScale;
        return wraps && worldWidth > period ? worldWidth / Math.Max(1.0, Math.Round(worldWidth / period)) : period;
    }
}
