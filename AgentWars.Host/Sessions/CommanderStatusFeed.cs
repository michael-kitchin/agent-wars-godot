using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends the status of the AI commanders to the clients that may read it.</summary>
/// <remarks>
/// <para>Purpose: A joined client cannot read the host's commander news, so the host tells it the same facts: which model leads each AI seat, its state, its planning time and its cost.</para>
/// <para>When to use: One for each session. The loop calls <see cref="Poll"/> after each event and <see cref="Final"/> just before the end of the match. <see cref="Wake"/> may be called from any thread.</para>
/// <para>Expected outcome: A client gets the whole current status on its first flush and again when a row changes, at most twice a second. The last message of a match holds the final costs. Nothing a prompt, a reply, a key or the set-up of a stand-in that does not play.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="claims">Who holds each seat.</param>
/// <param name="observers">Who watches.</param>
/// <param name="roster">The commanders, whose status board is null when no model leads a seat and nobody reads costs.</param>
/// <param name="time">The session's clock.</param>
/// <param name="wake">Posts a <see cref="FeedWake"/> to the loop, and never blocks.</param>
internal sealed class CommanderStatusFeed(HostedMatch match, SeatClaims claims, Observers observers, CommanderRoster roster, TimeProvider time, Action wake)
{
    private CommanderStatusBoard? Board => roster.Board;

    /// <summary>The shortest time between two messages to the same clients.</summary>
    private static readonly TimeSpan MinimumGap = TimeSpan.FromMilliseconds(500);

    /// <summary>The clients that have had the current status at least once.</summary>
    private readonly HashSet<ClientConnection> _had = [];

    /// <summary>The rows that were last sent to every client, without their planning times.</summary>
    private ImmutableArray<CommanderStatusRow> _sent;

    /// <summary>The time of the last message to every client, or null before the first.</summary>
    private long? _sentAt;

    /// <summary>The timer that wakes the loop when a change had to wait for the gap to pass.</summary>
    private ITimer? _timer;

    /// <summary>Whether a wake-up of the loop is already queued.</summary>
    private int _woken;

    /// <summary>Wakes the loop, because a status changed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a consultation's thread tell the loop without touching a client.</para>
    /// <para>When to use: As the board's change handler. Any thread.</para>
    /// <para>Expected outcome: At most one wake-up is queued at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Wake()
    {
        if (Interlocked.Exchange(ref _woken, 1) == 0)
        {
            wake();
        }
    }

    /// <summary>Notes that the loop has read the wake-up.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the next change queue another.</para>
    /// <para>When to use: When the loop handles a <see cref="FeedWake"/>, before it flushes.</para>
    /// <para>Expected outcome: A later change posts again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Woken() => Interlocked.Exchange(ref _woken, 0);

    /// <summary>Sends what changed, within the limit of twice a second.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every client's Command tab up to date without a flood.</para>
    /// <para>When to use: On the loop, after each event.</para>
    /// <para>Expected outcome: A client that has had nothing gets the whole at once. When rows changed and the gap has passed, every client gets them. A change inside the gap sets a timer, which wakes the loop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Poll()
    {
        if (Board is null)
        {
            return;
        }

        ImmutableArray<CommanderStatusRow> rows = Rows();
        if (rows.IsEmpty)
        {
            return;
        }

        ClientConnection[] audience = Audience();
        bool changed = _sentAt is null || !Same(rows, _sent);
        // Read the clock once: if the thread pauses between two reads, the gap can pass in between and leave a negative wait.
        TimeSpan left = _sentAt is { } at ? MinimumGap - time.GetElapsedTime(at) : TimeSpan.Zero;
        if (changed && left > TimeSpan.Zero)
        {
            Arm(left);
            changed = false;
        }

        foreach (ClientConnection client in audience.Where(candidate => changed || !_had.Contains(candidate)))
        {
            client.Send(new CommanderStatusUpdate(rows));
            _had.Add(client);
        }

        if (changed)
        {
            (_sent, _sentAt) = (rows, time.GetTimestamp());
        }
    }

