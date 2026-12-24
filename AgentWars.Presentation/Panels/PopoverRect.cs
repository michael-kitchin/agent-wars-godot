namespace AgentWars.Presentation.Panels;

/// <summary>A rectangle in the window, in pixels, as the anchored popovers read it.</summary>
/// <remarks>
/// <para>Purpose: Lets the placement and the closing test of the anchored popovers run without Godot, with the same single-precision numbers as Godot's <c>Rect2</c>.</para>
/// <para>When to use: Built by the Godot popover chrome from the anchor's or the popover's global rectangle.</para>
/// <para>Expected outcome: An immutable value. A rectangle with no width or height holds no point.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The x of the left edge, from the window's left.</param>
/// <param name="Top">The y of the top edge, from the window's top.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct PopoverRect(float Left, float Top, float Width, float Height)
{
    /// <summary>The x of the right edge.</summary>
    /// <remarks>
    /// <para>Purpose: Godot's <c>Rect2.End.X</c>.</para>
    /// <para>When to use: In the placement and the point test.</para>
    /// <para>Expected outcome: The left edge plus the width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float Right => Left + Width;

    /// <summary>The y of the bottom edge.</summary>
    /// <remarks>
    /// <para>Purpose: Godot's <c>Rect2.End.Y</c>.</para>
    /// <para>When to use: In the placement and the point test.</para>
    /// <para>Expected outcome: The top edge plus the height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float Bottom => Top + Height;

    /// <summary>Tells whether a point lies inside the rectangle.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Godot's <c>Rect2.HasPoint</c>: the left and top edges are inside, the right and bottom edges are outside, and the tests are written as Godot writes them.</para>
    /// <para>When to use: To test a mouse press against a popover or its anchor.</para>
    /// <para>Expected outcome: True when the point is inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The point's x in the window.</param>
    /// <param name="y">The point's y in the window.</param>
    public bool Contains(float x, float y) => !(x < Left) && !(y < Top) && !(x >= Right) && !(y >= Bottom);
}
