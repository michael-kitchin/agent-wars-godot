using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Playback;

/// <summary>The dice of one combat phase in one hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>CombatDiceChip</c>. The map draws one chip over its hex.</para>
/// <para>When to use: Built by <see cref="DiceChips.Build"/>.</para>
/// <para>Expected outcome: At most four lines, counting the line that says how many rows are not shown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex that the chip follows.</param>
/// <param name="Rows">The rows to draw.</param>
/// <param name="HiddenRowCount">How many rows were cut, which the chip shows as +N more.</param>
public sealed record DiceChip(HexCell Cell, ImmutableArray<DiceChipRow> Rows, int HiddenRowCount);
