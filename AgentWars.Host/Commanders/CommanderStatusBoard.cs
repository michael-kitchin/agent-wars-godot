using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Commanders;

/// <summary>Keeps the status of each AI commander and tells the news queue when one changes.</summary>
/// <remarks>
/// <para>Purpose: The session loop sets states, and the threads that run consultations add costs, tool uses and lines. One lock covers them, and every change posts the seat's whole status.</para>
/// <para>When to use: One for each match, made with its news queue and its clock.</para>
/// <para>Expected outcome: Costs are in memory only and start at zero. Tool counts go to zero when a round begins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="news">Where the changes go, or null when nobody reads them, as in a console match.</param>
/// <param name="time">The clock, so a test can move it.</param>
internal sealed class CommanderStatusBoard(CommanderNews? news, TimeProvider time)
{
    /// <summary>Guards the statuses and the noted seats, since consultation threads change them as well as the loop.</summary>
    private readonly Lock _gate = new();

    /// <summary>The last status of each seat that has been reported.</summary>
    private readonly Dictionary<SeatId, CommanderStatus> _seats = [];

    /// <summary>What each seat had cost when its present planning began.</summary>
    /// <remarks>Guarded by the gate. An entry lives from the start of planning to its end, and keeps the cost out of the status that clients receive.</remarks>
    private readonly Dictionary<SeatId, double> _planningCost = [];

    /// <summary>The line that says a model has no tool support, which is shown once for each seat.</summary>
    private readonly HashSet<SeatId> _noToolsNoted = [];

    /// <summary>Sets a seat's state.</summary>
    /// <remarks>
    /// <para>Purpose: A seat started to plan, finished, timed out, was stopped, or is played by the built-in commander.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: The state replaces the old one and keeps the cost and the tool counts. A status with no change posts nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="state">The new state.</param>
    /// <param name="modelLed">Whether a model leads the seat.</param>
    /// <param name="timedOut">The turn and the wait of a time-out.</param>
    /// <param name="model">The identifier of the model that leads the seat, or null for the built-in commander.</param>
    public void Set(SeatId seat, CommanderState state, bool modelLed, (int Turn, TimeSpan Waited)? timedOut = null, string? model = null)
    {
        DateTimeOffset now = time.GetUtcNow();
        Change(seat, old =>
        {
            (TimeSpan added, int counted) = (TimeSpan.Zero, 0);
            if (old.State == CommanderState.Planning && state != CommanderState.Planning)
            {
                (added, counted) = Settle(old, state, now, _planningCost.GetValueOrDefault(seat, old.CostUsd));
                _planningCost.Remove(seat);
            }
            else if (state == CommanderState.Planning && old.State != CommanderState.Planning)
            {
                _planningCost[seat] = old.CostUsd;
            }

            return old with
            {
                State = state,
                ModelLed = modelLed,
                Model = model,
                PlanningSince = state == CommanderState.Planning ? old.PlanningSince ?? now : null,
                TimedOutTurn = timedOut?.Turn,
                Waited = timedOut?.Waited,
                Consultations = old.Consultations + counted,
                LastConsultedAt = counted > 0 ? now : old.LastConsultedAt,
                ThinkTime = old.ThinkTime + added,
            };
        });
    }

    /// <summary>Works out what a finished stretch of planning adds to a seat's counts.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's settle rule as closely as status changes can show it: Ready counts one consultation and its time, a time-out counts only when the cost rose, and anything else counts nothing.</para>
    /// <para>When to use: From <see cref="Set"/>, when a planning seat takes another state.</para>
    /// <para>Expected outcome: The time to add, never negative, and 0 or 1 consultations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="old">The seat's status while it planned.</param>
    /// <param name="next">The state it takes.</param>
    /// <param name="now">The time of the change.</param>
    /// <param name="costAtStart">The seat's cost when planning began.</param>
    private static (TimeSpan Added, int Counted) Settle(CommanderStatus old, CommanderState next, DateTimeOffset now, double costAtStart)
    {
        TimeSpan spent = old.PlanningSince is { } since && now > since ? now - since : TimeSpan.Zero;
        return next switch
        {
            CommanderState.Ready => (spent, 1),
            CommanderState.TimedOut => (spent, old.CostUsd > costAtStart ? 1 : 0),
            _ => (TimeSpan.Zero, 0),
        };
    }

