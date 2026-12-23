using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The color key of the line charts.</summary>
/// <remarks>
/// <para>Purpose: Names each side that has a line, with the color of its line, as the reference's legend does. The reference draws each side's flag as well. Here the legend draws a color swatch, because the flag picture is not part of this dialog.</para>
/// <para>When to use: Once in the dialog's body, above the line charts.</para>
/// <para>Expected outcome: One swatch and name for each side with statistics.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChartLegend : HFlowContainer
{
    /// <summary>Builds an empty legend.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the spacing.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: No entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartLegend()
    {
        Name = "Legend";
        AddThemeConstantOverride("h_separation", 16);
        AddThemeConstantOverride("v_separation", 4);
    }

    /// <summary>Fills the legend.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the entries with the sides of the snapshot.</para>
    /// <para>When to use: When the dialog opens and when it refreshes.</para>
    /// <para>Expected outcome: One entry for each line-chart side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    public void Fill(ChartsSnapshot snapshot)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        foreach (ChartSeat seat in LineCharts.Sides(snapshot))
        {
            var entry = new HBoxContainer();
            entry.AddThemeConstantOverride("separation", 6);
            entry.AddChild(new ColorRect { Color = LineChartView.SeatColor(seat.Seat), CustomMinimumSize = new Vector2(16f, 4f), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            var label = new Label { Text = seat.Name };
            label.AddThemeFontSizeOverride("font_size", 13);
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
            var badge = new SeatBadge();
            badge.Show(seat.Seat.Number);
            entry.AddChild(badge);
            entry.AddChild(label);
            AddChild(entry);
        }
    }
}
