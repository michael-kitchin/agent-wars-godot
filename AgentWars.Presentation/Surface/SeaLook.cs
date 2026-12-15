using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The numbers of the sea's shallow band and sun glint.</summary>
/// <remarks>
/// <para>Purpose: Sea within a quarter of a hex of land is lighter, and the sea at the nearer views has a faint glint. Both are drawn by the terrain shader from these numbers, so the colors can be tested without the engine.</para>
/// <para>When to use: When the terrain is built, and each frame for the glint's strength.</para>
/// <para>Expected outcome: The constants below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeaLook
{
    /// <summary>The width of the shallow band in world units, a quarter of a hex.</summary>
    public const double ShallowWidth = 2.5;

    /// <summary>The share of the shallow tint that shows right at the coast.</summary>
    public const double ShallowStrength = 0.45;

    /// <summary>The tint that the shallow band mixes toward.</summary>
    public static readonly RgbColor ShallowTint = RgbColor.FromHex("3C7BA0");

    /// <summary>The share of the camera's largest distance up to which the glint is at full strength.</summary>
    public const double GlintFullUntil = 0.35;

    /// <summary>The share of the camera's largest distance at which the glint is gone.</summary>
    public const double GlintGoneAt = 0.5;

    /// <summary>Gives how much of the shallow tint a sea pixel takes.</summary>
    /// <remarks>
    /// <para>Purpose: The shader's rule, in one place: 0.45 times the square of how close the pixel is to land.</para>
    /// <para>When to use: By the tests and by the contrast set. The shader repeats the formula.</para>
    /// <para>Expected outcome: 0 at the band's width and beyond, 0.45 at the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distance from land in world units.</param>
    public static double ShallowMix(double distance)
    {
        double near = 1.0 - Math.Clamp(distance / ShallowWidth, 0.0, 1.0);
        return ShallowStrength * near * near;
    }

    /// <summary>Gives the sun glint's strength for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: The glint is full at the nearer views and fades out between 35 and 50 percent of the map's largest distance, in the style of <see cref="SeaRipples.Strength"/>.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A value from 0 to 1, 0 when the largest distance is not positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="maxDistance">The largest distance the camera can have.</param>
    public static double GlintStrength(double distance, double maxDistance)
    {
        if (!(maxDistance > 0.0))
        {
            return 0.0;
        }

        return Math.Clamp((GlintGoneAt - (distance / maxDistance)) / (GlintGoneAt - GlintFullUntil), 0.0, 1.0);
    }
}
