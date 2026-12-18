using AgentWars.Core.Turns;

namespace AgentWars.Host.Recording;

/// <summary>What one seat was shown of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>seat_playback</c>.</para>
/// <para>When to use: Written with the turn, one for each seat.</para>
/// <para>Expected outcome: Only what that seat saw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The seat's playback.</param>
/// <param name="Report">The seat's report, or null for a seat with none.</param>
public sealed record SeatPlaybackFacts(TurnPlayback Playback, TurnReport? Report);
