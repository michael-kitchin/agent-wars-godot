using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Players;

namespace AgentWars.Godot.Net;

/// <summary>Copies the host's clock and connection facts into the records of the banners.</summary>
/// <remarks>
/// <para>Purpose: Presentation cannot see the host's types, so this adapter copies fields and decides nothing. A goodbye reason maps to the cause of the same name, and two pinned lists of names, one in the Host tests and one in the Presentation tests, fail when a reason is added on one side only.</para>
/// <para>When to use: By the class that keeps the banner strip.</para>
/// <para>Expected outcome: One record for each message, field for field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class WaitingAdapter
{
    /// <summary>Copies a clock message, counting down the time that has passed since it arrived.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends the time left when a clock starts, stops or goes on, and the screen counts it down.</para>
    /// <para>When to use: Each frame that a clock is shown.</para>
    /// <para>Expected outcome: The same total, and the remaining time less the elapsed time while the clock runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The message.</param>
    /// <param name="elapsedMilliseconds">The time since the message was read.</param>
    public static ClockInput Clock(ClockChanged update, long elapsedMilliseconds) => new(
        KindOf(update.Kind),
        (long)update.Total.TotalMilliseconds,
        (long)update.Remaining.TotalMilliseconds - (update.Running ? Math.Max(0, elapsedMilliseconds) : 0),
        update.Running);

    /// <summary>Copies a clock kind.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation has its own copy.</para>
    /// <para>When to use: When a clock or a send-now message arrives.</para>
    /// <para>Expected outcome: The same kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The host's kind.</param>
    public static ClockKindInput KindOf(ClockKind kind) => kind switch
    {
        ClockKind.Beat => ClockKindInput.Beat,
        ClockKind.Offer => ClockKindInput.Offer,
        _ => ClockKindInput.Turn,
    };

    /// <summary>Copies the state of this client's connection.</summary>
    /// <remarks>
    /// <para>Purpose: The reconnecting banner counts attempts, and an end for good says why.</para>
    /// <para>When to use: Each frame, for a joined match.</para>
    /// <para>Expected outcome: Connected while connecting or signed in, Reconnecting with the attempt, or Ended with the cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The connection's state.</param>
    /// <param name="goodbye">The goodbye that was read before the end, or null.</param>
    public static BannerConnection Connection(RemoteState state, GoodbyeReason? goodbye) => state.Stage switch
    {
        RemoteStage.Reconnecting => new BannerConnection(ConnectionStateInput.Reconnecting, state.Attempt, ReconnectSchedule.Attempts, null),
        RemoteStage.Ended => new BannerConnection(ConnectionStateInput.Ended, 0, ReconnectSchedule.Attempts, EndCause(state, goodbye)),
        _ => new BannerConnection(ConnectionStateInput.Connected, 0, ReconnectSchedule.Attempts, null),
    };

    /// <summary>Says why a connection ended for good.</summary>
    /// <remarks>
    /// <para>Purpose: A goodbye names its reason. Without one, giving up is told from a plain loss.</para>
    /// <para>When to use: When the connection has ended.</para>
    /// <para>Expected outcome: The cause with the reason's name, or a lost connection for a reason this build does not know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The connection's state.</param>
    /// <param name="goodbye">The goodbye that was read, or null.</param>
    public static ConnectionEndCause EndCause(RemoteState state, GoodbyeReason? goodbye) =>
        (goodbye ?? state.Goodbye) is { } reason
            ? Enum.TryParse(reason.ToString(), out ConnectionEndCause named) && named < ConnectionEndCause.GaveUp ? named : ConnectionEndCause.Lost
            : state.End switch
            {
                RemoteEnd.GaveUp => ConnectionEndCause.GaveUp,
                // The host refused the way back, which it does for a seat that it released or removed.
                RemoteEnd.Refused => ConnectionEndCause.Removed,
                _ => ConnectionEndCause.Lost,
            };
}
