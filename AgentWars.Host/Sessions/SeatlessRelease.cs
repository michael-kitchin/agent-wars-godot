using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Lets go of a signed-in client that holds no seat in a running match.</summary>
/// <remarks>
/// <para>Purpose: A player who signed in and takes no seat only uses a connection, and the host has room for twelve. After two minutes without a seat the host says goodbye to the player. The player may sign in again.</para>
/// <para>When to use: One for each session. The loop calls <see cref="Check"/> on each pass. A client of this process and a connection that did not sign in are never released.</para>
/// <para>Expected outcome: A client that holds a seat, or watches, is never released, and its wait starts again if it gives the seat up. The wait runs on the session's clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="claims">Who holds each seat.</param>
/// <param name="clients">The attached clients.</param>
/// <param name="time">The session's clock.</param>
/// <param name="wake">Posts a wake-up to the loop, and never blocks.</param>
internal sealed class SeatlessRelease(SeatClaims claims, Func<IReadOnlyList<ClientConnection>> clients, TimeProvider time, Action wake)
{
    /// <summary>How long a signed-in client may stay without a seat.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    /// <summary>When each waiting client began to wait, and the timer that wakes the loop for it.</summary>
    private readonly Dictionary<ClientConnection, (long Since, ITimer Timer)> _waiting = [];

    /// <summary>Starts, stops and ends the waits.</summary>
    /// <remarks>
    /// <para>Purpose: Brings the waits in line with who holds a seat now.</para>
    /// <para>When to use: On the loop, on each pass.</para>
    /// <para>Expected outcome: A seatless client is released with <see cref="GoodbyeReason.NoSeat"/> once the limit has passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Check()
    {
        IReadOnlyList<ClientConnection> attached = clients();
        foreach (ClientConnection gone in _waiting.Keys.Where(client => !attached.Contains(client) || claims.SeatOf(client) is not null).ToArray())
        {
            Stop(gone);
        }

        foreach (ClientConnection client in attached.Where(candidate => candidate.PlayerId is not null && !candidate.IsLocal && claims.SeatOf(candidate) is null))
        {
            if (!_waiting.TryGetValue(client, out (long Since, ITimer Timer) wait))
            {
                _waiting[client] = (time.GetTimestamp(), time.CreateTimer(_ => wake(), null, Limit, Timeout.InfiniteTimeSpan));
            }
            else if (time.GetElapsedTime(wait.Since) >= Limit)
            {
                GameLog.Info("A client with no seat is let go");
                Stop(client);
                client.Retire(new Goodbye(GoodbyeReason.NoSeat));
            }
        }
    }

    /// <summary>Cancels every wait.</summary>
    /// <remarks>
    /// <para>Purpose: A session that ends leaves no timer on its clock.</para>
    /// <para>When to use: Once, when the loop ends.</para>
    /// <para>Expected outcome: No timer is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        foreach (ClientConnection client in _waiting.Keys.ToArray())
        {
            Stop(client);
        }
    }

    /// <summary>Ends one client's wait.</summary>
    /// <param name="client">The client.</param>
    private void Stop(ClientConnection client)
    {
        if (_waiting.Remove(client, out (long Since, ITimer Timer) wait))
        {
            wait.Timer.Dispose();
        }
    }
}
