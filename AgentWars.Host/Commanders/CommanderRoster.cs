using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Commanders;

/// <summary>The setup of each AI seat and whether the models plan.</summary>
/// <remarks>
/// <para>Purpose: One place says how a seat plans: its model, when it has a key and a model and planning is on, its standing orders when planning is off, and the built-in commander otherwise. A change made in the middle of a turn that the seat's own plan already settled waits for the next turn.</para>
/// <para>When to use: By the session loop and <see cref="AiConsultations"/>, never from another thread.</para>
/// <para>Expected outcome: The seats that are led, and the model seat of each, change only through <see cref="Apply"/> and <see cref="ApplyPending"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderRoster
{
    /// <summary>The wanted and applied setup of each AI seat that was ever given one, with its model seat.</summary>
    private readonly Dictionary<SeatId, Entry> _entries = [];

    /// <summary>The calls that a seat given a model later is led through, or null when no seat can be.</summary>
    private readonly IModelCalls? _calls;

    /// <summary>The consultation mode that every model seat uses, which the Commanders tab can change.</summary>
    private ConsultMode _mode;

    /// <summary>The tool groups the player turned on, or null until the player has chosen.</summary>
    private ImmutableArray<string>? _groups;

    /// <summary>The value behind <see cref="PlanningOn"/>, read and written with volatile access.</summary>
    private bool _planningOn;

    /// <summary>The value behind <see cref="AnyModel"/>, written by the loop and read by the client's thread.</summary>
    private bool _anyModel;

    /// <summary>Tells whether a seat is still in the match, as the last turn's start saw it. Every seat counts until then.</summary>
    private Func<SeatId, bool> _isActive = _ => true;

    /// <summary>Makes a roster from the seats that a model leads at the start.</summary>
    /// <remarks>
    /// <para>Purpose: The first state of the roster is what the session was given.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: Planning is on or off as given, and a led seat without a known setup counts as changed by any setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The seats that models lead.</param>
    /// <param name="setups">What each of them was set up with, when known.</param>
    /// <param name="calls">The calls that a seat given a model later is led through, or null when none can be.</param>
    /// <param name="mode">The consultation mode of a seat given a model later.</param>
    /// <param name="planningOn">Whether the models plan at the start.</param>
    public CommanderRoster(IReadOnlyDictionary<SeatId, ModelSeat>? first, IReadOnlyDictionary<SeatId, CommanderSetup>? setups, IModelCalls? calls, ConsultMode mode, bool planningOn)
        : this(first, setups, calls, mode, planningOn, null)
    {
    }

    /// <summary>Makes a roster whose seats report to a board.</summary>
    /// <remarks>
    /// <para>Purpose: The seats given a model later report their costs, tool uses and lines too.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: As the other constructor, with <see cref="Board"/> set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The seats that models lead.</param>
    /// <param name="setups">What each of them was set up with, when known.</param>
    /// <param name="calls">The calls that a seat given a model later is led through.</param>
    /// <param name="mode">The consultation mode of a seat given a model later.</param>
    /// <param name="planningOn">Whether the models plan at the start.</param>
    /// <param name="board">The status board, or null.</param>
    public CommanderRoster(IReadOnlyDictionary<SeatId, ModelSeat>? first, IReadOnlyDictionary<SeatId, CommanderSetup>? setups, IModelCalls? calls, ConsultMode mode, bool planningOn, CommanderStatusBoard? board)
    {
        Board = board;
        _calls = calls;
        _mode = mode;
        PlanningOn = planningOn;
        foreach ((SeatId seat, ModelSeat led) in first ?? new Dictionary<SeatId, ModelSeat>())
        {
            CommanderSetup? setup = setups is not null && setups.TryGetValue(seat, out CommanderSetup? known) ? known : null;
            _entries[seat] = new Entry { Wanted = setup, Applied = setup, Seat = led };
        }

        // A setup that cannot plan, such as a stored model with no key, still has an entry, so the file can name its model.
        foreach ((SeatId seat, CommanderSetup setup) in setups ?? new Dictionary<SeatId, CommanderSetup>())
        {
            _entries.TryAdd(seat, new Entry { Wanted = setup, Applied = setup });
        }

        Volatile.Write(ref _anyModel, AnyCanPlan(_isActive));
    }

    /// <summary>The board that keeps the status of each commander, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations set the states on it.</para>
    /// <para>When to use: Read by <see cref="AiConsultations"/>.</para>
    /// <para>Expected outcome: Null when nothing is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderStatusBoard? Board { get; }

    /// <summary>One seat's setup as wanted, as in force, and the model seat built from it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a change apart from its application, so a change after the seat's own plan can wait for the next turn.</para>
    /// <para>When to use: Made by the constructor or <see cref="Want"/>, and changed only on the session loop.</para>
    /// <para>Expected outcome: A mutable record of the seat, kept in <see cref="_entries"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Entry
    {
        /// <summary>The setup the player asked for last.</summary>
        /// <remarks>
        /// <para>Purpose: Says what <see cref="Apply"/> puts into force.</para>
        /// <para>When to use: Set by <see cref="Want"/>.</para>
        /// <para>Expected outcome: Null for a led seat whose first setup is not known.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public CommanderSetup? Wanted { get; set; }

        /// <summary>The setup now in force.</summary>
        /// <remarks>
        /// <para>Purpose: Lets <see cref="Want"/> tell whether the wanted setup still waits.</para>
        /// <para>When to use: Set by <see cref="Apply"/>, compared by <see cref="Want"/>.</para>
        /// <para>Expected outcome: Equal to <see cref="Wanted"/> once nothing waits.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public CommanderSetup? Applied { get; set; }

        /// <summary>The model seat that leads the seat now.</summary>
        /// <remarks>
        /// <para>Purpose: What <see cref="SeatOf"/> and <see cref="LedSeats"/> read.</para>
        /// <para>When to use: Built or cleared by <see cref="Apply"/>, and given a new mode by <see cref="ChangeTools"/>.</para>
        /// <para>Expected outcome: Null while the built-in commander plays the seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ModelSeat? Seat { get; set; }

        /// <summary>Whether the wanted setup differs from the one in force.</summary>
        /// <remarks>
        /// <para>Purpose: Marks the seats that <see cref="ApplyPending"/> puts into force at the start of a turn.</para>
        /// <para>When to use: Set by <see cref="Want"/>, cleared by <see cref="Apply"/>.</para>
        /// <para>Expected outcome: True while a change waits.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool Pending { get; set; }
    }

    /// <summary>Whether the models plan.</summary>
    /// <remarks>
    /// <para>Purpose: Stop turns it off and Start turns it on.</para>
    /// <para>When to use: Read when a turn's consultations start.</para>
    /// <para>Expected outcome: A seat that a model leads plays its standing orders while this is false. It is the one member that other threads may read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn
    {
        get => Volatile.Read(ref _planningOn);
        private set => Volatile.Write(ref _planningOn, value);
    }

    /// <summary>Whether some side has, or will have, a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's automatic next turn waits while planning is off and some side has a model.</para>
    /// <para>When to use: Read from the client's thread.</para>
    /// <para>Expected outcome: The value after the last change that the loop applied. A side that was out when the turn started does not count, so an observer's turns go on once every side with a model is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnyModel => Volatile.Read(ref _anyModel);

    /// <summary>The seats that a model leads in the turn in progress.</summary>
    /// <remarks>
    /// <para>Purpose: The match gathers the orders of these seats from their plans.</para>
    /// <para>When to use: When the match is told which seats are led.</para>
    /// <para>Expected outcome: Every seat with an applied model seat, whether planning is on or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<SeatId> LedSeats => _entries.Where(entry => entry.Value.Seat is not null).Select(entry => entry.Key);

    /// <summary>Gives the model seat that leads a seat now.</summary>
    /// <remarks>
    /// <para>Purpose: Consultations read the commander and the mode from it.</para>
    /// <para>When to use: When a seat's consultation starts.</para>
    /// <para>Expected outcome: Null for a seat that the built-in commander plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public ModelSeat? SeatOf(SeatId seat) => _entries.TryGetValue(seat, out Entry? entry) ? entry.Seat : null;

    /// <summary>Tells whether an active AI side has, or will have, a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: Planning can be on only while one does.</para>
    /// <para>When to use: When Start is asked for, and after a change.</para>
    /// <para>Expected outcome: True when some active seat is wanted with a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isActive">Tells whether a seat is still in the match.</param>
    public bool AnyCanPlan(Func<SeatId, bool> isActive)
    {
        ArgumentNullException.ThrowIfNull(isActive);
        return _entries.Any(entry => isActive(entry.Key) && (entry.Value.Wanted is { } wanted ? wanted.CanPlan : entry.Value.Seat is not null));
    }

    /// <summary>Takes who is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="AnyModel"/> leaves out the sides that are out.</para>
    /// <para>When to use: On the session loop, when a turn's consultations start.</para>
    /// <para>Expected outcome: <see cref="AnyModel"/> counts only active seats from now on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isActive">Tells whether a seat is still in the match.</param>
    public void FollowActive(Func<SeatId, bool> isActive)
    {
        ArgumentNullException.ThrowIfNull(isActive);
        _isActive = isActive;
        Volatile.Write(ref _anyModel, AnyCanPlan(isActive));
    }

    /// <summary>Turns planning on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Start and Stop.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: <see cref="PlanningOn"/> has the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">The new value.</param>
    public void SetPlanning(bool on) => PlanningOn = on;

    /// <summary>Gives the model settings that the seat wants, without its key.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write the model, effort and provider sort of a seat into the match file. A model ID or effort that holds a key of this session is left out, so that a key pasted into the wrong box never reaches the file.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: The settings, or null when the seat has no setup, no model or an unusable model ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public SeatCommander? SettingsOf(SeatId seat)
    {
        if (!_entries.TryGetValue(seat, out Entry? entry) || entry.Wanted is not { } wanted)
        {
            return null;
        }

        string? model = WithoutKey(seat, wanted.ModelId);
        return model is null ? null : new SeatCommander(model, WithoutKey(seat, wanted.Effort), wanted.Sort);
    }

    /// <summary>Tells whether the roster has an entry for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper keep what the state holds for a seat that the roster does not know.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: True for a seat with a setup or a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Knows(SeatId seat) => _entries.ContainsKey(seat);

    /// <summary>Drops a text that holds any key of the session.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a key out of the file, with one line that names the seat and nothing of the text.</para>
    /// <para>When to use: By <see cref="SettingsOf"/>.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="text">The text.</param>
    private string? WithoutKey(SeatId seat, string? text)
    {
        if (text is null)
        {
            return null;
        }

        foreach (ApiKey key in _entries.Values.Select(entry => entry.Wanted?.Key).OfType<ApiKey>())
        {
            if (!string.Equals(key.Redact(text), text, StringComparison.Ordinal))
            {
                GameLog.Info("A model setting of {0} held a key and was left out of the match file", seat);
                return null;
            }
        }

        return text;
    }

    /// <summary>Tells whether a seat's setup names a model that is not running.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that the player meant to have a model, such as one with no key set, reads "No commander model is set." A seat left to the built-in commander does not.</para>
    /// <para>When to use: By the status feed, for each AI seat.</para>
    /// <para>Expected outcome: True when the setup names a model but cannot plan, and no model leads the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool NamesModelWithoutLeading(SeatId seat) =>
        _entries.TryGetValue(seat, out Entry? entry) && entry.Seat is null && entry.Wanted is { ModelId: { Length: > 0 } } wanted && !wanted.CanPlan;

    /// <summary>Records a seat's new setup.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether the change restarts the seat's consultation. A new key also ends the wait that the client keeps after an empty account.</para>
    /// <para>When to use: On a change of model, key, effort or provider.</para>
    /// <para>Expected outcome: True when the setup differs in more than its key and a model is or was involved. The seat's lead does not change until <see cref="Apply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="setup">The new setup.</param>
    public bool Want(SeatId seat, CommanderSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        if (!_entries.TryGetValue(seat, out Entry? entry))
        {
            entry = new Entry();
            _entries[seat] = entry;
        }

        CommanderSetup? old = entry.Wanted;

        // As in the reference, a new key alone ends no consultation: only the model, the effort or the provider does, or a key that
        // gives the seat a model or takes it away.
        bool sameButKey = old is not null && Equals(old with { Key = setup.Key }, setup) && old.CanPlan == setup.CanPlan;
        bool changed = !Equals(old, setup) && !sameButKey && (old?.CanPlan == true || setup.CanPlan || entry.Seat is not null);
        bool newKey = setup.Key is not null && !Equals(old?.Key, setup.Key);
        entry.Wanted = setup;
        Volatile.Write(ref _anyModel, AnyCanPlan(_isActive));
        entry.Pending = !Equals(entry.Applied, setup) || (entry.Seat is not null) != setup.CanPlan;
        if (newKey && setup.Key is { } key && _calls is OpenRouterClient client)
        {
            client.ForgetLimits(key);
        }

        return changed;
    }

    /// <summary>Puts the wanted setup of a seat into force.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the seat's model seat, or takes it away when the setup has no key or no model.</para>
    /// <para>When to use: On a change that counts in the turn in progress, and at the start of a turn.</para>
    /// <para>Expected outcome: <see cref="SeatOf"/> gives the new model seat or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Apply(SeatId seat)
    {
        if (!_entries.TryGetValue(seat, out Entry? entry) || entry.Wanted is null)
        {
            return;
        }

        entry.Pending = false;
        entry.Applied = entry.Wanted;
        if (!entry.Wanted.CanPlan || _calls is null)
        {
            entry.Seat = null;
            return;
        }

        GameLog.Debug("{0} is now led by a model", seat);
        entry.Seat = SeatLeads.Lead(_calls, entry.Wanted, _mode, Board is null ? null : new SeatWatcher(seat, Board));
        Retool(entry.Seat.Commander);
    }

    /// <summary>Takes a seat's commander away.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in leaves a seat when its player returns, and its commander, with its memory, is dropped.</para>
    /// <para>When to use: When a stand-in seat goes back to its player.</para>
    /// <para>Expected outcome: The seat has no entry, so no model leads it and no card shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Release(SeatId seat)
    {
        _entries.Remove(seat);
        Volatile.Write(ref _anyModel, AnyCanPlan(_isActive));
    }

    /// <summary>Sets the tool groups and the consultation rule of every model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: The Commanders tab's cells apply to all commanders, from each one's next consultation. A running consultation is not touched.</para>
    /// <para>When to use: On the host's loop, when the player changes a cell.</para>
    /// <para>Expected outcome: Seats led now and seats led later use the groups, and the mode is Events or every turn.</para>
    /// <para>Exceptions: An argument null exception when the groups are null.</para>
    /// </remarks>
    /// <param name="groups">The ids of the groups that are on.</param>
    /// <param name="events">Whether a consultation follows events, instead of every turn.</param>
    public void ChangeTools(ImmutableArray<string> groups, bool events)
    {
        _groups = groups;
        _mode = events ? ConsultMode.Events : ConsultMode.EveryTurn;
        foreach (Entry entry in _entries.Values.Where(entry => entry.Seat is not null))
        {
            ModelSeat seat = entry.Seat!;
            Retool(seat.Commander);
            entry.Seat = seat with { Mode = _mode };
        }
    }

    /// <summary>Puts every change that waited into force.</summary>
    /// <remarks>
    /// <para>Purpose: A change that came after a seat's own plan was settled counts from the next turn.</para>
    /// <para>When to use: When a turn's consultations start.</para>
    /// <para>Expected outcome: No seat has a change waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplyPending()
    {
        foreach (SeatId seat in _entries.Where(entry => entry.Value.Pending).Select(entry => entry.Key).ToList())
        {
            Apply(seat);
        }
    }

    /// <summary>The consultation log that every model commander of the roster reports to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session keep what each model run cost and how it ended.</para>
    /// <para>When to use: Set once by the session, before its first consultation.</para>
    /// <para>Expected outcome: Commanders that exist report to it at once, and commanders made later too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IConsultLog? Log
    {
        get => _log;
        set
        {
            _log = value;
            foreach (Entry entry in _entries.Values)
            {
                if (entry.Seat?.Commander is { } commander)
                {
                    commander.Log = value;
                }
            }
        }
    }

    /// <summary>The log behind <see cref="Log"/>, kept for the commanders that are made later.</summary>
    private IConsultLog? _log;

    /// <summary>Gives a commander the tool groups that the player chose.</summary>
    /// <remarks>
    /// <para>Purpose: The Precomputation cell is the rule that precomputed answers replace the assessment and estimation tools.</para>
    /// <para>When to use: When a seat is made and when the groups change.</para>
    /// <para>Expected outcome: Nothing changes before the player has chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commander">The commander.</param>
    private void Retool(ModelCommander commander)
    {
        commander.Log = _log;
        if (_groups is not { } groups)
        {
            return;
        }

        commander.Use(commander.Settings with { EnabledGroups = groups, UsePrecomputation = groups.Contains("precomputation", StringComparer.Ordinal) });
    }
}
