using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Replay;
using AgentWars.Host.Recording;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Saving;

/// <summary>Writes the match, with the facts that only the session knows.</summary>
/// <remarks>
/// <para>Purpose: The model settings live in the commander roster, the tallies on the status board, the beat notes in the battle consultations and the waiting battles in the battle runner. The keeper copies them into the state just before it is written, and leaves the live state as it is. Every write of the session goes through it.</para>
/// <para>When to use: One for each session. Call <see cref="Keep"/> where the session used to store the state.</para>
/// <para>Expected outcome: The store gets a state that a load can start from. While a turn is held, between its first battle offer and its end, nothing is written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that the session plays.</param>
/// <param name="roster">The commanders of the seats.</param>
/// <param name="battling">The battle consultations, which keep the beat notes.</param>
/// <param name="store">Where the state goes.</param>
internal sealed class SessionKeeper(HostedMatch match, CommanderRoster roster, BattleConsultations battling, IMatchStore store)
{
    /// <summary>The events that wait for the next step.</summary>
    /// <remarks>
    /// <para>Purpose: The session's parts add what they see happen, and the keeper writes it with the state.</para>
    /// <para>When to use: By the turn cycle, the handover and the start of the session.</para>
    /// <para>Expected outcome: Emptied by each step that is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchRecorder Recorder { get; } = new(match.State);

    /// <summary>Gets which seats saw each recorded beat, for the playback.</summary>
    /// <remarks>
    /// <para>Purpose: The keeper writes every frame, so it notes what each person's seat sees of a battle as it writes it.</para>
    /// <para>When to use: By the replay requests, and filled by <see cref="CompleteSightsAsync"/> for a loaded match.</para>
    /// <para>Expected outcome: Empty until a battle is written or filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleSightIndex Sights { get; } = new(match.Map);

    /// <summary>Gets or sets whether the turn is held for its battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: A file in the middle of a held turn could hold a resolved turn that the recorder never saw, so nothing is written while the flag is set.</para>
    /// <para>When to use: Set by the turn cycle when it holds a turn and when it lets it go.</para>
    /// <para>Expected outcome: False until a turn is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Held { get; set; }

    /// <summary>Gets or sets the source of the AI sides' plans, which a turn that opens with a battle writes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write the key that lets a load keep the plans.</para>
    /// <para>When to use: Set once by the session when its parts exist.</para>
    /// <para>Expected outcome: Null until set, and no key is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlansSource? Plans { get; set; }

    /// <summary>The state from just before this turn's consultations started, or null while none is kept.</summary>
    /// <remarks>
    /// <para>Purpose: The live state holds half of the AI sides' planning, which would change their fresh turn after a load. While the AI sides plan, the file holds this copy instead, with every change of a person applied to it too.</para>
    /// <para>When to use: Set by <see cref="BeginPlanning"/>, changed by <see cref="Changed"/> and dropped by <see cref="DropBase"/>.</para>
    /// <para>Expected outcome: Null from the resolution of a turn until its consultations start again, and, in a turn that opened with a battle, from the moment every asked side has answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState? _base;

    /// <summary>Whether an accepted change has not been written yet.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session write after exactly the requests that changed something.</para>
    /// <para>When to use: Set by <see cref="Changed"/> and cleared by <see cref="Keep"/>.</para>
    /// <para>Expected outcome: False after every write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _dirty;

    /// <summary>Completes the record of who saw which beat of a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: The beats of earlier sessions are known only to the file.</para>
    /// <para>When to use: Before the first write and before any client is served.</para>
    /// <para>Expected outcome: The index is complete. A store with no records leaves it empty.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the fill.</param>
    public Task<int> CompleteSightsAsync(CancellationToken cancellationToken) => Sights.FillAsync(store, match.State, cancellationToken);

    /// <summary>Takes the planning base from the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the state that the AI sides' fresh turn starts from.</para>
    /// <para>When to use: Just before every start of a whole turn's consultations.</para>
    /// <para>Expected outcome: The base is the live state, with its battle when one is open. A load that brought plans back passes live, because its state already holds them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void BeginPlanning(bool live = false) => _base = live ? null : match.State;

    /// <summary>Drops the planning base.</summary>
    /// <remarks>
    /// <para>Purpose: A resolved turn and the start of a battle write the live state, and the base of an old turn is never written.</para>
    /// <para>When to use: Before the next write after a turn resolves or a battle starts.</para>
    /// <para>Expected outcome: The next write holds the live state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void DropBase() => _base = null;

    /// <summary>Applies a change that the live match accepted to the planning base.</summary>
    /// <remarks>
    /// <para>Purpose: A person's or the host's accepted change reaches the file, though the base is the state from before the AI sides planned.</para>
    /// <para>When to use: After the live match accepted a change of a human seat or of the host. An AI plan's edits never come this way.</para>
    /// <para>Expected outcome: True when the base took the change or there is no base. False when the base refused it and stays as it was, with one Debug line that names the kind. Either way a write is due.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of change, for the log.</param>
    /// <param name="change">The pure function that applies the change, giving null for a refusal.</param>
    public bool Changed(string kind, Func<MatchState, MatchState?> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        _dirty = true;
        if (_base is not { } planning)
        {
            return true;
        }

        MatchState? next;
        try
        {
            next = change(planning);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException or NullReferenceException)
        {
            // The live match already survived the same change, so a failure here only means that the planning copy cannot take it.
            next = null;
        }

        if (next is null)
        {
            GameLog.Debug("The planning copy of the match refused a change of kind {0}", kind);
            return false;
        }

        _base = next;
        return true;
    }

