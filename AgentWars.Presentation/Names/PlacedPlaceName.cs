namespace AgentWars.Presentation.Names;

/// <summary>A name with its place on the screen.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>PlacedMapLabel</c> and <c>NudgedMapLabel</c> in one record. <see cref="X"/> and <see cref="Y"/> already include the <see cref="Shift"/>.</para>
/// <para>When to use: The result of every step of the placement.</para>
/// <para>Expected outcome: The text to write and the box to write it in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FeatureId">The feature's id.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Text">The text, in capitals where the kind uses them.</param>
/// <param name="X">The middle's x in pixels.</param>
/// <param name="Y">The middle's y in pixels.</param>
/// <param name="Width">The text's width in pixels.</param>
/// <param name="Height">The text's height in pixels.</param>
/// <param name="AnchorIndex">The anchor that the name is written at.</param>
public sealed record PlacedPlaceName(string FeatureId, PlaceNameKind Kind, string Text, double X, double Y, double Width, double Height, int AnchorIndex)
{
    /// <summary>How far the name was moved from its anchor by the nudge.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>nudge</c>; the memory of the next frame keeps it.</para>
    /// <para>When to use: Read after <see cref="PlaceNameNudge"/> and <see cref="WaterNamePlacement"/>.</para>
    /// <para>Expected outcome: Zero until the name is moved.</para>
    /// </remarks>
    public PlaceNameShift Shift { get; init; }

    /// <summary>The screen x of the anchor, before any shift.</summary>
    /// <remarks>
    /// <para>Purpose: The label is attached to the anchor in the world and shifted on the screen by the difference of its place and this.</para>
    /// <para>When to use: By the layer that draws the names.</para>
    /// <para>Expected outcome: The projected anchor, in pixels.</para>
    /// </remarks>
    public double OriginX { get; init; }

    /// <summary>The screen y of the anchor, before any shift.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="OriginX"/>.</para>
    /// <para>When to use: By the layer that draws the names.</para>
    /// <para>Expected outcome: The projected anchor, in pixels.</para>
    /// </remarks>
    public double OriginY { get; init; }

    /// <summary>The name's box.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the overlap tests treat a name as a box.</para>
    /// <para>When to use: In every overlap test.</para>
    /// <para>Expected outcome: The box with the shift included.</para>
    /// </remarks>
    public PlaceNameBox Box => new(X, Y, Width, Height);

    /// <summary>Gives the name moved by a shift from where it was placed.</summary>
    /// <remarks>
    /// <para>Purpose: <c>withNudge</c>. The name's anchor box is moved, and the shift is remembered.</para>
    /// <para>When to use: By the nudge and the water placement.</para>
    /// <para>Expected outcome: A copy at the moved place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shift">The shift from the anchor.</param>
    public PlacedPlaceName ShiftedBy(PlaceNameShift shift) => this with { X = X + shift.Dx, Y = Y + shift.Dy, Shift = shift };
}
