using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>The pause as the host's pause message gave it.</summary>
/// <remarks>
/// <para>Purpose: Says who the match waits for and whether this client may answer.</para>
/// <para>When to use: Built by a thin adapter in the client from a host message, and read by <see cref="PlayersFeedModel"/>.</para>
/// <para>Expected outcome: An immutable record that holds no decision.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Paused">Whether the match plays no turn, beat or battle now.</param>
/// <param name="Seats">The seats that the match waits for.</param>
/// <param name="QuestionOpen">Whether somebody has yet to answer for a seat.</param>
/// <param name="CanAnswer">Whether this client may answer now.</param>
public sealed record PlayersFeedPause(bool Paused, ImmutableArray<int> Seats, bool QuestionOpen, bool CanAnswer)
{
    /// <summary>Why the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: A wait for players and a pause with nobody connected read differently.</para>
    /// <para>When to use: Set by the adapter from the pause message.</para>
    /// <para>Expected outcome: None until the host sends a pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PauseCauseInput Cause { get; init; }

    /// <summary>Whether this is the first client back to a match that was paused with nobody in it.</summary>
    /// <remarks>
    /// <para>Purpose: The one-time notice that the match was paused.</para>
    /// <para>When to use: Set by the adapter from the pause message.</para>
    /// <para>Expected outcome: False for every other message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ResumedAfterEmpty { get; init; }
}