    /// <summary>How long a seat has been planning.</summary>
    /// <remarks>
    /// <para>Purpose: A time-out records the wait.</para>
    /// <para>When to use: When a consultation settled.</para>
    /// <para>Expected outcome: Zero for a seat that is not planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public TimeSpan WaitedBy(SeatId seat)
    {
        lock (_gate)
        {
            return _seats.TryGetValue(seat, out CommanderStatus? status) && status.PlanningSince is { } since ? time.GetUtcNow() - since : TimeSpan.Zero;
        }
    }

    /// <summary>Gives what a seat's commander has used.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper copy the cost, the number of consultations and the thinking time into the file.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: The tally, or null when the board has never heard of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public CommanderTally? TallyOf(SeatId seat)
    {
        lock (_gate)
        {
            return _seats.TryGetValue(seat, out CommanderStatus? status) ? new CommanderTally(status.CostUsd, status.Consultations, status.ThinkTime) : null;
        }
    }

    /// <summary>Sets the starting tally of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the cost, the consultation count and the thinking time of a loaded match forward, so that the commander adds to them.</para>
    /// <para>When to use: Once for each seat, before its first consultation.</para>
    /// <para>Expected outcome: The seat's status holds the tally, and one status is posted when it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="tally">The values to start from.</param>
    public void Seed(SeatId seat, CommanderTally tally)
    {
        ArgumentNullException.ThrowIfNull(tally);
        Change(seat, old => old with { CostUsd = tally.CostUsd, Consultations = tally.Consultations, ThinkTime = tally.ThinkTime });
    }

    /// <summary>Reads what a seat's model has cost so far.</summary>
    /// <remarks>
    /// <para>Purpose: The statistics record each seat's cost after every resolved turn.</para>
    /// <para>When to use: From the session loop, when a turn resolves.</para>
    /// <para>Expected outcome: The cost in US dollars, 0 for a seat the board does not know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public double CostOf(SeatId seat)
    {
        lock (_gate)
        {
            return _seats.TryGetValue(seat, out CommanderStatus? status) ? status.CostUsd : 0;
        }
    }

    /// <summary>Adds the cost of an answered call.</summary>
    /// <remarks>
    /// <para>Purpose: The cost readout.</para>
    /// <para>When to use: From the thread that ran the call.</para>
    /// <para>Expected outcome: The seat's cost goes up. A call that reported none adds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="cost">The cost, or null.</param>
    public void AddCost(SeatId seat, double? cost)
    {
        if (cost is { } amount and > 0)
        {
            Change(seat, old => old with { CostUsd = old.CostUsd + amount });
        }
    }

    /// <summary>Counts a tool use.</summary>
    /// <remarks>
    /// <para>Purpose: The tool group counts.</para>
    /// <para>When to use: From the thread that ran the tool.</para>
    /// <para>Expected outcome: The group's count goes up by one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="groupId">The group.</param>
    public void ToolUsed(SeatId seat, string groupId) =>
        Change(seat, old => old with { ToolCounts = old.ToolCounts.SetItem(groupId, old.ToolCounts.GetValueOrDefault(groupId) + 1) });

    /// <summary>Starts a round of consultations.</summary>
    /// <remarks>
    /// <para>Purpose: The tool counts go to zero when the first commander of a round starts, as in the reference.</para>
    /// <para>When to use: On the session loop, when a turn's first model consultation starts.</para>
    /// <para>Expected outcome: Every seat's tool counts are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void BeginRound()
    {
        foreach (SeatId seat in Seats())
        {
            Change(seat, old => old.ToolCounts.IsEmpty ? old : old with { ToolCounts = ImmutableDictionary<string, int>.Empty });
        }
    }

    /// <summary>Whether the error lines and the stop sentences also go to the program's log.</summary>
    /// <remarks>
    /// <para>Purpose: A console or dedicated host has no screen that reads the news, so a bad key, no credits or a time-out would pass unseen. The texts are fixed sentences that were redacted where they were made.</para>
    /// <para>When to use: Set for a board that no screen reads. The client and its guests read the news and leave it off.</para>
    /// <para>Expected outcome: Each error line and each stop sentence is logged once, and still posted to the news.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool LogsFailures { get; init; }

