using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The view that Home returns to.</summary>
/// <remarks>
/// <para>Purpose: Keeps the name of the view instead of its distance, because the distance of the wide and middle views depends on the window's shape.</para>
/// <para>When to use: Set when a map or battle opens, and turned into a pose on each press of Home.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The view name: wide, middle or close.</param>
/// <param name="TargetX">The world X to look at.</param>
/// <param name="TargetZ">The world Z to look at.</param>
/// <param name="Turn">The rotation in degrees.</param>
internal readonly record struct CameraHome(string View, double TargetX, double TargetZ, double Turn)
{
    /// <summary>Gives the pose of this view inside some limits.</summary>
    /// <remarks>
    /// <para>Purpose: After the window changed shape, the wide view still shows the whole region, and still stops before the ends of the world.</para>
    /// <para>When to use: With the limits of the window's current shape.</para>
    /// <para>Expected outcome: A pose inside the limits, nearer when its rotation allows less than the view's distance (<see cref="CameraLimits.MaxDistanceAt"/>).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limits">The limits of the map and the window.</param>
    public CameraPose PoseIn(CameraLimits limits)
    {
        CameraPose turned = CameraPose.ForView(View, limits, TargetX, TargetZ).Rotated(Turn);
        return turned.WithDistance(turned.Distance, limits);
    }
}
