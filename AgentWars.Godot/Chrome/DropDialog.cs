using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The question about a player who dropped, after board 05.</summary>
/// <remarks>
/// <para>Purpose: Lets the person in control say what a dropped player's seat does. It blocks nothing: the map stays in reach, and closing it leaves the match paused and the question on the Players tab.</para>
/// <para>When to use: Built once by the match's players feed, as a child of the match screen.</para>
/// <para>Expected outcome: Answering raises <see cref="Answered"/> once and closes the dialog. Later, the host's first answer closes it for everyone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class DropDialog : PanelContainer
{
    /// <summary>The title.</summary>
    private readonly Label _title = new();

    /// <summary>The explanation under it.</summary>
    private readonly Label _body = NetworkLobbyRows.Small(string.Empty, ChromeColors.Text);

    /// <summary>The choices.</summary>
    private readonly VBoxContainer _options = new() { Name = "DropOptions" };

    /// <summary>What the other players are told.</summary>
    private readonly Label _others = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>Why this player may answer.</summary>
    private readonly Label _reason = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>Whether the player closed the dialog for the question that is open.</summary>
    private bool _dismissed;

    /// <summary>The seat of the open question, or null.</summary>
    private int? _seat;

    /// <summary>Raised with the seat and the answer when a choice is pressed.</summary>
    public event Action<int, DropAnswerKind>? Answered;

    /// <summary>Builds the hidden dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the choices and the close button.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A hidden panel in the middle of the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DropDialog()
    {
        Name = "DropDialog";
        Visible = false;
        CustomMinimumSize = new Vector2(520f, 0f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Loss), ContentMarginLeft = 22f, ContentMarginRight = 22f, ContentMarginTop = 18f, ContentMarginBottom = 18f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        AddThemeStyleboxOverride("panel", box);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        _title.AddThemeFontSizeOverride("font_size", 18);
        _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        column.AddChild(_title);
        _body.AddThemeFontSizeOverride("font_size", 14);
        column.AddChild(_body);
        _options.AddThemeConstantOverride("separation", 8);
        column.AddChild(_options);
        column.AddChild(_others);
        column.AddChild(_reason);
        var close = new Button { Text = "Decide later", Name = "DecideLater", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        close.Pressed += () =>
        {
            _dismissed = true;
            Visible = false;
        };
        column.AddChild(close);
        AddChild(column);
    }

    /// <summary>Whether the dialog shows.</summary>
    public bool IsOpen => Visible;

    /// <summary>Shows the open question, or hides the dialog when none is open for this client.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog follows the host's pause message. A player who closed it for a question does not see it again for the same question, and it comes back for the next one.</para>
    /// <para>When to use: After each pause message and players message.</para>
    /// <para>Expected outcome: Shown when <paramref name="view"/> is set and was not dismissed. Hidden when it is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The question, or null.</param>
    /// <param name="seat">The seat that it is about, or null.</param>
    public void Follow(DropDialogView? view, int? seat)
    {
        if (view is null || seat is null)
        {
            _seat = null;
            _dismissed = false;
            Visible = false;
            return;
        }

        if (_seat != seat)
        {
            _seat = seat;
            _dismissed = false;
        }

        _title.Text = view.Title;
        _body.Text = view.Body;
        _others.Text = view.OthersSee is { } others ? $"Other players see: \"{others}\"" : string.Empty;
        _others.Visible = view.OthersSee is not null;
        _reason.Text = view.Reason ?? string.Empty;
        _reason.Visible = view.Reason is not null;
        foreach (Node child in _options.GetChildren())
        {
            _options.RemoveChild(child);
            child.QueueFree();
        }

        int answered = seat.Value;
        foreach (DropOption option in view.Options)
        {
            var button = new Button { Text = option.Title + "\n" + option.Description, Name = "Drop" + option.Kind, Disabled = !option.Enabled, FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(470f, 58f) };
            button.AddThemeFontSizeOverride("font_size", 13);
            if (option.DisabledTip is { } tip)
            {
                button.SetTip(tip);
            }

            DropAnswerKind kind = option.Kind;
            button.Pressed += () =>
            {
                _dismissed = true;
                Visible = false;
                Answered?.Invoke(answered, kind);
            };
            _options.AddChild(button);
        }

        if (!_dismissed && !Visible)
        {
            Visible = true;
            MoveToFront();
        }
    }

    /// <summary>Shows the dialog again, for the Answer button of the Players tab.</summary>
    /// <remarks>
    /// <para>Purpose: Closing the dialog leaves the question on the tab, and this brings it back.</para>
    /// <para>When to use: When Answer is pressed.</para>
    /// <para>Expected outcome: The dialog shows when a question is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reopen()
    {
        _dismissed = false;
        if (_seat is not null)
        {
            Visible = true;
            MoveToFront();
        }
    }
}
