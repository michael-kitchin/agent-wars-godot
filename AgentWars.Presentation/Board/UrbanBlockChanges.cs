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

    /// <summary>Gives the hexes whose blocks differ from the last board, with their new blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each explored hex that has urban cells with what was shown last, and clears a hex that is no longer explored.</para>
    /// <para>When to use: When a board arrives.</para>
    /// <para>Expected outcome: Only changed hexes. An empty array means the hex shows no blocks now.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board or list.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="spots">The prepared urban cells.</param>
    public IReadOnlyDictionary<HexCell, ImmutableArray<HintSpot>> Next(MapBoard board, UrbanSpots spots)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(spots);
        var changed = new Dictionary<HexCell, ImmutableArray<HintSpot>>();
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
            changed[marks.Cell] = spots.Standing(marks.Cell, lost);
        }

        foreach (HexCell gone in _shown.Keys.Where(cell => !now.Contains(cell)).ToList())
        {
            _shown.Remove(gone);
            changed[gone] = [];
        }

        return changed;
    }
}
