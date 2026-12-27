using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Where hints may stand.</summary>
/// <remarks>
/// <para>Purpose: The cells that have hints with their terrain, and the cells whose middle keeps free because a coin may stand there, and the cells whose forests draw deciduous trees.</para>
/// <para>When to use: Built by the loaders and given to <see cref="HintLayer.Build"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cells">The cells whose terrain has hints, with that terrain.</param>
/// <param name="KeepFree">The cells whose center keeps no hint, because a coin may stand there.</param>
/// <param name="Levels">The level of each cell.</param>
/// <param name="Deciduous">The cells whose trees are deciduous (<see cref="ForestTrees"/>).</param>
internal sealed record HintGround(ImmutableArray<(HexCell Cell, TerrainKind Terrain)> Cells, ImmutableArray<HexCell> KeepFree, IReadOnlyDictionary<HexCell, HintLevel> Levels, IReadOnlySet<HexCell> Deciduous);
