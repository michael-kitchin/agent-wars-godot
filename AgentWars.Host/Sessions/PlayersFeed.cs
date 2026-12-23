using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends the list of players to the clients of a match that people have joined.</summary>
/// <remarks>
/// <para>Purpose: The Players tab needs to know who holds each human seat, who is connected, and whether the client may use the host's controls. A client without a seat gets this list and nothing else about the match.</para>
/// <para>When to use: One for each session. The loop calls <see cref="Poll"/> after each event.</para>
/// <para>Expected outcome: A client gets the whole list on its first poll and again when a row or its control changes. A change in round trips alone is sent at most every 5 seconds, and a timer wakes the loop for it. A match with one person and nobody joined sends nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="parts">What the feed reads.</param>
internal sealed class PlayersFeed(HostedMatch match, PlayersFeedParts parts)
{
    /// <summary>The shortest time between two messages that differ only in round trips.</summary>
    private static readonly TimeSpan RoundTripGap = TimeSpan.FromSeconds(5);

    /// <summary>When each away seat was first seen away, on the session's clock.</summary>
    private readonly Dictionary<SeatId, long> _awaySince = [];

    /// <summary>What each client has had.</summary>
    private readonly Dictionary<ClientConnection, Sent> _sent = [];

    /// <summary>The timer that wakes the loop for the next round-trip update.</summary>
    private ITimer? _timer;

    /// <summary>What a client was last sent.</summary>
    /// <param name="Rows">The rows, with their round trips left out.</param>
    /// <param name="Control">Whether the client had control.</param>
    /// <param name="At">The time of the message.</param>
    /// <param name="Trips">The round trips of that message.</param>
    private sealed record Sent(ImmutableArray<PlayerRow> Rows, bool Control, long At, ImmutableArray<long?> Trips);

    /// <summary>Sends what a client has not had.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the Players tab up to date.</para>
    /// <para>When to use: On the loop, after each event.</para>
    /// <para>Expected outcome: See the class. Clients that left are forgotten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Poll()
    {
        ClientConnection[] clients = [.. parts.Clients().Where(IsJoined)];
        if (clients.Length == 0)
        {
            _sent.Clear();

            // Nobody is here to be sent the rows, but a seat that went away still starts its clock, so the first player back reads the true time.
            _ = Rows();
            return;
        }

        foreach (ClientConnection gone in _sent.Keys.Where(client => !clients.Contains(client)).ToArray())
        {
            _sent.Remove(gone);
        }

        ImmutableArray<PlayerRow> rows = Rows();
        foreach (ClientConnection client in clients)
        {
            bool control = parts.Control.Controls(client, parts.Claims.SeatOf(client), client.IsLocal && parts.Observers.Contains(client));
            ImmutableArray<PlayerRow> bare = [.. rows.Select(row => row with { RoundTripMilliseconds = null, AwayMilliseconds = null })];
            ImmutableArray<long?> trips = [.. rows.Select(row => row.RoundTripMilliseconds)];
            if (_sent.TryGetValue(client, out Sent? had) && had.Rows.SequenceEqual(bare) && had.Control == control && (trips.SequenceEqual(had.Trips) || parts.Time.GetElapsedTime(had.At) < RoundTripGap))
            {
                continue;
            }

            client.Send(new PlayersUpdate(rows, control, parts.Control.Dedicated));
            _sent[client] = new Sent(bare, control, parts.Time.GetTimestamp(), trips);
        }

        Arm();
    }

    /// <summary>Cancels the timer that waits for the next round-trip update.</summary>
    /// <remarks>
    /// <para>Purpose: A session that ends leaves no timer on its clock behind, whichever way it ended.</para>
    /// <para>When to use: Once, when the session's loop ends.</para>
    /// <para>Expected outcome: The timer is gone, and a later poll could arm another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>Forgets what a client has had.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back starts with the whole list.</para>
    /// <para>When to use: When a client's connection ends or is replaced.</para>
    /// <para>Expected outcome: The next poll sends it the whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client) => _sent.Remove(client);

    /// <summary>Tells whether a client takes part in a match that others have joined.</summary>
    /// <param name="client">The client.</param>
    private bool IsJoined(ClientConnection client) => client.PlayerId is not null || parts.Players.Players().Count > 0;

    /// <summary>Makes the rows: one for each seat that a person plays or may play.</summary>
    private ImmutableArray<PlayerRow> Rows()
    {
        IReadOnlyList<PlayerSnapshot> players = parts.Players.Players();
        ImmutableArray<PlayerRow> rows = [.. match.State.Seats.Where(seat => seat.CountsAsHuman).Select(seat =>
        {
            ClientConnection? holder = parts.Claims.Holders.FirstOrDefault(pair => pair.Key == seat.Id).Value;
            PlayerSnapshot? kept = players.FirstOrDefault(player => player.Seat == seat.Id && player.HasToken);
            PlayerPresence presence = holder is not null ? PlayerPresence.Connected : kept is not null ? PlayerPresence.Away : PlayerPresence.Open;
            string? name = presence == PlayerPresence.Open ? null : kept?.Name ?? seat.Nickname;
            return new PlayerRow(seat.Id, name, presence, seat.IsStandIn, !seat.IsActive, holder is not null && (parts.RoundTrips?.Invoke(holder) ?? holder.RoundTrip) is { } trip ? (long)trip.TotalMilliseconds : null)
            {
                CanHandToAi = parts.Handovers?.Invoke() is { } handovers && handovers.Refusal(seat.Id) is null,
                AwayMilliseconds = presence == PlayerPresence.Away ? AwayFor(seat.Id) : null,
            };
        })];
        foreach (SeatId back in _awaySince.Keys.Where(seat => !rows.Any(row => row.Seat == seat && row.Presence == PlayerPresence.Away)).ToArray())
        {
            _awaySince.Remove(back);
        }

        return rows;
    }

    /// <summary>Gives how long a seat's player has been away, noting the time when the seat is first seen away.</summary>
    /// <remarks>
    /// <para>Purpose: A drop is an event that wakes the loop, so the first poll after it is the drop's time on the session's clock.</para>
    /// <para>When to use: When a row is made for an away seat.</para>
    /// <para>Expected outcome: Milliseconds, never negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private long AwayFor(SeatId seat)
    {
        if (!_awaySince.TryGetValue(seat, out long since))
        {
            since = parts.Time.GetTimestamp();
            _awaySince[seat] = since;
        }

        return (long)Math.Max(0, parts.Time.GetElapsedTime(since).TotalMilliseconds);
    }

    /// <summary>Sets the timer that wakes the loop for the next round-trip update.</summary>
    private void Arm()
    {
        if (_timer is not null)
        {
            return;
        }

        _timer = parts.Time.CreateTimer(_ =>
        {
            _timer = null;
            parts.Wake();
        }, null, RoundTripGap, Timeout.InfiniteTimeSpan);
    }
}
