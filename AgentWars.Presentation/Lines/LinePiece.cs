using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>A piece of one line inside one tile.</summary>
/// <remarks>
/// <para>Purpose: A tile holds the parts of lines that lie in it. A piece keeps how far along its line it starts, so that a dash goes on across the edge of a tile without a jump.</para>
/// <para>When to use: Read from a <see cref="LineTile"/>.</para>
/// <para>Expected outcome: Two or more points, all inside the tile, in the map's home width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StartDistance">The distance along the whole line, in world units, at the piece's first point.</param>
/// <param name="Points">The points in order.</param>
public sealed record LinePiece(double StartDistance, ImmutableArray<WorldPoint> Points);
