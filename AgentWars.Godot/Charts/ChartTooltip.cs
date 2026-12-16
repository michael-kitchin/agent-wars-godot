using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The floating text of a chart under the pointer.</summary>
/// <remarks>
/// <para>Purpose: Shows a heading, lines with an optional color swatch, and a total, as the reference's chart tooltip does. The text comes from Presentation.</para>
/// <para>When to use: One for the whole charts dialog. Each chart calls <see cref="ShowAt"/> and <see cref="Hide"/>.</para>
/// <para>Expected outcome: Stays inside the dialog, left of the pointer when there is no room on the right.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChartTooltip : PanelContainer
{
    /// <summary>The column of the heading, the lines and the total, refilled on each show.</summary>
    private readonly VBoxContainer _box = new();

    /// <summary>Builds a hidden tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the frame.</para>
    /// <para>When to use: Once, by the dialog.</para>
    /// <para>Expected outcome: Hidden and mouse-transparent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartTooltip()
    {
        Name = "ChartTooltip";
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 100;
        var style = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 6, ContentMarginBottom = 6 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        AddThemeStyleboxOverride("panel", style);
        _box.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_box);
    }

    /// <summary>Shows the tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the text and places it beside the pointer.</para>
    /// <para>When to use: When the pointer moves over a chart.</para>
    /// <para>Expected outcome: Visible, inside the dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heading">The bold first line.</param>
    /// <param name="lines">The lines, each with a swatch color or null.</param>
    /// <param name="total">The last line, or null.</param>
    /// <param name="at">The pointer in the dialog's coordinates.</param>
    /// <param name="bounds">The dialog's size.</param>
    public void ShowAt(string heading, IEnumerable<(string Text, Color? Swatch)> lines, string? total, Vector2 at, Vector2 bounds)
    {
        foreach (Node child in _box.GetChildren())
        {
            _box.RemoveChild(child);
            child.QueueFree();
        }

        var title = Line(heading, null);
        title.GetChild<Label>(title.GetChildCount() - 1).AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _box.AddChild(title);
        foreach ((string text, Color? swatch) in lines)
        {
            _box.AddChild(Line(text, swatch));
        }

        if (total is not null)
        {
            _box.AddChild(Line(total, null));
        }

        Visible = true;
        Size = Vector2.Zero;
        Vector2 size = GetCombinedMinimumSize();
        float x = at.X + 14f + size.X > bounds.X ? at.X - 14f - size.X : at.X + 14f;
        float y = Math.Clamp(at.Y + 14f, 0f, Math.Max(0f, bounds.Y - size.Y));
        Position = new Vector2(Math.Max(0f, x), y);
    }

    /// <summary>Hides the tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: The pointer left the chart.</para>
    /// <para>When to use: On exit and on close.</para>
    /// <para>Expected outcome: Not visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public new void Hide() => Visible = false;

    /// <summary>Builds one line of the tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the heading, each line and the total the same 12-point text, with a color swatch first when the line belongs to a side.</para>
    /// <para>When to use: From <see cref="ShowAt"/> for each line.</para>
    /// <para>Expected outcome: A mouse-transparent row whose last child is the label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The line's text.</param>
    /// <param name="swatch">The swatch color, or null for none.</param>
    /// <returns>The row.</returns>
    private static HBoxContainer Line(string text, Color? swatch)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        if (swatch is { } color)
        {
            row.AddChild(new ColorRect { Color = color, CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        }

        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(label);
        return row;
    }
}
