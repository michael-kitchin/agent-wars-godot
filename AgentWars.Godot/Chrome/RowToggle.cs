using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A square that shows whether a row's unit is selected.</summary>
/// <remarks>
/// <para>Purpose: The toggle of a callout row. A selected unit shows a gold square with a check mark, and an unselected one a hollow square with a light border, so both read on the dark panel.</para>
/// <para>When to use: At the start of each row of this seat's own units.</para>
/// <para>Expected outcome: A button of 22 by 22 pixels that raises the usual press signal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RowToggle : Button
{
    /// <summary>Builds the toggle for a state.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the size and the two looks, and shows the state.</para>
    /// <para>When to use: When a row is built.</para>
    /// <para>Expected outcome: A toggle that shows the given state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="selected">Whether the row's unit is selected.</param>
    public RowToggle(bool selected)
    {
        CustomMinimumSize = new Vector2(22f, 22f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        FocusMode = FocusModeEnum.None;
        ExpandIcon = false;
        Icon = selected ? ChromeIcons.Check : null;
        AddThemeColorOverride("icon_normal_color", new Color(0.07f, 0.1f, 0.15f));
        AddThemeColorOverride("icon_hover_color", new Color(0.07f, 0.1f, 0.15f));
        AddThemeColorOverride("icon_pressed_color", new Color(0.07f, 0.1f, 0.15f));
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
        {
            var box = new StyleBoxFlat
            {
                BgColor = selected ? ChromeTheme.ToColor(ChromeColors.Selection) : new Color(0.07f, 0.1f, 0.15f),
                BorderColor = selected ? ChromeTheme.ToColor(ChromeColors.Selection) : ChromeTheme.ToColor(ChromeColors.MutedText),
                ContentMarginLeft = 2f,
                ContentMarginRight = 2f,
                ContentMarginTop = 2f,
                ContentMarginBottom = 2f,
            };
            box.SetCornerRadiusAll(4);
            box.SetBorderWidthAll(2);
            AddThemeStyleboxOverride(state, box);
        }
    }
}
