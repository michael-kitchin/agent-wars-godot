using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The middle column of the multiplayer lobby: the seat table, the host player's seat controls and the start row.</summary>
/// <remarks>
/// <para>Purpose: Shows the seats as a table (Player, Seat, Home region, Commander, Status), with Add a seat and Load saved match for the host player, the name field of a seated player, the notes about AI commanders, and at the bottom what the start waits for beside Start game.</para>
/// <para>When to use: Built once by <see cref="NetworkLobbyScreen"/>, which hands it each lobby state.</para>
/// <para>Expected outcome: Raises one event for each request that the player makes. Nothing here sends it. The table is rebuilt only when what it shows changed, so an open drop-down is not closed by a chat line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The nodes belong to the scene tree, which frees them with the screen.")]
internal sealed class NetworkSeatTable
{
    /// <summary>The card.</summary>
    private readonly NetworkCard _card = new("Seats", "SeatsCard");

    /// <summary>Holds the table's heading line, which follows the columns the rows have.</summary>
    private readonly VBoxContainer _heading = new() { Name = "SeatHeadingHolder" };

    /// <summary>The seat rows.</summary>
    private readonly VBoxContainer _rows = new() { Name = "Seats" };

    /// <summary>The row of Add a seat and Load saved match.</summary>
    private readonly HBoxContainer _hostLine = new() { Name = "HostSeatControls", Visible = false };

    /// <summary>Opens the next closed seat.</summary>
    private readonly Button _add = new() { Name = "AddSeat" };

    /// <summary>Opens the dialog that loads a saved match.</summary>
    private readonly Button _load = new() { Name = "LoadSavedMatch", Text = "Load saved match…" };

    /// <summary>The line that says what the host controls do.</summary>
    private readonly Label _hostNote = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The notes about AI commanders.</summary>
    private readonly VBoxContainer _notes = new();

    /// <summary>The row with the player's own name.</summary>
    private readonly HBoxContainer _nameRow = new() { Name = "NameRow", Visible = false };

    /// <summary>The field of the player's own name.</summary>
    private readonly LineEdit _name = NetworkFields.Light(new LineEdit { MaxLength = Nicknames.MaxLength, CustomMinimumSize = new Vector2(170f, 0f) });

    /// <summary>The line that says why the match cannot start, or that it can.</summary>
    private readonly Label _wait = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The button that starts the match.</summary>
    private readonly Button _start = new() { Name = "StartGame", CustomMinimumSize = new Vector2(150f, 42f) };

    /// <summary>What the rows were last built from.</summary>
    private string _signature = string.Empty;

    /// <summary>The seat that Add a seat opens now.</summary>
    private int _addSeat;

    /// <summary>The question to ask before the start, or null for none.</summary>
    private string? _startQuestion;

    /// <summary>Raised when the player takes a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the screen which seat.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? TakeSeatRequested;

    /// <summary>Raised when the player gives up their seat.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the seat for another player.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveSeatRequested;

    /// <summary>Raised when a home is picked.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the screen the seat and the home.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the seat number and the home's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, string>? HomePicked;

    /// <summary>Raised when the player's name is changed.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the new name to the host.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the typed name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? NameChanged;

    /// <summary>Raised when Start game is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the screen to start, after its question when the model has one.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the question to ask first, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string?>? StartPressed;

    /// <summary>Raised when the player asks to release or remove somebody, with the text to ask.</summary>
    /// <remarks>
    /// <para>Purpose: Both ask first, so the screen opens its confirm dialog.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the words and what a yes does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ConfirmText, Action>? Asked;

    /// <summary>Raised when the host player changes what a seat is.</summary>
    /// <remarks>
    /// <para>Purpose: Opening, closing and giving a seat to an AI commander are requests to the host.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised with the seat's number and the kind it becomes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, LobbySeatKindInput>? SeatKindChosen;

    /// <summary>Raised when Add a seat is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a closed seat for a player.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? AddSeatRequested;

    /// <summary>Raised when Load saved match is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the dialog that picks a saved match.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LoadRequested;

    /// <summary>Raised when the player or a release or removal has been confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: The screen forwards the confirmed removal or release.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the seat's number and whether it is a removal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, bool>? RemovalConfirmed;

    /// <summary>The card to place in the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen adds it to its columns.</para>
    /// <para>When to use: When the screen is built.</para>
    /// <para>Expected outcome: The card with its parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control Root => _card;

