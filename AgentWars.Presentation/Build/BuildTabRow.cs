using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>One card of the Build tab: a hex with its queue.</summary>
/// <remarks>
/// <para>Purpose: Holds everything a card draws, so the Godot control holds no rules.</para>
/// <para>When to use: In <see cref="BuildTabModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A hire-only row has no chips, no pill and no progress.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BuildTabRow
{
    /// <summary>The hex that the card stands for.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the hex when the player presses the card or its Keep building pill.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> for each build hex and hire hex of the seat. The Godot client's <c>BuildQueueCard</c> sends it in the <see cref="BuildTabPress"/> of a press, and the Godot client's <c>BuildTab</c> checks it against the selected hexes.</para>
    /// <para>Expected outcome: A hex of the map that the seat can build or hire at.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>The hex's map code, or <c>?</c> when the hex has none.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hex on the card's first line and in the card's node name.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from the map's codes. The Godot client's <c>BuildQueueCard</c> draws it, in parentheses after the place name when the hex has one.</para>
    /// <para>Expected outcome: A code such as <c>E8</c>, or <c>?</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Code { get; init; }

    /// <summary>The hex's place name, or null when it has none.</summary>
    /// <remarks>
    /// <para>Purpose: Leads the card's first line, so that the player knows the hex by its name.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from the hex's place. The Godot client's <c>BuildQueueCard</c> draws it before the code.</para>
    /// <para>Expected outcome: The place name. Null leaves the code alone on the first line, in the larger type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>The production of the hex as the build popup words it, or empty for a hire-only hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows on the card's first line how many points the hex makes each turn.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from <see cref="BuildPopupModel.ProductionText"/>, and drawn by the Godot client's <c>BuildQueueCard</c>.</para>
    /// <para>Expected outcome: Such as the production mark, the points and <c>/ turn</c>, or <c>(none)</c> for a hex with no urban cells. Empty for a hire-only row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ProductionText { get; init; }

    /// <summary>One label for each entry of the hex's queue, or for the item the hex keeps building.</summary>
    /// <remarks>
    /// <para>Purpose: Lists what the hex will build on the card's second line.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>, and drawn as one chip each by the Godot client's <c>BuildQueueCard</c>.</para>
    /// <para>Expected outcome: An item label, with <c>×</c> and the count for an entry of more than one. Only the kept item when the queue is empty, and empty when the hex has neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> Chips { get; init; }

    /// <summary>Whether the hex keeps building its item when the queue runs out.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the state of the card's Keep building pill.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from <see cref="BuildPopupModel.KeepBuilding"/>. The Godot client's <c>BuildQueueCard</c> fills and brightens the pill when it is true.</para>
    /// <para>Expected outcome: True when the hex has a kept item. Always false for a hire-only row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KeepBuilding { get; init; }

    /// <summary>Whether the player can turn Keep building on or off for the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the pill from being pressed when there is nothing to keep.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from <see cref="BuildPopupModel.KeepEnabled"/>. The Godot client's <c>BuildQueueCard</c> disables the pill when it is false or while a turn plays.</para>
    /// <para>Expected outcome: True when the queue has an entry or the hex already keeps building. Always false for a hire-only row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KeepEnabled { get; init; }

    /// <summary>The points stored toward the next item, as a share of its cost, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the card's progress bar.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>, and drawn as a thin bar by the Godot client's <c>BuildQueueCard</c>.</para>
    /// <para>Expected outcome: The stored points over the next item's cost, clamped to 0 through 1. 0 when nothing is next, when the item costs nothing, and for a hire-only row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Progress { get; init; }

    /// <summary>The status on the card's last line.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player when the next item comes, or why it does not.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>, and drawn by the Godot client's <c>BuildQueueCard</c>.</para>
    /// <para>Expected outcome: The paused note for a paused hex, <c>next in</c> and the turns for a building hex, <c>Nothing queued</c> for an idle hex, or <c>Mercenaries for hire</c> for a hire-only row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StatusText { get; init; }

    /// <summary>Whether the status shows in the warning color.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a paused queue stand out among the cards.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>, and read by the Godot client's <c>BuildQueueCard</c> to color the status.</para>
    /// <para>Expected outcome: True only when <see cref="Kind"/> is <see cref="BuildRowKind.Paused"/>. False draws the status in the muted text color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsWarning { get; init; }

    /// <summary>What the hex is doing: building, paused, idle, or only hiring.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the rows into the Build tab's filters.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>, and read by <see cref="BuildTabModel.Shown"/> for the Building, Paused and Idle filters.</para>
    /// <para>Expected outcome: <see cref="BuildRowKind.Paused"/> when the popup has a paused note, <see cref="BuildRowKind.Building"/> when an item is next, <see cref="BuildRowKind.Idle"/> otherwise, and <see cref="BuildRowKind.HireOnly"/> for a hex that only hires.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BuildRowKind Kind { get; init; }

    /// <summary>Whether the seat can hire mercenaries at the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which rows the Build tab's Hire filter shows.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/> from the seat's hire hexes, and read by <see cref="BuildTabModel.Shown"/> for <see cref="BuildTabFilter.Hire"/>.</para>
    /// <para>Expected outcome: True for a hire hex, which every hire-only row is. False for a build hex where the seat cannot hire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanHire { get; init; }

    /// <summary>Whether the hex is one of the seat's build hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Separates the build hexes from the hexes that only hire.</para>
    /// <para>When to use: Set by <see cref="BuildTabModel.Create"/>. The Godot client's <c>BuildQueueCard</c> draws the chips, pill and progress lines only when it is true, and <see cref="BuildTabModel"/> counts it for the subtitle and the All filter.</para>
    /// <para>Expected outcome: True for a build hex. False for a hire-only row, whose card shows only its first line and its status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsBuildHex { get; init; }
}
