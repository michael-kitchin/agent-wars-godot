using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The lobby of a match that several people play, as a guest and as a player in control see it.</summary>
/// <remarks>
/// <para>Purpose: Shows <see cref="HostLobbyView"/> in three columns, as the mockup of the host lobby does: the map, forces and game options on the left (<see cref="NetworkSetupColumn"/>), the seat table with the start row in the middle (<see cref="NetworkSeatTable"/>), and the invitation and the chat on the right (<see cref="NetworkInviteColumn"/>), under a bar with Leave lobby and over a footer with the lobby's state. A control exists only where the model enabled it, and the host checks every request again.</para>
/// <para>When to use: After a sign-in to a host that is still in its lobby, until the match starts or the player leaves.</para>
/// <para>Expected outcome: Raises one event for each request that the player makes. Nothing here sends it. The map of the lobby shows behind the columns where the window is wider than they are.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NetworkLobbyScreen : Control
{
    /// <summary>The name of the screen's node.</summary>
    public const string NodeName = "NetworkLobby";

    /// <summary>The ground that clears while the map behind the screen is drawn.</summary>
    private ColorRect _backdrop = null!;

    /// <summary>The role words at the top right.</summary>
    private Label _role = null!;

    /// <summary>The box of the three columns.</summary>
    private readonly HBoxContainer _columns = new() { Name = "Columns" };

    /// <summary>The left column.</summary>
    private readonly NetworkSetupColumn _setup = new();

    /// <summary>The middle column.</summary>
    private readonly NetworkSeatTable _seats = new();

    /// <summary>The right column.</summary>
    private readonly NetworkInviteColumn _invite = new();

    /// <summary>Folds the side columns into panels when the window is too narrow for them.</summary>
    private NetworkLobbyFold? _fold;

    /// <summary>The state of the lobby at the bottom left.</summary>
    private readonly Label _statusLine = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The hint at the bottom right.</summary>
    private readonly Label _hint = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The line that shows a refusal or a lost connection for a few seconds.</summary>
    private readonly Label _notice = NetworkLobbyRows.Small(string.Empty, ChromeColors.ErrorText);

    /// <summary>The seconds that the notice still shows.</summary>
    private double _noticeLeft;

    /// <summary>The question before a start with empty seats, or a removal.</summary>
    private readonly ConfirmDialog _confirm = new();

    /// <summary>The question that the confirm dialog's answer belongs to.</summary>
    private Action? _confirmed;

    /// <summary>Whether the map behind the screen is drawn.</summary>
    private bool _previewDrawn;

    /// <summary>The words that name the map still loading, shown on the dark ground right of the columns.</summary>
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

    /// <summary>Raised when Leave lobby is pressed.</summary>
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

    /// <summary>Raised when the host player presses Load saved match.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the system's file dialog.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LoadRequested;

    /// <summary>Raised when the host player picks another map.</summary>
    /// <remarks>
    /// <para>Purpose: A map change is a request to the host.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the map's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? MapPicked
    {
        add => _setup.MapPicked += value;
        remove => _setup.MapPicked -= value;
    }

    /// <summary>Raised when the host player changes a game option or the forces.</summary>
    /// <remarks>
    /// <para>Purpose: The options go to the host as one request.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the whole set of options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyOptions>? SetupChanged
    {
        add => _setup.SetupChanged += value;
        remove => _setup.SetupChanged -= value;
    }

    /// <summary>Raised when the host player picks a choice in an option row for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: Each such row is a drop-down.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the row's key and the index of the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string, int>? OptionPicked
    {
        add => _setup.OptionPicked += value;
        remove => _setup.OptionPicked -= value;
    }

    /// <summary>Raised when the host player flips a check box in an option row for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: The on-or-off rows are check boxes.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the row's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? OptionToggled
    {
        add => _setup.OptionToggled += value;
        remove => _setup.OptionToggled -= value;
    }

    /// <summary>Raised when the host player changes a commander.</summary>
    /// <remarks>
    /// <para>Purpose: The driver sends the model to the lobby and keeps the keys on this computer.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the model after the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyModel>? CommandersChanged
    {
        add => _setup.CommandersChanged += value;
        remove => _setup.CommandersChanged -= value;
    }

    /// <summary>Raised when the host player presses Add a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the next closed seat for a player.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? AddSeatRequested
    {
        add => _seats.AddSeatRequested += value;
        remove => _seats.AddSeatRequested -= value;
    }

    /// <summary>The dialog of the door.</summary>
    /// <remarks>
    /// <para>Purpose: Open to players asks for a port and a password in it, and only its button starts the listener.</para>
    /// <para>When to use: By the host's driver.</para>
    /// <para>Expected outcome: Opens from the invitation card's button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OpenToPlayersDialog Door { get; } = new();

    /// <summary>The left column, for the host's driver to read the commanders from.</summary>
    /// <remarks>
    /// <para>Purpose: The driver reads the model's commander choices and sets the keys and the model list.</para>
    /// <para>When to use: By the host's driver.</para>
    /// <para>Expected outcome: The column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkSetupColumn Setup => _setup;

    /// <summary>Builds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ground, the top bar, the three columns and the footer.</para>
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
        AddChild(_previewName);
        _role = NetworkFrame.AddLobbyBar(this, HostLobbyModel.Title, () => LeaveRequested?.Invoke());
        _columns.AddThemeConstantOverride("separation", (int)NetworkLobbyColumns.Gap);
        _columns.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        _columns.OffsetLeft = NetworkLobbyColumns.Gap;
        _columns.OffsetTop = TopBar.BarHeight + NetworkLobbyColumns.Gap;
        _columns.OffsetBottom = -(FooterHeight + NetworkLobbyColumns.Gap);
        _columns.AddChild(_setup.Root);
        _columns.AddChild(_seats.Root);
        _columns.AddChild(_invite.Root);
        AddChild(_columns);
        _fold = new NetworkLobbyFold(this, _columns, _setup.Root, _invite.Root, _role);
        AddFooter();
        AddChild(Door);
        AddChild(_confirm);
        AddChild(_setup.Options.Popover);
        AddChild(_setup.Commanders.Popover);
        _setup.Options.Popover.ForLobby();
        _confirm.Confirmed += () => _confirmed?.Invoke();
        Wire();
        Resized += Arrange;
        _setup.Root.MinimumSizeChanged += () => Callable.From(Arrange).CallDeferred();
        Arrange();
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
    /// <param name="heading">The question that heads the dialog.</param>
    public void Confirm(string sentence, Action then, string heading = "Change this seat?")
    {
        _confirmed = then;
        _confirm.Ask(heading, sentence, "Change it");
    }

    /// <summary>Shows a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the view to the three columns, the bar and the footer.</para>
    /// <para>When to use: After each lobby message and each chat line.</para>
    /// <para>Expected outcome: A field that the player is typing in keeps its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the model made.</param>
    /// <param name="input">The lobby that the view was made from.</param>
    /// <param name="maps">The maps installed on this computer.</param>
    /// <param name="map">The lobby's map when it is installed here.</param>
    public void Show(HostLobbyView view, LobbyInput input, ImmutableArray<MapSummary> maps, MapSummary? map)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(input);
        _role.Text = view.Role;
        _statusLine.Text = view.StatusLine;
        _hint.Text = view.Hint;
        _setup.Show(view, input, maps, map);
        _seats.Show(view, input, map?.Homes ?? []);
        _invite.Show(view, input);
        _fold?.CountChat(view.Chat.Length);
    }

    /// <summary>Shows the addresses that the open door has.</summary>
    /// <remarks>
    /// <para>Purpose: The invitation card shows where players join.</para>
    /// <para>When to use: When the door opens or closes.</para>
    /// <para>Expected outcome: One field with Copy for each address, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="addresses">The addresses with their port, empty while the door is closed.</param>
    public void SetAddresses(IReadOnlyList<string> addresses) => _invite.SetAddresses(addresses);

    /// <summary>Keeps the chat at its newest line and hides the notice in time.</summary>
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

        _invite.Tick();
    }

    /// <summary>Shows a sentence in the footer for a few seconds.</summary>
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

    /// <summary>The height of the footer.</summary>
    private const float FooterHeight = 34f;

    /// <summary>Joins the columns' events to this screen's events.</summary>
    /// <remarks>
    /// <para>Purpose: The flows subscribe to this screen alone.</para>
    /// <para>When to use: Once, when the screen is built.</para>
    /// <para>Expected outcome: Each column event raises the screen's event, with the questions that need a yes asked first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Wire()
    {
        _seats.TakeSeatRequested += seat => TakeSeatRequested?.Invoke(seat);
        _seats.LeaveSeatRequested += () => LeaveSeatRequested?.Invoke();
        _seats.HomePicked += (seat, home) => HomePicked?.Invoke(seat, home);
        _seats.NameChanged += name => NameChanged?.Invoke(name);
        _seats.SeatKindChosen += (seat, kind) => SeatKindChosen?.Invoke(seat, kind);
        _seats.LoadRequested += () => LoadRequested?.Invoke();
        _seats.Asked += (text, then) =>
        {
            _confirmed = then;
            _confirm.Ask(text.Heading, text.Body, text.ConfirmLabel);
        };
        _seats.RemovalConfirmed += (seat, remove) =>
        {
            if (remove)
            {
                RemoveConfirmed?.Invoke(seat);
            }
            else
            {
                ReleaseConfirmed?.Invoke(seat);
            }
        };
        _seats.StartPressed += question =>
        {
            if (question is not null)
            {
                _confirmed = () => StartRequested?.Invoke(true);
                _confirm.Ask(LobbyWaiting.ConfirmHeading, question, LobbyWaiting.ConfirmLabel);
            }
            else
            {
                StartRequested?.Invoke(false);
            }
        };
        _invite.ChatSent += text => ChatSent?.Invoke(text);
        _invite.DoorPressed += _ => Door.Open();
        _seats.CommanderButton = index => _setup.Model is { } model ? _setup.Commanders.ButtonFor(model, index) : null;
    }

    /// <summary>Adds the footer with the lobby's state, the notice and the hint.</summary>
    /// <remarks>
    /// <para>Purpose: The mockup shows the state at the bottom left and the hint at the bottom right.</para>
    /// <para>When to use: Once, when the screen is built.</para>
    /// <para>Expected outcome: A bar along the bottom edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddFooter()
    {
        var bar = new PanelContainer { Name = "LobbyFooter", CustomMinimumSize = new Vector2(0f, FooterHeight) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        bar.OffsetTop = -FooterHeight;
        bar.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthTop = 1, ContentMarginLeft = 20f, ContentMarginRight = 20f });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _statusLine.AutowrapMode = TextServer.AutowrapMode.Off;
        _statusLine.VerticalAlignment = VerticalAlignment.Center;
        _statusLine.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(_statusLine);
        _notice.Visible = false;
        _notice.AutowrapMode = TextServer.AutowrapMode.Off;
        _notice.VerticalAlignment = VerticalAlignment.Center;
        _notice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _notice.HorizontalAlignment = HorizontalAlignment.Center;
        row.AddChild(_notice);
        _hint.AutowrapMode = TextServer.AutowrapMode.Off;
        _hint.VerticalAlignment = VerticalAlignment.Center;
        _hint.HorizontalAlignment = HorizontalAlignment.Right;
        _hint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hint.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(_hint);
        bar.AddChild(row);
        AddChild(bar);
    }

    /// <summary>Sizes the columns to the window.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="NetworkLobbyColumns"/> works out the widths, and the map's name shows right of them.</para>
    /// <para>When to use: When the screen is built, each time its size changes, and when the settings column's content needs another width.</para>
    /// <para>Expected outcome: The columns have their widths, a side column that does not fit is folded into a panel that a button in the bar opens, and the preview's name is centered on the ground that remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Arrange()
    {
        // The content's own minimum, without the width set here, so that content wider than the column's share, with the scroll bar's room, widens the column and the folds follow it.
        NetworkLobbyColumns widths = NetworkLobbyColumns.For(Size.X, _setup.Root.GetMinimumSize().X);
        _setup.Root.CustomMinimumSize = new Vector2(widths.Left, 0f);
        _seats.Root.CustomMinimumSize = new Vector2(widths.Middle, 0f);
        _seats.Compact = widths.CompactSeats;
        _invite.Root.CustomMinimumSize = new Vector2(widths.Right, 0f);
        _fold?.Apply(widths, _columns.OffsetTop, _columns.OffsetBottom);
        _columns.OffsetRight = widths.Total - NetworkLobbyColumns.Gap;
        _previewName.OffsetLeft = widths.Total;
    }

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
}
