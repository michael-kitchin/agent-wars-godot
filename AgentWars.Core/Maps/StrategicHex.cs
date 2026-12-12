using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Maps;

/// <summary>One strategic hex of a map.</summary>
/// <remarks>
/// <para>Purpose: Holds the stored terrain, the role, the land mass data and the infrastructure at the start of a match. The infrastructure never changes here, because the home loss rule needs the original numbers, and what bombing leaves is match state.</para>
/// <para>When to use: In a loaded map.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic cell.</param>
/// <param name="Terrain">The stored terrain kind.</param>
/// <param name="Role">The role in a regional map, or <see cref="HexRole.None"/> on the global map.</param>
/// <param name="LandMass">The land mass data.</param>
/// <param name="Infrastructure">The urban cells, airports and seaports at the start.</param>
public sealed record StrategicHex(HexCell Cell, TerrainKind Terrain, HexRole Role, LandMass LandMass, HexInfrastructure Infrastructure);
