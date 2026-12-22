namespace AgentWars.Presentation.Map;

/// <summary>The faint haze toward the far edge of the map's view.</summary>
/// <remarks>
/// <para>Purpose: At the camera's fixed tilt no sky shows, so the haze grows from the middle of the view to its top, where the ground is about 1.5 times as far from the camera as the ground in the middle. The amount at a pixel is the strength times a smoothstep of the ratio of its distance from the camera to the camera's pose distance, between 1.0 and 1.6. A wider view is hazier. The ground, the sea, the lines and the hints take it, and coins, names, marks and the seat colors on borders do not. The map's own shaders draw it, because the engine's fog would also tint those.</para>
/// <para>When to use: Each frame by the client's look bands, and by the tests. The shaders repeat the formulas.</para>
/// <para>Expected outcome: The numbers below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapHaze
{
    /// <summary>The haze's color on the screen.</summary>
    public static RgbColor Color => MapPaletteChoice.Process.Palette.HazeColor;

    /// <summary>The strength at the nearest view.</summary>
    public static double NearStrength => MapPaletteChoice.Process.Palette.HazeNear;

    /// <summary>The strength at the widest view.</summary>
    public static double FarStrength => MapPaletteChoice.Process.Palette.HazeFar;

    /// <summary>The ratio of a pixel's distance to the pose distance below which there is no haze.</summary>
    public const double StartRatio = 1.0;

    /// <summary>The ratio from which the haze has its whole strength.</summary>
    public const double FullRatio = 1.6;

    /// <summary>Gives the haze's strength for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: A straight line from 0.05 at no distance to 0.16 at the largest distance.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A value between 0.05 and 0.16. A largest distance that is not positive gives the near strength.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="maxDistance">The largest distance the camera can have.</param>
    public static double Strength(double distance, double maxDistance)
    {
        double share = maxDistance > 0.0 ? Math.Clamp(distance / maxDistance, 0.0, 1.0) : 0.0;
        return NearStrength + ((FarStrength - NearStrength) * share);
    }

    /// <summary>Gives the share of the haze at a pixel.</summary>
    /// <remarks>
    /// <para>Purpose: The strength times a smoothstep of the ratio between 1.0 and 1.6.</para>
    /// <para>When to use: By the tests. The shaders repeat the formula.</para>
    /// <para>Expected outcome: 0 at a ratio of 1 or less, the strength at 1.6 or more, and a rise between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ratio">The pixel's distance from the camera divided by the camera's pose distance.</param>
    /// <param name="strength">The strength from <see cref="Strength"/>.</param>
    public static double Amount(double ratio, double strength)
    {
        double t = Math.Clamp((ratio - StartRatio) / (FullRatio - StartRatio), 0.0, 1.0);
        return strength * t * t * (3.0 - (2.0 * t));
    }
}
