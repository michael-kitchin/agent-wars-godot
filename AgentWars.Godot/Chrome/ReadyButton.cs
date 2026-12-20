using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The button that ends planning.</summary>
/// <remarks>
/// <para>Purpose: Shows a <see cref="ReadyState"/>: its label, an optional second line and whether it can be pressed. It decides nothing; the state says which press the click means.</para>
/// <para>When to use: Add it to the console footer, call <see cref="Show"/> whenever the state changes, and listen to <see cref="PressedWith"/>.</para>
/// <para>Expected outcome: <see cref="PressedWith"/> is raised with the state's press when an enabled button is clicked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReadyButton : Button
{
    /// <summary>The press that a click means now.</summary>
    private ReadyPress _press;

    /// <summary>Raised when the button is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The game sends Ready, Un-ready or the next turn.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised only for a press other than none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReadyPress>? PressedWith;

    /// <summary>The check mark.</summary>
    private readonly TextureRect _check = new() { Texture = ChromeIcons.Check, CustomMinimumSize = new Vector2(18f, 18f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The words. They are not the button's own text, because Godot would put the check mark at the button's left edge, away from centered text.</summary>
    private readonly Label _words = new() { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The second line, such as "1 of 3 ready", under the words in a smaller muted type, as the board draws it.</summary>
    private readonly Label _second = new() { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The words of the state while the console is folded, for the tip, or null when it is not.</summary>
    public string? FoldedTip { get; private set; }

    /// <summary>The last state shown.</summary>
    private ReadyState? _state;

    /// <summary>Whether the console is folded, so the button is small.</summary>
    private bool _folded;

    /// <summary>Sets the size, lays the check mark and the words out, and connects the click.</summary>
    /// <remarks>
    /// <para>Purpose: Full width and 46 px, with 4 px corners and a check mark 8 px left of the semibold words, the pair centered, as the reference's.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A button across its parent, 46 pixels high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0f, 46f);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
        {
            var box = (StyleBoxFlat)GetThemeStylebox(state).Duplicate();
            box.SetCornerRadiusAll(4);
            AddThemeStyleboxOverride(state, box);
        }

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", -2);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 8);
        _words.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _second.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(_check);
        row.AddChild(_words);
        column.AddChild(row);
        column.AddChild(_second);
        center.AddChild(column);
        AddChild(center);
        Pressed += () =>
        {
            if (_press != ReadyPress.None)
            {
                PressedWith?.Invoke(_press);
            }
        };
        Apply();
    }

    /// <summary>Shows a state.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the label, second line and enabled flag.</para>
    /// <para>When to use: When the state changes, and once a second for a changing time.</para>
    /// <para>Expected outcome: The button reads like the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Show(ReadyState state)
    {
        if (state == _state)
        {
            return;
        }

        _press = state.Press;
        Disabled = !state.IsEnabled;
        _state = state;
        Apply();
    }

    /// <summary>Shrinks the button to the folded form.</summary>
    /// <remarks>
    /// <para>Purpose: Folded, only the check mark remains, 44 px high, and the AI wait wraps onto two lines.</para>
    /// <para>When to use: When the console folds or unfolds. A repeated call does nothing.</para>
    /// <para>Expected outcome: The button redraws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folded">Whether the console is folded.</param>
    public void SetFolded(bool folded)
    {
        if (folded == _folded)
        {
            return;
        }

        _folded = folded;
        CustomMinimumSize = new Vector2(0f, folded ? 44f : 46f);
        Apply();
    }

    /// <summary>Applies the last state to the check mark and the words.</summary>
    /// <remarks>
    /// <para>Purpose: The check mark sits with "Ready"; a wait label has no check.</para>
    /// <para>When to use: After a state or a fold.</para>
    /// <para>Expected outcome: The label matches the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Apply()
    {
        if (_state is null)
        {
            return;
        }

        bool isReadyWord = _state.Mode is ReadyMode.Ready or ReadyMode.Playback or ReadyMode.Resolving or ReadyMode.NextTurn;
        string text = _state.SecondLine is { } second ? $"{_state.Label}\n{second}" : _state.Label;
        bool stacked = !_folded && _state.SecondLine is not null;
        Color color = ChromeTheme.ToColor(Disabled ? ChromeColors.DisabledText : ChromeColors.Text);
        AccessibilityName = text;
        _check.Visible = isReadyWord;
        _check.Modulate = color;
        FoldedReady? folded = _folded ? FoldedReady.Of(_state) : null;
        FoldedTip = folded?.Tip;
        if (folded is not null)
        {
            _check.Texture = folded.Icon == FoldedReadyIcon.Undo ? ChromeIcons.Undo : ChromeIcons.Check;
            _check.Visible = folded.Icon != FoldedReadyIcon.None;
            _words.Visible = folded.Icon == FoldedReadyIcon.None;
            _words.Text = FoldedText(folded.Count ?? text);
            _second.Visible = folded.Icon != FoldedReadyIcon.None && folded.Count is not null;
            _second.Text = folded.Count ?? string.Empty;
            CustomMinimumSize = new Vector2(0f, folded.Icon == FoldedReadyIcon.None ? Math.Max(44f, (_words.Text.Count(c => c == '\n') + 1) * 14f + 12f) : 44f);
            _words.AddThemeFontSizeOverride("font_size", 11);
            _second.AddThemeFontSizeOverride("font_size", 12);
        }
        else
        {
            _check.Texture = ChromeIcons.Check;
            _words.Visible = true;
            _words.Text = stacked ? _state.Label : text;
            _words.AddThemeFontSizeOverride("font_size", stacked ? 15 : 16);
            _second.Visible = stacked;
            _second.Text = _state.SecondLine ?? string.Empty;
        }
        _second.AddThemeColorOverride("font_color", ChromeTheme.ToColor(Disabled ? ChromeColors.DisabledText : ChromeColors.MutedText));
        _words.AddThemeColorOverride("font_color", color);
    }

    /// <summary>Breaks a label so that it fits the folded rail.</summary>
    /// <remarks>
    /// <para>Purpose: The folded button is about 44 px wide, so "Un-ready", "Waiting on 2" and "AI: 00:30 (x2)" break at the hyphen and at spaces.</para>
    /// <para>When to use: By <see cref="Apply"/> while the console is folded.</para>
    /// <para>Expected outcome: One short word or two on each line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label, with its second line.</param>
    /// <returns>The text with line breaks.</returns>
    private static string FoldedText(string text) =>
        text.Replace(" (", "\n(", StringComparison.Ordinal).Replace("Un-ready", "Un-\nready", StringComparison.Ordinal).Replace("Waiting on ", "Waiting\non ", StringComparison.Ordinal);
}
