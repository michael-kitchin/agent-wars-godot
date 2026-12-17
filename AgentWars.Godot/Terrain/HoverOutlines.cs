using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Chooses which stacks show the hover outline.</summary>
/// <remarks>
/// <para>Purpose: The player's own coin under the pointer gets a thin outline. Pool nodes are reused between views, so the choice is made again from the hovered hex after every view.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>.</para>
/// <para>Expected outcome: At most one hex's stacks show an outline, and only when <see cref="HoverOutline.Shows(MapBoard, UnitPile?, AgentWars.Core.Seats.SeatId?)"/> allows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HoverOutlines
{
    /// <summary>The hex whose coin is under the pointer, or null.</summary>
    private HexCell? _cell;

    /// <summary>Remembers the hovered hex.</summary>
    /// <remarks>
    /// <para>Purpose: Kept for the next <see cref="Apply"/>.</para>
    /// <para>When to use: When the coin under the pointer changes.</para>
    /// <para>Expected outcome: The hex is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex, or null.</param>
    public void Hover(HexCell? cell) => _cell = cell;

    /// <summary>Puts the outline on the right stacks.</summary>
    /// <remarks>
    /// <para>Purpose: Writes only the stacks whose answer changed.</para>
    /// <para>When to use: After the hovered hex changes and after every view.</para>
    /// <para>Expected outcome: Only a stack of the player's own pile in the hovered hex shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pool">Every stack.</param>
    /// <param name="used">How many of them, from the first, are in use.</param>
    /// <param name="board">The board that the coins show.</param>
    public void Apply(IReadOnlyList<CoinStack> pool, int used, IUnitBoard? board)
    {
        bool allowed = _cell is { } hovered && board is not null && HoverOutline.Shows(board, board.PileAt(hovered), board.Viewer);
        for (int index = 0; index < pool.Count; index++)
        {
            CoinStack stack = pool[index];
            stack.SetHover(allowed && index < used && !stack.IsGhost && stack.Cell == _cell);
        }
    }
}
