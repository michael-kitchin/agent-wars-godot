using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>The lines of one kind inside one tile of the map.</summary>
/// <remarks>
/// <para>Purpose: The camera sees a small part of a map, so the lines are cut into tiles and only the tiles near the camera are drawn. A tile is one terrain column wide and about as deep.</para>
/// <para>When to use: Made by <see cref="LineTiles"/>, and turned into a mesh by <see cref="LineMesh"/>.</para>
/// <para>Expected outcome: Pieces that lie inside the tile's box, with no piece crossing its edge.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind of line.</param>
/// <param name="Column">The tile's column, 0 to 15, as <see cref="TerrainColumns"/> counts them.</param>
/// <param name="Row">The tile's row.</param>
/// <param name="Bounds">The tile's box in the map's home width.</param>
/// <param name="Pieces">The pieces of lines in the tile.</param>
public sealed record LineTile(GroundLineKind Kind, int Column, int Row, GroundRect Bounds, ImmutableArray<LinePiece> Pieces);
