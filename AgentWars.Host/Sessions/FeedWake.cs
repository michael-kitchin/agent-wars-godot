namespace AgentWars.Host.Sessions;

/// <summary>Tells the session's loop that a live feed may have something to send.</summary>
/// <remarks>
/// <para>Purpose: A commander's status changes on the thread of its consultation, and a timer runs out on its own thread. Neither may touch the state or a client, so each posts this event and the loop reads the facts itself.</para>
/// <para>When to use: Posted by <see cref="CommanderStatusFeed"/> and <see cref="PlayersFeed"/>, never with a payload.</para>
/// <para>Expected outcome: The loop flushes the live feeds after it handles the event.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record FeedWake : SessionEvent;
