using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends every human client the history of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Works like <see cref="WordsFeed"/>: it remembers the history each client has and sends only what changed since, and a whole history to a client that has none. The records are the AI commanders' own, so only clients that hold a seat or observe get them, and no AI side reads them.</para>
/// <para>When to use: One for a session, flushed with the message feed.</para>
/// <para>Expected outcome: Each human client has every record, in parts of at most 200 records of all kinds. A record that changed is sent again and replaces the old one at the client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match whose history is sent.</param>
/// <param name="claims">The seats and their holders.</param>
/// <param name="observers">The clients that observe.</param>
internal sealed class RelationsFeed(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>The most records in one update.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps an update at about 140 KB, far under the limit of a socket line.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: Two hundred.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartRecords = 200;

    /// <summary>The relations history each client has had, compared with the current one to find what to send.</summary>
    private readonly Dictionary<ClientConnection, RelationsHistory> _sent = [];

    /// <summary>Sends each client what it has not had.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the history with what the client has and sends the difference.</para>
    /// <para>When to use: After every view that the session sends.</para>
    /// <para>Expected outcome: Each human client has every record once, and again when it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Flush()
    {
        HashSet<ClientConnection> clients = [.. claims.Holders.Select(holder => holder.Value), .. observers.Watching.Select(entry => entry.Client)];
        foreach (ClientConnection client in clients)
        {
            RelationsHistory current = Visible(claims.SeatOf(client));
            bool first = !_sent.TryGetValue(client, out RelationsHistory? had);
            if (!first && ReferenceEquals(had, current))
            {
                continue;
            }

            RelationsHistory fresh = first ? current : Changed(had!, current);
            _sent[client] = current;
            if (fresh.Count == 0 && !first)
            {
                continue;
            }

            GameLog.Debug("Sending {0} relation records, {1}", fresh.Count, first ? "a whole history" : "the new ones");
            Send(client, fresh, first);
        }
    }

    /// <summary>Forgets what a client has had.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back starts with the whole history.</para>
    /// <para>When to use: When a client's connection ends.</para>
    /// <para>Expected outcome: The next flush after a new connection sends everything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client) => _sent.Remove(client);

    /// <summary>The history that was read last for the clients that read none of a stand-in's agreements, and what it came from, so that an unchanged state gives the same object.</summary>
    private (RelationsHistory Whole, bool Ended, int Hidden, RelationsHistory Shown)? _shown;

    /// <summary>The history that was read last for each seat whose person plays it again, with what it came from.</summary>
    private readonly Dictionary<SeatId, (RelationsHistory Whole, bool Ended, int Hidden, RelationsHistory Shown)> _shownToReturned = [];

    /// <summary>Reads the history that a client may see now.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out what the stand-in commander recorded for a person until the match has ended, except that a person who has the seat back reads the agreements that their own stand-in made. It keeps the same object while nothing changed, so that the feed can skip its comparison.</para>
    /// <para>When to use: At each flush, for each client.</para>
    /// <para>Expected outcome: The visible history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that the client holds, or null for an observer.</param>
    private RelationsHistory Visible(SeatId? seat)
    {
        AgentWars.Core.State.MatchState state = match.State;
        bool ended = state.Phase == AgentWars.Core.State.MatchPhase.Ended;
        int hidden = state.Seats.Count(candidate => StandIns.StandInPrivacy.Hides(state, candidate));
        (RelationsHistory Whole, bool Ended, int Hidden, RelationsHistory Shown)? known = seat is { } own ? _shownToReturned.GetValueOrDefault(own) : _shown;
        if (known is { } kept && ReferenceEquals(kept.Whole, state.Relations) && kept.Ended == ended && kept.Hidden == hidden)
        {
            return kept.Shown;
        }

        RelationsHistory shown = StandIns.StandInPrivacy.Visible(state, state.Relations, seat);
        if (seat is { } holder)
        {
            _shownToReturned[holder] = (state.Relations, ended, hidden, shown);
        }
        else
        {
            _shown = (state.Relations, ended, hidden, shown);
        }

        return shown;
    }

    /// <summary>Finds the records that are new or changed.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each list with the one the client has.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: A history of the records that the client does not have.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="had">What the client has.</param>
    /// <param name="current">The history now.</param>
    /// <returns>The difference.</returns>
    private static RelationsHistory Changed(RelationsHistory had, RelationsHistory current) => new()
    {
        Stances = Fresh(had.Stances, current.Stances),
        Agreements = Fresh(had.Agreements, current.Agreements),
        Versions = Fresh(had.Versions, current.Versions),
        Verdicts = Fresh(had.Verdicts, current.Verdicts),
        Attacks = Fresh(had.Attacks, current.Attacks),
        Postures = Fresh(had.Postures, current.Postures),
    };

    /// <summary>Finds the records of one list that the client does not have.</summary>
    /// <remarks>
    /// <para>Purpose: A list that is the same array needs no comparison.</para>
    /// <para>When to use: By <see cref="Changed"/>.</para>
    /// <para>Expected outcome: The new or changed records, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="had">The list the client has.</param>
    /// <param name="current">The list now.</param>
    /// <returns>The records.</returns>
    private static ImmutableArray<T> Fresh<T>(ImmutableArray<T> had, ImmutableArray<T> current)
    {
        if (current.IsDefaultOrEmpty || had == current)
        {
            return [];
        }

        HashSet<T> known = had.IsDefault ? [] : [.. had];
        return [.. current.Where(record => !known.Contains(record))];
    }

    /// <summary>Sends the records in parts.</summary>
    /// <remarks>
    /// <para>Purpose: A part holds at most 200 records of all kinds, in the order stances, agreements, versions, verdicts, attacks and postures.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: One update for each part, the first with the restart flag when the history is whole, and one empty update for an empty whole history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="records">The records.</param>
    /// <param name="restart">Whether this is a whole history.</param>
    private static void Send(ClientConnection client, RelationsHistory records, bool restart)
    {
        List<object> all = [.. records.Stances.Cast<object>(), .. records.Agreements.Cast<object>(), .. records.Versions.Cast<object>(), .. records.Verdicts.Cast<object>(), .. records.Attacks.Cast<object>(), .. records.Postures.Cast<object>()];
        if (all.Count == 0)
        {
            client.Send(new RelationsUpdate(restart));
            return;
        }

        for (int start = 0; start < all.Count; start += PartRecords)
        {
            object[] part = [.. all.Skip(start).Take(PartRecords)];
            client.Send(new RelationsUpdate(restart && start == 0)
            {
                Stances = [.. part.OfType<StanceEntry>()],
                Agreements = [.. part.OfType<AgreementEntry>()],
                Versions = [.. part.OfType<AgreementVersion>()],
                Verdicts = [.. part.OfType<AgreementVerdict>()],
                Attacks = [.. part.OfType<AgreementAttack>()],
                Postures = [.. part.OfType<PostureEntry>()],
            });
        }
    }
}