    /// <summary>Ends the battle in the state that the file holds while the AI sides plan.</summary>
    /// <remarks>
    /// <para>Purpose: A player can leave the battle that opened the turn while the AI sides still plan, by Exit Battle or by being given up while away. The file then holds the state from before their plans, so the battle ends there too, and the battle that waited behind it starts there as it did in the match.</para>
    /// <para>When to use: After a battle ended at once because a player, the observer or an absent party left it.</para>
    /// <para>Expected outcome: The stored state follows the match. The placement of a battle is seeded by its ID, so the next battle is the same one, and its draws are not recorded again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">How the battle ended in the match.</param>
    public void BattleLeft(AgentWars.Core.Battles.BattleEndMode mode) => Changed("battle exit", state =>
    {
        MatchState ended = AgentWars.Core.Battles.BattleSession.End(match.Map, state, mode).State;
        return match.State.Battle is { } next ? AgentWars.Core.Battles.BattleSession.Start(match.Map, ended, next.Hex, new AgentWars.Core.Randomness.SeededRandomSources(), id: next.Id).State : ended;
    });

    /// <summary>Writes the match when an accepted change has not been written.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session write after each request that changed something and after no other.</para>
    /// <para>When to use: After a request or a command was handled.</para>
    /// <para>Expected outcome: Writes once when a change is waiting, and nothing otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void KeepIfChanged()
    {
        if (_dirty)
        {
            Keep();
        }
    }

    /// <summary>Writes the match as it is now.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the store the planning base while there is one, and the live state otherwise, with the session's own facts copied in.</para>
    /// <para>When to use: After a change that a load should find, and never while a turn is held.</para>
    /// <para>Expected outcome: The store holds the newest state. A held turn writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Keep() => Write(false);

    /// <summary>Writes the state as a whole step, with its events and a frame.</summary>
    /// <remarks>
    /// <para>Purpose: A resolved turn, a battle's start and the start of the session must reach the file even when the writer is behind.</para>
    /// <para>When to use: Where a step of the match ends.</para>
    /// <para>Expected outcome: The recorder's events and a frame are appended with the state, unless the turn is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void KeepStep() => Write(true);

    /// <summary>Hands the store the match, as a loose state or as a step.</summary>
    /// <remarks>
    /// <para>Purpose: Every write goes through here, so a battle that started or ended since the last one is noticed.</para>
    /// <para>When to use: By <see cref="Keep"/> and <see cref="KeepStep"/>.</para>
    /// <para>Expected outcome: A step when one was asked for or events wait, and a loose state otherwise. Nothing while the turn is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Write(bool step)
    {
        _dirty = false;
        if (Held)
        {
            GameLog.Debug("The match is not written while its turn is held");
            return;
        }

        Recorder.Observe(match.State);
        TurnPlans? plans = PlansToWrite();
        MatchState built = Build(_base ?? match.State) with { TurnPlans = plans, ConsultBasis = ConsultBasisToWrite() };
        if (step || Recorder.Pending)
        {
            MatchStep recorded = Recorder.Take(built, step);
            if (recorded.WithFrame)
            {
                Sights.Note(built);
            }

            store.Append(recorded);
        }
        else
        {
            store.Store(built);
        }
    }

    /// <summary>Gives what decides which AI sides a load asks.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of the last turn and the verdict on the open battle's beat live in memory, and the file keeps them so that a load skips the same sides.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: Null when there is nothing to keep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ConsultBasis? ConsultBasisToWrite()
    {
        ConsultBasis basis = ConsultBasis.Of((_base ?? match.State).TurnNumber, match.LastFacts, battling.Skips());
        return basis.IsEmpty ? null : basis;
    }

    /// <summary>Decides what a write holds of the AI sides' plans, and whether the base is still the state to write.</summary>
    /// <remarks>
    /// <para>Purpose: While an asked side has not answered, the file holds the state from before the plans and an empty list. When every side has answered, the live state is written with the seats that have a plan. A copy that refused the end of a battle is kept too: a load then opens that battle again, while the live state would hold the sides' talks without their plans and double their messages.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: Null for a turn that did not open with a battle. May drop the base.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TurnPlans? PlansToWrite()
    {
        if (Plans is not { OpenedWithBattle: true } source)
        {
            return null;
        }

        if (_base is not null && !source.AwaitsAnswers)
        {
            _base = null;
        }

        return _base is not null ? new TurnPlans(_base.TurnNumber, []) : source.Listed();
    }

    /// <summary>Copies the session's own facts into a state.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the state that is written.</para>
    /// <para>When to use: By <see cref="Keep"/>.</para>
    /// <para>Expected outcome: A state whose seats hold their commander settings, tallies and battle notes, and that names the waiting battles. A seat that the roster does not know keeps what the state holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The live state.</param>
    private MatchState Build(MatchState state)
    {
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(state.Seats.Length);
        foreach (MatchSeat seat in state.Seats)
        {
            MatchSeat kept = seat with { BattleNotes = battling.NotesOf(seat.Id) };
            if (roster.Knows(seat.Id))
            {
                kept = kept with { Commander = roster.SettingsOf(seat.Id), Tally = roster.Board?.TallyOf(seat.Id) ?? seat.Tally };
            }

            seats.Add(kept);
        }

        return state with { Seats = seats.MoveToImmutable(), ChosenBattles = WaitingBattles(state) };
    }

    /// <summary>Names the battles that wait in a state.</summary>
    /// <remarks>
    /// <para>Purpose: A planning copy that refused the end of a battle still has it open, so the battle that followed it in the match must wait there again.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The match's waiting battles, with its open battle first when the state has another one open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to write.</param>
    private ImmutableArray<HexCell> WaitingBattles(MatchState state) =>
        state.Battle is { } kept && match.State.Battle is { } open && kept.Id != open.Id ? [open.Hex, .. match.Battles.Chosen] : match.Battles.Chosen;
}
