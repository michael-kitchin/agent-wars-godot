namespace AgentWars.Host.Sessions;

/// <summary>The feeds that tell clients how the commanders and the players are doing.</summary>
/// <remarks>
/// <para>Purpose: Groups the two feeds that are sent on a change and on a timer, so that the message feed and the loop treat them as one.</para>
/// <para>When to use: One for each session, in <see cref="MessageFeed.Live"/>.</para>
/// <para>Expected outcome: Each call goes to both feeds, in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="status">The commanders' status.</param>
/// <param name="players">The players.</param>
internal sealed class LiveFeeds(CommanderStatusFeed status, PlayersFeed players)
{
    /// <summary>Sends what changed.</summary>
    public void Poll()
    {
        status.Poll();
        players.Poll();
    }

    /// <summary>Notes that the loop read the wake-up, so that the next change posts another.</summary>
    public void Woken() => status.Woken();

    /// <summary>Sends the last status, whatever the limit says.</summary>
    public void Final() => status.Final();

    /// <summary>Forgets what a client has had.</summary>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client)
    {
        status.Forget(client);
        players.Forget(client);
    }
}