    /// <summary>Sends the status once more, whatever the limit says.</summary>
    /// <remarks>
    /// <para>Purpose: The results show what each commander cost, so the last costs must arrive before the end of the match.</para>
    /// <para>When to use: On the loop, just before the end message.</para>
    /// <para>Expected outcome: Every client gets the rows again when they differ from the last it had, and the timer is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Final()
    {
        _timer?.Dispose();
        _timer = null;
        if (Board is null || Rows() is not { IsEmpty: false } rows)
        {
            return;
        }

        bool changed = _sentAt is null || !Same(rows, _sent);
        foreach (ClientConnection client in Audience().Where(candidate => changed || !_had.Contains(candidate)))
        {
            client.Send(new CommanderStatusUpdate(rows));
            _had.Add(client);
        }

        (_sent, _sentAt) = (rows, time.GetTimestamp());
    }

    /// <summary>Cancels the timer that waits for the gap to pass.</summary>
    /// <remarks>
    /// <para>Purpose: A session that is cancelled or fails leaves no timer on its clock behind, because <see cref="Final"/> runs only after a normal end.</para>
    /// <para>When to use: Once, when the session's loop ends.</para>
    /// <para>Expected outcome: The timer is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>Forgets that a client has had the status.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back starts with the whole.</para>
    /// <para>When to use: When a client's connection ends or is replaced.</para>
    /// <para>Expected outcome: The next poll sends it the whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client) => _had.Remove(client);

    /// <summary>Makes the rows from the match and the board.</summary>
    private ImmutableArray<CommanderStatusRow> Rows()
    {
        ImmutableArray<CommanderStatus> statuses = Board!.Snapshot();
        DateTimeOffset now = time.GetUtcNow();
        return [.. match.State.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat =>
        {
            CommanderStatus status = statuses.FirstOrDefault(candidate => candidate.Seat == seat.Id) ?? new CommanderStatus(seat.Id, CommanderState.BuiltIn);
            return new CommanderStatusRow(seat.Id, status.State, status.ModelLed, seat.IsStandIn, status.CostUsd, status.Consultations, (long)status.ThinkTime.TotalMilliseconds)
            {
                Model = status.ModelLed ? status.Model : null,
                PlanningMilliseconds = status.PlanningSince is { } since ? (long)Math.Max(0, (now - since).TotalMilliseconds) : null,
                LastConsultAgoMilliseconds = status.LastConsultedAt is { } consulted ? (long)Math.Max(0, (now - consulted).TotalMilliseconds) : null,
                TimedOutTurn = status.TimedOutTurn,
                WaitedMilliseconds = status.Waited is { } waited ? (long)waited.TotalMilliseconds : null,
                NoModel = roster.NamesModelWithoutLeading(seat.Id) ? true : null,
                NoUnitsInBattle = status.NoUnitsInBattle ? true : null,
            };
        })];
    }

    /// <summary>Tells whether two lists of rows say the same, without the clock of a planning seat and the time since a consultation.</summary>
    /// <param name="first">One list.</param>
    /// <param name="second">The other.</param>
    private static bool Same(ImmutableArray<CommanderStatusRow> first, ImmutableArray<CommanderStatusRow> second) =>
        !second.IsDefault && first.Select(row => row with { PlanningMilliseconds = null, LastConsultAgoMilliseconds = null }).SequenceEqual(second.Select(row => row with { PlanningMilliseconds = null, LastConsultAgoMilliseconds = null }));

    /// <summary>Lists the clients that may read it: those that hold a seat or watch.</summary>
    private ClientConnection[] Audience() => [.. claims.Holders.Select(holder => holder.Value).Concat(observers.Watching.Select(entry => entry.Client)).Distinct()];

    /// <summary>Sets the timer that ends the wait for the gap to pass.</summary>
    /// <param name="left">How much of the gap is left, which is more than zero.</param>
    private void Arm(TimeSpan left)
    {
        if (_timer is not null)
        {
            return;
        }

        GameLog.Trace("A commander status change waits for the gap to pass");
        // Started only after it is stored: with almost no wait left it can fire first, and storing it then would block every later timer.
        ITimer timer = time.CreateTimer(_ =>
        {
            _timer = null;
            Wake();
        }, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _timer = timer;
        timer.Change(left, Timeout.InfiniteTimeSpan);
    }
}
