using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Network;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>What the player typed on the join screen.</summary>
/// <remarks>
/// <para>Purpose: Carries the three fields to the code that connects. The password is a plain string here, because the player typed it, and it is passed on once and cleared from the field when the sign-in succeeds.</para>
/// <para>When to use: Raised by <see cref="JoinScreen.JoinRequested"/>.</para>
/// <para>Expected outcome: The name as typed, the address as typed and the password, empty for none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The player's name.</param>
/// <param name="Address">The host's address.</param>
/// <param name="Password">The password, or an empty text.</param>
internal sealed record JoinRequest(string Name, string Address, string Password)
{
    /// <summary>Hides the password from every text made of this record.</summary>
    /// <remarks>
    /// <para>Purpose: A record prints its fields, and a password must never reach a log or a message.</para>
    /// <para>When to use: Called by the runtime when the record is turned into text.</para>
    /// <para>Expected outcome: A fixed text with no field in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override string ToString() => nameof(JoinRequest);
}

/// <summary>The screen where a player types a host's address, a name and a password, and joins.</summary>
/// <remarks>
/// <para>Purpose: Shows <see cref="JoinModel"/> and the recent games. Every text and every rule about enabling the button comes from Presentation. Nothing here connects.</para>
/// <para>When to use: Join multiplayer on the title screen opens it, and a refusal brings it back with the fields kept.</para>
/// <para>Expected outcome: Raises <see cref="JoinRequested"/>, <see cref="RecentChosen"/>, <see cref="RecentRemoved"/>, <see cref="CancelRequested"/> or <see cref="BackRequested"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class JoinScreen : Control
{
    /// <summary>The name field.</summary>
    private readonly LineEdit _name = NetworkFields.Light(new LineEdit { MaxLength = Nicknames.MaxLength, PlaceholderText = "Your name" });

    /// <summary>The address field.</summary>
    private readonly LineEdit _address = NetworkFields.Light(new LineEdit { MaxLength = 255, PlaceholderText = "192.168.1.20:47800" });

    /// <summary>The password field, which shows dots.</summary>
    private readonly LineEdit _password = NetworkFields.Light(new LineEdit { Secret = true, MaxLength = JoinModel.MaxPassword + 8, PlaceholderText = "Password, if the host set one" });

    /// <summary>The line under the name.</summary>
    private readonly Label _nameHint = Small(ChromeColors.MutedText);

    /// <summary>The line under the address.</summary>
    private readonly Label _addressProblem = Small(ChromeColors.ErrorText);

    /// <summary>The line under the password.</summary>
    private readonly Label _passwordProblem = Small(ChromeColors.ErrorText);

    /// <summary>The note that joining needs no key.</summary>
    private readonly Label _note = Small(ChromeColors.MutedText);

    /// <summary>The warning about what the connection protects.</summary>
    private readonly Label _warning = Small(ChromeColors.Text);

    /// <summary>The connecting state or the refusal.</summary>
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>The bar under the status line while a host is being reached or signed in to.</summary>
    private readonly AgentWars.Godot.Chrome.Progress.WorkBar _work = new(300f, 10f) { Name = "JoinWork" };

    /// <summary>The button that joins.</summary>
    private readonly Button _join = new() { Name = "JoinLobby", CustomMinimumSize = new Vector2(0f, 42f), SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The button that stops an attempt.</summary>
    private readonly Button _cancel = new() { Text = "Cancel", Name = "CancelAttempt", CustomMinimumSize = new Vector2(0f, 42f) };

    /// <summary>The list of recent games.</summary>
    private readonly VBoxContainer _recent = new() { Name = "RecentGames" };

    /// <summary>The phase of the attempt.</summary>
    private JoinPhase _phase;

    /// <summary>The attempt number while reconnecting.</summary>
    private int _attempt;

    /// <summary>The refusal to show, or null.</summary>
    private string? _refusal;

    /// <summary>Raised when Join lobby is pressed or Enter is pressed in a field.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client what to connect to.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the typed values. Raised only while the model allows joining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<JoinRequest>? JoinRequested;

    /// <summary>Raised when Rejoin or Join of a recent game is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client which entry the player chose, by its place in the list that was given.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the entry's index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? RecentChosen;

    /// <summary>Raised when a recent game's remove button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player drop an entry.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the entry's index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? RecentRemoved;

    /// <summary>Raised when Cancel is pressed during an attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the connection and returns to editing.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CancelRequested;

    /// <summary>Raised when Back is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Returns to the title screen.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? BackRequested;

    /// <summary>The text of the connection warning, which the host program owns.</summary>
    /// <remarks>
    /// <para>Purpose: Presentation cannot see the host project, so the client passes its words in.</para>
    /// <para>When to use: Set once before the screen shows.</para>
    /// <para>Expected outcome: The model shows this text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Warning { get; set; } = string.Empty;

    /// <summary>Builds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the dark ground, the top bar, the form and the recent games.</para>
    /// <para>When to use: Called by Godot when the node enters the tree.</para>
    /// <para>Expected outcome: The fields and buttons follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        NetworkFrame.AddBackdrop(this);
        NetworkFrame.AddTopBar(this, JoinModel.Title, () => BackRequested?.Invoke());
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore, OffsetTop = TopBar.BarHeight };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.OffsetTop = TopBar.BarHeight;
        AddChild(center);
        var panel = new NetworkCard("Join multiplayer", "JoinCard") { CustomMinimumSize = new Vector2(540f, 0f), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        panel.AddTitleTag(NetworkFields.NewTag());
        center.AddChild(panel);
        VBoxContainer form = panel.Body;
        form.AddThemeConstantOverride("separation", 6);
        form.AddChild(Field("Your name", _name, _nameHint));
        form.AddChild(Field("Host address", _address, _addressProblem));
        form.AddChild(Field("Password", _password, _passwordProblem));
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _warning.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note.CustomMinimumSize = new Vector2(480f, 0f);
        _warning.CustomMinimumSize = new Vector2(480f, 0f);
        _join.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.AddChild(_cancel);
        buttons.AddChild(_join);
        form.AddChild(buttons);
        form.AddChild(_status);
        form.AddChild(_work);
        form.AddChild(_recent);
        form.AddChild(_note);
        form.AddChild(_warning);
        _name.TextChanged += _ => Refresh();
        _address.TextChanged += _ => Refresh();
        _password.TextChanged += _ => Refresh();
        _name.TextSubmitted += _ => TryJoin();
        _address.TextSubmitted += _ => TryJoin();
        _password.TextSubmitted += _ => TryJoin();
        _join.Pressed += TryJoin;
        _cancel.Pressed += () => CancelRequested?.Invoke();
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree())
            {
                (_address.Text.Length == 0 ? _address : _password).GrabFocus();
            }
        };
        Refresh();
    }

    /// <summary>Fills the name and address, for a recent game that has no token.</summary>
    /// <remarks>
    /// <para>Purpose: Join on a recent game fills the form, and the player types the password.</para>
    /// <para>When to use: When the player picks such a game, and when a saved name is first shown.</para>
    /// <para>Expected outcome: The fields hold the values and the password field is empty and has focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name to show, or null to keep the one in the field.</param>
    /// <param name="address">The address to show, or null to keep the one in the field.</param>
    public void Fill(string? name, string? address)
    {
        if (name is not null)
        {
            _name.Text = name;
        }

        if (address is not null)
        {
            _address.Text = address;
        }

        _password.Text = string.Empty;
        Refresh();
        if (IsVisibleInTree())
        {
            _password.GrabFocus();
        }
    }

    /// <summary>Clears the password field.</summary>
    /// <remarks>
    /// <para>Purpose: After a sign-in nothing keeps the password.</para>
    /// <para>When to use: When the sign-in succeeded.</para>
    /// <para>Expected outcome: The field is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ClearPassword() => _password.Text = string.Empty;

    /// <summary>Shows the phase of the attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Connecting, signing in or reconnecting lock the fields, and a refusal unlocks them with its sentence.</para>
    /// <para>When to use: Whenever the attempt changes.</para>
    /// <para>Expected outcome: The status line, the buttons and the fields follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The phase.</param>
    /// <param name="refusal">The sentence to show while editing, or null.</param>
    /// <param name="attempt">The attempt number while reconnecting.</param>
    public void SetPhase(JoinPhase phase, string? refusal, int attempt)
    {
        _phase = phase;
        _refusal = refusal;
        _attempt = attempt;
        Refresh();
    }

    /// <summary>Lists the recent games.</summary>
    /// <remarks>
    /// <para>Purpose: Rejoin goes straight into the seat that a token holds, and Join fills the form.</para>
    /// <para>When to use: When the screen opens and after a sign-in or a removal.</para>
    /// <para>Expected outcome: One row for each game, newest first, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="games">The games, in the order that the indexes refer to.</param>
    public void SetRecent(IReadOnlyList<RecentGameInput> games)
    {
        foreach (Node child in _recent.GetChildren())
        {
            _recent.RemoveChild(child);
            child.QueueFree();
        }

        System.Collections.Immutable.ImmutableArray<RecentGameRow> rows = RecentGameRows.Of(games, DateTimeOffset.UtcNow);
        if (rows.IsEmpty)
        {
            return;
        }

        _recent.AddThemeConstantOverride("separation", 8);
        _recent.AddChild(new NetworkDashedRule());
        _recent.AddChild(NetworkFields.Caps(RecentGameRows.Heading));
        foreach (RecentGameRow row in rows)
        {
            _recent.AddChild(RecentLine(row));
        }
    }

    /// <summary>Builds the line of one recent game.</summary>
    /// <remarks>
    /// <para>Purpose: The host, who and when, with the button and a remove button.</para>
    /// <para>When to use: By <see cref="SetRecent"/>.</para>
    /// <para>Expected outcome: A row of controls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's text.</param>
    private HBoxContainer RecentLine(RecentGameRow row)
    {
        var line = new HBoxContainer { Name = "Recent" + row.Index };
        line.AddThemeConstantOverride("separation", 8);
        var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        texts.AddThemeConstantOverride("separation", 0);
        var title = new Label { Text = row.Title, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        var detail = Small(ChromeColors.MutedText);
        detail.Text = row.Detail;
        detail.AutowrapMode = TextServer.AutowrapMode.Off;
        detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        texts.AddChild(title);
        texts.AddChild(detail);
        line.AddChild(texts);
        var act = new Button { Text = row.ButtonLabel, Name = row.ButtonLabel };
        act.Pressed += () => RecentChosen?.Invoke(row.Index);
        line.AddChild(act);
        var remove = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = FocusModeEnum.None, Name = "Remove", CustomMinimumSize = new Vector2(30f, 0f), TooltipText = "Remove this game from the list" };
        remove.Pressed += () => RecentRemoved?.Invoke(row.Index);
        line.AddChild(remove);
        return line;
    }

    /// <summary>Makes a label of the small size.</summary>
    /// <remarks>
    /// <para>Purpose: Hints, problems and notes share one look.</para>
    /// <para>When to use: When the labels are made.</para>
    /// <para>Expected outcome: A label that wraps words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The text color.</param>
    private static Label Small(RgbColor color)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(color));
        return label;
    }

    /// <summary>Puts a caption, a field and its note in one box.</summary>
    /// <remarks>
    /// <para>Purpose: The three fields share one layout.</para>
    /// <para>When to use: When the form is built.</para>
    /// <para>Expected outcome: A box with the three parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="caption">The caption.</param>
    /// <param name="edit">The field.</param>
    /// <param name="note">The line under it.</param>
    private static VBoxContainer Field(string caption, LineEdit edit, Label note)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 2);
        box.AddChild(NetworkFields.Caps(caption));
        box.AddChild(edit);
        box.AddChild(note);
        return box;
    }

    /// <summary>Joins when the model allows it.</summary>
    /// <remarks>
    /// <para>Purpose: Enter in a field does what the button does.</para>
    /// <para>When to use: When Join lobby is pressed or Enter is pressed.</para>
    /// <para>Expected outcome: Raises <see cref="JoinRequested"/> only while the button is enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TryJoin()
    {
        if (!_join.Disabled)
        {
            JoinRequested?.Invoke(new JoinRequest(_name.Text, _address.Text, _password.Text));
        }
    }

    /// <summary>Redraws every text and every enabled state from the model.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing here decides: the model gives each text and flag.</para>
    /// <para>When to use: After each change of a field or of the phase.</para>
    /// <para>Expected outcome: The labels, the buttons and the fields follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Refresh()
    {
        JoinView view = JoinModel.Of(new JoinInput { Name = _name.Text, Address = _address.Text, Password = _password.Text, Phase = _phase, Refusal = _refusal, Attempt = _attempt, Warning = Warning });
        _nameHint.Text = view.NameHint;
        Put(_addressProblem, view.AddressProblem);
        Put(_passwordProblem, view.PasswordProblem);
        _note.Text = view.KeyNote;
        _warning.Text = view.Warning;
        _status.Text = view.Status ?? string.Empty;
        _status.Visible = view.Status is not null;
        _status.AddThemeColorOverride("font_color", ChromeTheme.ToColor(view.StatusIsError ? ChromeColors.ErrorText : ChromeColors.MutedText));
        _work.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _work.Track(_phase != JoinPhase.Editing);
        _join.Text = view.JoinLabel;
        _join.Disabled = !view.CanJoin;
        _cancel.Visible = view.CanCancel;
        _name.Editable = view.FieldsEditable;
        _address.Editable = view.FieldsEditable;
        _password.Editable = view.FieldsEditable;
    }

    /// <summary>Shows a line when it has text.</summary>
    /// <remarks>
    /// <para>Purpose: A field's problem shows only while there is one.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: The label shows the text or hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="text">The text, or null.</param>
    private static void Put(Label label, string? text)
    {
        label.Text = text ?? string.Empty;
        label.Visible = text is not null;
    }
}
