using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A thin horizontal bar that shows a fraction.</summary>
/// <remarks>
/// <para>Purpose: The progress of a build card and the cap meters of the Build tab: a faint track with a filled part.</para>
/// <para>When to use: Make one with <see cref="Make"/> and add it to a row.</para>
/// <para>Expected outcome: A 4 px high bar that lets mouse presses through to its parent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ThinBar : Control
{
    /// <summary>The filled part, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: How much of the bar is filled.</para>
    /// <para>When to use: Set when the bar is made and read when it is drawn.</para>
    /// <para>Expected outcome: A share of the bar's width, clamped to the range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float _fraction;

    /// <summary>The fill color.</summary>
    /// <remarks>
    /// <para>Purpose: Colors the filled part.</para>
    /// <para>When to use: Set when the bar is made and read when it is drawn.</para>
    /// <para>Expected outcome: The color of the filled rectangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Color _fill;

    /// <summary>Makes a bar.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the fraction and the fill.</para>
    /// <para>When to use: When a card or meter is built.</para>
    /// <para>Expected outcome: A bar that expands across its row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fraction">The filled part, from 0 to 1.</param>
    /// <param name="fill">The fill color.</param>
    public static ThinBar Make(double fraction, Color fill) => new()
    {
        _fraction = (float)Math.Clamp(fraction, 0, 1),
        _fill = fill,
        CustomMinimumSize = new Vector2(0f, 4f),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Draws the track and the fill.</summary>
    /// <remarks>
    /// <para>Purpose: The bar's look.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A track in the divider color and the fill over its left part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), ChromeTheme.ToColor(ChromeColors.Divider));
        DrawRect(new Rect2(Vector2.Zero, new Vector2(Size.X * _fraction, Size.Y)), _fill);
    }
}
