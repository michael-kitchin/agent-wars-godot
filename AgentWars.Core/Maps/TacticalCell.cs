using AgentWars.Core.Terrain;

namespace AgentWars.Core.Maps;

/// <summary>One tactical cell.</summary>
/// <remarks>
/// <para>Purpose: Holds the cell's own terrain and whether it is urban or has a major airport or seaport.</para>
/// <para>When to use: In a loaded map.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Terrain">The terrain kind of the cell itself.</param>
/// <param name="IsUrban">Whether an urban overlay of a counted scalerank covers the cell.</param>
/// <param name="IsAirport">Whether the cell has a major airport.</param>
/// <param name="IsSeaport">Whether the cell has a major seaport.</param>
public readonly record struct TacticalCell(TerrainKind Terrain, bool IsUrban, bool IsAirport, bool IsSeaport);
