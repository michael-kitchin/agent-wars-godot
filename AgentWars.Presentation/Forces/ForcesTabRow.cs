using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Forces;

/// <summary>One unit's row on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Holds what a row draws, so the control holds no rules. It is not named ForcesRow because the lobby has a type of that name.</para>
/// <para>When to use: In <see cref="ForcesGroup.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ForcesTabRow
{
    /// <summary>The id of the unit that the row stands for.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the unit for selection, for the idle list and as the last sort key.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit. The Godot client's <c>ForcesTab</c> checks it against the selection, <c>ForcesTabHost</c> selects it when the row is pressed, and <see cref="ForcesTabModel"/> filters, sorts and lists idle units by it.</para>
    /// <para>Expected outcome: One of the seat's own units, embarked ones included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>The unit's label, such as <c>3rd Infantry</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Names the unit on its row and in the tab's text search.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit with <see cref="UnitLabels.Of(UnitId)"/>, drawn by the Godot client's <c>ForcesUnitRow</c> and matched by the search of <see cref="ForcesTabModel"/>.</para>
    /// <para>Expected outcome: The ordinal and the unit type's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The code of the unit's origin flag, or null when the unit has none.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the flag that leads the row, as the selection panel does.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit, and passed by the Godot client's <c>ForcesUnitRow</c> to its <c>OriginFlag</c>, which looks it up in the map's flag atlas.</para>
    /// <para>Expected outcome: The subdivision code, or else the country code, of the unit's birth area. Null shows the atlas's placeholder flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? OriginCode { get; init; }

    /// <summary>Whether the unit is a hired mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Marks hired units on their rows and lets the tab filter and count them.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit. The Godot client's <c>ForcesUnitRow</c> adds the <c>¤ merc</c> line under the name, and <see cref="ForcesTabModel"/> counts it and uses it for <see cref="ForcesFilter.Mercenary"/>.</para>
    /// <para>Expected outcome: True for a hired unit. False for a unit the seat built or started with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsMercenary { get; init; }

    /// <summary>The hex that the unit stands on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a press on the row move the camera to the unit.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit, and read by the Godot client's <c>ForcesTabHost</c>, which focuses the map on it when the row is pressed.</para>
    /// <para>Expected outcome: A hex of the map. The row's <see cref="Code"/> names it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>The map code of the unit's hex, or <c>?</c> when the hex has none.</summary>
    /// <remarks>
    /// <para>Purpose: Shows where the unit is and is the key of the Hex sort.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit and the map's hex codes. The Godot client's <c>ForcesUnitRow</c> draws it, and <see cref="ForcesTabModel"/> sorts by it and matches it in the text search.</para>
    /// <para>Expected outcome: A code such as <c>E8</c>, or <c>?</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Code { get; init; }

    /// <summary>What the unit is doing this turn, as a kind and its words.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the unit's order on its row and drives the tab's status filters, sort and idle list.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit and <see cref="UnitStatuses.Of"/>, which reads the seat's standing orders and order drafts. The Godot client's <c>ForcesUnitRow</c> draws its text, in the combat color when the unit is idle, and <see cref="ForcesTabModel"/> filters and sorts by its kind.</para>
    /// <para>Expected outcome: A <see cref="UnitStatus"/> whose <see cref="UnitStatus.Kind"/> says idle, moving, embarked or another order, and whose text is shown as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitStatus Status { get; init; }

    /// <summary>Whether the map can select the unit, which is false for an embarked unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a press on an embarked unit's row from selecting a unit that the map cannot select.</para>
    /// <para>When to use: Set by <see cref="ForcesTabModel.Create"/> from the seat's own unit, true when the unit has no carrier. The Godot client's <c>ForcesTabHost</c> selects the unit on a press only when it is true, and focuses the camera either way.</para>
    /// <para>Expected outcome: True for a unit on the map. False for a unit carried by another unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsSelectable { get; init; }
}