    /// <summary>Writes a line of the activity log.</summary>
    /// <remarks>
    /// <para>Purpose: Retries, time-outs, credits and the summary of a plan.</para>
    /// <para>When to use: From any thread. The text holds no prompt, reply, message or key.</para>
    /// <para>Expected outcome: The line waits in the news queue, stamped with the clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat, or null for a line that belongs to none.</param>
    /// <param name="text">The text.</param>
    /// <param name="isError">Whether it is an error line.</param>
    public void Line(SeatId? seat, string text, bool isError)
    {
        if (seat is { } own && text == AgentWars.Core.Consultations.Consultation.NoToolsText)
        {
            lock (_gate)
            {
                if (!_noToolsNoted.Add(own))
                {
                    return;
                }
            }
        }

        if (LogsFailures && isError)
        {
            GameLog.Info("Commander of seat {0}: {1}", seat is { } logged ? logged.Number : "none", text);
        }

        news?.Post(new CommanderNewsItem(CommanderNewsKind.Line, time.GetUtcNow()) { Seat = seat, Text = text, IsError = isError });
    }

    /// <summary>Says why planning stopped.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes one sentence when a stop aborted a call.</para>
    /// <para>When to use: On the session loop, only when a call was ended.</para>
    /// <para>Expected outcome: One item of the Stopped kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    public void Stopped(string sentence)
    {
        if (LogsFailures)
        {
            GameLog.Info("{0}", sentence);
        }

        news?.Post(new CommanderNewsItem(CommanderNewsKind.Stopped, time.GetUtcNow()) { Text = sentence });
    }

    /// <summary>Copies the seats that have a status.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a change go over every seat without holding the lock while each seat is changed.</para>
    /// <para>When to use: Before a change that applies to every seat, such as the start of a round.</para>
    /// <para>Expected outcome: A new list of the seats, taken under the lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private List<SeatId> Seats()
    {
        lock (_gate)
        {
            return [.. _seats.Keys];
        }
    }

    /// <summary>Edits a seat's status and posts it when it changed.</summary>
    /// <remarks>
    /// <para>Purpose: The one path for every change, so each is made and posted under the lock and reaches the client in order.</para>
    /// <para>When to use: From every public change of the board, on any thread.</para>
    /// <para>Expected outcome: The edited status is stored and posted as a Status item. A seat seen for the first time starts from the built-in commander, and an edit that changes nothing on a known seat posts nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">Makes the new status from the old one.</param>
    private void Change(SeatId seat, Func<CommanderStatus, CommanderStatus> edit)
    {
        lock (_gate)
        {
            CommanderStatus old = _seats.GetValueOrDefault(seat) ?? new CommanderStatus(seat, CommanderState.BuiltIn);
            CommanderStatus changed = edit(old);
            if (changed == old && _seats.ContainsKey(seat))
            {
                return;
            }

            _seats[seat] = changed;

            // Posted under the lock, so two threads' changes reach the client in the order they were made. The news takes only its own lock.
            news?.Post(new CommanderNewsItem(CommanderNewsKind.Status, time.GetUtcNow()) { Seat = seat, Status = changed });
        }

        // Outside the lock, so that whoever listens can never block a consultation's thread.
        Changed?.Invoke();
    }

    /// <summary>Says whether a seat has no units left in the battle that it fights.</summary>
    /// <remarks>
    /// <para>Purpose: The commander's tab then says "No units left in this battle."</para>
    /// <para>When to use: When a battle consultation starts or ends.</para>
    /// <para>Expected outcome: The seat's status holds the flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="none">Whether it has no units left.</param>
    public void NoUnits(SeatId seat, bool none) => Change(seat, old => old with { NoUnitsInBattle = none });

    /// <summary>Gives the status of every seat that the board has heard of.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session tell joined clients what the Command tab shows, and what each commander has cost.</para>
    /// <para>When to use: By the session, when <see cref="Changed"/> was raised and when the match ends.</para>
    /// <para>Expected outcome: The seats in seat order, each with its latest status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderStatus> Snapshot()
    {
        lock (_gate)
        {
            return [.. _seats.Values.OrderBy(status => status.Seat.Number)];
        }
    }

    /// <summary>Raised on the thread that changed a status, after the change.</summary>
    /// <remarks>
    /// <para>Purpose: Wakes the session, which reads <see cref="Snapshot"/> on its own loop.</para>
    /// <para>When to use: Set once by the session, before its first consultation. The handler must not block.</para>
    /// <para>Expected outcome: One call for each change, from any thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action? Changed { get; set; }
}
