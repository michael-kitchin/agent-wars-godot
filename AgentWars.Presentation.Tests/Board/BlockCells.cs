using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Finds the cell of each block of a hex.</summary>
/// <remarks>
/// <para>Purpose: A lost city has more heaps than it had blocks, so a block's cell cannot be read from the list of heaps by its number.</para>
/// <para>When to use: By tests that check blocks against their cells.</para>
/// <para>Expected outcome: One cell for each block, in the order of <see cref="UrbanSpots.Standing"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BlockCells
{
    /// <summary>Gives the cell under each block that stands in a hex with no losses.</summary>
    /// <param name="spots">The prepared places.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="hex">The strategic hex.</param>
    public static ImmutableArray<HexCell> Of(UrbanSpots spots, MapSurface surface, HexCell hex)
    {
        // A street square belongs to the cell under its middle, where its block stands.
        ImmutableArray<HexCell> lost = spots.FallenCells(hex, int.MaxValue);
        return [.. spots.Standing(hex, 0).Select(spot => HexGrid.CellAt(surface.Frame.LatLngAtWorld(spot.Point.X, spot.Point.Z), lost[0].Resolution))];
    }
}
