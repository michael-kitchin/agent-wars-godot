using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions;

/// <summary>Tracks how the consultations of a turn relate to the battles that open it.</summary>
/// <remarks>
/// <para>Purpose: In the reference the AI sides plan a turn while an offered battle is open, and the battle waits for them. This holds whether the consultations of the turn are due and whether they run beside an open battle or after it, whether planning has opened for the human seats, and whether the battle must still wait for a plan.</para>
/// <para>When to use: One for each session. The turn cycle notes each turn's consultations here, and asks it before it begins them, before it plays a beat and before it opens planning.</para>
/// <para>Expected outcome: One answer for each question, with no other state to keep in step. A turn's consultations begin at once when it opens with a battle, and after the battle when a human started it during planning.</para>
/// <para>Exceptions: An argument null exception when a delegate is missing.</para>
/// </remarks>
/// <param name="loaded">Whether the match was loaded, so that its first consultations wait for the battles that were open.</param>
/// <param name="battleBusy">Whether a battle is open or waiting.</param>
/// <param name="battleOpen">Whether a battle is open.</param>
/// <param name="pending">The seats whose answer for the turn is awaited.</param>
/// <param name="isActive">Whether a seat is still in the match.</param>
internal sealed class TurnOpening(bool loaded, Func<bool> battleBusy, Func<bool> battleOpen, Func<IReadOnlySet<SeatId>> pending, Func<SeatId, bool> isActive)
{
    /// <summary>Whether the first notice of consultations belongs to a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match runs its first consultations after the battles that were open, until a load can tell the two cases apart.</para>
    /// <para>When to use: Read and cleared by <see cref="NoteDue"/>.</para>
    /// <para>Expected outcome: True until the first notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _loaded = loaded;

    /// <summary>Whether the consultations of the turn are due.</summary>
    /// <remarks>
    /// <para>Purpose: A due turn has not asked its AI sides yet, so no answer for it can arrive.</para>
    /// <para>When to use: Read by the turn cycle and by the event loop.</para>
    /// <para>Expected outcome: True from <see cref="NoteDue"/> until <see cref="Began"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Due { get; private set; }

    /// <summary>Whether the due consultations wait until the battles have ended.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that a human started during planning, and a loaded match, keep the order in which the AI sides plan after the battle.</para>
    /// <para>When to use: Read with <see cref="Due"/>.</para>
    /// <para>Expected outcome: False when the consultations run beside the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AfterBattle { get; private set; }

    /// <summary>Whether this turn's consultations were noted while a battle held the turn open.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a turn that opened with a battle from one that did not, for what the match file keeps.</para>
    /// <para>When to use: Read when the match is written.</para>
    /// <para>Expected outcome: True from <see cref="NoteDue"/> of such a turn to the next one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OpenedWithBattle { get; private set; }

    /// <summary>Whether planning is open for the human seats.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="TryOpenPlanning"/> fires once for each opening of planning.</para>
    /// <para>When to use: Read by the turn cycle.</para>
    /// <para>Expected outcome: False while consultations are due or a battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _planningIsOpen;

    /// <summary>How many times planning has opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read that planning opens once for each opening, with no log line.</para>
    /// <para>When to use: Read by tests.</para>
    /// <para>Expected outcome: Counts up by one for each opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int PlanningOpenings { get; private set; }

    /// <summary>Whether the open battle must wait for an AI side's plan for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses a beat while the sides are asked, and the battle's own talk and consultations start only after the last answer. The network session reads it to start a beat clock only when it is false.</para>
    /// <para>When to use: Read before a beat is asked or resolved.</para>
    /// <para>Expected outcome: True only while a battle is open and some active seat is pending. A seat that is out of the match, or no longer an AI seat, never counts, because it leaves the pending set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WaitsForTurnPlans => battleOpen() && AwaitsAnswers;

