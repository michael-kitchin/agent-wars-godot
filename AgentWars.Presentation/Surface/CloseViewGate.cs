namespace AgentWars.Presentation.Surface;

/// <summary>Decides when the map switches to the close view.</summary>
/// <remarks>
/// <para>Purpose: The reference switches to its tactical cells when one strategic hex fills 80 percent of the view, and back when it falls to 70 percent. This camera cannot zoom in that far on a regional map, where a hex fills at most about 43 percent. So the thresholds are the reference's, or 90 and 79 percent of the largest fill the camera can reach, whichever is smaller.</para>
/// <para>When to use: Each frame, with the hex's fill of the view.</para>
/// <para>Expected outcome: A switch with hysteresis, so the marks do not flicker at the limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CloseViewGate
{
    /// <summary>The reference's show threshold.</summary>
    public const double ShowFraction = 0.8;

    /// <summary>The reference's hide threshold.</summary>
    public const double HideFraction = 0.7;

    /// <summary>The part of the reachable maximum at which the close view shows, when that is lower.</summary>
    public const double ReachableShow = 0.9;

    /// <summary>The part of the reachable maximum at which the close view hides, when that is lower.</summary>
    public const double ReachableHide = 0.79;

    /// <summary>The fill at which the view shows.</summary>
    private readonly double _show;

    /// <summary>The fill at which the view hides.</summary>
    private readonly double _hide;

    /// <summary>Whether the close view is on.</summary>
    private bool _on;

    /// <summary>Creates a gate for a map.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the two thresholds from the largest fill that the camera reaches.</para>
    /// <para>When to use: Once for each map.</para>
    /// <para>Expected outcome: A gate that is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxFill">The fill of the view by one hex at the camera's closest distance.</param>
    public CloseViewGate(double maxFill)
    {
        _show = Math.Min(ShowFraction, maxFill * ReachableShow);
        _hide = Math.Min(HideFraction, maxFill * ReachableHide);
    }

    /// <summary>Gives how much of the view one hex fills.</summary>
    /// <remarks>
    /// <para>Purpose: The hex's span against the height of the camera's footprint at that distance.</para>
    /// <para>When to use: Each frame, and once for the closest distance.</para>
    /// <para>Expected outcome: A number from 0 up. It exceeds 1 when the hex is larger than the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The hex's width across its flats, in world units.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="aspect">The window's width over its height.</param>
    public static double Fill(double span, double distance, double aspect)
    {
        System.Collections.Immutable.ImmutableArray<(double X, double Z)> unit = CameraFootprint.Unit(aspect);
        double depth = unit.Max(corner => corner.Z) - unit.Min(corner => corner.Z);
        return span / (depth * distance);
    }

    /// <summary>Gives whether the close view is on for a fill.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on at the show threshold and off at the hide threshold.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The state after this fill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill from <see cref="Fill"/>.</param>
    public bool Update(double fill)
    {
        if (_on)
        {
            _on = fill > _hide;
        }
        else
        {
            _on = fill >= _show;
        }

        return _on;
    }
}
