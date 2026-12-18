using System.Collections.Immutable;

namespace AgentWars.Core.Storage;

/// <summary>What a match file says about its match, read without loading the map.</summary>
/// <remarks>
/// <para>Purpose: Lets a screen show a saved match, and lets a load find who holds which seat, before anything is loaded.</para>
/// <para>When to use: Returned by <see cref="MatchFileInspector.Inspect"/>.</para>
/// <para>Expected outcome: The map the match was played on, the turn the file holds, whether the match is over and its seats in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The map the match was played on.</param>
/// <param name="TurnNumber">The turn that the file holds.</param>
/// <param name="IsFinished">Whether the match has ended.</param>
/// <param name="Seats">The seats, in seat order.</param>
public sealed record MatchFileHeader(string MapId, int TurnNumber, bool IsFinished, ImmutableArray<MatchFileSeat> Seats);
