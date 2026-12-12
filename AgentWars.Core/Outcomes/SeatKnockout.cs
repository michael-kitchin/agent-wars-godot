using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>How and when a seat was knocked out.</summary>
/// <remarks>
/// <para>Purpose: Holds the turn, the seat that is credited, and every reason that held.</para>
/// <para>When to use: On a knocked-out seat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The turn on which the seat fell.</param>
/// <param name="By">The active seat that holds most of the seat's home cities, or null.</param>
/// <param name="Reasons">Every knockout test that held, in the fixed order.</param>
public sealed record SeatKnockout(int Turn, SeatId? By, ImmutableArray<SeatOutReason> Reasons);
