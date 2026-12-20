using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The lobby of a match that several people play, as a guest and as a player in control see it.</summary>
/// <remarks>
/// <para>Purpose: Shows <see cref="HostLobbyView"/>: the seat rows, the options, who the start waits for, the chat and the buttons. A control exists only where the model enabled it, and the host checks every request again.</para>
/// <para>When to use: After a sign-in to a host that is still in its lobby, until the match starts or the player leaves.</para>
/// <para>Expected outcome: Raises one event for each request that the player makes. Nothing here sends it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NetworkLobbyScreen : Control
{
    /// <summary>The width of the panel, wide enough for a long home name in its drop-down.</summary>
    private const float PanelWidth = 880f;

    /// <summary>The ground that clears while the map behind the screen is drawn.</summary>
    private ColorRect _backdrop = null!;

    /// <summary>The role line at the top of the panel.</summary>
    private readonly Label _role = new();

    /// <summary>The status line.</summary>
    private readonly Label _statusLine = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The header over the seat rows.</summary>
    private readonly Label _seatsHeader = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The seat rows.</summary>
    private readonly VBoxContainer _seats = new() { Name = "Seats" };

    /// <summary>The option rows.</summary>
    private readonly VBoxContainer _options = new() { Name = "Options" };

    /// <summary>The notes under the options and the waiting sentences.</summary>
    private readonly VBoxContainer _notes = new();

    /// <summary>The row with the player's own name, shown while the model lets the player rename.</summary>
    private readonly HBoxContainer _nameRow = new() { Name = "NameRow", Visible = false };

    /// <summary>The field of the player's own name.</summary>
    private readonly LineEdit _name = new() { MaxLength = Nicknames.MaxLength, CustomMinimumSize = new Vector2(170f, 0f) };

    /// <summary>The chat lines.</summary>
    private readonly VBoxContainer _chat = new();

    /// <summary>The scroll that holds the chat lines.</summary>
    private readonly ScrollContainer _chatScroll = new() { CustomMinimumSize = new Vector2(0f, 64f), Name = "ChatScroll" };

    /// <summary>The field of the chat line to send.</summary>
    private readonly LineEdit _chatLine = new() { MaxLength = 300, PlaceholderText = "Say something to the lobby", SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = "ChatLine" };

    /// <summary>The button that starts the match.</summary>
    private readonly Button _start = new() { Name = "StartGame", CustomMinimumSize = new Vector2(0f, 40f) };

    /// <summary>The line that says why the match cannot start, or that it can.</summary>
    private readonly Label _footer = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The line that shows a refusal or a lost connection for a few seconds.</summary>
    private readonly Label _notice = NetworkLobbyRows.Small(string.Empty, ChromeColors.ErrorText);

    /// <summary>The seconds that the notice still shows.</summary>
    private double _noticeLeft;

    /// <summary>The question before a start with empty seats, or a removal.</summary>
    private readonly ConfirmDialog _confirm = new();

    /// <summary>The question that the confirm dialog's answer belongs to.</summary>
    private Action? _confirmed;

    /// <summary>The question to ask before the start, or null for none.</summary>
    private string? _startQuestion;

    /// <summary>Whether the chat should scroll to its end on the next frame.</summary>
    private bool _stick;

    /// <summary>Whether the map behind the screen is drawn.</summary>
    private bool _previewDrawn;

    /// <summary>The words that name the map still loading, shown on the dark ground right of the panel.</summary>
    private readonly Label _previewName = new() { Name = "PreviewName", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Raised when the player takes a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client which seat.</para>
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
    /// <para>Purpose: Tells the client the seat and the home.</para>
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

    /// <summary>Raised when a chat line is sent.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the line to the lobby.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the line, never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? ChatSent;

    /// <summary>Raised when Start game is pressed and confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the host to start.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries whether the player confirmed a start with empty seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? StartRequested;

    /// <summary>Raised when a seat of an away player is released.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the seat to anyone.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the seat number, after the player confirmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? ReleaseConfirmed;

    /// <summary>Raised when a player is removed.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the player out of the lobby.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the seat number, after the player confirmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? RemoveConfirmed;

    /// <summary>Raised when Leave is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the lobby.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveRequested;

    /// <summary>Raised when the host player changes what a seat is.</summary>
    /// <remarks>
    /// <para>Purpose: Opening, closing and giving a seat to an AI commander are requests to the host.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised with the seat's number and the kind it becomes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, LobbySeatKindInput>? SeatKindChosen;

    /// <summary>Raised when the host player presses the value of an option row.</summary>
    /// <remarks>
    /// <para>Purpose: The row steps to its next choice, which <see cref="HostOptionCycle"/> works out.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised with the row's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? OptionPressed;

    /// <summary>The box above the seats where the host's own controls go.</summary>
    /// <remarks>
    /// <para>Purpose: The host's controls are built by a class of their own and placed here, so this screen holds no host-only widget.</para>
    /// <para>When to use: By <see cref="HostLobbyBar"/>.</para>
    /// <para>Expected outcome: An empty box that shows only when something is in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public VBoxContainer HostSlot { get; } = new() { Name = "HostSlot" };

    /// <summary>Builds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ground, the top bar and the panel with its fixed parts.</para>
    /// <para>When to use: Called by Godot when the node enters the tree.</para>
    /// <para>Expected outcome: An empty lobby that waits for <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop = NetworkFrame.AddBackdrop(this);
        _previewName.AddThemeFontSizeOverride("font_size", 22);
        _previewName.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _previewName.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _previewName.OffsetLeft = LobbyPanelPlace.Inset + PanelWidth;
        AddChild(_previewName);
        NetworkFrame.AddTopBar(this, HostLobbyModel.Title, () => LeaveRequested?.Invoke(), "Leave");
        var panel = new PanelContainer { Name = "LobbyPanel", CustomMinimumSize = new Vector2(PanelWidth, 0f) };
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        panel.OffsetLeft = LobbyPanelPlace.Inset;
        panel.OffsetRight = LobbyPanelPlace.Inset + PanelWidth;
        panel.OffsetTop = TopBar.BarHeight + LobbyPanelPlace.Inset;
        panel.OffsetBottom = -LobbyPanelPlace.Inset;
        panel.AddThemeStyleboxOverride("panel", NetworkFrame.PanelBox());
        AddChild(panel);
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 6);
        var top = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        top.AddThemeConstantOverride("separation", 6);
        var topScroll = new ScrollContainer { Name = "LobbyScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        topScroll.AddChild(top);
        body.AddChild(topScroll);
        _role.AddThemeFontSizeOverride("font_size", 15);
        _role.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        top.AddChild(_role);
        top.AddChild(_statusLine);
        top.AddChild(HostSlot);
        top.AddChild(_seatsHeader);
        _seats.AddThemeConstantOverride("separation", 4);
        top.AddChild(_seats);
        _nameRow.AddThemeConstantOverride("separation", 8);
        _nameRow.AddChild(new Label { Text = "Your name" });
        _nameRow.AddChild(_name);
        var rename = new Button { Text = "Rename", Name = "Rename" };
        rename.Pressed += SendName;
        _name.TextSubmitted += _ => SendName();
        _nameRow.AddChild(rename);
        top.AddChild(_nameRow);
        top.AddChild(Rule());
        _options.AddThemeConstantOverride("separation", 2);
        top.AddChild(_options);
        top.AddChild(_notes);
        body.AddChild(Rule());
        _chat.AddThemeConstantOverride("separation", 2);
        _chat.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _chatScroll.AddChild(_chat);
        body.AddChild(_chatScroll);
        var chatRow = new HBoxContainer();
        chatRow.AddThemeConstantOverride("separation", 8);
        chatRow.AddChild(_chatLine);
        var send = new Button { Text = "Send", Name = "Send" };
        send.Pressed += SendChat;
        _chatLine.TextSubmitted += _ => SendChat();
        chatRow.AddChild(send);
        body.AddChild(chatRow);
        body.AddChild(_footer);
        _notice.Visible = false;
        body.AddChild(_notice);
        _start.Pressed += OnStart;
        _start.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        body.AddChild(_start);
        panel.AddChild(NetworkFrame.Padded(body));
        AddChild(_confirm);
        _confirm.Confirmed += () => _confirmed?.Invoke();
    }

    /// <summary>Clears the ground while the map behind the screen is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The preview of the lobby's map shows through, as it does behind the new-game screen.</para>
    /// <para>When to use: When the preview reports its state.</para>
    /// <para>Expected outcome: The ground is clear while the map is drawn, and dark otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">The name of the map that loads, or null.</param>
    /// <param name="drawn">Whether the map is drawn.</param>
    public void SetPreviewStatus(string? loading, bool drawn)
    {
        _previewDrawn = drawn;
        _previewName.Text = LobbyPreviewRows.LoadingText(loading);
        _previewName.Visible = _previewName.Text.Length > 0;
        ApplyGround();
    }

    /// <summary>Asks the player a question before a change that the host wants confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: The host answers a change that would remove a player with a sentence, and the player says yes or no here.</para>
    /// <para>When to use: When the host asks for confirmation.</para>
    /// <para>Expected outcome: The dialog opens, and <paramref name="then"/> runs only on yes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The host's sentence.</param>
    /// <param name="then">What a yes does.</param>
    public void Confirm(string sentence, Action then)
    {
        _confirmed = then;
        _confirm.Ask("Change this seat?", sentence, "Change it");
    }

    /// <summary>Shows a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Redraws the rows, the options, the notes, the chat and the buttons from the model's view.</para>
    /// <para>When to use: After each lobby message and each chat line.</para>
    /// <para>Expected outcome: A field that the player is typing in keeps its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the model made.</param>
    /// <param name="input">The lobby that the view was made from.</param>
    /// <param name="homes">The homes of the lobby's map, or none when the map is not installed here.</param>
    public void Show(HostLobbyView view, LobbyInput input, ImmutableArray<HomeSummary> homes)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(input);
        _role.Text = view.Role;
        _statusLine.Text = view.StatusLine;
        _seatsHeader.Text = view.SeatsHeader;
        Clear(_seats);
        var actions = new LobbyRowActions(
            seat => TakeSeatRequested?.Invoke(seat),
            () => LeaveSeatRequested?.Invoke(),
            (seat, home) => HomePicked?.Invoke(seat, home),
            seat => Ask(RemovePlayerText.Release(view.Rows.First(row => row.Number == seat).Player), () => ReleaseConfirmed?.Invoke(seat)),
            seat => Ask(RemovePlayerText.Remove(view.Rows.First(row => row.Number == seat).Player, false), () => RemoveConfirmed?.Invoke(seat)))
        {
            Kind = (seat, kind) => SeatKindChosen?.Invoke(seat, kind),
        };
        LobbySeatRow? mine = null;
        foreach (LobbySeatRow row in view.Rows)
        {
            ImmutableArray<HomeChoice> choices = row.Controls.CanPickHome ? LobbyHomeChoices.For(input, view, row.Number, homes) : [];
            string? home = input.Seats.FirstOrDefault(seat => seat.Number == row.Number)?.HomeId;
            LobbySeatKindInput? kind = input.Seats.FirstOrDefault(seat => seat.Number == row.Number)?.Kind;
            ImmutableArray<SeatKindChoice> kinds = row.Controls.CanChangeKind && kind is { } now ? HostSeatKindChoices.For(now, input.Loaded) : [];
            _seats.AddChild(NetworkLobbyRows.Row(row, choices, home, actions, kinds));
            mine = row.Controls.CanRename ? row : mine;
        }

        _nameRow.Visible = mine is not null;
        if (mine is not null && !_name.HasFocus() && input.Seats.FirstOrDefault(seat => seat.Number == mine.Number)?.PlayerName is { } own)
        {
            _name.Text = own;
        }

        Clear(_options);
        foreach (HostLobbyOptionRow option in view.Options)
        {
            _options.AddChild(NetworkLobbyRows.Option(option, key => OptionPressed?.Invoke(key)));
        }

        Clear(_notes);
        AddNote(view.DefaultsNote);
        AddNote(view.AiNote);
        AddNote(view.Hint);
        ShowChat(view.Chat);
        _footer.Text = view.Footer;
        _start.Visible = view.Controls.CanStart;
        _start.Text = view.StartLabel;
        _start.Disabled = !view.StartEnabled;
        _startQuestion = view.StartQuestion;
        _chatLine.Editable = view.Controls.CanChat;
    }

    /// <summary>Keeps the chat at its newest line.</summary>
    /// <remarks>
    /// <para>Purpose: The scroll bar's range is known only after the lines have a size.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The chat shows its end after a new line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_noticeLeft > 0.0)
        {
            _noticeLeft -= delta;
            _notice.Visible = _noticeLeft > 0.0;
        }

        if (_stick)
        {
            _stick = false;
            _chatScroll.ScrollVertical = (int)_chatScroll.GetVScrollBar().MaxValue;
        }
    }

    /// <summary>Shows a sentence under the footer for a few seconds.</summary>
    /// <remarks>
    /// <para>Purpose: A refused request, or a connection that is being mended, must not pass unseen.</para>
    /// <para>When to use: When the host refuses a request or the link reconnects.</para>
    /// <para>Expected outcome: The sentence shows in the error color and hides by itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence, or null for none.</param>
    public void ShowNotice(string? sentence)
    {
        _notice.Text = sentence ?? string.Empty;
        _noticeLeft = string.IsNullOrWhiteSpace(sentence) ? 0.0 : 6.0;
        _notice.Visible = _noticeLeft > 0.0;
    }

    /// <summary>Makes the divider line.</summary>
    /// <remarks>
    /// <para>Purpose: Separates the parts of the panel.</para>
    /// <para>When to use: When the panel is built.</para>
    /// <para>Expected outcome: A thin rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ColorRect Rule() => LobbyParts.Rule();

    /// <summary>Sets the ground's color from the preview's state.</summary>
    /// <remarks>
    /// <para>Purpose: A clear ground lets the map show, and its clicks go to the panel only.</para>
    /// <para>When to use: When the preview's state changes.</para>
    /// <para>Expected outcome: The ground follows the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyGround()
    {
        if (_backdrop is null)
        {
            return;
        }

        _backdrop.Color = _previewDrawn ? new Color(0f, 0f, 0f, 0f) : ChromeTheme.ToColor(ChromeColors.Bar);
        _backdrop.MouseFilter = _previewDrawn ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
    }

    /// <summary>Removes every child of a box.</summary>
    /// <remarks>
    /// <para>Purpose: The rows are rebuilt for each lobby state.</para>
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

    /// <summary>Adds a note when it has text.</summary>
    /// <remarks>
    /// <para>Purpose: The option notes show only when they apply.</para>
    /// <para>When to use: When the notes are rebuilt.</para>
    /// <para>Expected outcome: A muted, wrapped line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    private void AddNote(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            Label note = NetworkLobbyRows.Small(text, ChromeColors.MutedText);
            note.CustomMinimumSize = new Vector2(PanelWidth - 70f, 0f);
            _notes.AddChild(note);
        }
    }

    /// <summary>Redraws the chat lines.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the last lines of the lobby's chat, each with its sender.</para>
    /// <para>When to use: After each lobby state.</para>
    /// <para>Expected outcome: One wrapped label for each line, and the scroll goes to the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    private void ShowChat(ImmutableArray<LobbyChatLineInput> lines)
    {
        Clear(_chat);
        foreach (LobbyChatLineInput line in lines)
        {
            var label = new Label { Text = $"{line.From}: {line.Text}", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(PanelWidth - 70f, 0f) };
            label.AddThemeFontSizeOverride("font_size", 13);
            _chat.AddChild(label);
        }

        _stick = true;
    }

    /// <summary>Asks a question before an action that cannot be undone.</summary>
    /// <remarks>
    /// <para>Purpose: Removing a player and releasing a seat each ask first.</para>
    /// <para>When to use: When such a button is pressed.</para>
    /// <para>Expected outcome: The dialog opens, and the action runs only on its confirm.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The question's words.</param>
    /// <param name="then">What to do on confirm.</param>
    private void Ask(ConfirmText text, Action then)
    {
        _confirmed = then;
        _confirm.Ask(text.Heading, text.Body, text.ConfirmLabel);
    }

    /// <summary>Starts the match, after a question when the model has one.</summary>
    /// <remarks>
    /// <para>Purpose: A start with empty seats is confirmed first.</para>
    /// <para>When to use: When Start game is pressed.</para>
    /// <para>Expected outcome: Raises <see cref="StartRequested"/>, now or after the confirm.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnStart()
    {
        if (_startQuestion is { } question)
        {
            _confirmed = () => StartRequested?.Invoke(true);
            _confirm.Ask(LobbyWaiting.ConfirmHeading, question, LobbyWaiting.ConfirmLabel);
        }
        else
        {
            StartRequested?.Invoke(false);
        }
    }

    /// <summary>Sends the chat line.</summary>
    /// <remarks>
    /// <para>Purpose: Enter and Send do the same.</para>
    /// <para>When to use: When either is pressed.</para>
    /// <para>Expected outcome: Raises <see cref="ChatSent"/> for a line with text and clears the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendChat()
    {
        string text = _chatLine.Text.Trim();
        if (text.Length > 0)
        {
            ChatSent?.Invoke(text);
            _chatLine.Text = string.Empty;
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
}
