using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Which layers of a piece stand for selected units.</summary>
/// <remarks>
/// <para>Purpose: A piece has one layer for each unit, in the order of the stack callout's rows with the first row on top, so a selected unit can be shown on its own layer.</para>
/// <para>When to use: When the selection or a pile changes.</para>
/// <para>Expected outcome: A set of bits, bit 0 for the bottom layer. Only the first <see cref="PieceGeometry.MaxLayers"/> rows have a layer, and a selected unit past them lights the bottom layer.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class LitLayers
{
    /// <summary>Gives the lit layers of the piece of some units.</summary>
    /// <param name="units">The units of the piece, in any order.</param>
    /// <param name="isSelected">Whether a unit is selected.</param>
    public static int Of(ImmutableArray<BoardUnit> units, Func<UnitId, bool> isSelected)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        if (units.IsDefaultOrEmpty || !units.Any(unit => isSelected(unit.Id)))
        {
            return 0;
        }

        ImmutableArray<BoardUnit> rows = CalloutOrder.Of(units);
        int layers = PieceGeometry.LayersOf(rows.Length);
        int lit = 0;
        for (int row = 0; row < rows.Length; row++)
        {
            if (isSelected(rows[row].Id))
            {
                lit |= 1 << Math.Max(0, layers - 1 - row);
            }
        }

        return lit;
    }
}
