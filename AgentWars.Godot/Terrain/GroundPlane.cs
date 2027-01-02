using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The plane at height 0 that the camera's moves are measured on.</summary>
/// <remarks>
/// <para>Purpose: A drag and a zoom toward the pointer hold a point of the ground, and the relief above it does not matter to them.</para>
/// <para>When to use: By <see cref="CameraRig"/>. Picking a hex follows the relief and uses <see cref="CameraRig.RayAt"/>.</para>
/// <para>Expected outcome: Points of the plane.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class GroundPlane
{
    /// <summary>Finds the point of the plane under a viewport position.</summary>
    /// <remarks>
    /// <para>Purpose: The ground point for panning and zooming.</para>
    /// <para>When to use: By the drag handlers and the wheel.</para>
    /// <para>Expected outcome: The point, or null when the ray misses the plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="camera">The camera to look through.</param>
    /// <param name="screen">The viewport position.</param>
    public static Vector3? Under(Camera3D camera, Vector2 screen) => new Plane(Vector3.Up, 0f).IntersectsRay(camera.ProjectRayOrigin(screen), camera.ProjectRayNormal(screen));
}
