using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>Closes a host session.</summary>
/// <remarks>
/// <para>Purpose: Keeps the shutdown out of <see cref="HostSession"/>, which holds the loop.</para>
/// <para>When to use: Once, when the loop of a session ends for any reason.</para>
/// <para>Expected outcome: No client task or consultation of the session is left running.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SessionClosing
{
    /// <summary>Ends the session.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the queue, adopts clients that attached too late to be started, says goodbye to every client and lets the last messages go out, disposes them all and waits for the consultations and the battle consultations. A normal end waits for slow clients. A close that was asked for, a cancelled match or a failed one gives all clients together two seconds.</para>
    /// <para>When to use: Once, when the loop ends for any reason.</para>
    /// <para>Expected outcome: No client task or consultation of this session is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queue">The session's queue.</param>
    /// <param name="clients">The attached clients, which this adds the late ones to.</param>
    /// <param name="time">The clock of the limits.</param>
    /// <param name="consultations">The consultations to wait for.</param>
    /// <param name="battling">The battle consultations to wait for.</param>
    /// <param name="end">How the session ended.</param>
    internal static async Task CloseAsync(SessionQueue queue, List<ClientConnection> clients, TimeProvider time, AiConsultations consultations, BattleConsultations battling, SessionEnd end)
    {
        var gone = new HashSet<ClientConnection>();
        foreach (SessionEvent pending in queue.CompleteAndDrain())
        {
            if (pending is ClientAttached attached)
            {
                // A client that attached too late for the loop was never started, and its last messages would never be written.
                clients.Add(attached.Client);
                attached.Client.Start();
            }
            else if (pending is ClientDropped dropped)
            {
                gone.Add(dropped.Client);
            }
        }

        // A match that did not end by its own rules is over for the clients already, so their wait starts out as the short one.
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(end.Leaving);
        if (!end.EndedNormally)
        {
            await leaving.CancelAsync().ConfigureAwait(false);
        }

        if (end.EndedNormally && end.Handback is { } handback)
        {
            // A connection whose drop was still waiting is dead and goes with no goodbye. The others get their last messages, and then stay open for the next lobby.
            await Task.WhenAll(clients.Where(gone.Contains).Select(client => client.DisposeAsync().AsTask())).ConfigureAwait(false);
            clients.RemoveAll(gone.Contains);
            await Task.WhenAll(clients.Select(client => client.WaitSentAsync(time, leaving.Token))).ConfigureAwait(false);
            await handback([.. clients]).ConfigureAwait(false);
            await consultations.WhenAllAsync().ConfigureAwait(false);
            await battling.WhenAllAsync().ConfigureAwait(false);
            return;
        }

        var goodbye = new Goodbye(end.EndedNormally ? GoodbyeReason.MatchOver : end.StopReason);
        await Task.WhenAll(clients.Select(async client =>
        {
            client.Send(goodbye);
            await client.FlushAsync(time, leaving.Token).ConfigureAwait(false);
            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
        await consultations.WhenAllAsync().ConfigureAwait(false);
        await battling.WhenAllAsync().ConfigureAwait(false);
    }
}
