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
/// <param name="Cell">The hex.</param>
/// <param name="Code">The hex code, or "?" when the hex has none.</param>
/// <param name="Name">The place name, or null.</param>
/// <param name="ProductionText">The popup's production text, or empty for a hire-only hex.</param>
/// <param name="Chips">One label for each queue entry, or for the kept item.</param>
/// <param name="KeepBuilding">Whether the hex keeps building.</param>
/// <param name="KeepEnabled">Whether Keep building can change.</param>
/// <param name="Progress">The stored points over the next item's cost, from 0 to 1.</param>
/// <param name="StatusText">The status on the card's last line.</param>
/// <param name="IsWarning">Whether the status shows in the warning color.</param>
/// <param name="Kind">What the row is doing.</param>
/// <param name="CanHire">Whether the seat can hire at this hex.</param>
/// <param name="IsBuildHex">Whether the hex is a build hex.</param>
public sealed record BuildTabRow(
    HexCell Cell,
    string Code,
    string? Name,
    string ProductionText,
    ImmutableArray<string> Chips,
    bool KeepBuilding,
    bool KeepEnabled,
    double Progress,
    string StatusText,
    bool IsWarning,
    BuildRowKind Kind,
    bool CanHire,
    bool IsBuildHex);
