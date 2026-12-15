using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>A tile that is near the camera, with the copy of the world it is seen in.</summary>
/// <remarks>
/// <para>Purpose: On a map that wraps the same tile is seen again a world's width to the side, so a tile comes with how many widths it must be moved.</para>
/// <para>When to use: Returned by <see cref="LineTiles.Near"/>.</para>
/// <para>Expected outcome: A tile and a whole number of widths.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tile">The tile.</param>
/// <param name="WidthsFromHome">The number of world widths to add to the tile's X, or 0 on a map that does not wrap.</param>
public sealed record NearTile(LineTile Tile, int WidthsFromHome);
