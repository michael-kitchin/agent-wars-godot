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
    /// <para>Purpose: Closes the queue, adopts clients that attached too late to be started, then flushes every client after a normal end, disposes them all and waits for the consultations and the battle consultations.</para>
    /// <para>When to use: Once, when the loop ends for any reason.</para>
    /// <para>Expected outcome: No client task or consultation of this session is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queue">The session's queue.</param>
    /// <param name="clients">The attached clients, which this adds the late ones to.</param>
    /// <param name="time">The clock of the limits.</param>
    /// <param name="consultations">The consultations to wait for.</param>
    /// <param name="battling">The battle consultations to wait for.</param>
    /// <param name="endedNormally">Whether the match ended. A cancelled or failed one does not wait for its clients.</param>
    internal static async Task CloseAsync(SessionQueue queue, List<ClientConnection> clients, TimeProvider time, AiConsultations consultations, BattleConsultations battling, bool endedNormally)
    {
        foreach (SessionEvent pending in queue.CompleteAndDrain())
        {
            if (pending is ClientAttached attached)
            {
                clients.Add(attached.Client);
            }
        }

        await Task.WhenAll(clients.Select(async client =>
        {
            if (endedNormally)
            {
                await client.FlushAsync(time).ConfigureAwait(false);
            }

            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
        await consultations.WhenAllAsync().ConfigureAwait(false);
        await battling.WhenAllAsync().ConfigureAwait(false);
    }
}
