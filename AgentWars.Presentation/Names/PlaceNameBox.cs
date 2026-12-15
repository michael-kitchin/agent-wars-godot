namespace AgentWars.Presentation.Names;

/// <summary>The box of a name on the screen, given by its middle.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>LabelBox</c>. Every overlap test of the names uses it.</para>
/// <para>When to use: To compare two names, or a name with a reserved box.</para>
/// <para>Expected outcome: A box with its middle at (X, Y).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The middle's x in pixels.</param>
/// <param name="Y">The middle's y in pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct PlaceNameBox(double X, double Y, double Width, double Height)
{
    /// <summary>Tells whether two boxes meet, with space kept between them.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>centeredBoxesMeet</c>. Two boxes meet when their middles are nearer than their half sizes and the padding, on both axes.</para>
    /// <para>When to use: For every pair that must not touch.</para>
    /// <para>Expected outcome: True when they meet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other box.</param>
    /// <param name="paddingPx">The space kept free on each side.</param>
    public bool Meets(PlaceNameBox other, double paddingPx) =>
        Math.Abs(X - other.X) * 2 < Width + other.Width + (paddingPx * 2)
        && Math.Abs(Y - other.Y) * 2 < Height + other.Height + (paddingPx * 2);

    /// <summary>Tells whether the middle of the box is inside the margin of a view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>insideInset</c>. Only the middle counts, as in the reference.</para>
    /// <para>When to use: Before a name is given an anchor or a shift.</para>
    /// <para>Expected outcome: True when the middle is at least 24 pixels from each edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public bool IsInsideInset(PlaceNameView view) =>
        X >= PlaceNameRules.ViewInsetPx
        && Y >= PlaceNameRules.ViewInsetPx
        && X <= view.Width - PlaceNameRules.ViewInsetPx
        && Y <= view.Height - PlaceNameRules.ViewInsetPx;
}
