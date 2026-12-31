namespace AgentWars.Presentation.Tooltips;

/// <summary>What the "Strength:" line of a unit's tip holds.</summary>
/// <remarks>
/// <para>Purpose: The numbers, the damage mark and the repair price stay apart, so the mark can stand between them.</para>
/// <para>When to use: In <see cref="UnitIdentity.Strength"/>, with step losses on.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Numbers">Hits left and hits, such as "2/3".</param>
/// <param name="Mark">The damage mark.</param>
/// <param name="RepairPrice">The points a repair costs, for the viewer's own damaged unit only.</param>
public sealed record StrengthLine(string Numbers, TipIcon Mark, int? RepairPrice);
