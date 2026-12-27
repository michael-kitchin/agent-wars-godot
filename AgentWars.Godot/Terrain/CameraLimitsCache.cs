using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Keeps the camera limits of a map and an aspect.</summary>
/// <remarks>
/// <para>Purpose: What shows by zoom needs the widest distance every frame, and the limits change only with the map or the window's shape.</para>
/// <para>When to use: One for each thing that follows the camera.</para>
/// <para>Expected outcome: The limits, made again only on a change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CameraLimitsCache
{
    private CameraLimits? _limits;

    /// <summary>Gives the limits for a map and an aspect.</summary>
    /// <param name="frame">The map's frame.</param>
    /// <param name="aspect">The view's width over its height.</param>
    public CameraLimits Of(SurfaceFrame frame, double aspect)
    {
        if (_limits is null || _limits.WorldWidth != frame.WorldWidth || _limits.WorldDepth != frame.WorldDepth || _limits.Wraps != frame.Wraps || _limits.Aspect != aspect)
        {
            _limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, aspect);
        }

        return _limits;
    }
}
