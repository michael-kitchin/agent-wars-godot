using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>The camera distances at which the map's lighting effects are on, and their numbers.</summary>
/// <remarks>
/// <para>Purpose: Each effect is measured and, where a view goes over the frame budget, limited to the views where it passes. The band of each effect and its settings are decided here, with no Godot type, so they can be tested. This holds screen-space ambient occlusion and the ground's materials.</para>
/// <para>When to use: By the client's look bands each frame, and by the lighting once.</para>
/// <para>Expected outcome: The numbers and the answers below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapLookBands
{
    /// <summary>The share of the map's largest camera distance up to which ambient occlusion is on.</summary>
    /// <remarks>
    /// <para>Purpose: A radius of 1.2 units is under a pixel at the wide views, so the band shrinks to where the frame time allows. 1 would mean every view.</para>
    /// <para>When to use: By <see cref="AmbientOcclusionOn"/>.</para>
    /// <para>Expected outcome: 0.25, which keeps the occlusion at the close and closest views, where it fits the frame budget.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double AmbientOcclusionUntil = 0.25;

    /// <summary>The radius of the occlusion in world units.</summary>
    public const double AmbientOcclusionRadius = 1.2;

    /// <summary>The intensity of the occlusion.</summary>
    public const double AmbientOcclusionIntensity = 1.2;

    /// <summary>The power of the occlusion.</summary>
    public const double AmbientOcclusionPower = 1.5;

    /// <summary>The detail of the occlusion.</summary>
    public const double AmbientOcclusionDetail = 0.5;

    /// <summary>The horizon of the occlusion.</summary>
    public const double AmbientOcclusionHorizon = 0.06;

    /// <summary>The sharpness of the occlusion.</summary>
    public const double AmbientOcclusionSharpness = 0.98;

    /// <summary>The share of the map's largest camera distance up to which the ground's materials are drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The materials' patterns are a few feature sizes of 1 to 6 units, so at the widest views the texture's mipmaps average each pattern to its mean anyway. Leaving the pattern out there costs nothing in looks and saves its noise reads on every pixel of a view that has no frame time to spare.</para>
    /// <para>When to use: By <see cref="MaterialsOn"/>.</para>
    /// <para>Expected outcome: 0.6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaterialsUntil = 0.6;

    /// <summary>Tells whether the ground's materials are drawn at a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: On up to <see cref="MaterialsUntil"/> times the map's largest distance.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True at or nearer than the edge of the band, false beyond it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    public static bool MaterialsOn(double distance, double maxDistance) =>
        distance <= (maxDistance * MaterialsUntil) + 1e-9;

    /// <summary>Tells whether ambient occlusion is on at a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: It is on up to <see cref="AmbientOcclusionUntil"/> times the map's largest distance.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True at or nearer than the edge of the band, false beyond it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    public static bool AmbientOcclusionOn(double distance, double maxDistance) =>
        distance <= (maxDistance * AmbientOcclusionUntil) + 1e-9;

    /// <summary>Gives the distance from the camera at which the occlusion has faded out.</summary>
    /// <remarks>
    /// <para>Purpose: The engine fades the occlusion between two distances from the camera, 50 and 300 units by default, which would hide it at almost every view. This lies beyond the farthest ground in view at the edge of the band, so the occlusion never fades inside the picture.</para>
    /// <para>When to use: When the map's limits or the window's shape change.</para>
    /// <para>Expected outcome: At least the farthest ground of every view in the band, and more than <see cref="AmbientOcclusionFadeStart"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public static double AmbientOcclusionFadeEnd(double maxDistance, double aspect) =>
        AmbientOcclusionFadeStart(maxDistance, aspect) * 1.25;

    /// <summary>Gives the distance from the camera at which the occlusion starts to fade.</summary>
    /// <remarks>
    /// <para>Purpose: The farthest ground in view at the edge of the band, so nothing in the band fades.</para>
    /// <para>When to use: With <see cref="AmbientOcclusionFadeEnd"/>.</para>
    /// <para>Expected outcome: A distance beyond the farthest corner of the widest view in the band.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public static double AmbientOcclusionFadeStart(double maxDistance, double aspect) =>
        CameraFootprint.FarthestDistance(maxDistance * AmbientOcclusionUntil, aspect) * 1.05;
}