    /// <summary>Whether an AI side that was asked about the turn has not answered yet.</summary>
    /// <remarks>
    /// <para>Purpose: A player can leave the battle that opened the turn while the sides still plan. Nothing waits for them then, and the match file must still hold the state from before their plans.</para>
    /// <para>When to use: By <see cref="WaitsForTurnPlans"/>, and by the keeper through its source of plans.</para>
    /// <para>Expected outcome: True while some active seat is pending, with or without a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AwaitsAnswers => pending().Any(isActive.Invoke);

    /// <summary>Notes that the consultations of a turn are due.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a turn's opening. The consultations begin at once beside an open battle, and after the battles for a loaded match or a battle that a human started.</para>
    /// <para>When to use: When a turn opens, when a match starts, and when a battle starts during planning.</para>
    /// <para>Expected outcome: The turn is due, and planning is closed until the last battle has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="afterBattle">Whether the consultations wait for the battles whatever the battle state is.</param>
    public void NoteDue(bool afterBattle)
    {
        bool busy = battleBusy();
        bool restored = _loaded && Restored is not null;
        AfterBattle = !restored && busy && (afterBattle || _loaded);
        OpenedWithBattle = restored || (busy && !AfterBattle);
        _loaded = false;
        Due = true;
        _planningIsOpen = false;
    }

    /// <summary>The plans that a load brought back for the open turn, until the consultations take them.</summary>
    /// <remarks>
    /// <para>Purpose: A match loaded in a battle that opened the turn keeps the plans that were made there and asks only the other seats.</para>
    /// <para>When to use: Set once by a load, read and cleared by <see cref="TakeRestored"/>.</para>
    /// <para>Expected outcome: Null in every other case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlans? Restored { get; set; }

    /// <summary>Hands out the restored plans once.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations put the plans back when they begin.</para>
    /// <para>When to use: When the due consultations begin.</para>
    /// <para>Expected outcome: The plans the first time, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlans? TakeRestored()
    {
        TurnPlans? plans = Restored;
        Restored = null;
        return plans;
    }

    /// <summary>Notes, before the new turn is written, whether it opens with a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The write that starts a turn must already say that the turn opens with a battle, so that a load from it plans beside the battle. <see cref="NoteDue"/> repeats the answer later.</para>
    /// <para>When to use: When a turn resolved, before its state is written.</para>
    /// <para>Expected outcome: <see cref="OpenedWithBattle"/> is true while a battle is open or waiting, and for a load that brought plans back. A load without plans keeps its old order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ExpectTurn() => OpenedWithBattle = Restored is not null || (battleBusy() && !_loaded);

    /// <summary>Tells whether the due consultations may begin now.</summary>
    /// <remarks>
    /// <para>Purpose: Beside an open battle they begin at once, and after one they wait for it.</para>
    /// <para>When to use: Once each time the turn cycle resumes.</para>
    /// <para>Expected outcome: True when they are due and nothing holds them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShouldBegin() => Due && (!AfterBattle || !battleBusy());

    /// <summary>Notes that the due consultations have begun.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the due state.</para>
    /// <para>When to use: Just before the consultations are begun.</para>
    /// <para>Expected outcome: The turn is no longer due.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Began() => Due = false;

    /// <summary>Tells whether the AI seats of a seat that is asked again may be asked now.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is never asked for its turn while its beat is being asked. It is asked at once when no battle is open or the gate is closed, and otherwise when planning opens.</para>
    /// <para>When to use: When a seat becomes an AI seat or is asked again.</para>
    /// <para>Expected outcome: True when the seat may be asked now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool MayAskNow() => !battleOpen() || WaitsForTurnPlans;

    /// <summary>Tells whether planning opens for the human seats now, and notes it.</summary>
    /// <remarks>
    /// <para>Purpose: Planning opens once for each opening: when the last battle has ended, or at once when the turn has none, and again after a battle that started during planning.</para>
    /// <para>When to use: Once each time the turn cycle resumes, last.</para>
    /// <para>Expected outcome: True once, at the moment planning opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TryOpenPlanning()
    {
        if (_planningIsOpen || Due || battleBusy())
        {
            return false;
        }

        _planningIsOpen = true;
        PlanningOpenings++;
        return true;
    }
}
