using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>What was prepared for the urban cells of one hex.</summary>
/// <remarks>
/// <para>Purpose: The blocks and heaps of a hex, its street grid and the squares where a block may stand, which the merging of distant blocks reads again.</para>
/// <para>When to use: Made by <see cref="UrbanSpots.Prepare"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The strategic hex.</param>
/// <param name="Coin">The hex's middle, where its piece hovers.</param>
/// <param name="Lattice">The hex's street grid, or null when it has no city on land.</param>
/// <param name="ClearSquares">The middles of the squares where a block may stand, filled or not.</param>
/// <param name="Cells">The urban cells in cell order, which is the order that cities are lost.</param>
internal sealed record PreparedHex(HexCell Hex, WorldPoint Coin, StreetLattice? Lattice, ImmutableArray<WorldPoint> ClearSquares, ImmutableArray<UrbanCell> Cells);

/// <summary>One urban cell of a hex.</summary>
/// <param name="Cell">The cell.</param>
/// <param name="Level">The cell's level, from the map's start data.</param>
/// <param name="Spots">The cell's blocks and its places for rubble.</param>
internal readonly record struct UrbanCell(HexCell Cell, HintLevel Level, CellSpots Spots);

/// <summary>What stands in a cell, and what more lies there once it is lost.</summary>
/// <param name="Blocks">The cell's blocks, each of which leaves a heap. Empty when the cell takes none.</param>
/// <param name="Ruins">The places that take a heap and never a block.</param>
internal sealed record CellSpots(ImmutableArray<HintSpot> Blocks, ImmutableArray<HintSpot> Ruins)
{
    /// <summary>A cell that shows neither blocks nor heaps.</summary>
    public static CellSpots None { get; } = new([], []);

    /// <summary>Whether the one place for a heap is the cell's own middle, which no square of the grid covers, because the cell has no clear square.</summary>
    public bool RuinAtMiddle { get; init; }

    /// <summary>Every place where a heap lies once the cell is lost, the blocks' first.</summary>
    public IEnumerable<HintSpot> All => Blocks.Concat(Ruins);
}
