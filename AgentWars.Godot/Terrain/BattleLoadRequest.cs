using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>What the loader of a played battle needs.</summary>
/// <remarks>
/// <para>Purpose: Holds the map, its open elevation pack, the battle as the host told it, the relief setting and what the details read, so that <see cref="BattleLoader.Load(BattleLoadRequest, EngineGate, CancellationToken)"/> stays within the limit on arguments.</para>
/// <para>When to use: Made when a battle opens.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="Pack">The map's open elevation pack.</param>
/// <param name="View">The battle as the host told it, which holds the frozen terrain of every cell.</param>
/// <param name="Relief">The relief setting.</param>
/// <param name="PackFolder">The folder of the map packs, for the place names.</param>
/// <param name="Lines">The lines of the whole map, read once for the match, or null to read none.</param>
internal sealed record BattleLoadRequest(GameMap Map, ElevationPack Pack, BattleView View, ReliefExaggeration Relief, string PackFolder, Task<GroundLineData>? Lines);