    /// <summary>Whether the commander sits under the player's name, because the table is narrow.</summary>
    /// <remarks>
    /// <para>Purpose: At about 1,280 wide the five columns and the buttons do not fit.</para>
    /// <para>When to use: Set by the screen each time its size changes.</para>
    /// <para>Expected outcome: The rows are drawn again at the next <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Compact { get; set; }

    /// <summary>The Game Options pop-over and the commander pop-over need the seat table's commander buttons, so the screen gives it a way to make one.</summary>
    /// <remarks>
    /// <para>Purpose: The commander button of an AI seat belongs to the solo screen's commander parts.</para>
    /// <para>When to use: Set once by the screen, in the host's role.</para>
    /// <para>Expected outcome: Called with the seat's index (its number less one) for each AI seat that the host player edits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<int, Control?>? CommanderButton { get; set; }

    /// <summary>Builds the card's parts.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the rows, the host's controls, the notes and the start row.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A card that waits for <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkSeatTable()
    {
        VBoxContainer body = _card.Body;
        body.AddChild(_heading);
        body.AddChild(LobbyParts.Rule());
        var scroll = new ScrollContainer { Name = "SeatScroll", SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var inner = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        inner.AddThemeConstantOverride("separation", 8);
        _rows.AddThemeConstantOverride("separation", 0);
        inner.AddChild(_rows);
        _hostLine.AddThemeConstantOverride("separation", 10);
        _hostLine.AddChild(_add);
        _hostLine.AddChild(_load);
        inner.AddChild(_hostLine);
        _nameRow.AddThemeConstantOverride("separation", 8);
        _nameRow.AddChild(new Label { Text = "Your name" });
        _nameRow.AddChild(_name);
        var rename = new Button { Text = "Rename", Name = "Rename" };
        rename.Pressed += SendName;
        _name.TextSubmitted += _ => SendName();
        _nameRow.AddChild(rename);
        inner.AddChild(_nameRow);
        inner.AddChild(_hostNote);
        inner.AddChild(LobbyParts.Rule());
        inner.AddChild(_notes);
        scroll.AddChild(inner);
        body.AddChild(scroll);
        body.AddChild(LobbyParts.Rule());
        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 12);
        _wait.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _wait.VerticalAlignment = VerticalAlignment.Center;
        _wait.AddThemeFontSizeOverride("font_size", 14);
        bottom.AddChild(_wait);
        _start.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _start.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        bottom.AddChild(_start);
        body.AddChild(bottom);
        _add.Pressed += () => AddSeatRequested?.Invoke(_addSeat);
        _load.Pressed += () => LoadRequested?.Invoke();
        _start.Pressed += () => StartPressed?.Invoke(_startQuestion);
    }

    /// <summary>Shows a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Redraws the rows when their content changed, and the notes and the start row each time.</para>
    /// <para>When to use: After each lobby message.</para>
    /// <para>Expected outcome: A field that the player is typing in keeps its text, and an open drop-down stays open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the model made.</param>
    /// <param name="input">The lobby that the view was made from.</param>
    /// <param name="homes">The homes of the lobby's map, or none when the map is not installed here.</param>
    public void Show(HostLobbyView view, LobbyInput input, ImmutableArray<HomeSummary> homes)
    {
        _card.Aside.Text = view.SeatsHeader;
        string signature = string.Join('|', view.Rows.Select(row => row.ToString())) + string.Join('|', input.Seats.Select(seat => seat.ToString())) + homes.Length + input.YourSeat + (Compact ? "|compact" : string.Empty);
        if (!string.Equals(signature, _signature, StringComparison.Ordinal))
        {
            _signature = signature;
            Rebuild(view, input, homes);
        }

        _hostLine.Visible = view.AddSeat is not null || view.Controls.CanLoad;
        _add.Visible = view.AddSeat is not null;
        if (view.AddSeat is { } add)
        {
            _add.Text = add.Label;
            _add.Disabled = !add.Enabled;
            _addSeat = add.Seat;
        }

        _load.Visible = view.Controls.CanLoad && LoadRequested is not null;
        _hostNote.Text = view.Controls.CanEditSeats ? HostNoteText(input.Loaded) : string.Empty;
        _hostNote.Visible = _hostNote.Text.Length > 0;
        Clear(_notes);
        if (view.AiNote is not null)
        {
            Control head = NetworkFields.Caps("AI commanders");
            _notes.AddChild(head);
            _notes.AddChild(NetworkLobbyRows.Small(view.AiNote, ChromeColors.MutedText));
        }

        _wait.Text = view.Footer;
        _start.Visible = view.Controls.CanStart;
        _start.Text = view.StartLabel;
        _start.Disabled = !view.StartEnabled;
        _startQuestion = view.StartQuestion;
    }

