using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Board;

/// <summary>Finds the hex edges where opposing units stand face to face.</summary>
/// <remarks>
/// <para>Purpose: A front line marks where a fight can start. It reads only the piles of a board, which hold the units that the view shows now, so it tells a viewer nothing that the pieces do not.</para>
/// <para>When to use: Each time a map or a battle shows a new board.</para>
/// <para>Expected outcome: The shared edge of every two neighboring hexes in which a unit of one and a unit of the other have different owners. Neutral is an owner of its own. Agreements between sides are ignored, because a seat does not always know them, and a front line that vanished would give one away.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FrontLines
{
    /// <summary>Finds the edges of a board.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed order lets a layer tell with one comparison whether the lines changed.</para>
    /// <para>When to use: With the board of a world map or of a battle.</para>
    /// <para>Expected outcome: Each edge once, taken from the lower of its two hexes, ordered by that hex and then by the other. A ghost of a last-seen unit makes none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> without a board.</para>
    /// </remarks>
    /// <param name="board">The board to read.</param>
    /// <returns>The edges.</returns>
    public static ImmutableArray<HexEdge> Of(IUnitBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        ImmutableArray<HexEdge>.Builder edges = ImmutableArray.CreateBuilder<HexEdge>();
        foreach (UnitPile pile in board.Piles.OrderBy(pile => pile.Cell))
        {
            IEnumerable<(HexEdge Edge, HexCell Other)> neighbors = HexGrid.EdgesFrom(pile.Cell)
                .Select(edge => (Edge: edge, Other: HexGrid.EdgeCells(edge).Destination))
                .Where(pair => pile.Cell < pair.Other)
                .OrderBy(pair => pair.Other);
            foreach ((HexEdge edge, HexCell other) in neighbors)
            {
                if (board.PileAt(other) is { } facing && Oppose(pile, facing))
                {
                    edges.Add(edge);
                }
            }
        }

        return edges.ToImmutable();
    }

    /// <summary>Whether any unit of one pile has another owner than any unit of the other.</summary>
    /// <param name="first">One pile.</param>
    /// <param name="second">The other pile.</param>
    private static bool Oppose(UnitPile first, UnitPile second) =>
        first.Units.Any(unit => second.Units.Any(other => other.Owner != unit.Owner));
}
