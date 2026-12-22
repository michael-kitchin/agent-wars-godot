using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>Decides who may read a message.</summary>
/// <remarks>
/// <para>Purpose: The one place that says which messages a client receives, so no other code can leak a message that the table hides.</para>
/// <para>When to use: Whenever the host builds the history or the new lines for a client.</para>
/// <para>Expected outcome: A human seat reads Public, what it wrote or was sent, and every message between two AI seats. A watcher also reads every message that an AI wrote or was sent. After the match everyone reads those, and the direct messages between two humans only when the match reveals them.</para>
/// <para>Exceptions: An argument null exception when an argument is missing.</para>
/// </remarks>
public static class MessageVisibility
{
    /// <summary>Picks the row of the table that a client reads by.</summary>
    /// <remarks>
    /// <para>Purpose: The match decides it, not the client: after the match everyone is on the last row.</para>
    /// <para>When to use: Before the history or the new lines of a client are read.</para>
    /// <para>Expected outcome: The last row once the match has ended, the watcher row for a client that observes, and the player row otherwise.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="isWatching">True for a client that observes.</param>
    public static MessageReader ReaderFor(MatchState state, bool isWatching)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Phase == MatchPhase.Ended ? MessageReader.Everyone : isWatching ? MessageReader.Watcher : MessageReader.Player;
    }

    /// <summary>Tells whether a reader may read a message.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the table: Public to everyone, then what involves the reader's own seat, then a message between two AI seats for a player, then every message of an AI for a watcher and for everyone after the match, and last a direct message between two humans, which only everyone after the match may read, and only when the match reveals them.</para>
    /// <para>When to use: For each message of a history.</para>
    /// <para>Expected outcome: True when the reader may read it.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="reader">The row of the table.</param>
    /// <param name="own">The seat the reader holds, or null for a client with none.</param>
    /// <param name="message">The message.</param>
    public static bool CanRead(MatchState state, MessageReader reader, SeatId? own, SideMessage message)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(message);
        if (message.To is null)
        {
            return true;
        }

        if (own is { } seat && (message.From == seat || message.To == seat))
        {
            return true;
        }

        bool aiSent = IsAi(state, message.From);
        bool aiReceived = IsAi(state, message.To.Value);
        if (reader == MessageReader.Player)
        {
            return aiSent && aiReceived;
        }

        bool aiInvolved = aiSent || aiReceived;
        return aiInvolved || (reader == MessageReader.Everyone && state.Settings.Diplomacy.RevealDirectMessages);
    }

    /// <summary>Lists the messages a reader may read, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a client its history.</para>
    /// <para>When to use: When a client claims a seat, starts to observe, changes its row, or reads new lines.</para>
    /// <para>Expected outcome: The readable messages in the order they were sent.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="reader">The row of the table.</param>
    /// <param name="own">The seat the reader holds, or null for a client with none.</param>
    public static ImmutableArray<SideMessage> VisibleTo(MatchState state, MessageReader reader, SeatId? own)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Listing the messages that {0} may read", reader);
        return [.. state.Diplomacy.Messages.Where(message => CanRead(state, reader, own, message)).OrderBy(message => message.Id)];
    }

    /// <summary>Tells whether a seat is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A message of an AI is one that an AI wrote or was sent.</para>
    /// <para>When to use: By <see cref="CanRead"/>.</para>
    /// <para>Expected outcome: True for an AI seat of the match, in or out of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    private static bool IsAi(MatchState state, SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai && !candidate.IsStandIn);
}
