using System.Collections.Frozen;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>How far each kind of hint reaches over the ground.</summary>
/// <remarks>
/// <para>Purpose: A model stands at its middle but covers ground around it, so keeping models off water needs their outline, not only their middle. The reaches come from the meshes themselves.</para>
/// <para>When to use: By <see cref="HintPlacement.IsDry"/>.</para>
/// <para>Expected outcome: For eight directions 45 degrees apart in the mesh's own frame, the farthest horizontal reach as a share of the mesh's size.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HintFootprint
{
    /// <summary>The number of directions that a footprint has.</summary>
    /// <remarks>
    /// <para>Purpose: Every 45 degrees.</para>
    /// <para>When to use: By <see cref="Reaches"/> and its callers.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Directions = 8;

    /// <summary>The reaches of every kind, computed once.</summary>
    /// <remarks>
    /// <para>Purpose: A mesh is walked once, not once for every spot.</para>
    /// <para>When to use: By <see cref="Reaches"/>.</para>
    /// <para>Expected outcome: Eight reaches for every kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly FrozenDictionary<HintKind, ImmutableArray<double>> All = Enum.GetValues<HintKind>().ToFrozenDictionary(kind => kind, Measure);

    /// <summary>Gives how far a kind reaches in each direction.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup.</para>
    /// <para>When to use: When testing a spot.</para>
    /// <para>Expected outcome: Eight shares, the first along the mesh's +X and each next one 45 degrees toward its +Z. A tree takes the wider of the evergreen and the deciduous tree, because a tree's spot may be drawn as either. Trees, tufts and reeds are round enough to take their widest reach all round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static ImmutableArray<double> Reaches(HintKind kind) => All[kind];

    /// <summary>Measures a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Builds one entry of the table.</para>
    /// <para>When to use: Once for each kind.</para>
    /// <para>Expected outcome: Eight shares.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static ImmutableArray<double> Measure(HintKind kind) => kind switch
    {
        HintKind.Tree => Round(Math.Max(EvergreenRadius(), Widest(DeciduousCorners()))),
        HintKind.DeciduousTree => Round(Widest(DeciduousCorners())),
        HintKind.GrassTuft => Round(BladeReach(HintPlantShapes.Grass)),
        HintKind.Reed => Round(BladeReach(HintPlantShapes.Reed)),
        // A heap is drawn in any of its shapes, so its outline holds them all.
        HintKind.Rubble => Outline([.. Enumerable.Range(0, HintMeshData.RubbleVariants).SelectMany(variant => HintMeshData.Rubble(variant))]),
        _ => Outline(HintMeshData.Of(kind)),
    };

    /// <summary>Gives the same reach all round.</summary>
    /// <param name="reach">The reach.</param>
    private static ImmutableArray<double> Round(double reach) => [.. Enumerable.Repeat(reach, Directions)];

    /// <summary>Gives the reach of a mesh in each direction.</summary>
    /// <param name="corners">The mesh's corners.</param>
    private static ImmutableArray<double> Outline(IReadOnlyCollection<HintPoint> corners) =>
    [
        .. Enumerable.Range(0, Directions).Select(step =>
        {
            double angle = step * Math.Tau / Directions;
            return corners.Max(corner => (corner.X * Math.Cos(angle)) + (corner.Z * Math.Sin(angle)));
        }),
    ];

    /// <summary>Gives the farthest horizontal distance of any corner from the mesh's axis.</summary>
    /// <param name="corners">The mesh's corners.</param>
    private static double Widest(IEnumerable<HintPoint> corners) => corners.Max(corner => Math.Sqrt((corner.X * corner.X) + (corner.Z * corner.Z)));

    /// <summary>Gives the corners of the deciduous tree.</summary>
    private static IEnumerable<HintPoint> DeciduousCorners() => DeciduousTreeMesh.Corners().Select(corner => corner.Point);

    /// <summary>Gives the widest ring of the evergreen tree.</summary>
    private static double EvergreenRadius() => HintPlantShapes.Evergreen.Max(ring => Math.Max(ring.LowRadius, ring.HighRadius));

    /// <summary>Gives the reach of a ring of blades: the farther of a tip and a corner of a foot.</summary>
    /// <param name="blades">The blades.</param>
    private static double BladeReach((int Count, float Ring, float Width, float Lean) blades) =>
        Math.Max(blades.Ring + blades.Lean, Math.Sqrt((blades.Ring * blades.Ring) + (blades.Width * blades.Width / 4.0)));
}
