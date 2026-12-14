using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Selection;

/// <summary>The units that this seat has selected, in the order it selected them.</summary>
/// <remarks>
/// <para>Purpose: One selection drives the selection panel, the gold rings, the Orders tab highlight, the aim buttons and double-click orders.</para>
/// <para>When to use: The client holds one and replaces it with the result of each operation.</para>
/// <para>Expected outcome: An immutable list without repeats. The first unit names the panel's hex. Enemy units never belong here, so callers pass only this seat's units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record UnitSelection
{
    /// <summary>The empty selection.</summary>
    /// <remarks>
    /// <para>Purpose: The start state, and the result of a right-click.</para>
    /// <para>When to use: At the start of a match and after a clear.</para>
    /// <para>Expected outcome: No units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static UnitSelection Empty { get; } = new();

    /// <summary>The selected units, first selected first.</summary>
    /// <remarks>
    /// <para>Purpose: The panel lists the rows in this order.</para>
    /// <para>When to use: When listing or ordering the selection.</para>
    /// <para>Expected outcome: Distinct IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Units { get; init; } = [];

    /// <summary>Whether nothing is selected.</summary>
    /// <remarks>
    /// <para>Purpose: An empty selection hides the panel and the aim buttons.</para>
    /// <para>When to use: When deciding what to show.</para>
    /// <para>Expected outcome: True for no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Units.IsDefaultOrEmpty;

    /// <summary>Tells whether a unit is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Rows show a toggle and a gold dot for selected units.</para>
    /// <para>When to use: When drawing a row.</para>
    /// <para>Expected outcome: True when the unit is in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public bool Contains(UnitId unit) => !Units.IsDefaultOrEmpty && Units.Contains(unit);

    /// <summary>Makes a selection of the given units.</summary>
    /// <remarks>
    /// <para>Purpose: A plain click on a unit, or on a callout row, replaces the selection with a new one.</para>
    /// <para>When to use: For a plain pick.</para>
    /// <para>Expected outcome: Exactly those units, without repeats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units to select.</param>
    public static UnitSelection Of(IEnumerable<UnitId> units) => new() { Units = [.. units.Distinct()] };

    /// <summary>Adds a unit if it is not selected, or removes it if it is.</summary>
    /// <remarks>
    /// <para>Purpose: Shift toggles one unit.</para>
    /// <para>When to use: For a Shift-click on a unit.</para>
    /// <para>Expected outcome: A new selection with the unit added last, or removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public UnitSelection Toggle(UnitId unit) => Contains(unit) ? Without([unit]) : this with { Units = [.. Units.IsDefault ? [] : Units, unit] };

    /// <summary>Applies a press on a unit's row in a panel.</summary>
    /// <remarks>
    /// <para>Purpose: A plain press on an Orders row selects only that row's unit. A press with Shift held toggles the unit in the selection, as the reference does.</para>
    /// <para>When to use: When a row of the Orders tab is pressed.</para>
    /// <para>Expected outcome: The unit alone, or this selection with the unit added or removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The row's unit.</param>
    /// <param name="shift">Whether Shift was held.</param>
    public UnitSelection PressRow(UnitId unit, bool shift) => shift ? Toggle(unit) : Of([unit]);

    /// <summary>Adds units that are not selected.</summary>
    /// <remarks>
    /// <para>Purpose: Shift with "+ All" adds the selectable units of a hex.</para>
    /// <para>When to use: For "+ All" with Shift.</para>
    /// <para>Expected outcome: The old units, then the new ones in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units to add.</param>
    public UnitSelection With(IEnumerable<UnitId> units) => Of([.. Units.IsDefault ? [] : Units, .. units]);

    /// <summary>Removes units.</summary>
    /// <remarks>
    /// <para>Purpose: "- All", a confirmed Dismiss and units that no longer exist take units out.</para>
    /// <para>When to use: For those cases.</para>
    /// <para>Expected outcome: The selection without the given units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units to remove.</param>
    public UnitSelection Without(IEnumerable<UnitId> units)
    {
        HashSet<UnitId> removed = [.. units];
        return this with { Units = [.. (Units.IsDefault ? [] : Units).Where(unit => !removed.Contains(unit))] };
    }

    /// <summary>Drops the units that a new view no longer lists.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that was lost or dismissed leaves the selection when the next view arrives.</para>
    /// <para>When to use: Each time a view arrives.</para>
    /// <para>Expected outcome: The selection of the units that still exist, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="present">The IDs of this seat's selectable units in the new view.</param>
    public UnitSelection Keeping(IReadOnlySet<UnitId> present) => this with { Units = [.. (Units.IsDefault ? [] : Units).Where(present.Contains)] };

    /// <summary>Tells whether two lists name different units, in any order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>selectionUnitIdSetsDiffer</c>. A double-click is dropped when the selection changed while its check ran.</para>
    /// <para>When to use: When comparing the selection at the start of a gesture with the live one.</para>
    /// <para>Expected outcome: True when the lengths differ or one list has a unit the other lacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The first list.</param>
    /// <param name="after">The second list.</param>
    public static bool Differ(IReadOnlyCollection<UnitId> before, IReadOnlyCollection<UnitId> after)
    {
        if (before.Count != after.Count)
        {
            return true;
        }

        HashSet<UnitId> known = [.. before];
        return after.Any(unit => !known.Contains(unit));
    }
}
