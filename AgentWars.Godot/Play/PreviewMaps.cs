using AgentWars.Godot.Terrain;

namespace AgentWars.Godot.Play;

/// <summary>Makes a loaded map ready for a second scene.</summary>
/// <remarks>
/// <para>Purpose: A scene frees the images of its terrain once the textures are uploaded, so a map that the preview already drew needs new images before a match draws it. The map data, the elevation pack and the surface are kept.</para>
/// <para>When to use: By the start, on a worker, for a map taken from the preview.</para>
/// <para>Expected outcome: The same map with fresh images.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PreviewMaps
{
    /// <summary>Makes the images again.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the elevation pack and the surface, and redoes only what is spent.</para>
    /// <para>When to use: When <see cref="PreviewTake.NeedsImages"/> is true.</para>
    /// <para>Expected outcome: A map with the same content and new images, or null when the engine closed or the start was cancelled. The pack is disposed then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loaded">The map that the preview drew.</param>
    /// <param name="gate">The engine gate.</param>
    /// <param name="token">The start's cancellation.</param>
    /// <returns>The map, or null.</returns>
    public static LoadedMap? Remake(LoadedMap loaded, EngineGate gate, CancellationToken token)
    {
        TerrainImages? images = TerrainImages.Create(loaded.Content.Ground.Surface, gate, token);
        if (images is null)
        {
            loaded.Pack.Dispose();
            return null;
        }

        return loaded with { Content = loaded.Content with { Images = images } };
    }
}
