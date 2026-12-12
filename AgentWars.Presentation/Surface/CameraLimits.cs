namespace AgentWars.Presentation.Surface;

/// <summary>How far out the camera may go on one map and in one window shape.</summary>
/// <remarks>
/// <para>Purpose: A map that does not wrap may go out as far as all four corners of its frame are in view, with the target in the middle and no rotation. The global map may go out as far as the longest line between two corners of the footprint is 0.9 of the world's width. That line does not change when the camera turns, so rotating never changes the zoom, and the east and west ends of the world stay out of view. The rest of the width is room for raised ground and for coins that stick out over an edge.</para>
/// <para>When to use: Make one when a map loads and again when the window changes shape. Keep the last one while the window has no size.</para>
/// <para>Expected outcome: An immutable value with the widest distance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraLimits
{
    /// <summary>The share of the world's width that the longest footprint line may fill.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves 5 percent on each side.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: 0.9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WrapShare = 0.9;

    /// <summary>Works out the limits.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules above.</para>
    /// <para>When to use: When a map loads or the window changes shape.</para>
    /// <para>Expected outcome: A positive widest distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The map's width in world units.</param>
    /// <param name="worldDepth">The map's depth in world units.</param>
    /// <param name="wraps">Whether the map wraps around the world.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public CameraLimits(double worldWidth, double worldDepth, bool wraps, double aspect)
    {
        WorldWidth = worldWidth;
        WorldDepth = worldDepth;
        Wraps = wraps;
        Aspect = aspect;
        MaxDistance = wraps ? WrappingDistance(worldWidth, aspect) : FullMapDistance(worldWidth, worldDepth, aspect);
    }

    /// <summary>The map's width in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Clamps and wraps the target.</para>
    /// <para>When to use: By <see cref="CameraPose.ClampedTo"/>.</para>
    /// <para>Expected outcome: The width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldWidth { get; }

    /// <summary>The map's depth in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Clamps the target.</para>
    /// <para>When to use: By <see cref="CameraPose.ClampedTo"/>.</para>
    /// <para>Expected outcome: The depth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldDepth { get; }

    /// <summary>Whether the map wraps around the world.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the rule for the target and the distance.</para>
    /// <para>When to use: By the pose.</para>
    /// <para>Expected outcome: The flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Wraps { get; }

    /// <summary>The window's width divided by its height.</summary>
    /// <remarks>
    /// <para>Purpose: Lets callers see which shape the limit is for.</para>
    /// <para>When to use: By tests and the rig.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Aspect { get; }

    /// <summary>The widest distance in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The most that the wheel may zoom out.</para>
    /// <para>When to use: By <see cref="CameraPose"/>.</para>
    /// <para>Expected outcome: A positive distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MaxDistance { get; }

    /// <summary>Gives the distance at which the longest footprint line is 0.9 of the world's width.</summary>
    /// <remarks>
    /// <para>Purpose: The rule for the global map.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The world's width.</param>
    /// <param name="aspect">The window's shape.</param>
    private static double WrappingDistance(double worldWidth, double aspect)
    {
        var unit = CameraFootprint.Unit(aspect);
        double longest = 0.0;
        for (int first = 0; first < unit.Length; first++)
        {
            for (int second = first + 1; second < unit.Length; second++)
            {
                longest = Math.Max(longest, Math.Sqrt(Math.Pow(unit[first].X - unit[second].X, 2) + Math.Pow(unit[first].Z - unit[second].Z, 2)));
            }
        }

        return WrapShare * worldWidth / longest;
    }

    /// <summary>Gives the smallest distance at which all four corners of the frame are in view.</summary>
    /// <remarks>
    /// <para>Purpose: With the target at the middle and no rotation, a corner (x, z) is in view when its offsets across and up the view are inside the field of view. Each such condition is linear in the distance, so the answer is the largest of the distances that the conditions need.</para>
    /// <para>When to use: By the constructor, for a map that does not wrap.</para>
    /// <para>Expected outcome: A distance at which the frame's corners just fit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The frame's width.</param>
    /// <param name="worldDepth">The frame's depth.</param>
    /// <param name="aspect">The window's shape.</param>
    private static double FullMapDistance(double worldWidth, double worldDepth, double aspect)
    {
        double tilt = CameraPose.TiltDegrees * Math.PI / 180.0;
        double half = Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0);
        double sin = Math.Sin(tilt);
        double cos = Math.Cos(tilt);
        double needed = 0.0;
        foreach (double x in new[] { -worldWidth / 2.0, worldWidth / 2.0 })
        {
            foreach (double z in new[] { -worldDepth / 2.0, worldDepth / 2.0 })
            {
                double along = -(z * cos);
                double up = -(z * sin);
                needed = Math.Max(needed, Math.Max(Math.Abs(x) / (half * aspect), Math.Abs(up) / half) - along);
            }
        }

        return needed;
    }
}
