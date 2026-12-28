namespace AgentWars.Presentation.Surface;

/// <summary>How far out the camera may go on one map and in one window shape.</summary>
/// <remarks>
/// <para>Purpose: A map that does not wrap may go out as far as all four corners of its frame are in view, with the target in the middle and no rotation. The global map may go out as far as the longest line between two corners of the footprint is 0.91 of the world's width (<see cref="MaxDistance"/>), at any rotation, and farther at a rotation where the footprint's east-west reach is shorter than that line (<see cref="MaxDistanceAt"/>), so the east and west ends of the world stay out of view. Both rules use the tilt of each distance (<see cref="CameraPose.TiltAt"/>). The rest of the width is room for raised ground and for coins that stick out over an edge.</para>
/// <para>When to use: Make one when a map loads and again when the window changes shape. Keep the last one while the window has no size.</para>
/// <para>Expected outcome: An immutable value with the widest distance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraLimits
{
    /// <summary>The share of the world's width that the longest footprint line may fill.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves 4.5 percent on each side. It was 0.9 while the camera stayed tilted at the widest views. Since they look straight down, an observer's frame of sides spread around the world uses the width, up to what the ground's columns cover: each of the 16 columns is drawn once, within half a world of the view's middle, so a footprint may span at most 15/16 of the world less 5 units on each side (December 28, 2026).</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: 0.91.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WrapShare = 0.91;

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

    /// <summary>The widest distance at one rotation of the camera.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MaxDistance"/> holds at every rotation, because the footprint's longest line is its diagonal. On the global map what counts is how far the footprint reaches east and west of its middle, which the ground's columns must cover, and at the usual rotation of 0 that is the window's width and not its diagonal. So the camera may stand farther out there, up to where the footprint's east-west reach is 0.91 of the world's width, and an observer's frame of sides spread around the world shows them. As the camera turns, the reach grows toward the diagonal and the widest distance falls back to <see cref="MaxDistance"/>, never below it. The widest views look straight down, where the footprint is the window's rectangle scaled by the distance, so the distance is worked out directly. A map that does not wrap, or a window whose widest view is still tilted, keeps <see cref="MaxDistance"/>.</para>
    /// <para>When to use: Wherever a distance is held inside the limits for a pose that has a rotation.</para>
    /// <para>Expected outcome: A distance at least <see cref="MaxDistance"/>, the largest at rotations of 0 and 180 degrees on a landscape window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rotationDegrees">The camera's rotation.</param>
    public double MaxDistanceAt(double rotationDegrees)
    {
        if (!Wraps || MaxDistance < CameraPose.TopDownDistance)
        {
            return MaxDistance;
        }

        double reach = 0.0;
        foreach ((double x, double z) in CameraFootprint.Unit(Aspect, 90.0))
        {
            reach = Math.Max(reach, 2.0 * Math.Abs(CameraPose.Rotate(x, z, rotationDegrees).X));
        }

        return reach > 0.0 ? Math.Max(MaxDistance, WrapShare * WorldWidth / reach) : MaxDistance;
    }

    /// <summary>Gives the widest distance at which the longest footprint line is at most 0.91 of the world's width.</summary>
    /// <remarks>
    /// <para>Purpose: The rule for the global map. The tilt follows the distance, so the footprint does not simply grow with it, and the distance is found by search: every distance up to the answer keeps to the rule.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The world's width.</param>
    /// <param name="aspect">The window's shape.</param>
    private static double WrappingDistance(double worldWidth, double aspect) =>
        LastWhile(worldWidth, distance => Longest(CameraFootprint.Unit(aspect, CameraPose.TiltAt(distance))) * distance <= WrapShare * worldWidth);

    /// <summary>Gives the longest line between two corners of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: That line keeps its length when the camera turns, so the global map's limit does not change with the turn.</para>
    /// <para>When to use: By <see cref="WrappingDistance"/>.</para>
    /// <para>Expected outcome: The longest of the six lines between the four corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corners">The corners.</param>
    private static double Longest(System.Collections.Immutable.ImmutableArray<(double X, double Z)> corners)
    {
        double longest = 0.0;
        for (int first = 0; first < corners.Length; first++)
        {
            for (int second = first + 1; second < corners.Length; second++)
            {
                longest = Math.Max(longest, Math.Sqrt(Math.Pow(corners[first].X - corners[second].X, 2) + Math.Pow(corners[first].Z - corners[second].Z, 2)));
            }
        }

        return longest;
    }

    /// <summary>Gives the smallest distance at which all four corners of the frame are in view.</summary>
    /// <remarks>
    /// <para>Purpose: The rule for a map that does not wrap. The tilt follows the distance, so the distance is found by search: the first distance at which the corners fit at that distance's own tilt.</para>
    /// <para>When to use: By the constructor, for a map that does not wrap.</para>
    /// <para>Expected outcome: A distance at which the frame's corners just fit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The frame's width.</param>
    /// <param name="worldDepth">The frame's depth.</param>
    /// <param name="aspect">The window's shape.</param>
    private static double FullMapDistance(double worldWidth, double worldDepth, double aspect) =>
        LastWhile(Math.Max(worldWidth, worldDepth), distance => distance < NeededDistance(worldWidth, worldDepth, aspect, CameraPose.TiltAt(distance)));

    /// <summary>Gives the smallest distance at which the frame's corners fit at one tilt.</summary>
    /// <remarks>
    /// <para>Purpose: With the target at the middle and no rotation, a corner (x, z) is in view when its offsets across and up the view are inside the field of view. Each such condition is linear in the distance, so the answer is the largest of the distances that the conditions need.</para>
    /// <para>When to use: By <see cref="FullMapDistance"/>.</para>
    /// <para>Expected outcome: A distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The frame's width.</param>
    /// <param name="worldDepth">The frame's depth.</param>
    /// <param name="aspect">The window's shape.</param>
    /// <param name="tiltDegrees">The tilt.</param>
    private static double NeededDistance(double worldWidth, double worldDepth, double aspect, double tiltDegrees)
    {
        double tilt = tiltDegrees * Math.PI / 180.0;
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

    /// <summary>Gives the largest distance up to which a rule holds, from a tiny distance outward.</summary>
    /// <remarks>
    /// <para>Purpose: Steps out by 1 percent until the rule fails, then halves the last step 60 times.</para>
    /// <para>When to use: By the two limit rules.</para>
    /// <para>Expected outcome: The distance where the rule stops holding, to rounding, or the cap of a thousand map sizes when it never stops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="size">The map's size, which sets where the search starts and stops.</param>
    /// <param name="holds">The rule.</param>
    private static double LastWhile(double size, Func<double, bool> holds)
    {
        double good = Math.Max(size, 1e-6) * 1e-4;
        double cap = Math.Max(size, 1e-6) * 1e3;
        double bad = good * 1.01;
        while (holds(bad))
        {
            good = bad;
            bad *= 1.01;
            if (bad > cap)
            {
                return cap;
            }
        }

        for (int step = 0; step < 60; step++)
        {
            double middle = (good + bad) / 2.0;
            if (holds(middle))
            {
                good = middle;
            }
            else
            {
                bad = middle;
            }
        }

        return bad;
    }
}
