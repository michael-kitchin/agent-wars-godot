using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>What the end of turn rules need to know about one active seat.</summary>
/// <remarks>
/// <para>Purpose: Holds whether its home is lost, its city hexes, its intact home cells, and how many original home cells each other seat holds.</para>
/// <para>When to use: In <see cref="EndOfTurnFacts"/>.</para>
/// <para>Expected outcome: An immutable value of plain numbers, which is easy to test and log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="HomeLost">Whether the seat's home counts as lost.</param>
/// <param name="CityHexes">The hexes the seat controls that have urban cells now.</param>
/// <param name="IntactHomeUrbanCells">The urban cells that the seat's home has now.</param>
/// <param name="HomeCityCellsHeldBy">For each other seat, the original urban cells of this seat's home that it controls.</param>
public sealed record SeatFacts(SeatId Seat, bool HomeLost, int CityHexes, int IntactHomeUrbanCells, ImmutableDictionary<SeatId, int> HomeCityCellsHeldBy);

/// <summary>What the end of turn rules need to know about a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the turn number, the win rule and the facts of each active seat in seat order.</para>
/// <para>When to use: By <see cref="EndOfTurnRules.Decide"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn that has just finished.</param>
/// <param name="Victory">The win rule and its limit.</param>
/// <param name="Seats">The active seats in seat order.</param>
public sealed record EndOfTurnFacts(int TurnNumber, VictorySettings Victory, ImmutableArray<SeatFacts> Seats);
