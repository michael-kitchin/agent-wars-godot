using AgentWars.Presentation.Map;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.Terrain;

/// <summary>The environment and sun of the map.</summary>
/// <remarks>
/// <para>Purpose: A background in the color of the lit unexplored sea that shows beyond the edges of the map, an ambient light and a low, warm sun with orthogonal shadows. The numbers come from <see cref="MapLight"/>, which keeps the light of flat ground as it was, so the palette's colors do not change.</para>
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
    /// <para>Expected outcome: The sun, which the caller moves its shadow distance with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The node that receives them.</param>
    public static DirectionalLight3D AddTo(Node parent)
    {
        parent.AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color,
                // The unexplored sea as it looks under this light, so that the sea goes on beyond the edge of the map.
                BackgroundColor = ToColor(MapLight.LitOnFlatGround(TerrainPalette.UnexploredSea)),
                AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = ToColor(LinearToSrgb(MapLight.Ambient)),
                AmbientLightEnergy = (float)MapLight.AmbientEnergy,
            },
        });
        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-(float)MapLight.SunElevationDegrees, (float)MapLight.SunAzimuthDegrees, 0f),
            LightColor = ToColor(LinearToSrgb(MapLight.SunColor)),
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = (float)MapLight.SunEnergy,
        };
        parent.AddChild(sun);
        return sun;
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
