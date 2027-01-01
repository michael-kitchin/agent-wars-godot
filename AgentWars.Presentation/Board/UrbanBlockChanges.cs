using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Finds the hexes whose urban blocks changed between two views.</summary>
/// <remarks>
/// <para>Purpose: A view arrives every turn, but the blocks of a hex change only when the seat explores it or the hex loses a city. This keeps each hex's last explored state and lost count, so the client rebuilds only the chunks that changed.</para>
/// <para>When to use: Make one for a match map, and call <see cref="Next"/> with each board.</para>
/// <para>Expected outcome: The same board twice gives no changed hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanBlockChanges
{
    /// <summary>The cities lost in each hex that shows blocks now.</summary>
    private readonly Dictionary<HexCell, int> _shown = [];

    /// <summary>The cells that carry a piece of rubble in each hex that shows blocks now.</summary>
    private readonly Dictionary<HexCell, ImmutableArray<HexCell>> _pieces = [];

    /// <summary>The cells that carry a piece of rubble now, in every hex.</summary>
    /// <remarks>
    /// <para>Purpose: A lost city's rubble disk is left out only on these cells, because only they show a piece.</para>
    /// <para>When to use: After <see cref="Next"/>, by the layer that draws the disks.</para>
    /// <para>Expected outcome: Empty before the first board and for a hex that is not explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> PieceCells { get; private set; } = new HashSet<HexCell>();

    /// <summary>Gives the cities that a hex had lost at the last board.</summary>
    /// <remarks>
    /// <para>Purpose: The merged blocks are chosen by the same count of losses as the single ones.</para>
    /// <para>When to use: After Next, for each changed hex.</para>
    /// <para>Expected outcome: The count, as the returns text says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <returns>The count, or null for a hex that shows no blocks and no rubble.</returns>
    public int? LostIn(HexCell hex) => _shown.TryGetValue(hex, out int lost) ? lost : null;

    /// <summary>Gives the hexes whose blocks differ from the last board, with their new blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each explored hex that has urban cells with what was shown last, and clears a hex that is no longer explored.</para>
    /// <para>When to use: When a board arrives.</para>
    /// <para>Expected outcome: Only changed hexes. An empty <see cref="UrbanBlocks"/> means the hex shows no blocks and no rubble now. <see cref="PieceCells"/> follows.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board or list.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="spots">The prepared urban cells.</param>
    public IReadOnlyDictionary<HexCell, UrbanBlocks> Next(MapBoard board, UrbanSpots spots)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(spots);
        var changed = new Dictionary<HexCell, UrbanBlocks>();
        HashSet<HexCell> now = [];
        foreach (HexMarks marks in board.Marks.Where(item => spots.Has(item.Cell)))
        {
            int lost = marks.Start.UrbanCells - marks.Now.UrbanCells;
            now.Add(marks.Cell);
            if (_shown.TryGetValue(marks.Cell, out int before) && before == lost)
            {
                continue;
            }

            _shown[marks.Cell] = lost;
            changed[marks.Cell] = new UrbanBlocks(spots.Standing(marks.Cell, lost), spots.Fallen(marks.Cell, lost));
            _pieces[marks.Cell] = spots.FallenCells(marks.Cell, lost);
        }

        foreach (HexCell gone in _shown.Keys.Where(cell => !now.Contains(cell)).ToList())
        {
            _shown.Remove(gone);
            _pieces.Remove(gone);
            changed[gone] = UrbanBlocks.None;
        }

        if (changed.Count > 0)
        {
            PieceCells = new HashSet<HexCell>(_pieces.Values.SelectMany(cells => cells));
        }

        return changed;
    }
}
