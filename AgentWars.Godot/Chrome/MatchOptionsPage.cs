using AgentWars.Godot.Chrome.Forms;
using AgentWars.Presentation.Forms;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Match tab of Settings: the options of the match in play, open for the host seat while it plans a turn.</summary>
/// <remarks>
/// <para>Purpose: Draws the options as the new-game screen's Game Options does, from a <see cref="MatchTabModel"/>. A row that can change is an open control, the rest are locked. An open tab has Cancel and Apply, and a locked one has Close. A line under the tabs says why a tab is locked, or what the host refused.</para>
/// <para>When to use: One in the Settings dialog.</para>
/// <para>Expected outcome: The page is rebuilt only when the model changes, and keeps its scroll position. Without a match it holds one sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchOptionsPage : VBoxContainer
{
    /// <summary>The window height kept for the dialog's title, tabs and buttons, so the rows scroll inside the rest.</summary>
    private const float ReservedHeight = 250f;

    /// <summary>The model the page was last drawn from.</summary>
    private MatchTabModel? _shown;

    /// <summary>Whether the page was drawn at least once, so an unchanged model is not drawn again.</summary>
    private bool _drawn;

    /// <summary>Raised when Close or Cancel is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog closes, and an edit is dropped.</para>
    /// <para>When to use: Subscribed by the dialog.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Raised when the player picks on an open row.</summary>
    /// <remarks>
    /// <para>Purpose: The edit takes the value and the page is drawn again.</para>
    /// <para>When to use: Subscribed by the dialog.</para>
    /// <para>Expected outcome: Raised for each pick with the option and its value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<MatchField, int>? Chosen;

    /// <summary>Raised when Apply is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The client sends what changed.</para>
    /// <para>When to use: Subscribed by the dialog.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? ApplyRequested;

    /// <summary>Draws the empty page.</summary>
    /// <remarks>
    /// <para>Purpose: Before a match the page holds one sentence.</para>
    /// <para>When to use: When the page enters the tree.</para>
    /// <para>Expected outcome: The sentence that says no match is in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 0);
        Rebuild(null);
    }

    /// <summary>Scrolls to the top.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens its dialog at the top.</para>
    /// <para>When to use: When the dialog opens.</para>
    /// <para>Expected outcome: The first section is in view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ScrollToTop()
    {
        if (GetNodeOrNull<ScrollContainer>("MatchOptionsScroll") is { } scroll)
        {
            scroll.ScrollVertical = 0;
        }
    }

    /// <summary>Draws a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the controls when the model differs from the one shown.</para>
    /// <para>When to use: When the tab's model changes.</para>
    /// <para>Expected outcome: The page shows the model. An equal model changes nothing, so an open list is not closed under the player's hand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null when no match is in play.</param>
    public void Show(MatchTabModel? model)
    {
        if (_drawn && Same(model, _shown))
        {
            return;
        }

        Rebuild(model);
    }

    /// <summary>Tells whether two models show the same.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the note, the buttons and the rows by value.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: True when drawing either gives the same page.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">One model.</param>
    /// <param name="b">The other.</param>
    /// <returns>Whether they are the same.</returns>
    private static bool Same(MatchTabModel? a, MatchTabModel? b) =>
        a is null || b is null ? a is null && b is null : a.Note == b.Note && a.Editable == b.Editable && a.Applying == b.Applying && a.Sections.SelectMany(section => section.Rows).SequenceEqual(b.Sections.SelectMany(section => section.Rows));

    /// <summary>Builds the controls of a model.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the note, the sections in a scroll area, and the buttons.</para>
    /// <para>When to use: When the model changes.</para>
    /// <para>Expected outcome: The page holds the controls of the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    private void Rebuild(MatchTabModel? model)
    {
        int kept = GetNodeOrNull<ScrollContainer>("MatchOptionsScroll")?.ScrollVertical ?? 0;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        _shown = model;
        _drawn = true;
        if (model is null)
        {
            AddChild(new Label { Text = MatchTabModel.NoMatch });
            return;
        }

        if (model.Note is { } text)
        {
            var note = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(340f, 0f), Name = "MatchOptionsNote" };
            note.AddThemeFontSizeOverride("font_size", 12);
            note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(model.Editable ? ChromeColors.ErrorText : ChromeColors.MutedText));
            AddChild(note);
            AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f) });
        }

        var body = new FormColumns { PairsPerRow = 2, RowGap = 6f };
        foreach (MatchTabSection section in model.Sections)
        {
            Part(body, section);
        }

        var scroll = new ScrollContainer { Name = "MatchOptionsScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(body);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(scroll);
        Callable.From(() => FitScroll(scroll, body, kept)).CallDeferred();
        AddChild(Footer(model));
    }

    /// <summary>Builds the buttons under the rows.</summary>
    /// <remarks>
    /// <para>Purpose: An open tab has Cancel and Apply, a locked one has Close. Both are locked while the host answers.</para>
    /// <para>When to use: When the page is built.</para>
    /// <para>Expected outcome: A row of buttons at the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <returns>The row.</returns>
    private HBoxContainer Footer(MatchTabModel model)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(Button(model.Editable ? "Cancel" : "Close", model.Editable ? "MatchOptionsCancel" : "MatchOptionsClose", !model.Applying, () => CloseRequested?.Invoke()));
        if (model.Editable)
        {
            row.AddChild(Button("Apply", "MatchOptionsApply", !model.Applying, () => ApplyRequested?.Invoke()));
        }

        return row;
    }

    /// <summary>Makes one button.</summary>
    /// <remarks>
    /// <para>Purpose: The footer's buttons look alike.</para>
    /// <para>When to use: When the footer is built.</para>
    /// <para>Expected outcome: A button that does not take focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The words.</param>
    /// <param name="name">The node name.</param>
    /// <param name="enabled">Whether it can be pressed.</param>
    /// <param name="pressed">What it does.</param>
    /// <returns>The button.</returns>
    private static Button Button(string text, string name, bool enabled, Action pressed)
    {
        var button = new Button { Text = text, Name = name, Disabled = !enabled, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(80f, 30f) };
        button.Pressed += pressed;
        return button;
    }

    /// <summary>Sizes the scroll area to its rows and restores its position.</summary>
    /// <remarks>
    /// <para>Purpose: A form can answer its height only inside the tree, so the scroll's height is set after the page is drawn.</para>
    /// <para>When to use: Deferred from <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: The scroll is as tall as its rows, or as tall as the window leaves, and shows the kept position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scroll">The scroll area.</param>
    /// <param name="body">The form it holds.</param>
    /// <param name="kept">The position to restore.</param>
    private void FitScroll(ScrollContainer scroll, FormColumns body, int kept)
    {
        if (!IsInstanceValid(scroll) || !scroll.IsInsideTree())
        {
            return;
        }

        scroll.CustomMinimumSize = new Vector2(0f, Mathf.Min(body.GetCombinedMinimumSize().Y, Mathf.Max(160f, GetViewportRect().Size.Y - ReservedHeight)));
        scroll.ScrollVertical = kept;
    }

    /// <summary>Adds one section to the form.</summary>
    /// <remarks>
    /// <para>Purpose: A rule, a title and the section's controls: lists in pairs of two to a row, then the checks, one to a row in the control column. The columns line up across every section.</para>
    /// <para>When to use: When the page is built.</para>
    /// <para>Expected outcome: The section's rows are in the form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="form">The form.</param>
    /// <param name="section">The section.</param>
    private void Part(FormColumns form, MatchTabSection section)
    {
        form.AddWide(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
        form.AddWide(new Control { CustomMinimumSize = new Vector2(0f, 4f) });
        var title = new Label { Text = section.Title };
        title.AddThemeFontSizeOverride("font_size", 11);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        form.AddWide(title);
        foreach (MatchTabRow row in section.Rows.Where(row => !row.IsCheck))
        {
            var label = new Label { Text = row.Label };
            if (row.Marked)
            {
                label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Selection));
            }

            form.AddPair(label, ListOf(row), FieldKind.List);
        }

        foreach (MatchTabRow row in section.Rows.Where(row => row.IsCheck))
        {
            form.AddSelfLabelled(CheckOf(row));
        }

        form.AddWide(new Control { CustomMinimumSize = new Vector2(0f, 4f) });
    }

    /// <summary>Builds the control of a list row.</summary>
    /// <remarks>
    /// <para>Purpose: An open row lists its entries, with the ones that cannot be chosen disabled. A locked row shows its value alone.</para>
    /// <para>When to use: When a section is built.</para>
    /// <para>Expected outcome: A drop-down list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The control.</returns>
    private OptionButton ListOf(MatchTabRow row)
    {
        var list = new OptionButton { FocusMode = FocusModeEnum.None, ClipText = true, Disabled = !row.IsOpen, Name = row.Name };
        if (row.Choices.IsDefaultOrEmpty)
        {
            list.AddItem(row.Value);
        }
        else
        {
            foreach (MatchChoice choice in row.Choices)
            {
                list.AddItem(choice.Label, choice.Value);
                list.SetItemDisabled(list.ItemCount - 1, !choice.Enabled);
            }

            list.Selected = Math.Max(list.GetItemIndex(row.Selected), 0);
            if (row.Field is { } field)
            {
                list.ItemSelected += index => Chosen?.Invoke(field, list.GetItemId((int)index));
            }
        }

        list.SetTip(row.Tip);
        return list;
    }

    /// <summary>Builds the control of a check row.</summary>
    /// <remarks>
    /// <para>Purpose: An open check changes the option, a locked one shows its value.</para>
    /// <para>When to use: When a section is built.</para>
    /// <para>Expected outcome: A check box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The control.</returns>
    private CheckBox CheckOf(MatchTabRow row)
    {
        var check = new CheckBox { Text = row.Label, ButtonPressed = row.IsOn, Disabled = !row.IsOpen, Name = row.Name };
        if (row.Marked)
        {
            check.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Selection));
        }

        if (row.Field is { } field)
        {
            check.Toggled += on => Chosen?.Invoke(field, on ? 1 : 0);
        }

        check.SetTip(row.Tip);
        return check;
    }
}
