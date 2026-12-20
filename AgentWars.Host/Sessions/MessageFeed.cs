using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends each client the messages it may read, once.</summary>
/// <remarks>
/// <para>Purpose: Remembers for each client the row of the visibility table that it reads by and the last message it has had, so a client gets its whole history once and then only what is new.</para>
/// <para>When to use: One for a session. The session calls <see cref="Flush"/> after every send of views and after the end of the match, and <see cref="Forget"/> when a client drops. It also flushes the <see cref="WordsFeed"/>, the <see cref="RelationsFeed"/> and the <see cref="StatisticsFeed"/>, which send the commanders' broadcasts, strategy notes, agreements, stances and postures, and the side statistics that a seat may see, to the same clients.</para>
/// <para>Expected outcome: A client that has just claimed a seat or started to observe, or whose row changed, gets the whole history it may read in parts of at most 200 lines, the first with <see cref="MessagesUpdate.IsRestart"/> on. An empty history is sent as one empty part. Any other client gets the lines since its last one, or nothing when there are none. A client with no seat that does not observe gets nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that holds the messages.</param>
/// <param name="claims">Tells who holds a seat.</param>
/// <param name="observers">Tells who observes.</param>
internal sealed class MessageFeed(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>The most lines in one part.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one message under the size limit of the wire.</para>
    /// <para>When to use: When a history or new lines are cut into parts.</para>
    /// <para>Expected outcome: 200.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartSize = MessagesUpdate.PartSize;

    /// <summary>What each client has been sent.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a flush send only what is new.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: One entry for each client that has had a message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<ClientConnection, Position> _positions = [];

    /// <summary>The broadcasts and strategy notes that go to the same clients, at the same moments.</summary>
    private readonly WordsFeed _words = new(match, claims, observers);

    /// <summary>The agreements, stances and postures that go to the same clients, at the same moments.</summary>
    private readonly RelationsFeed _relations = new(match, claims, observers);

    /// <summary>Sends each client the side statistics that its seat may see.</summary>
    /// <remarks>
    /// <para>Purpose: The charts read them.</para>
    /// <para>When to use: Flushed after the relations feed, so a redraw already has that turn's relations.</para>
    /// <para>Expected outcome: One feed for the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StatisticsFeed _statistics = new(match, claims, observers);

    /// <summary>The row, the seat and the last message of a client.</summary>
    /// <remarks>
    /// <para>Purpose: A change of the row or the seat starts the client's history again. The side an observer watches as is not part of it.</para>
    /// <para>When to use: Kept by <see cref="Flush"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Reader">The row of the table.</param>
    /// <param name="Own">The seat the client holds.</param>
    /// <param name="LastId">The number of the last message the client has had, which it never sees.</param>
    private sealed record Position(MessageReader Reader, SeatId? Own, int LastId);

    /// <summary>Sends every client what it has not had.</summary>
    /// <remarks>
    /// <para>Purpose: New lines appear when a talk round is stored, in the middle of a turn's planning, and when a turn resolves.</para>
    /// <para>When to use: After every send of views, and after the end of the match.</para>
    /// <para>Expected outcome: Each client with a role has its messages up to date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Flush()
    {
        FlushRecords();
        FlushLive();
    }

    /// <summary>Sends the status of the commanders and the list of players, when they changed.</summary>
    /// <remarks>
    /// <para>Purpose: The two feeds that are sent on a change and on a timer, and not with each view.</para>
    /// <para>When to use: After each event of the loop, and by <see cref="Flush"/>.</para>
    /// <para>Expected outcome: Nothing when nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void FlushLive() => Live?.Poll();

    /// <summary>The feeds that are sent on a change and on a timer.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session add the status and players feeds, which need more of the session than the others.</para>
    /// <para>When to use: Set when the feed is made.</para>
    /// <para>Expected outcome: Null in a feed that has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LiveFeeds? Live { get; init; }

    /// <summary>Sends the messages, words, relations and statistics that a client has not had.</summary>
    /// <remarks>
    /// <para>Purpose: The part of <see cref="Flush"/> that follows the state of the match.</para>
    /// <para>When to use: By <see cref="Flush"/> only.</para>
    /// <para>Expected outcome: Each client has every record it may read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FlushRecords()
    {
        MatchState state = match.State;
        foreach ((SeatId seat, ClientConnection client) in claims.Holders.ToArray())
        {
            if (!observers.Contains(client))
            {
                Feed(client, state, MessageVisibility.ReaderFor(state, false), seat);
            }
        }

        bool humansPlay = state.Seats.Any(seat => seat.CountsAsHuman && seat.IsActive);
        foreach ((ClientConnection client, _) in observers.Watching)
        {
            // A knocked-out player who watches while others still play reads as a player: the option opens no one's direct messages.
            Feed(client, state, MessageVisibility.ReaderFor(state, !humansPlay), claims.SeatOf(client));
        }

        _words.Flush();
        _relations.Flush();
        _statistics.Flush();
    }

    /// <summary>Forgets a client.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back is a new client and gets its history again.</para>
    /// <para>When to use: When a client drops.</para>
    /// <para>Expected outcome: Nothing is remembered of the client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public void Forget(ClientConnection client)
    {
        _positions.Remove(client);
        _words.Forget(client);
        _relations.Forget(client);
        _statistics.Forget(client);
        Live?.Forget(client);
    }

    /// <summary>Sends one client its history or its new lines.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules of the feed to one client.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: The client's position is the last message that was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="state">The match state.</param>
    /// <param name="reader">The row of the table.</param>
    /// <param name="own">The seat the client holds, or null.</param>
    private void Feed(ClientConnection client, MatchState state, MessageReader reader, SeatId? own)
    {
        ImmutableArray<SideMessage> visible = MessageVisibility.VisibleTo(state, reader, own);
        int last = visible.IsEmpty ? 0 : visible[^1].Id;
        if (!_positions.TryGetValue(client, out Position? known) || known.Reader != reader || known.Own != own)
        {
            GameLog.Debug("Sending {0} messages as a whole history", visible.Length);
            Send(client, visible, true);
        }
        else
        {
            ImmutableArray<SideMessage> fresh = [.. visible.Where(message => message.Id > known.LastId)];
            if (fresh.IsEmpty)
            {
                return;
            }

            Send(client, fresh, false);
        }

        _positions[client] = new Position(reader, own, last);
    }

    /// <summary>Cuts messages into parts and sends them.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every part under the size limit.</para>
    /// <para>When to use: By <see cref="Feed"/>.</para>
    /// <para>Expected outcome: Parts of at most <see cref="PartSize"/> lines, with the restart mark on the first part of a history. A history with no message is one empty part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="messages">The messages, oldest first.</param>
    /// <param name="restart">True for a whole history.</param>
    private static void Send(ClientConnection client, ImmutableArray<SideMessage> messages, bool restart)
    {
        if (messages.IsEmpty)
        {
            client.Send(new MessagesUpdate(restart, []));
            return;
        }

        for (int start = 0; start < messages.Length; start += PartSize)
        {
            ImmutableArray<MessageLine> part = [.. messages.Skip(start).Take(PartSize).Select(message => new MessageLine(message.From, message.To, message.Text, message.TurnNumber) { InBattle = message.Battle is not null, FromStandIn = message.FromStandIn })];
            client.Send(new MessagesUpdate(restart && start == 0, part));
        }
    }
}
