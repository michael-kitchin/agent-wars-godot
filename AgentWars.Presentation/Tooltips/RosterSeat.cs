using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Tooltips;

/// <summary>A seat that may have a line in the list of opponents.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RangedTargetRosterSeat</c>: lines follow the order of the seats.</para>
/// <para>When to use: One for each seat of the match, in seat order.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat.</param>
/// <param name="Name">The name that the line shows, from <c>SideNames</c>.</param>
public sealed record RosterSeat(SeatId Id, string Name);
