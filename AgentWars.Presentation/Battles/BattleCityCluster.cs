using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Battles;

/// <summary>Spreads the urban spot of one battle cell into a cluster of small blocks.</summary>
/// <remarks>
/// <para>Purpose: A city on the world map reads as many small blocks, one for each urban cell of a hex. A battle's cell is as wide as that hex, so it shows a cluster of blocks of the same build, a little larger, and not one large box that stands through the unit coins.</para>
/// <para>When to use: By <see cref="BattleGround.UrbanSpots"/> and <see cref="BattleGround.RubbleSpots"/>.</para>
/// <para>Expected outcome: <see cref="Count"/> spots in a ring around the cell's spot, each sized differently, the blocks at the city turn of the battle's hex and the heaps each at its own, and each lower than a piece's underside. The ring leaves the cell's middle clear, where the unit's piece stands, and turns with the cell's own yaw, and a hash of the cell deals the six places to the blocks, so neighboring cities do not look alike.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCityCluster
{
    /// <summary>How many blocks a battle cell shows.</summary>
    public const int Count = 6;

    /// <summary>How far from the cell's spot the ring of blocks lies, in world units, inside and outside.</summary>
    private const double InnerRing = 1.9;

    /// <summary>The outer distance of the ring, for every other block.</summary>
    private const double OuterRing = 2.7;

    /// <summary>The height of each heap against the cell's own, so the cluster has a ragged outline and not one height.</summary>
    private static readonly double[] HeapHeights = [1.0, 0.65, 0.85, 0.5, 0.95, 0.7];

    /// <summary>Gives the blocks of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Each block takes a height of its own in its cell's band (<see cref="UrbanHeights"/>) under the battle's top, and the width of the level.</para>
    /// <para>When to use: For each urban cell of a battle that stands.</para>
    /// <para>Expected outcome: <see cref="Count"/> blocks on the two rings, whose scale is their height in world units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null spot.</para>
    /// </remarks>
    /// <param name="spot">The cell's spot, at its middle.</param>
    /// <param name="cell">The cell, whose hash spreads the heights.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="cityYaw">The yaw of the battle hex's city turn (<see cref="Board.CityTurn.YawOf"/>).</param>
    public static ImmutableArray<HintSpot> Blocks(HintSpot spot, HexCell cell, HintLevel level, double cityYaw)
    {
        ArgumentNullException.ThrowIfNull(spot);
        double width = HintKinds.StepOf(HintKind.Block, level).WidthShare;
        return Ring(spot, cell, (index, place) => Board.UrbanFootprint.Apply(place with
        {
            Yaw = cityYaw,
            Scale = UrbanHeights.Block(level, HintPlacement.Unit($"{cell}:{HintKind.Block}", index, 3), UrbanHeights.BattleTop),
            Width = width,
            Variant = level == HintLevel.High ? HintMeshData.SteppedVariant : 0,
        }, cell));
    }

    /// <summary>Gives the clearance lights of a battle map.</summary>
    /// <remarks>
    /// <para>Purpose: Up to <see cref="Board.CityLightLook.MostPerHex"/> lights on the whole map, on the tallest standing blocks of high cells, with ties broken by a hash of the block.</para>
    /// <para>When to use: With the standing blocks of the battle (<see cref="BattleGround.UrbanSpots"/>), which hold no rubble.</para>
    /// <para>Expected outcome: No light without a high block.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="standing">The blocks of each cell.</param>
    public static ImmutableArray<Board.CityLight> Lights(IReadOnlyDictionary<HexCell, ImmutableArray<HintSpot>> standing)
    {
        ArgumentNullException.ThrowIfNull(standing);
        return
        [
            .. standing.SelectMany(pair => pair.Value.Select((spot, index) => (Cell: pair.Key, Spot: spot, Text: $"{pair.Key}:light:{index}")))
                .Where(block => block.Spot.Variant == HintMeshData.SteppedVariant)
                .OrderByDescending(block => block.Spot.Scale * block.Spot.Height)
                .ThenBy(block => HintPlacement.Unit(block.Text, 0, 0))
                .ThenBy(block => block.Text, StringComparer.Ordinal)
                .Take(Board.CityLightLook.MostPerHex)
                .Select(block => Board.CityLightLook.On(block.Cell, block.Text, block.Spot)),
        ];
    }

    /// <summary>Gives the heaps of rubble of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A cell that lost its city shows heaps where the blocks stood, at a battle's own heap heights with the mild step of its level.</para>
    /// <para>When to use: For each rubble cell of a battle.</para>
    /// <para>Expected outcome: <see cref="Count"/> heaps at the places of the blocks.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null spot.</para>
    /// </remarks>
    /// <param name="spot">The cell's spot, at its middle, whose scale is a block's size.</param>
    /// <param name="cell">The cell, whose hash deals the places.</param>
    /// <param name="level">The cell's level.</param>
    public static ImmutableArray<HintSpot> Heaps(HintSpot spot, HexCell cell, HintLevel level)
    {
        ArgumentNullException.ThrowIfNull(spot);
        HintStep step = HintKinds.StepOf(HintKind.Rubble, level);
        return Ring(spot, cell, (index, place) => HintPlacement.ShapeHeap(place with
        {
            Scale = spot.Scale * HeapHeights[index] * HintKinds.BattleBlockScale * HintKinds.RubbleHeightShare,
            Height = step.HeightShare,
            Width = step.WidthShare,
        }, cell, index));
    }

    /// <summary>Places the six pieces of a cluster.</summary>
    /// <remarks>
    /// <para>Purpose: The blocks and the heaps of a cell stand on the same two rings, and the same hash deals each its place, so a heap lies where its block stood.</para>
    /// <para>When to use: By <see cref="Blocks"/> and <see cref="Heaps"/>.</para>
    /// <para>Expected outcome: <see cref="Count"/> pieces, each shaped by <paramref name="shape"/> from its own index, at the place and turn that the deal gives it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spot">The cell's spot.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="shape">Gives a piece its size from its index and its place.</param>
    private static ImmutableArray<HintSpot> Ring(HintSpot spot, HexCell cell, Func<int, HintSpot, HintSpot> shape)
    {
        int[] places = [.. Enumerable.Range(0, Count).OrderBy(place => HintPlacement.Unit($"{cell}:cluster", place, 1)).ThenBy(place => place)];
        ImmutableArray<HintSpot>.Builder pieces = ImmutableArray.CreateBuilder<HintSpot>(Count);
        for (int index = 0; index < Count; index++)
        {
            int place = places[index];
            double angle = spot.Yaw + (place * 2.0 * Math.PI / Count);
            double ring = place % 2 == 0 ? InnerRing : OuterRing;
            var point = new WorldPoint(spot.Point.X + (Math.Cos(angle) * ring), spot.Point.Z + (Math.Sin(angle) * ring));
            pieces.Add(shape(index, spot with { Point = point, Yaw = spot.Yaw + (place * 0.9) }));
        }

        return pieces.MoveToImmutable();
    }
}
