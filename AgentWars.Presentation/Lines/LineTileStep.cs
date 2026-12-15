using System.Collections.Immutable;

namespace AgentWars.Presentation.Lines;

/// <summary>What the line layer must do after one look of <see cref="LineTileScheduler"/>.</summary>
/// <remarks>
/// <para>Purpose: Names the tiles to start building, the tiles to drop, and whether a tile that the view shows is still missing.</para>
/// <para>When to use: Returned by <see cref="LineTileScheduler.Plan"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Build">The tiles to start building, nearest to the camera first. Each is now counted as pending.</param>
/// <param name="Drop">The built tiles to free, farthest first. Each is no longer counted as built.</param>
/// <param name="Missing">Whether a tile that the zoom shows and the camera sees is not built yet.</param>
public sealed record LineTileStep(ImmutableArray<LineTile> Build, ImmutableArray<LineTile> Drop, bool Missing);
