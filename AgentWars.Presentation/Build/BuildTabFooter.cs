using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Build;

/// <summary>The rules of the Build tab's footer.</summary>
/// <remarks>
/// <para>Purpose: Edit Selected and Select All are the same width, each centered in one of two equal columns, and the Godot control only applies the number.</para>
/// <para>When to use: After the footer's labels are set.</para>
/// <para>Expected outcome: One width for both buttons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildTabFooter
{
    /// <summary>Gives the width that both buttons take.</summary>
    /// <remarks>
    /// <para>Purpose: The wider label decides, so the two never differ.</para>
    /// <para>When to use: With each button's own natural width.</para>
    /// <para>Expected outcome: The larger of the two, never less than <see cref="ChromeMetrics.ButtonSide"/>. A negative or missing width counts as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">One button's natural width.</param>
    /// <param name="second">The other button's natural width.</param>
    public static double SharedWidth(double first, double second) => Math.Max(ChromeMetrics.ButtonSide, Math.Max(Own(first), Own(second)));

    private static double Own(double width) => double.IsNaN(width) ? 0 : Math.Max(0, width);
}
