using System.Collections.Immutable;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>Which hints each terrain class has, and their colors, sizes and distances.</summary>
/// <remarks>
/// <para>Purpose: The table of the map's hints. Hints are sparse, low and muted. Coastal and mountain ground, and land in a water hex, have none, because their ground already tells them. A tree is 0.45 to 0.65 units high, a dune 1.6 long and 0.12 high, and every hint stays well under a hovering piece.</para>
/// <para>When to use: By the placement and by the client's hint layer.</para>
/// <para>Expected outcome: The numbers below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HintKinds
{
    /// <summary>The width and depth of a block in world units on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: One number for the block's footprint, which the layer draws and a battle scales.</para>
    /// <para>When to use: By the hint layer and by <see cref="BattleBlockScale"/>.</para>
    /// <para>Expected outcome: 0.28.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double BlockWidth = 0.28;

    /// <summary>How high the pieces of rubble are against a block of the same cell.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble is the same footprint as a block but lies low, so a lost city reads as fallen and not as a smaller one.</para>
    /// <para>When to use: By the rubble spots of the world map and of a battle, for each spot's height.</para>
    /// <para>Expected outcome: 0.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RubbleHeightShare = 0.3;

    /// <summary>The range of a heap's squash along each of its ground axes, chosen by the hash of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: Heaps of one shape still differ. The squash comes before <see cref="RubbleSpread"/> widens the heap.</para>
    /// <para>When to use: By <see cref="HintPlacement.ShapeHeap"/>.</para>
    /// <para>Expected outcome: 0.85 to 1.0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly (double Low, double High) RubbleStretch = (0.85, 1.0);

    /// <summary>The range of a heap's widening, chosen by the hash of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble spills unevenly. A wide heap may reach past its street square, over its neighbors and over water, though its middle is always on land. Its height grows by half of the widening (<see cref="HintPlacement.ShapeHeap"/>), so a wide heap is not flattened.</para>
    /// <para>When to use: By <see cref="HintPlacement.ShapeHeap"/>.</para>
    /// <para>Expected outcome: 1 to 3 times as wide, and so 1 to 2 times as high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly (double Low, double High) RubbleSpread = (1.0, 3.0);

    /// <summary>The range of a heap's squash or stretch in height, chosen by the hash of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: Some heaps lie flatter and some stand a little higher, all far under a piece.</para>
    /// <para>When to use: By <see cref="HintPlacement.ShapeHeap"/>.</para>
    /// <para>Expected outcome: 0.8 to 1.1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly (double Low, double High) RubbleRise = (0.8, 1.1);

    /// <summary>How much larger a block and its height are in a battle than on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: A block is sized for an urban cell of the world map, where a cell is a small part of a strategic hex. A battle's cell is as wide as that hex, 10 units, so a block of 0.28 units is invisible there. In a battle a block is 0.12 of a cell wide, and a cell shows a cluster of them (<see cref="Battles.BattleCityCluster"/>), so the tallest stays under a hovering piece.</para>
    /// <para>When to use: By the battle's blocks, for their width and their height.</para>
    /// <para>Expected outcome: About 4.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double BattleBlockScale = 0.12 * MapScale.CellSpanUnits / BlockWidth;

    /// <summary>Gives the hints of a terrain class and how many of each stand in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Forest has 40 trees, desert 6 dunes and 5 rocks, plains 30 grass tufts, arctic 10 ice floes and wetlands 24 reeds.</para>
    /// <para>When to use: When the map loads, for each hex.</para>
    /// <para>Expected outcome: An empty array for coastal, mountain and water ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain class.</param>
    public static ImmutableArray<(HintKind Kind, int PerHex)> For(TerrainKind terrain) => terrain switch
    {
        TerrainKind.Forest => [(HintKind.Tree, PerHex(HintKind.Tree))],
        TerrainKind.Desert => [(HintKind.Dune, PerHex(HintKind.Dune)), (HintKind.Rock, PerHex(HintKind.Rock))],
        TerrainKind.Plains => [(HintKind.GrassTuft, PerHex(HintKind.GrassTuft))],
        TerrainKind.Arctic => [(HintKind.IceFloe, PerHex(HintKind.IceFloe))],
        TerrainKind.Wetlands => [(HintKind.Reed, PerHex(HintKind.Reed))],
        _ => [],
    };

    /// <summary>How many models of a kind a hex of its terrain holds at the medium level, or zero for a kind that no terrain lists. A deciduous tree stands in a tree's places (<see cref="ForestTrees"/>).</summary>
    /// <param name="kind">The kind.</param>
    public static int PerHex(HintKind kind) => kind switch
    {
        HintKind.Tree => 40,
        HintKind.Dune => 6,
        HintKind.Rock => 5,
        HintKind.GrassTuft => 30,
        HintKind.IceFloe => 10,
        HintKind.Reed => 24,
        _ => 0,
    };

    /// <summary>Tells whether a hint draws its sides darker than its top.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks, rubble, rocks, dunes and floes read as shapes with dark sides. Grass and reed blades have no top, and a tree's cones are steep enough to count as sides, so those keep their full color, as the round crowns of deciduous trees do, by the owner's decision of December 24, 2026.</para>
    /// <para>When to use: When the models' materials are chosen.</para>
    /// <para>Expected outcome: False for both trees, grass and reeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static bool ShadesSides(HintKind kind) => kind is not (HintKind.Tree or HintKind.DeciduousTree or HintKind.GrassTuft or HintKind.Reed);

    /// <summary>Gives a hint's color.</summary>
    /// <remarks>
    /// <para>Purpose: A muted color that reads on its ground, checked by eye. The model varies its value by up to 8 percent.</para>
    /// <para>When to use: When the models' materials are made.</para>
    /// <para>Expected outcome: The sRGB color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static RgbColor ColorOf(HintKind kind) => ColorOf(MapPaletteChoice.Process.Palette, kind);

    /// <summary>Gives the color of a kind of hint in a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The form that tests use, so a palette can be checked without choosing it for the program.</para>
    /// <para>When to use: By tests, and by <see cref="ColorOf(HintKind)"/> with the palette in force.</para>
    /// <para>Expected outcome: The palette's color.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    /// <param name="kind">The kind of hint.</param>
    public static RgbColor ColorOf(MapPalette palette, HintKind kind)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.HintOf(kind);
    }

    /// <summary>What a level does to a kind on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: Trees, grass, reeds, dunes, rocks and floes get more numerous and taller. A cell's blocks fill its street squares, so a block gets wider and much taller instead. Rubble has one step, since a fallen city is flat everywhere.</para>
    /// <para>When to use: When a hex's models are placed.</para>
    /// <para>Expected outcome: The factors. The tallest model at the high level still ends well under a hovering piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="level">The level of the hex or cell.</param>
    public static HintStep StepOf(HintKind kind, HintLevel level) => (kind, level) switch
    {
        (HintKind.Rubble, HintLevel.Low) => new(1.0, 0.8, 0.85),
        (HintKind.Rubble, HintLevel.Medium) => new(1.0, 1.0, 1.0),
        (HintKind.Rubble, _) => new(1.0, 1.25, 1.2),

        // A block's height comes from its band (UrbanHeights), so only its width steps here.
        (HintKind.Block, HintLevel.Low) => new(1.0, 1.0, 0.85),
        (HintKind.Block, HintLevel.Medium) => new(1.0, 1.0, 1.0),
        (HintKind.Block, _) => new(1.0, 1.0, 1.2),
        (_, HintLevel.Low) => new(0.7, 0.8, 1.0),
        (_, HintLevel.Medium) => new(1.0, 1.25, 1.0),
        _ => new(1.3, 1.7, 1.0),
    };

    /// <summary>Gives the range of a hint's main size in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The main size is the height of a tree, grass tuft or reed, the length of a dune and the width of a rock or ice floe. A block's height comes from its band (<see cref="UrbanHeights"/>), and a battle's heap takes its height from a block's size.</para>
    /// <para>When to use: By the placement, for each spot's scale.</para>
    /// <para>Expected outcome: A positive range with the low end at most the high end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static (double Low, double High) SizeOf(HintKind kind) => kind switch
    {
        HintKind.Tree or HintKind.DeciduousTree => (0.45, 0.65),
        HintKind.Dune => (1.4, 1.8),
        HintKind.Rock => (0.2, 0.3),
        HintKind.GrassTuft => (0.15, 0.2),
        HintKind.IceFloe => (0.5, 0.9),
        HintKind.Block => (0.25, 0.5),

        // Lower than a block, so that the pieces read as broken and not as small houses.
        HintKind.Rubble => (0.25 * RubbleHeightShare, 0.5 * RubbleHeightShare),
        _ => (0.25, 0.35),
    };

    /// <summary>Gives a hint's height as a share of its main size.</summary>
    /// <remarks>
    /// <para>Purpose: The models are made with their main size as 1, so their height is this share. It sets the custom box of each group, and is checked against the hovering pieces.</para>
    /// <para>When to use: By the hint layer.</para>
    /// <para>Expected outcome: A positive share, 1 or less except for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static double HeightShare(HintKind kind) => kind switch
    {
        HintKind.Dune => 0.075,
        HintKind.Rock => 0.6,
        HintKind.IceFloe => 0.24,
        _ => 1.0,
    };

    /// <summary>Gives the camera distance up to which a hint shows.</summary>
    /// <remarks>
    /// <para>Purpose: Small hints are lost at far views and cost frame time there. Grass tufts and reeds show at 90 or nearer and rocks at 140 or nearer. The others show at every distance.</para>
    /// <para>When to use: Each frame, through the layer's visibility.</para>
    /// <para>Expected outcome: A distance, or infinity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static double ShownUntil(HintKind kind) => kind switch
    {
        HintKind.GrassTuft or HintKind.Reed => 90.0,
        HintKind.Rock => 140.0,
        _ => double.PositiveInfinity,
    };
}
