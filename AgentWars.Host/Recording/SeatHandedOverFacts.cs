using AgentWars.Core.Battles;

namespace AgentWars.Host.Recording;

/// <summary>The facts of a handover while the match waited.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>seat_handed_over</c>.</para>
/// <para>When to use: Written with the handover.</para>
/// <para>Expected outcome: The seat's number, and the battle's new parties when it was in one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number.</param>
/// <param name="Battle">The open battle's id, or null.</param>
/// <param name="Parties">The battle's parties after the handover, or null.</param>
public sealed record SeatHandedOverFacts(int Seat, BattleId? Battle, BattleParties? Parties);
