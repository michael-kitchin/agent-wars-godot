namespace AgentWars.Presentation.Names;

/// <summary>A name with its place on the screen.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>PlacedMapLabel</c> and <c>NudgedMapLabel</c> in one record. <see cref="X"/> and <see cref="Y"/> already include the <see cref="Shift"/>.</para>
/// <para>When to use: The result of every step of the placement.</para>
/// <para>Expected outcome: The text to write and the box to write it in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlacedPlaceName
{
    /// <summary>The id of the feature that the name is for.</summary>
    /// <remarks>
    /// <para>Purpose: Ties a placed name back to its feature, and keys what the next frame remembers.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor. <see cref="PlaceNameFrame"/> keys the remembered anchors and shifts by it, finds the feature by it, and makes it the drawn name's key. <see cref="PlaceNameNudge"/> uses it to skip the name itself in an overlap test.</para>
    /// <para>Expected outcome: The <see cref="PlaceNameFeature.Id"/> of the feature.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FeatureId { get; init; }

    /// <summary>The kind of place that the name is for.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which names a nudge moves and which stay put, and the drawn name's style and opacity.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor from <see cref="PlaceNameFeature.Kind"/>. <see cref="PlaceNameNudge.NudgeBroad"/> keeps the names of the last kind in place and moves the others, and <see cref="PlaceNameFrame"/> styles the drawn name by it.</para>
    /// <para>Expected outcome: A <see cref="PlaceNameKind"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameKind Kind { get; init; }

    /// <summary>The text to write, in capitals where the kind uses them.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the written form of the name to the drawn name.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor with <see cref="PlaceNameRules.DisplayText"/>, and copied by <see cref="PlaceNameFrame"/> to the drawn name.</para>
    /// <para>Expected outcome: The feature's name, in capitals for the kinds whose style asks for them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>The x of the middle of the name's box, in pixels from the view's left.</summary>
    /// <remarks>
    /// <para>Purpose: Places the name on the screen, after any shift that moved it clear of other names.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor to the projected anchor's x, moved by <see cref="ShiftedBy"/>, and read through <see cref="Box"/> by every overlap test.</para>
    /// <para>Expected outcome: Screen pixels, with <see cref="Shift"/> already included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double X { get; init; }

    /// <summary>The y of the middle of the name's box, in pixels from the view's top.</summary>
    /// <remarks>
    /// <para>Purpose: Places the name on the screen, after any shift that moved it clear of other names.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor to the projected anchor's y, moved by <see cref="ShiftedBy"/>, and read through <see cref="Box"/> by every overlap test.</para>
    /// <para>Expected outcome: Screen pixels, growing downward, with <see cref="Shift"/> already included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Y { get; init; }

    /// <summary>The width of the name's text, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the name's box its width for the overlap tests.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor from the measured text, and read through <see cref="Box"/> and by the nudge and the water placement.</para>
    /// <para>Expected outcome: Screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Width { get; init; }

    /// <summary>The height of the name's text, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the name's box its height for the overlap tests, and decides which anchors have room.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor from the font size of the name's style, and read through <see cref="Box"/> and by the nudge and the water placement.</para>
    /// <para>Expected outcome: Screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Height { get; init; }

    /// <summary>The index in <see cref="PlaceNameFeature.Anchors"/> of the anchor that the name is written at.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a name at the same anchor from frame to frame while that anchor stays usable.</para>
    /// <para>When to use: Set by <see cref="PlaceNamePlacement.Place"/> when it picks an anchor. <see cref="PlaceNameFrame"/> remembers it for the next frame and passes that anchor to the drawn name.</para>
    /// <para>Expected outcome: 0 for the main anchor, or the index of another piece of the feature.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AnchorIndex { get; init; }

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
