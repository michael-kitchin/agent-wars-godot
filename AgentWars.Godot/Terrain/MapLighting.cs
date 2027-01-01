using AgentWars.Presentation.Map;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.Terrain;

/// <summary>The environment and sun of the map.</summary>
/// <remarks>
/// <para>Purpose: A background in the color of the lit unexplored sea that shows beyond the edges of the map, an ambient light and a low, warm sun. Its shadows are orthogonal with a blur, and the occlusion's settings are set here and switched by <see cref="LookBands"/>. The switches of <see cref="LookSwitches"/> leave the blur and the occlusion out. The numbers come from <see cref="MapLight"/>, which keeps the light of flat ground as it was, so the palette's colors do not change.</para>
/// <para>When to use: Call <see cref="AddTo"/> once when the map view starts.</para>
/// <para>Expected outcome: A world environment and a sun under the node.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MapLighting
{
    /// <summary>Adds the environment and the sun to a node.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the light of every scene in one place.</para>
    /// <para>When to use: Once, in <c>_Ready</c> of the map view.</para>
    /// <para>Expected outcome: The sun and the environment. Where the renderer is not Forward+, the occlusion is left off and one line says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The node that receives them.</param>
    public static MapLights AddTo(Node parent)
    {
        bool occlusion = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        if (LookSwitches.IsOn(LookEffect.Ssao) && !occlusion)
        {
            GD.Print("Ambient occlusion is off: it needs the Forward+ renderer.");
        }

        var environment = new Environment
        {
            BackgroundMode = Environment.BGMode.Color,
            // The unexplored sea as it looks under this light, so that the sea goes on beyond the edge of the map.
            BackgroundColor = ToColor(MapLight.LitOnFlatGround(TerrainPalette.UnexploredSea)),
            AmbientLightSource = Environment.AmbientSource.Color,
            AmbientLightColor = ToColor(LinearToSrgb(MapLight.Ambient)),
            AmbientLightEnergy = (float)MapLight.AmbientEnergy,
            SsaoRadius = (float)MapLookBands.AmbientOcclusionRadius,
            SsaoIntensity = (float)MapLookBands.AmbientOcclusionIntensity,
            SsaoPower = (float)MapLookBands.AmbientOcclusionPower,
            SsaoDetail = (float)MapLookBands.AmbientOcclusionDetail,
            SsaoHorizon = (float)MapLookBands.AmbientOcclusionHorizon,
            SsaoSharpness = (float)MapLookBands.AmbientOcclusionSharpness,
            SsaoLightAffect = 0f,
            SsaoAOChannelAffect = 0f,
        };
        parent.AddChild(new WorldEnvironment { Environment = environment });
        GC.KeepAlive(environment);
        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-(float)MapLight.SunElevationDegrees, (float)MapLight.SunAzimuthDegrees, 0f),
            LightColor = ToColor(LinearToSrgb(MapLight.SunColor)),
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = (float)MapLight.SunEnergy,
        };
        var lights = new MapLights(sun, environment, occlusion);
        ApplyShadows(lights);
        parent.AddChild(sun);
        return lights;
    }

    /// <summary>Softens the shadows' edges when the Shadows row is on.</summary>
    /// <remarks>
    /// <para>Purpose: The row switches only the blur, and the engine's own blur is the default of a light.</para>
    /// <para>When to use: When the lights are made and when the row changes.</para>
    /// <para>Expected outcome: The sun's shadow blur is the map's, or the engine's default of 1 with the row off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lights">The lights of the view.</param>
    public static void ApplyShadows(MapLights lights) => lights.Sun.ShadowBlur = LookSwitches.IsOn(LookEffect.Shadows) ? (float)MapLight.ShadowBlur : 1f;

    /// <summary>Gives the background the unexplored sea of the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: The background goes on past the map's edge as sea, so it follows the palette.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The environment's background color is the lit unexplored sea.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lights">The lights of the view.</param>
    public static void Recolor(MapLights lights) => lights.Environment.BackgroundColor = ToColor(MapLight.LitOnFlatGround(TerrainPalette.UnexploredSea));

    /// <summary>Gives the sun, the ambient light and the background a tint.</summary>
    /// <remarks>
    /// <para>Purpose: All three take it, or a seam would show at the edge of the map, where the background goes on from the sea.</para>
    /// <para>When to use: When the season's tint changes, and after the lights were set anew.</para>
    /// <para>Expected outcome: A tint of 1, 1, 1 gives the lights as <see cref="AddTo"/> and <see cref="Recolor"/> set them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lights">The lights.</param>
    /// <param name="tint">The tint in linear light.</param>
    public static void Tint(MapLights lights, (double R, double G, double B) tint)
    {
        (var sun, double sunEnergy) = SeasonLight.Lit(MapLight.SunColor, tint);
        lights.Sun.LightColor = ToColor(LinearToSrgb(sun));
        lights.Sun.LightEnergy = (float)(MapLight.SunEnergy * sunEnergy);
        (var ambient, double ambientEnergy) = SeasonLight.Lit(MapLight.Ambient, tint);
        lights.Environment.AmbientLightColor = ToColor(LinearToSrgb(ambient));
        lights.Environment.AmbientLightEnergy = (float)(MapLight.AmbientEnergy * ambientEnergy);
        (double r, double g, double b) = MapLight.LitOnFlatGround(TerrainPalette.UnexploredSea);
        (var sea, double seaEnergy) = SeasonLight.Lit((ColorSpace.SrgbToLinear(r), ColorSpace.SrgbToLinear(g), ColorSpace.SrgbToLinear(b)), tint);
        lights.Environment.BackgroundColor = ToColor(LinearToSrgb(sea));
        lights.Environment.BackgroundEnergyMultiplier = (float)seaEnergy;
    }

    /// <summary>Converts linear channels to sRGB channels.</summary>
    /// <remarks>
    /// <para>Purpose: The engine takes a light's color as sRGB, and <see cref="MapLight"/> holds linear values.</para>
    /// <para>When to use: For the light colors of <see cref="AddTo"/>.</para>
    /// <para>Expected outcome: The same color in sRGB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="linear">The linear channels.</param>
    private static (double R, double G, double B) LinearToSrgb((double R, double G, double B) linear) =>
        (ColorSpace.LinearToSrgb(linear.R), ColorSpace.LinearToSrgb(linear.G), ColorSpace.LinearToSrgb(linear.B));

    /// <summary>Makes an engine color from sRGB channels.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the presentation project's numbers to the engine's color type.</para>
    /// <para>When to use: For each color of <see cref="AddTo"/>.</para>
    /// <para>Expected outcome: An opaque color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="srgb">The sRGB channels from 0 to 1.</param>
    private static Color ToColor((double R, double G, double B) srgb) => new((float)srgb.R, (float)srgb.G, (float)srgb.B);
}
