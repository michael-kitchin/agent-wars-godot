using AgentWars.Core.Seats;

namespace AgentWars.Core.Statistics;

/// <summary>The hexes that one side took from another in one turn.</summary>
/// <remarks>
/// <para>Purpose: Feeds the "Taken" column of the relationship rows. A hex that fell to no one, or came from or went to Neutral, is not a capture.</para>
/// <para>When to use: Recorded by <see cref="StatisticsRecorder"/> after a turn resolves.</para>
/// <para>Expected outcome: An immutable value, with a count above 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn of the frame the capture shows in, as for <see cref="SideStatistics.TurnNumber"/>.</param>
/// <param name="By">The side that took the hexes.</param>
/// <param name="From">The side that lost them.</param>
/// <param name="Hexes">How many hexes changed hands.</param>
public sealed record HexesTaken(int TurnNumber, SeatId By, SeatId From, int Hexes);
