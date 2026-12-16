using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends every client the side statistics that its seat may see.</summary>
/// <remarks>
/// <para>Purpose: Works like <see cref="RelationsFeed"/>: it remembers what each client has and sends only what is new or changed, and a whole history to a client that has none. It differs in that the history is filtered for each client (<see cref="StatisticsVisibility"/>), so it sends a whole history again when a client's visibility changes: when it gains or changes a seat, starts observing, or the match ends.</para>
/// <para>When to use: One for a session, flushed with the message feed, after the <see cref="RelationsFeed"/>, so a client that redraws on a statistics update already has that turn's relations.</para>
/// <para>Expected outcome: Each client has every record it may see, in parts of at most 200 records of both kinds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match whose statistics are sent.</param>
/// <param name="claims">The seats and their holders.</param>
/// <param name="observers">The clients that observe.</param>
internal sealed class StatisticsFeed(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>The most records in one update.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps an update far under the limit of a socket line.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: Two hundred.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartRecords = 200;

    /// <summary>What decided a client's filter, and what it was sent.</summary>
    /// <remarks>
    /// <para>Purpose: A changed key means a whole history again.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record Sent(SeatId? Own, bool Observer, bool Ended, StatisticsHistory History);

    /// <summary>What each client has been sent.</summary>
    /// <remarks>
    /// <para>Purpose: The next flush sends the difference.</para>
    /// <para>When to use: By <see cref="Flush"/> and <see cref="Forget"/>.</para>
    /// <para>Expected outcome: One entry for each client that has had a send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<ClientConnection, Sent> _sent = [];

    /// <summary>Sends each client what is new for it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the clients' charts current.</para>
    /// <para>When to use: After the relations feed has flushed.</para>
    /// <para>Expected outcome: Nothing for a client that already has everything it may see.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Flush()
    {
        MatchState state = match.State;
        HashSet<ClientConnection> clients = [.. claims.Holders.Select(holder => holder.Value), .. observers.Watching.Select(entry => entry.Client)];
        foreach (ClientConnection client in clients)
        {
            SeatId? own = claims.SeatOf(client);
            bool observer = observers.Contains(client);
            bool ended = state.Phase == MatchPhase.Ended;
            StatisticsHistory visible = StatisticsVisibility.For(state, own, observer);
            bool first = !_sent.TryGetValue(client, out Sent? had) || had.Own != own || had.Observer != observer || had.Ended != ended;
            if (!first && had!.History == visible)
            {
                continue;
            }

            StatisticsHistory fresh = first ? visible : Changed(had!.History, visible);
            _sent[client] = new Sent(own, observer, ended, visible);
            if (fresh.Count == 0 && !first)
            {
                continue;
            }

            GameLog.Debug("Sending {0} statistics records, {1}", fresh.Count, first ? "a whole history" : "the new ones");
            Send(client, fresh, first);
        }
    }

    /// <summary>Forgets a client that dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back gets a whole history.</para>
    /// <para>When to use: When a client drops.</para>
    /// <para>Expected outcome: The next flush for it is whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public void Forget(ClientConnection client) => _sent.Remove(client);

    /// <summary>Finds the records that are new or changed.</summary>
    /// <remarks>
    /// <para>Purpose: Sends only the difference.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: The records of the current history that the old one lacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StatisticsHistory Changed(StatisticsHistory had, StatisticsHistory current)
    {
        HashSet<SideStatistics> sides = [.. had.Sides];
        HashSet<HexesTaken> taken = [.. had.Taken];
        return new StatisticsHistory
        {
            Sides = [.. current.Sides.Where(row => !sides.Contains(row))],
            Taken = [.. current.Taken.Where(row => !taken.Contains(row))],
        };
    }

    /// <summary>Sends records in parts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each message small. A restart goes on the first part only, and an empty whole history is one empty restart.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: One update for each 200 records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void Send(ClientConnection client, StatisticsHistory records, bool restart)
    {
        List<object> all = [.. records.Sides.Cast<object>(), .. records.Taken.Cast<object>()];
        if (all.Count == 0)
        {
            client.Send(new StatisticsUpdate(restart));
            return;
        }

        for (int start = 0; start < all.Count; start += PartRecords)
        {
            object[] part = [.. all.Skip(start).Take(PartRecords)];
            client.Send(new StatisticsUpdate(restart && start == 0)
            {
                Sides = [.. part.OfType<SideStatistics>()],
                Taken = [.. part.OfType<HexesTaken>()],
            });
        }
    }
}
