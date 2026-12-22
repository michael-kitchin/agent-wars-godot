using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A thin dashed line that divides the parts of a card.</summary>
/// <remarks>
/// <para>Purpose: Board 01 puts a dashed line above the recent games, where the other rules are solid.</para>
/// <para>When to use: Add it to a box where the board draws a dashed divider.</para>
/// <para>Expected outcome: A one pixel line of short dashes across the width of its parent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NetworkDashedRule : Control
{
    /// <summary>The length of a dash and of a gap.</summary>
    private const float Dash = 4f;

    /// <summary>Makes the line.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the line its height and keeps it from taking the mouse.</para>
    /// <para>When to use: Once for each line.</para>
    /// <para>Expected outcome: A line that is one pixel high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkDashedRule()
    {
        CustomMinimumSize = new Vector2(0f, 1f);
        MouseFilter = MouseFilterEnum.Ignore;
        Name = "DashedRule";
    }

    /// <summary>Draws the dashes.</summary>
    /// <remarks>
    /// <para>Purpose: Godot has no dashed style box, so the line is drawn.</para>
    /// <para>When to use: Called by Godot when the node needs drawing.</para>
    /// <para>Expected outcome: Dashes from the left edge to the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        Color color = ChromeTheme.ToColor(ChromeColors.Border);
        for (float x = 0f; x < Size.X; x += Dash * 2f)
        {
            DrawLine(new Vector2(x, 0.5f), new Vector2(Math.Min(x + Dash, Size.X), 0.5f), color, 1f);
        }
    }
}
