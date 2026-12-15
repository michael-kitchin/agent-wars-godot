using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The "Tool groups" section of the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Draws the heading and two columns of cells, each with a count button that looks pressed while its group is on, and its label.</para>
/// <para>When to use: One in the Commanders tab, drawn from a <see cref="ToolGroupsModel"/>.</para>
/// <para>Expected outcome: Pressing a count raises <see cref="Toggled"/> with the group's id. The view never changes a group itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ToolGroupsView : VBoxContainer
{
    /// <summary>The grid of cells.</summary>
    private readonly GridContainer _grid = new() { Columns = 2, Name = "ToolGroupCells" };

    /// <summary>The count buttons by group id.</summary>
    private readonly Dictionary<string, Button> _buttons = [];

    /// <summary>Raised with the group's id when a count is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The match applies the change.</para>
    /// <para>When to use: Subscribed once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? Toggled;

    /// <summary>Builds the heading and the grid.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the nodes once.</para>
    /// <para>When to use: When the node enters the tree.</para>
    /// <para>Expected outcome: The heading with "uses this consult, all" beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
        var head = new HBoxContainer();
        var heading = new Label { Text = "Tool groups" };
        heading.AddThemeFontSizeOverride("font_size", 13);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        var note = new Label { Text = "uses this consult, all", HorizontalAlignment = HorizontalAlignment.Right, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        note.AddThemeFontSizeOverride("font_size", 11);
        note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        head.AddChild(heading);
        head.AddChild(note);
        AddChild(head);
        _grid.AddThemeConstantOverride("h_separation", 8);
        _grid.AddThemeConstantOverride("v_separation", 6);
        AddChild(_grid);
    }

    /// <summary>Draws the cells of a model.</summary>
    /// <remarks>
    /// <para>Purpose: The count on each button, and its pressed state.</para>
    /// <para>When to use: After a press and after a report changes a count.</para>
    /// <para>Expected outcome: Cells are made the first time, and later only their text and state change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The tool groups.</param>
    public void Show(ToolGroupsModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        foreach (ToolCell cell in model.Cells)
        {
            if (!_buttons.TryGetValue(cell.Id, out Button? button))
            {
                button = Add(cell);
            }

            string text = cell.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (button.Text != text)
            {
                button.Text = text;
            }

            if (button.ButtonPressed != cell.On)
            {
                button.SetPressedNoSignal(cell.On);
            }
        }
    }

    /// <summary>Adds the count button and the label of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A button that is 2 rem wide at least, as the reference's, beside the label.</para>
    /// <para>When to use: The first time a cell is drawn.</para>
    /// <para>Expected outcome: The button is remembered by the id of its group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private Button Add(ToolCell cell)
    {
        var button = new Button { Name = "Tool_" + cell.Id, ToggleMode = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(32f, 26f) };
        button.AddThemeFontSizeOverride("font_size", 12);
        StyleBoxFlat on = Face(ChromeColors.ButtonFace, ChromeColors.ButtonBorder);
        StyleBoxFlat off = Face(ChromeColors.ButtonDisabled, ChromeColors.ButtonDisabledBorder);
        button.AddThemeStyleboxOverride("normal", off);
        button.AddThemeStyleboxOverride("hover", off);
        button.AddThemeStyleboxOverride("pressed", on);
        button.AddThemeStyleboxOverride("hover_pressed", on);
        button.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.DisabledText));
        button.AddThemeColorOverride("font_hover_color", ChromeTheme.ToColor(ChromeColors.DisabledText));
        button.AddThemeColorOverride("font_pressed_color", ChromeTheme.ToColor(ChromeColors.Text));
        button.AddThemeColorOverride("font_hover_pressed_color", ChromeTheme.ToColor(ChromeColors.Text));
        string id = cell.Id;
        button.Pressed += () => Toggled?.Invoke(id);
        if (ToolGroupTips.Of(id) is { } tip)
        {
            button.SetTip(tip);
        }

        var label = new Label { Text = cell.Label, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true };
        label.AddThemeFontSizeOverride("font_size", 13);
        var box = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(button);
        box.AddChild(label);
        _grid.AddChild(box);
        _buttons[cell.Id] = button;
        return button;
    }

    /// <summary>Makes the face of a cell's button.</summary>
    /// <remarks>
    /// <para>Purpose: On is the chrome's button face, and off is the dimmed teal, so both read as buttons, as the reference's cells do.</para>
    /// <para>When to use: When a cell is added.</para>
    /// <para>Expected outcome: A one-pixel bordered box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="border">The border.</param>
    private static StyleBoxFlat Face(RgbColor fill, RgbColor border)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(border), ContentMarginLeft = 6f, ContentMarginRight = 6f, ContentMarginTop = 3f, ContentMarginBottom = 3f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        return box;
    }
}
