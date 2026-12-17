using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Start;

/// <summary>The next opening cell for a unit, and the cursor after it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>{ cell, nextCursor }</c>.</para>
/// <para>When to use: Returned by <see cref="OpeningCells.TakeNext"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell that was taken.</param>
/// <param name="NextCursor">Where the walk goes on.</param>
internal readonly record struct OpeningCell(HexCell Cell, int NextCursor);

/// <summary>Walks the ordered cells of a battle to place the next sub-unit of a side.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>takeNextOpeningCell</c> and <c>claimInitialPlacementHex</c>. A cell may hold units of one side only, and the walk wraps around the ordered cells up to three times.</para>
/// <para>When to use: By <see cref="BattleStart"/> for every sub-unit.</para>
/// <para>Expected outcome: Pure functions of the cells and the claims.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OpeningCells
{
    /// <summary>Claims a cell for a side unless another side holds it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two sides on separate cells at the opening.</para>
    /// <para>When to use: Before a sub-unit is put on a cell.</para>
    /// <para>Expected outcome: True when the cell is the side's now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="claims">The side that holds each cell taken so far.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="side">The side that places.</param>
    public static bool Claim(Dictionary<HexCell, Owner> claims, HexCell cell, Owner side)
    {
        ArgumentNullException.ThrowIfNull(claims);
        if (claims.TryGetValue(cell, out Owner holder) && holder != side)
        {
            return false;
        }

        claims[cell] = side;
        return true;
    }

    /// <summary>Takes the next cell that the unit may stand on and the side may claim.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's walk: from the cursor, wrapping, until the cursor reaches the limit.</para>
    /// <para>When to use: For each sub-unit that is placed.</para>
    /// <para>Expected outcome: The cell and the cursor after it, or null when none is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ordered">The cells in the order to try them.</param>
    /// <param name="cursor">Where the walk starts.</param>
    /// <param name="maxCursor">Where it ends.</param>
    /// <param name="passable">Whether the unit may stand on a cell.</param>
    /// <param name="claims">The side that holds each cell taken so far.</param>
    /// <param name="side">The side that places.</param>
    public static OpeningCell? TakeNext(IReadOnlyList<HexCell> ordered, int cursor, int maxCursor, Func<HexCell, bool> passable, Dictionary<HexCell, Owner> claims, Owner side)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        ArgumentNullException.ThrowIfNull(passable);
        GameLog.Trace("Taking the next opening cell for {0} from {1}", side, cursor);
        if (ordered.Count == 0)
        {
            return null;
        }

        int at = cursor;
        while (at < maxCursor)
        {
            HexCell cell = ordered[at % ordered.Count];
            at++;
            if (passable(cell) && Claim(claims, cell, side))
            {
                return new OpeningCell(cell, at);
            }
        }

        return null;
    }
}
