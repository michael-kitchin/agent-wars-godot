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
    /// <summary>The hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>The hex code, or "?" when the hex has none.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex code, or "?" when the hex has none.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Code { get; init; }

    /// <summary>The place name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the place name, or null.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>The popup's production text, or empty for a hire-only hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the popup's production text, or empty for a hire-only hex.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ProductionText { get; init; }

    /// <summary>One label for each queue entry, or for the kept item.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies one label for each queue entry, or for the kept item.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> Chips { get; init; }

    /// <summary>Whether the hex keeps building.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the hex keeps building.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KeepBuilding { get; init; }

    /// <summary>Whether Keep building can change.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Keep building can change.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KeepEnabled { get; init; }

    /// <summary>The stored points over the next item's cost, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stored points over the next item's cost, from 0 to 1.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Progress { get; init; }

    /// <summary>The status on the card's last line.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the status on the card's last line.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StatusText { get; init; }

    /// <summary>Whether the status shows in the warning color.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the status shows in the warning color.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsWarning { get; init; }

    /// <summary>What the row is doing.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what the row is doing.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BuildRowKind Kind { get; init; }

    /// <summary>Whether the seat can hire at this hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat can hire at this hex.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanHire { get; init; }

    /// <summary>Whether the hex is a build hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the hex is a build hex.</para>
    /// <para>When to use: Set it when a <see cref="BuildTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsBuildHex { get; init; }
}
