using AgentWars.Core.Maps;

namespace AgentWars.Godot.Terrain;

/// <summary>What <see cref="MapDetails"/> reads to draw a map's lines and names.</summary>
/// <remarks>
/// <para>Purpose: The play and replay code that shows a map knows neither the pack folder nor the loaded map, and should not. The loader puts both here, so that the layer of details can read its packs on a worker.</para>
/// <para>When to use: Set in <see cref="SceneContent.Details"/> by <see cref="MapLoader"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PackFolder">The folder of the map packs.</param>
/// <param name="Map">The loaded map.</param>
internal sealed record MapDetailSource(string PackFolder, GameMap Map);
