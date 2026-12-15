namespace AgentWars.Presentation.Map;

/// <summary>The sun and the ambient light of the map.</summary>
/// <remarks>
/// <para>Purpose: A lower, warmer sun shows the relief better, but the palette's colors must not look different on flat ground. So the ambient light is computed from the new sun, so that flat ground gets exactly the light that the earlier sun (48 degrees high, energy 1.1, white) and ambient light (energy 0.55) gave it. All values are linear, per channel, as the engine lights.</para>
/// <para>When to use: By the client's lighting, and by tests of what a color looks like on the screen.</para>
/// <para>Expected outcome: The numbers of the sun and the ambient light, and the light of flat ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapLight
{
    /// <summary>How far the sun is turned down from horizontal, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The sun's pitch is the negative of this, which is a sun 36 degrees above the horizon.</para>
    /// <para>When to use: By the lighting.</para>
    /// <para>Expected outcome: 36.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SunElevationDegrees = 36.0;

    /// <summary>The sun's turn around the vertical axis, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the earlier direction of the shadows.</para>
    /// <para>When to use: By the lighting.</para>
    /// <para>Expected outcome: 35.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SunAzimuthDegrees = 35.0;

    /// <summary>The sun's energy.</summary>
    /// <remarks>
    /// <para>Purpose: Stronger than before, because it stands lower.</para>
    /// <para>When to use: By the lighting.</para>
    /// <para>Expected outcome: 1.45.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SunEnergy = 1.45;

    /// <summary>The energy of the ambient light.</summary>
    /// <remarks>
    /// <para>Purpose: The ambient color already holds the strength, so its energy is 1.</para>
    /// <para>When to use: By the lighting.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double AmbientEnergy = 1.0;

    /// <summary>The blur of the sun's shadows.</summary>
    /// <remarks>
    /// <para>Purpose: Softens the edge of a shadow a little, as the user chose better shadows.</para>
    /// <para>When to use: By the lighting, as the light's shadow blur.</para>
    /// <para>Expected outcome: 1.5, which is positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double ShadowBlur = 1.5;

    /// <summary>The share of the camera's distance that the sun's shadows reach.</summary>
    /// <remarks>
    /// <para>Purpose: Shadows are drawn as far as the ground in view and no farther.</para>
    /// <para>When to use: By the look bands, each frame.</para>
    /// <para>Expected outcome: 1.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double ShadowReach = 1.5;

    /// <summary>The sun's color in linear light, a little warm.</summary>
    /// <remarks>
    /// <para>Purpose: A slightly warmer sun, as the user decided.</para>
    /// <para>When to use: By the lighting, which converts it to sRGB for the engine.</para>
    /// <para>Expected outcome: (1.0, 0.96, 0.89).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (double R, double G, double B) SunColor => (1.0, 0.96, 0.89);

    /// <summary>The earlier sun's height above the horizon, in degrees.</summary>
    private const double EarlierElevationDegrees = 48.0;

    /// <summary>The earlier sun's energy.</summary>
    private const double EarlierSunEnergy = 1.1;

    /// <summary>The earlier ambient light's energy.</summary>
    private const double EarlierAmbientEnergy = 0.55;

    /// <summary>The earlier ambient light's color in sRGB, from 0 to 1.</summary>
    private static readonly (double R, double G, double B) EarlierAmbientSrgb = (0.72, 0.76, 0.85);

    /// <summary>The ambient light in linear light.</summary>
    /// <remarks>
    /// <para>Purpose: <c>earlier ambient x 0.55 + sin(48) x 1.1 - sin(36) x 1.45 x sun color</c>, for each channel, so that flat ground keeps its light. It comes out near (0.23, 0.30, 0.44).</para>
    /// <para>When to use: By the lighting, which converts it to sRGB for the engine.</para>
    /// <para>Expected outcome: Three linear channels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (double R, double G, double B) Ambient
    {
        get
        {
            (double r, double g, double b) = EarlierFlatGround;
            (double sr, double sg, double sb) = SunColor;
            double sun = Math.Sin(SunElevationDegrees * Math.PI / 180.0) * SunEnergy;
            return (r - (sun * sr), g - (sun * sg), b - (sun * sb));
        }
    }

    /// <summary>Gives the light that flat ground gets.</summary>
    /// <remarks>
    /// <para>Purpose: The ambient light plus the sun's share on a surface facing up, per channel. A color on flat ground is its linear value times this.</para>
    /// <para>When to use: To work out what a palette color looks like on the screen.</para>
    /// <para>Expected outcome: Three linear factors, above 1 in the blue channel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (double R, double G, double B) OnFlatGround()
    {
        (double ar, double ag, double ab) = Ambient;
        (double sr, double sg, double sb) = SunColor;
        double sun = Math.Sin(SunElevationDegrees * Math.PI / 180.0) * SunEnergy;
        return ((ar * AmbientEnergy) + (sun * sr), (ag * AmbientEnergy) + (sun * sg), (ab * AmbientEnergy) + (sun * sb));
    }

    /// <summary>Gives the light that flat ground got from the earlier sun and ambient light.</summary>
    /// <remarks>
    /// <para>Purpose: The value that the new light must reproduce on flat ground.</para>
    /// <para>When to use: By <see cref="Ambient"/> and by tests.</para>
    /// <para>Expected outcome: Three linear factors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (double R, double G, double B) EarlierFlatGround
    {
        get
        {
            double sun = Math.Sin(EarlierElevationDegrees * Math.PI / 180.0) * EarlierSunEnergy;
            return (
                (ColorSpace.SrgbToLinear(EarlierAmbientSrgb.R) * EarlierAmbientEnergy) + sun,
                (ColorSpace.SrgbToLinear(EarlierAmbientSrgb.G) * EarlierAmbientEnergy) + sun,
                (ColorSpace.SrgbToLinear(EarlierAmbientSrgb.B) * EarlierAmbientEnergy) + sun);
        }
    }

    /// <summary>Gives the sRGB color that a palette color has on flat lit ground.</summary>
    /// <remarks>
    /// <para>Purpose: The background beyond the map's edges is the lit unexplored sea, so the sea goes on past the edge. It is computed from the palette and the light, so that a change of either cannot leave a stale copy.</para>
    /// <para>When to use: By the lighting for the background, and by tests that compare colors on the screen.</para>
    /// <para>Expected outcome: Three sRGB channels from 0 to 1, with the lit value clamped to 1 as the engine's tone mapping does for a linear value above it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The palette color.</param>
    public static (double R, double G, double B) LitOnFlatGround(RgbColor color)
    {
        (double lr, double lg, double lb) = OnFlatGround();
        return (
            ColorSpace.LinearToSrgb(Math.Min(1.0, ColorSpace.SrgbToLinear(color.R / 255.0) * lr)),
            ColorSpace.LinearToSrgb(Math.Min(1.0, ColorSpace.SrgbToLinear(color.G / 255.0) * lg)),
            ColorSpace.LinearToSrgb(Math.Min(1.0, ColorSpace.SrgbToLinear(color.B / 255.0) * lb)));
    }
}
