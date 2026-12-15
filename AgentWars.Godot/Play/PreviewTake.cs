using AgentWars.Godot.Terrain;

namespace AgentWars.Godot.Play;

/// <summary>A map that the preview hands to a start.</summary>
/// <remarks>
/// <para>Purpose: Start reuses the preview's map instead of loading it again. The elevation pack has exactly one owner: the preview until it hands the map over, and the start after that.</para>
/// <para>When to use: Made by <see cref="LobbyPreview.Take"/>, read by <see cref="MatchStarter"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Load">The finished or still running load of the map.</param>
/// <param name="NeedsImages">Whether the terrain's images must be made again, because the preview's scene already used and released them.</param>
internal sealed record PreviewTake(Task<LoadedMap?> Load, bool NeedsImages);
