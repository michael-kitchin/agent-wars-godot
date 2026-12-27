using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Chooses which pieces show the hover outline.</summary>
/// <remarks>
/// <para>Purpose: The player's own piece under the pointer gets a thin outline. Pool nodes are reused between views, so the choice is made again from the hovered hex after every view.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>.</para>
/// <para>Expected outcome: At most one hex's pieces show an outline, and only when <see cref="HoverOutline.Shows(MapBoard, UnitPile?, AgentWars.Core.Seats.SeatId?)"/> allows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HoverOutlines
{
    /// <summary>The hex whose piece is under the pointer, or null.</summary>
    private HexCell? _cell;

    /// <summary>Remembers the hovered hex.</summary>
    /// <remarks>
    /// <para>Purpose: Kept for the next <see cref="Apply"/>.</para>
    /// <para>When to use: When the piece under the pointer changes.</para>
    /// <para>Expected outcome: The hex is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex, or null.</param>
    public void Hover(HexCell? cell) => _cell = cell;

    /// <summary>Puts the outline on the right pieces.</summary>
    /// <remarks>
    /// <para>Purpose: Writes only the pieces whose answer changed.</para>
    /// <para>When to use: After the hovered hex changes and after every view.</para>
    /// <para>Expected outcome: Only a piece of the player's own pile in the hovered hex shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pool">Every piece.</param>
    /// <param name="used">How many of them, from the first, are in use.</param>
    /// <param name="board">The board that the pieces show.</param>
    public void Apply(IReadOnlyList<UnitPiece> pool, int used, IUnitBoard? board)
    {
        bool allowed = _cell is { } hovered && board is not null && HoverOutline.Shows(board, board.PileAt(hovered), board.Viewer);
        for (int index = 0; index < pool.Count; index++)
        {
            UnitPiece stack = pool[index];
            stack.SetHover(allowed && index < used && !stack.IsGhost && stack.Cell == _cell);
        }
    }
}
