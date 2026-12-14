using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.Terrain;

/// <summary>The environment and sun of the map.</summary>
/// <remarks>
/// <para>Purpose: A background in the color of the lit unexplored sea that shows beyond the edges of the map, a soft ambient light and a sun with orthogonal shadows. The user accepted the look.</para>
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
                BackgroundColor = new Color(0.145f, 0.298f, 0.478f),
                AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.72f, 0.76f, 0.85f),
                AmbientLightEnergy = 0.55f,
            },
        });
        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48f, 35f, 0f),
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = 1.1f,
        };
        parent.AddChild(sun);
        return sun;
    }
}
