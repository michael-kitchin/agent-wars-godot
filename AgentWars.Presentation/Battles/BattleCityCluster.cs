using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Battles;

/// <summary>Spreads the urban spot of one battle cell into a cluster of small blocks.</summary>
/// <remarks>
/// <para>Purpose: A city on the world map reads as many small blocks, one for each urban cell of a hex. A battle's cell is as wide as that hex, so it shows a cluster of blocks of the same build, a little larger, and not one large box that stands through the unit coins.</para>
/// <para>When to use: By <see cref="BattleGround.UrbanSpots"/> and <see cref="BattleGround.RubbleSpots"/>.</para>
/// <para>Expected outcome: <see cref="Count"/> spots in a ring around the cell's spot, each turned and sized differently, and each lower than a piece's underside.</para>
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

    /// <summary>The height of each block against the cell's own, so the cluster has a skyline and not one height.</summary>
    private static readonly double[] Heights = [1.0, 0.65, 0.85, 0.5, 0.95, 0.7];

    /// <summary>Gives the blocks of one battle cell.</summary>
    /// <remarks>
    /// <para>Purpose: The ring leaves the cell's middle clear, where the unit's piece stands, and turns with the cell's own yaw, so neighboring cities do not look alike.</para>
    /// <para>When to use: For each urban or rubble cell of a battle.</para>
    /// <para>Expected outcome: <see cref="Count"/> spots, each with the spot's shade and a height of <paramref name="heightScale"/> times a share of the spot's.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when <paramref name="spot"/> is null.</para>
    /// </remarks>
    /// <param name="spot">The cell's spot, as the world map places it.</param>
    /// <param name="heightScale">What a block's height is multiplied by: <see cref="HintKinds.BattleBlockScale"/>, and the rubble share as well for rubble.</param>
    public static ImmutableArray<HintSpot> Of(HintSpot spot, double heightScale)
    {
        ArgumentNullException.ThrowIfNull(spot);
        ImmutableArray<HintSpot>.Builder blocks = ImmutableArray.CreateBuilder<HintSpot>(Count);
        for (int index = 0; index < Count; index++)
        {
            double angle = spot.Yaw + (index * 2.0 * Math.PI / Count);
            double ring = index % 2 == 0 ? InnerRing : OuterRing;
            var point = new WorldPoint(spot.Point.X + (Math.Cos(angle) * ring), spot.Point.Z + (Math.Sin(angle) * ring));
            blocks.Add(spot with { Point = point, Yaw = spot.Yaw + (index * 0.9), Scale = spot.Scale * Heights[index] * heightScale });
        }

        return blocks.MoveToImmutable();
    }
}
