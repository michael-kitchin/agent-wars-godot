using System.Globalization;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The row above the bar with the turn field and the slider.</summary>
/// <remarks>
/// <para>Purpose: Copies the Electron panel's seek row: a field five characters wide and a slider over every step. The field shows an invalid entry in red as it is typed. Enter and leaving the field go to the turn, and Escape puts back the shown turn without closing the recording. The row holds no rule: it parses with <see cref="StepEntry"/> and reports what happened.</para>
/// <para>When to use: The replay panel makes one and slides it open with the expand button.</para>
/// <para>Expected outcome: Events for a typed turn, a drag and a key on the slider.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplaySeekRow : PanelContainer
{
    /// <summary>The most digits the field takes, which keeps an entry inside a long.</summary>
    private const int MaxDigits = 9;

    /// <summary>The field.</summary>
    private readonly LineEdit _field = new() { Name = "ReplayTurnField", Alignment = HorizontalAlignment.Center, MaxLength = MaxDigits, SelectAllOnFocus = true, CustomMinimumSize = new Vector2(54f, 0f), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.All };

    /// <summary>The slider.</summary>
    private readonly HSlider _slider = new() { Name = "ReplaySlider", Step = 1.0, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0f, 20f), FocusMode = FocusModeEnum.All, Scrollable = false };

    /// <summary>How many steps there are.</summary>
    /// <remarks>
    /// <para>Purpose: The field takes a place from 1 to this.</para>
    /// <para>When to use: Set by <see cref="Apply"/>.</para>
    /// <para>Expected outcome: 0 before the first model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _count;

    /// <summary>The text that the field shows for the step on screen.</summary>
    private string _shownText = string.Empty;

    /// <summary>Whether the thumb is held down.</summary>
    private bool _dragging;

    /// <summary>Creates the row.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the field, the slider and their looks once.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A row 10 px above and below its controls, 12 px at the sides, with a line under it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplaySeekRow()
    {
        Name = "ReplaySeekRow";
        var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 10f, ContentMarginBottom = 10f };
        box.SetBorderWidth(Side.Bottom, 1);
        this.OverrideStylebox("panel", box);
        StyleField();
        StyleSlider();
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(_field);
        row.AddChild(_slider);
        AddChild(row);
        _field.SetTip(ReplayPanelModel.StepFieldTip);
        _slider.SetTip(ReplayPanelModel.SliderTip);
        _field.TextChanged += OnTyped;
        _field.TextSubmitted += _ => Commit();
        _field.FocusExited += Commit;
        _field.GuiInput += OnFieldInput;
        _slider.DragStarted += () =>
        {
            _dragging = true;
            Pressed?.Invoke((int)_slider.Value);
        };
        _slider.DragEnded += _ =>
        {
            _dragging = false;
            Released?.Invoke();
        };
        _slider.ValueChanged += OnValue;
        _slider.GuiInput += OnSliderInput;
    }

    /// <summary>Raised when the thumb is pressed, with the step under it.</summary>
    public event Action<int>? Pressed;

    /// <summary>Raised when the thumb moves during a drag, with the step under it.</summary>
    public event Action<int>? Moved;

    /// <summary>Raised when the thumb is let go.</summary>
    public event Action? Released;

    /// <summary>Raised when a key moves the focused slider, with the new step. There is no preview for it.</summary>
    public event Action<int>? Keyed;

    /// <summary>Raised when an entry in the field is valid and the player committed it, with its step.</summary>
    public event Action<int>? TurnEntered;

    /// <summary>Whether the thumb is held down.</summary>
    public bool IsDragging => _dragging;

    /// <summary>The slider, which the panel offers as a place for the focus.</summary>
    public HSlider Slider => _slider;

    /// <summary>The field.</summary>
    public LineEdit Field => _field;

    /// <summary>Shows the position.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the range, the value and the field's text from the model. While the thumb is held, the value and the field are left to the drag, and a field that has the focus keeps what the player typed.</para>
    /// <para>When to use: After each change of the position.</para>
    /// <para>Expected outcome: The slider and the field match the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="count">How many steps there are.</param>
    public void Apply(ReplayPanelModel model, int count)
    {
        _count = count;
        _shownText = model.StepText;
        _field.PlaceholderText = ReplayPanelModel.StepName;
        _slider.MaxValue = model.SliderMax;
        _slider.Editable = model.CanSeek;
        _field.Editable = model.CanSeek;
        _slider.Modulate = model.CanSeek ? Colors.White : new Color(1f, 1f, 1f, 0.5f);
        if (!_dragging)
        {
            _slider.SetValueNoSignal(model.SliderValue);
            if (!_field.HasFocus())
            {
                _field.Text = model.StepText;
                MarkInvalid(false);
            }
        }
    }

    /// <summary>Follows the thumb with the field.</summary>
    /// <remarks>
    /// <para>Purpose: The field shows the turn under the thumb while it moves.</para>
    /// <para>When to use: When the slider's value changes.</para>
    /// <para>Expected outcome: A key moves straight to the turn, and a drag previews it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The slider's new value.</param>
    private void OnValue(double value)
    {
        int step = (int)value;
        if (step >= 0 && step < _count && !_field.HasFocus())
        {
            _field.Text = (step + 1).ToString(CultureInfo.InvariantCulture);
            MarkInvalid(false);
        }

        if (_dragging)
        {
            Moved?.Invoke(step);
        }
        else
        {
            Keyed?.Invoke(step);
        }
    }

    /// <summary>Keeps the digits that were typed and marks an entry that is not a recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: A letter is dropped as it is typed, so P in the field types nothing and never leaves the recording. An invalid entry gets a red border.</para>
    /// <para>When to use: On every change of the field's text.</para>
    /// <para>Expected outcome: The field holds only digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The new text.</param>
    private void OnTyped(string text)
    {
        string digits = new([.. text.Where(char.IsAsciiDigit)]);
        if (digits != text)
        {
            int caret = Math.Max(0, _field.CaretColumn - (text.Length - digits.Length));
            _field.Text = digits;
            _field.CaretColumn = caret;
            return;
        }

        MarkInvalid(!StepEntry.Parse(text, _count).IsValid);
    }

    /// <summary>Goes to the typed turn when it is valid.</summary>
    /// <remarks>
    /// <para>Purpose: Enter and leaving the field both commit an entry. An invalid entry stays as typed with its red border.</para>
    /// <para>When to use: On Enter and when the field loses the focus.</para>
    /// <para>Expected outcome: <see cref="TurnEntered"/> for a valid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Commit()
    {
        StepEntry entry = StepEntry.Parse(_field.Text, _count);
        MarkInvalid(!entry.IsValid);
        if (entry.Index is { } step)
        {
            TurnEntered?.Invoke(step);
        }
    }

    /// <summary>Puts Escape to work as a restore.</summary>
    /// <remarks>
    /// <para>Purpose: Escape in the field puts back the shown turn and does not close the recording, so the event is used up here.</para>
    /// <para>When to use: On every input event of the field.</para>
    /// <para>Expected outcome: Escape restores the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    private void OnFieldInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            _field.Text = _shownText;
            _field.CaretColumn = _shownText.Length;
            MarkInvalid(false);
            _field.AcceptEvent();
        }
    }

    /// <summary>Moves the focused slider with the keys that Godot leaves out.</summary>
    /// <remarks>
    /// <para>Purpose: Godot moves a horizontal slider with Left, Right, Home and End only, and Up and Down would move the focus to another control. The rule is in <see cref="SliderKeys"/>.</para>
    /// <para>When to use: On every input event of the slider.</para>
    /// <para>Expected outcome: Up, Down, Page Up and Page Down move the value, also while held, and are used up. A slider that is disabled keeps its value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    private void OnSliderInput(InputEvent @event)
    {
        SliderKey? key = @event is InputEventKey { Pressed: true } pressed
            ? pressed.Keycode switch
            {
                Key.Up => SliderKey.Up,
                Key.Down => SliderKey.Down,
                Key.Pageup => SliderKey.PageUp,
                Key.Pagedown => SliderKey.PageDown,
                _ => null,
            }
            : null;
        if (key is not { } known)
        {
            return;
        }

        if (_slider.Editable)
        {
            _slider.Value = SliderKeys.Move(known, (int)_slider.Value, (int)_slider.MaxValue);
        }

        _slider.AcceptEvent();
    }

    /// <summary>Colors the field's border for an invalid entry.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's field has the error color as a border and a one pixel outline.</para>
    /// <para>When to use: When the field's validity is known.</para>
    /// <para>Expected outcome: A red border, or the normal one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="invalid">Whether the entry is invalid.</param>
    private void MarkInvalid(bool invalid)
    {
        _field.OverrideStylebox("normal", FieldBox(invalid));
        _field.OverrideStylebox("focus", FieldBox(invalid, focused: true));
    }

    /// <summary>Gives the field its look.</summary>
    /// <remarks>
    /// <para>Purpose: The field colors of the other inputs, centered text.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A light field with dark text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StyleField()
    {
        MarkInvalid(false);
        _field.OverrideStylebox("read_only", FieldBox(false));
        foreach (string color in new[] { "font_color", "font_selected_color", "caret_color" })
        {
            _field.AddThemeColorOverride(color, ChromeTheme.ToColor(ChromeColors.FieldText));
        }

        _field.AddThemeColorOverride("font_uneditable_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        _field.AddThemeColorOverride("selection_color", ChromeTheme.ToColor(ChromeColors.Accent) with { A = 0.5f });
    }

    /// <summary>Makes a box of the field.</summary>
    /// <remarks>
    /// <para>Purpose: A 2 px radius, the field colors, and the error color for an invalid entry.</para>
    /// <para>When to use: By <see cref="MarkInvalid"/> and the constructor.</para>
    /// <para>Expected outcome: A flat box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="invalid">Whether the entry is invalid.</param>
    /// <param name="focused">Whether the field has the focus.</param>
    private static StyleBoxFlat FieldBox(bool invalid, bool focused = false)
    {
        RgbColor border = invalid ? ChromeColors.ErrorText : ChromeColors.FieldBorder;
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(border), ContentMarginLeft = 6f, ContentMarginRight = 6f, ContentMarginTop = 2f, ContentMarginBottom = 2f };
        box.SetBorderWidthAll(invalid || focused ? 2 : 1);
        box.SetCornerRadiusAll(2);
        return box;
    }

    /// <summary>Gives the slider its look.</summary>
    /// <remarks>
    /// <para>Purpose: A thin track with the accent color of the reference's style sheet and a round thumb.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A themed slider.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StyleSlider()
    {
        var track = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginTop = 2f, ContentMarginBottom = 2f };
        track.SetCornerRadiusAll(2);
        StyleBoxFlat filled = (StyleBoxFlat)track.Duplicate();
        filled.BgColor = ChromeTheme.ToColor(ChromeColors.Accent);
        _slider.OverrideStylebox("slider", track);
        _slider.OverrideStylebox("grabber_area", filled);
        _slider.OverrideStylebox("grabber_area_highlight", filled);
        _slider.OverrideIcon("grabber", ChromeIcons.Grabber(false));
        _slider.OverrideIcon("grabber_highlight", ChromeIcons.Grabber(true));
        _slider.OverrideIcon("grabber_disabled", ChromeIcons.Grabber(false));
    }
}