    /// <summary>Says what the host player's seat controls do.</summary>
    /// <remarks>
    /// <para>Purpose: A short line under the table, as in the mockup, in words that match the controls that exist.</para>
    /// <para>When to use: For the host player.</para>
    /// <para>Expected outcome: One sentence for a new match and one for a saved match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loaded">Whether the lobby is that of a saved match.</param>
    private static string HostNoteText(bool loaded) => loaded
        ? "Host controls on each seat: give a human seat to the AI, or remove a player. A seat with nobody plays its standing orders until somebody takes it."
        : "Host controls on each seat: swap Human and AI, close it, or remove a player. Each seat picks a home region of its own.";

    /// <summary>Redraws the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Builds one line for each seat that is not closed.</para>
    /// <para>When to use: When the rows' content changed.</para>
    /// <para>Expected outcome: The rows are replaced and the name field follows the player's own name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="input">The lobby.</param>
    /// <param name="homes">The homes of the map.</param>
    private void Rebuild(HostLobbyView view, LobbyInput input, ImmutableArray<HomeSummary> homes)
    {
        Clear(_rows);
        Clear(_heading);
        bool hasActions = view.Rows.Any(row => !row.Closed && (row.Controls.CanTake || row.Controls.CanLeave || row.Controls.CanRelease || row.Controls.CanRemove));
        _heading.AddChild(NetworkLobbyRows.Heading(Compact, hasActions));
        var actions = new LobbyRowActions(
            seat => TakeSeatRequested?.Invoke(seat),
            () => LeaveSeatRequested?.Invoke(),
            (seat, home) => HomePicked?.Invoke(seat, home),
            seat => Asked?.Invoke(RemovePlayerText.Release(view.Rows.First(row => row.Number == seat).Player), () => RemovalConfirmed?.Invoke(seat, false)),
            seat => Asked?.Invoke(RemovePlayerText.Remove(view.Rows.First(row => row.Number == seat).Player, view.Rows.First(row => row.Number == seat).Status is not "Away"), () => RemovalConfirmed?.Invoke(seat, true)))
        {
            Kind = (seat, kind) => SeatKindChosen?.Invoke(seat, kind),
        };
        LobbySeatRow? mine = null;
        foreach (LobbySeatRow row in view.Rows.Where(row => !row.Closed))
        {
            LobbySeatInput? seat = input.Seats.FirstOrDefault(candidate => candidate.Number == row.Number);
            ImmutableArray<HomeChoice> choices = row.Controls.CanPickHome ? LobbyHomeChoices.For(input, view, row.Number, homes) : [];
            ImmutableArray<SeatKindChoice> kinds = seat is not null ? HostSeatKindChoices.ForRow(row.Controls, seat.Kind, input.Loaded) : [];
            Control? commander = row.Controls.CanSetCommander ? CommanderButton?.Invoke(row.Number - 1) : null;
            _rows.AddChild(NetworkLobbyRows.Row(row, new SeatRowParts(choices, seat?.HomeId, kinds, commander) { Compact = Compact, HasActions = hasActions }, actions));
            mine = row.Controls.CanRename ? row : mine;
        }

        _nameRow.Visible = mine is not null;
        if (mine is not null && !_name.HasFocus() && input.Seats.FirstOrDefault(seat => seat.Number == mine.Number)?.PlayerName is { } own)
        {
            _name.Text = own;
        }
    }

    /// <summary>Sends the player's name.</summary>
    /// <remarks>
    /// <para>Purpose: Enter and Rename do the same.</para>
    /// <para>When to use: When either is pressed.</para>
    /// <para>Expected outcome: Raises <see cref="NameChanged"/> for a name with text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendName()
    {
        string name = Nicknames.Normalize(_name.Text);
        if (name.Length > 0)
        {
            NameChanged?.Invoke(name);
        }
    }

    /// <summary>Removes every child of a box.</summary>
    /// <remarks>
    /// <para>Purpose: The rows are rebuilt when they change.</para>
    /// <para>When to use: Before a box is filled again.</para>
    /// <para>Expected outcome: The box is empty and the old children are freed at the end of the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The box.</param>
    private static void Clear(Container box)
    {
        foreach (Node child in box.GetChildren())
        {
            box.RemoveChild(child);
            child.QueueFree();
        }
    }
}
