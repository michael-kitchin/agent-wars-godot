using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Commanders;
using AgentWars.Presentation.Commanders;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Changes a commander while the match runs, from the button on its card.</summary>
/// <remarks>
/// <para>Purpose: Opens the same popover as the new-game screen, titled "{name} commander" and without the copy button, keeps each seat's choices and key, and sends what changed to the host. A change also updates what the next game remembers.</para>
/// <para>When to use: One for each running match, made when the match's interface is built.</para>
/// <para>Expected outcome: A change of the model, effort, provider or key replaces that seat's model and nothing else. A change of the doctrine or nickname only describes the seat. Choosing Random keeps the doctrine the seat drew, because the draw is made once at the start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchCommanderSettings
{
    /// <summary>The match's session.</summary>
    private readonly ICommanderControls _session;

    /// <summary>The client's keys and model list.</summary>
    private readonly CommanderDesk _desk;

    /// <summary>The popover, which belongs to the match's interface.</summary>
    private readonly CommanderPopover _popover;

    /// <summary>Remembers the commanders for the next game.</summary>
    private readonly Action<LastGameCommanders, ApiKey?> _remember;

    /// <summary>What each seat is set to.</summary>
    private readonly SortedDictionary<int, CommanderChoice> _choices = [];

    /// <summary>The key of each seat, held only in this process.</summary>
    private readonly Dictionary<int, ApiKey?> _keys = [];

    /// <summary>The name and the default nickname of each seat, from the latest view.</summary>
    private readonly Dictionary<int, (string Name, string Default)> _names = [];

    /// <summary>The line under the key field.</summary>
    private string _note = string.Empty;

    /// <summary>Raised with a seat and the words of its button when they change.</summary>
    /// <remarks>
    /// <para>Purpose: The card shows what the seat is set to.</para>
    /// <para>When to use: Subscribed once, by <see cref="MatchCommanders"/>.</para>
    /// <para>Expected outcome: Raised at the start for each seed and after each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId, string>? SummaryChanged;

    /// <summary>Wires the popover to the session.</summary>
    /// <remarks>
    /// <para>Purpose: The popover reports a change, a key and a refresh, and the model list reports its updates.</para>
    /// <para>When to use: When the match's interface is built.</para>
    /// <para>Expected outcome: The popover works for the seeds given to <see cref="Seed"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The match's session.</param>
    /// <param name="desk">The client's keys and model list.</param>
    /// <param name="popover">The popover.</param>
    /// <param name="remember">Remembers the commanders and the first key for the next game.</param>
    public MatchCommanderSettings(ICommanderControls session, CommanderDesk desk, CommanderPopover popover, Action<LastGameCommanders, ApiKey?> remember)
    {
        _session = session;
        _desk = desk;
        _popover = popover;
        _remember = remember;
        popover.Changed += OnChanged;
        popover.KeyEntered = OnKey;
        popover.RefreshRequested += () => desk.List.Refresh(KeyOpen());
        desk.List.Updated += ShowModels;
    }

    /// <summary>Takes what the seats started with.</summary>
    /// <remarks>
    /// <para>Purpose: The popover shows and changes a seat from its start.</para>
    /// <para>When to use: When the match starts.</para>
    /// <para>Expected outcome: Every seed is held, and its button words are announced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seeds">The seeds.</param>
    public void Seed(ImmutableArray<CommanderSeed> seeds)
    {
        foreach (CommanderSeed seed in seeds.IsDefault ? [] : seeds)
        {
            _choices[seed.Seat.Number] = seed.Choice;
            _keys[seed.Seat.Number] = seed.Key;
            SummaryChanged?.Invoke(seed.Seat, SummaryOf(seed.Choice));
        }
    }

    /// <summary>Takes the names of the seats from a view.</summary>
    /// <remarks>
    /// <para>Purpose: The title reads "{name} commander", and a cleared nickname goes back to the short home name.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The names are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="name">The name shown for the seat.</param>
    /// <param name="defaultNickname">The short home name.</param>
    public void Name(SeatId seat, string name, string defaultNickname) => _names[seat.Number] = (name, defaultNickname);

    /// <summary>Opens or closes the popover of a card.</summary>
    /// <remarks>
    /// <para>Purpose: The card's button toggles its popover, as the new-game screen's buttons do.</para>
    /// <para>When to use: When a card's button is pressed.</para>
    /// <para>Expected outcome: The popover opens under the button, or closes when it is that seat's already.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="anchor">The button.</param>
    public void Toggle(SeatId seat, Control anchor)
    {
        if (_popover.Visible && _popover.Row == seat.Number)
        {
            _popover.Close();
            return;
        }

        _note = _keys.GetValueOrDefault(seat.Number) is not null ? _desk.Keys.WhereText : string.Empty;
        _popover.Open(anchor, seat.Number, ViewOf(seat));
        ShowModels();
        if (_desk.List is { Started: false } list && KeyOpen() is { } key)
        {
            list.Refresh(key);
        }
    }

    /// <summary>Builds what the popover shows for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The title, the default nickname, the choices with the key flag, and no copy button.</para>
    /// <para>When to use: When the popover opens.</para>
    /// <para>Expected outcome: The view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private CommanderPopoverView ViewOf(SeatId seat)
    {
        (string name, string defaultNickname) = _names.GetValueOrDefault(seat.Number, ("Side " + seat.Number, string.Empty));
        return new CommanderPopoverView(name + " commander", defaultNickname, ChoiceOf(seat.Number), null, _note);
    }

    /// <summary>Gives a seat's choices with the key flag that matches its key.</summary>
    /// <remarks>
    /// <para>Purpose: The flag never disagrees with the held key.</para>
    /// <para>When to use: By every read of a choice.</para>
    /// <para>Expected outcome: The seed's choice, or none for a seat that had none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number.</param>
    private CommanderChoice ChoiceOf(int seat) => (_choices.GetValueOrDefault(seat) ?? CommanderChoice.None) with { HasKey = _keys.GetValueOrDefault(seat) is not null };

    /// <summary>The key of the seat whose popover is open.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the model list with that key.</para>
    /// <para>When to use: By the refresh button.</para>
    /// <para>Expected outcome: The key, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ApiKey? KeyOpen() => _keys.GetValueOrDefault(_popover.Row);

    /// <summary>Applies a change that the popover reports.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the host only what changed, and remembers the result.</para>
    /// <para>When to use: Each time a field of the popover is left.</para>
    /// <para>Expected outcome: A new model, effort or provider replaces the seat's model. A doctrine or nickname describes the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The choice that the popover reports.</param>
    private void OnChanged(CommanderChoice next)
    {
        int number = _popover.Row;
        if (number < 1)
        {
            return;
        }

        CommanderChange change = CommanderChange.Between(ChoiceOf(number), next);
        if (change.IsNone)
        {
            return;
        }

        _choices[number] = next;
        var seat = new SeatId(number);
        if (change.Setup)
        {
            SendSetup(seat);
        }

        if (change.Doctrine || change.Nickname)
        {
            SeatDoctrine? doctrine = next.Doctrine == DoctrineChoice.Random ? null : new SeatDoctrine(next.Doctrine, Enum.Parse<Doctrine>(next.Doctrine.ToString()));
            _session.DescribeCommander(seat, change.Doctrine ? doctrine : null, next.Nickname);
        }

        Settle(seat);
    }

    /// <summary>Takes a key that was typed in the popover.</summary>
    /// <remarks>
    /// <para>Purpose: The key is kept here and in the host, and nowhere else. A refused text keeps the earlier key.</para>
    /// <para>When to use: When the key field is left or Enter is pressed.</para>
    /// <para>Expected outcome: The reply says whether the seat has a key and what to write under the field. A new key replaces the seat's model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The typed text, which is never logged.</param>
    private KeyReply OnKey(string text)
    {
        int number = _popover.Row;
        if (number < 1)
        {
            return new KeyReply(false, string.Empty);
        }

        string trimmed = (text ?? string.Empty).Trim();
        ApiKey? key = _keys.GetValueOrDefault(number);
        bool refused = false;
        if (trimmed.Length == 0)
        {
            key = null;
        }
        else
        {
            try
            {
                key = new ApiKey(trimmed);
            }
            catch (ArgumentException)
            {
                refused = true;
            }
        }

        bool changed = !Equals(key, _keys.GetValueOrDefault(number));
        _keys[number] = key;
        _note = refused ? CommanderKeys.RefusedText : key is not null ? _desk.Keys.WhereText : string.Empty;
        if (changed)
        {
            var seat = new SeatId(number);
            SendSetup(seat);
            Settle(seat);
            if (key is not null && _desk.List is { Started: false } list)
            {
                list.Refresh(key);
            }
        }

        return new KeyReply(key is not null, _note);
    }

    /// <summary>Sends the seat's model, key, effort and provider to the host.</summary>
    /// <remarks>
    /// <para>Purpose: Typing a key or picking a model in the last missing field makes the seat plan when planning is on, which the host does.</para>
    /// <para>When to use: When one of those fields changed.</para>
    /// <para>Expected outcome: The host has the new setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private void SendSetup(SeatId seat)
    {
        CommanderChoice choice = ChoiceOf(seat.Number);
        _session.ChangeCommander(seat, new CommanderSetup(_keys.GetValueOrDefault(seat.Number), choice.ModelId, choice.Effort, choice.Sort));
    }

    /// <summary>Announces the seat's button words and remembers the commanders.</summary>
    /// <remarks>
    /// <para>Purpose: After a change the card follows, and the next game copies the new commanders.</para>
    /// <para>When to use: After a change was applied.</para>
    /// <para>Expected outcome: The button shows the new words, and the settings and key file are up to date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private void Settle(SeatId seat)
    {
        SummaryChanged?.Invoke(seat, SummaryOf(ChoiceOf(seat.Number)));
        ImmutableArray<RememberedCommander> rows = [.. _choices.Keys.Select(number => new RememberedCommander(ChoiceOf(number), ChoiceOf(number).HasKey))];
        string? model = rows.Select(row => row.Choice.ModelId).FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
        _remember(new LastGameCommanders(rows, model), _choices.Count == 0 ? null : _keys.GetValueOrDefault(_choices.Keys.First()));
    }

    /// <summary>Writes the words of a card's button.</summary>
    /// <remarks>
    /// <para>Purpose: The same label as the new-game rows: the model's name, the effort and the doctrine.</para>
    /// <para>When to use: When a choice is seeded or changed.</para>
    /// <para>Expected outcome: "Select Model" when the seat has no model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    private string SummaryOf(CommanderChoice choice) =>
        CommanderTexts.ButtonText(choice.ModelId is { Length: > 0 } id ? ModelLabelOf(id) : null, choice.Effort, choice.Doctrine);

    /// <summary>Finds a model's label in the model list.</summary>
    /// <remarks>
    /// <para>Purpose: The button and the end-of-match standings name a model by the label that the list gives it.</para>
    /// <para>When to use: When a summary is written.</para>
    /// <para>Expected outcome: The list's label, or the ID when the list does not hold the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model's ID.</param>
    public string ModelLabelOf(string modelId) =>
        _desk.List.Models.FirstOrDefault(known => string.Equals(known.Id, modelId, StringComparison.Ordinal)) is { } found ? ModelChoices.Label(found) : modelId;

    /// <summary>Gives a seat's reasoning effort.</summary>
    /// <remarks>
    /// <para>Purpose: The standings print the effort that the seat's commander used.</para>
    /// <para>When to use: When the end-of-match standings are built.</para>
    /// <para>Expected outcome: The seat's current effort, or null for a seat that has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public string? EffortOf(SeatId seat) => ChoiceOf(seat.Number).Effort;

    /// <summary>Shows the model list in the popover.</summary>
    /// <remarks>
    /// <para>Purpose: Every popover shares the one list.</para>
    /// <para>When to use: When the popover opens and when the list changes.</para>
    /// <para>Expected outcome: The list, its status line and the refresh button's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowModels()
    {
        if (_popover.Visible)
        {
            _popover.ShowModels(_desk.List.Models, _desk.List.Status, _desk.List.Loading);
        }

        foreach (int number in _choices.Keys)
        {
            SummaryChanged?.Invoke(new SeatId(number), SummaryOf(ChoiceOf(number)));
        }
    }
}
