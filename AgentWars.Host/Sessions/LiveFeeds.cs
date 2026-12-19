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

    /// <summary>Cancels the timers of both feeds.</summary>
    /// <remarks>
    /// <para>Purpose: The close of a session must not leave a timer waiting on its clock. A test that gives a session a manual clock must still move that clock by hand until the session is closed, because the close gives clients a grace period on the same clock. That, and not these timers, is what holds such a session open.</para>
    /// <para>When to use: Once, when the loop ends.</para>
    /// <para>Expected outcome: No timer of the feeds is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        status.Stop();
        players.Stop();
    }

    /// <summary>Forgets what a client has had.</summary>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client)
    {
        status.Forget(client);
        players.Forget(client);
    }
}
