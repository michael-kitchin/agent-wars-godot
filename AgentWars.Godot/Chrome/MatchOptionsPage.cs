using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Match tab of Settings: the options of the match in play, locked.</summary>
/// <remarks>
/// <para>Purpose: Draws the options as the new-game screen's Game Options does, with every control disabled, and a Close button. Until options can be changed during a match, a line under the tabs says that these are the settings in force.</para>
/// <para>When to use: One in the Settings dialog, drawn from a <see cref="MatchTabModel"/>.</para>
/// <para>Expected outcome: The page is rebuilt only when the model changes. Without a match it holds one sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchOptionsPage : VBoxContainer
{
    /// <summary>The model that is drawn, or null.</summary>
    private MatchTabModel? _shown;

    /// <summary>Raised when Close is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog closes.</para>
    /// <para>When to use: Subscribed by the dialog.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Sets the spacing and shows the empty state.</summary>
    /// <remarks>
    /// <para>Purpose: Starts with no match.</para>
    /// <para>When to use: When the node enters the tree.</para>
    /// <para>Expected outcome: The page says that no match is in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 0);
        Rebuild(null);
    }

    /// <summary>Draws the options of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The page follows the settings of the match in play.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: Nothing is rebuilt while the model's rows are unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null when no match is in play.</param>
    public void Show(MatchTabModel? model)
    {
        if (model is null ? _shown is null : _shown is not null && SameRows(model, _shown))
        {
            return;
        }

        Rebuild(model);
    }

    /// <summary>Tells whether two models hold the same rows.</summary>
    /// <remarks>
    /// <para>Purpose: A model holds arrays, so records do not compare by value.</para>
    /// <para>When to use: Before a redraw.</para>
    /// <para>Expected outcome: True when every row is equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">One model.</param>
    /// <param name="b">The other.</param>
    private static bool SameRows(MatchTabModel a, MatchTabModel b) =>
        a.Note == b.Note && a.Sections.SelectMany(section => section.Rows).SequenceEqual(b.Sections.SelectMany(section => section.Rows));

    /// <summary>Rebuilds the page.</summary>
    /// <remarks>
    /// <para>Purpose: Clears the old rows and makes the new ones.</para>
    /// <para>When to use: When the rows changed.</para>
    /// <para>Expected outcome: The note, the sections and Close, or the sentence for no match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    private void Rebuild(MatchTabModel? model)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        _shown = model;
        if (model is null)
        {
            AddChild(new Label { Text = MatchTabModel.NoMatch });
            return;
        }

        var note = new Label { Text = model.Note };
        note.AddThemeFontSizeOverride("font_size", 12);
        note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        AddChild(note);
        AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f) });
        foreach (MatchTabSection section in model.Sections)
        {
            AddChild(Part(section));
        }

        var close = new Button { Text = "Close", Name = "MatchOptionsClose", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd, CustomMinimumSize = new Vector2(80f, 30f) };
        close.Pressed += () => CloseRequested?.Invoke();
        AddChild(close);
    }

    /// <summary>Makes one titled group of locked controls.</summary>
    /// <remarks>
    /// <para>Purpose: A rule, the muted title, then the choices in two label and control pairs a row, and the checks below.</para>
    /// <para>When to use: For each section.</para>
    /// <para>Expected outcome: Every control is disabled and has the tip of its row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="section">The section.</param>
    private static VBoxContainer Part(MatchTabSection section)
    {
        var box = new VBoxContainer();
        box.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        var title = new Label { Text = section.Title };
        title.AddThemeFontSizeOverride("font_size", 11);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        box.AddChild(title);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 8);
        var checks = new VBoxContainer();
        foreach (MatchTabRow row in section.Rows)
        {
            if (row.IsCheck)
            {
                var check = new CheckBox { Text = row.Label, ButtonPressed = row.Value == "On", Disabled = true, Name = row.Name };
                check.SetTip(row.Tip);
                checks.AddChild(check);
                continue;
            }

            grid.AddChild(new Label { Text = row.Label });
            var choice = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, Disabled = true, Name = row.Name };
            choice.AddItem(row.Value);
            choice.SetTip(row.Tip);
            grid.AddChild(choice);
        }

        if (grid.GetChildCount() > 0)
        {
            box.AddChild(grid);
        }

        if (checks.GetChildCount() > 0)
        {
            box.AddChild(checks);
        }

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        return box;
    }
}
