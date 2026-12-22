namespace AgentWars.Host.Sessions;

/// <summary>Moves a started connection into another session's queue.</summary>
/// <remarks>
/// <para>Purpose: The one place that fixes the order of a move: the new queue gets the connection's attach event first, and only then does the connection post there, so that no event of it can reach the new queue before its attach.</para>
/// <para>When to use: By a hosted game, when it moves its connections between the lobby, the match and the room that waits after a match.</para>
/// <para>Expected outcome: The connection posts to the new queue from now on.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
/// </remarks>
internal static class QueueHandover
{
    /// <summary>Moves one connection.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: For each connection, after its old session decided to let it go.</para>
    /// <para>Expected outcome: True when the new queue took the connection. False when that queue was closed, and the connection stays where it was.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
    /// </remarks>
    /// <param name="queue">The new session's queue.</param>
    /// <param name="client">The connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    public static async Task<bool> AdoptAsync(SessionQueue queue, ClientConnection client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(client);
        if (!await queue.TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        client.Retarget(queue);
        return true;
    }
}
