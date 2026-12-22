using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>Tells clients about one clock when it changes.</summary>
/// <remarks>
/// <para>Purpose: Sends a clock message when a clock starts, stops, goes on, ends or is cleared, and never in between, since a client counts down by itself.</para>
/// <para>When to use: One for each clock, called from the reconcile step of the loop.</para>
/// <para>Expected outcome: Nothing is sent for a clock that never ran, so a match with the timer off sends no clock message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="kind">Which clock this reports.</param>
/// <param name="clock">The countdown that it watches.</param>
internal sealed class ClockReport(ClockKind kind, SessionClock clock)
{
    /// <summary>What was last sent: whether the clock was active, whether it ran and its total.</summary>
    /// <remarks>
    /// <para>Purpose: A message goes out only when this changes.</para>
    /// <para>When to use: Read and set by <see cref="Publish"/>.</para>
    /// <para>Expected outcome: Null before the first look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (bool Active, bool Running, long Total)? _sent;

    /// <summary>Who was told last.</summary>
    /// <remarks>
    /// <para>Purpose: The message that clears a clock goes to those who were told of it, also when the thing that chose them has ended.</para>
    /// <para>When to use: Set by <see cref="Publish"/>.</para>
    /// <para>Expected outcome: Empty before the first message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private List<ClientConnection> _told = [];

    /// <summary>The message that describes the clock now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client that attaches while the clock runs learn of it.</para>
    /// <para>When to use: By <see cref="HostClocks"/> when a client attaches or takes a seat.</para>
    /// <para>Expected outcome: Null when no clock of this kind is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClockUpdate? Current => clock.Active ? new ClockUpdate(kind, (long)clock.Total.TotalMilliseconds, (long)clock.Remaining.TotalMilliseconds, clock.Running) : null;

    /// <summary>Sends a message if the clock has changed since the last one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every client that may see the clock up to date.</para>
    /// <para>When to use: Once for each pass of the loop.</para>
    /// <para>Expected outcome: One message to each client of <paramref name="audience"/>, or, when the clock was cleared, to those who were told of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="audience">The clients that may see this clock now. It is read only when something changed.</param>
    public void Publish(Func<IEnumerable<ClientConnection>> audience)
    {
        var now = (clock.Active, clock.Running, clock.Total.Ticks);
        if (_sent == now)
        {
            return;
        }

        bool wasActive = _sent?.Active ?? false;
        _sent = now;
        if (!clock.Active && !wasActive)
        {
            return;
        }

        ClockUpdate update = Current ?? new ClockUpdate(kind, 0, 0, false);
        List<ClientConnection> targets = clock.Active ? [.. audience().Distinct()] : _told;
        foreach (ClientConnection client in targets)
        {
            client.Send(update);
        }

        _told = targets;
    }
}
