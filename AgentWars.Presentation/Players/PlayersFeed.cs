using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>Everything the Players tab, the drop dialog and the leave question are worked out from.</summary>
/// <remarks>
/// <para>Purpose: Gathers the host's players, pause and commander messages with the match view, so that one model decides every row and question.</para>
/// <para>When to use: Built by <c>MatchPlayers</c> in the client after each message that changes one of its parts.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Humans">The human rows of the last players message, empty before one arrived.</param>
/// <param name="Seats">Every seat of the view.</param>
/// <param name="Commanders">What each commander has cost.</param>
/// <param name="Pause">The pause.</param>
/// <param name="Context">What this client is, and what the match is doing.</param>
public sealed record PlayersFeed(
    ImmutableArray<PlayersFeedHuman> Humans,
    ImmutableArray<PlayersFeedSeat> Seats,
    ImmutableArray<PlayersFeedCommander> Commanders,
    PlayersFeedPause Pause,
    PlayersFeedContext Context);
