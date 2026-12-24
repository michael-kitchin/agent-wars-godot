using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Progress;

/// <summary>Where a bar or a spinner of machine work stands in its area.</summary>
/// <remarks>
/// <para>Purpose: A bar or spinner that stands for work in an area sits in the middle of that area, across and up and down.</para>
/// <para>When to use: Each frame that the work shows, with the visible map as the area.</para>
/// <para>Expected outcome: The corner that centers the box, never left of or above the area's own corner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WorkPlacement
{
    /// <summary>Gives the top-left corner that centers a box in an area.</summary>
    /// <param name="area">The area.</param>
    /// <param name="width">The box's width.</param>
    /// <param name="height">The box's height.</param>
    public static (double Left, double Top) Center(VisibleMapArea area, double width, double height)
    {
        return (Math.Max(area.Left, area.Left + ((area.Width - width) / 2)), Math.Max(area.Top, area.Top + ((area.Height - height) / 2)));
    }
}
