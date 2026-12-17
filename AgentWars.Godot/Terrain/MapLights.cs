using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.Terrain;

/// <summary>The sun and the environment that <see cref="MapLighting.AddTo"/> made.</summary>
/// <remarks>
/// <para>Purpose: The look bands change the sun's shadow reach and switch the occlusion on the environment as the camera moves.</para>
/// <para>When to use: Keep the one that <see cref="MapLighting.AddTo"/> returns, and pass it to <see cref="LookBands"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sun">The sun.</param>
/// <param name="Environment">The environment, which holds the occlusion's settings.</param>
/// <param name="OcclusionAvailable">Whether ambient occlusion can be drawn: the renderer is Forward+ and the effect is not switched off.</param>
internal sealed record MapLights(DirectionalLight3D Sun, Environment Environment, bool OcclusionAvailable);
