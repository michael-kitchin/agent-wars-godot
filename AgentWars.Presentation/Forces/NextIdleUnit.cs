using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Forces;

/// <summary>Picks the next idle unit.</summary>
/// <remarks>
/// <para>Purpose: The "Next idle unit" button and the N key walk the idle units as a ring.</para>
/// <para>When to use: When either is pressed.</para>
/// <para>Expected outcome: The unit after the selected one, wrapping around, or the first unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class NextIdleUnit
{
    /// <summary>Gives the unit to choose.</summary>
    /// <remarks>
    /// <para>Purpose: When the selection is exactly one unit and that unit is in the ring, the next one after it. Otherwise the first.</para>
    /// <para>When to use: When Next idle unit is pressed.</para>
    /// <para>Expected outcome: A unit, or null when no unit is idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="idle">The idle units, in the default order.</param>
    /// <param name="selection">The map's selection.</param>
    public static UnitId? After(ImmutableArray<UnitId> idle, UnitSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (idle.IsDefaultOrEmpty)
        {
            return null;
        }

        if (selection.Units.Length == 1 && idle.IndexOf(selection.Units[0]) is >= 0 and int at)
        {
            return idle[(at + 1) % idle.Length];
        }

        return idle[0];
    }
}
