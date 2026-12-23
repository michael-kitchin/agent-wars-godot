namespace AgentWars.Presentation.Names;

/// <summary>A name that is to be drawn, with everything the drawing needs.</summary>
/// <remarks>
/// <para>Purpose: The result of a frame of names for the layer that makes the labels.</para>
/// <para>When to use: Read from <see cref="PlaceNameFrameResult"/>.</para>
/// <para>Expected outcome: The text, the middle of its box, its style and its opacity.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record DrawnPlaceName
{
    /// <summary>A key that stays the same for the same name from frame to frame, so a label can be reused.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a key that stays the same for the same name from frame to frame, so a label can be reused.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Key { get; init; }

    /// <summary>The kind, or null for a city name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the kind, or null for a city name.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameKind? Kind { get; init; }

    /// <summary>The text to write.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the text to write.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>The box's middle x in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the box's middle x in pixels.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double X { get; init; }

    /// <summary>The box's middle y in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the box's middle y in pixels.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Y { get; init; }

    /// <summary>The text's width in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the text's width in pixels.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Width { get; init; }

    /// <summary>The text's height in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the text's height in pixels.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Height { get; init; }

    /// <summary>How to write it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how to write it.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameStyle Style { get; init; }

    /// <summary>The ink's opacity.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the ink's opacity.</para>
    /// <para>When to use: Set it when a <see cref="DrawnPlaceName"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Opacity { get; init; }

    /// <summary>The anchor that the name is written at, or null for a city name.</summary>
    /// <remarks>
    /// <para>Purpose: The layer puts the label at this place on the ground.</para>
    /// <para>When to use: By the layer that draws the names.</para>
    /// <para>Expected outcome: The anchor of the feature.</para>
    /// </remarks>
    public PlaceNameAnchor? Anchor { get; init; }

    /// <summary>The screen x of the thing that the name is attached to.</summary>
    /// <remarks>
    /// <para>Purpose: The anchor for a place name and the cell's middle for a city name. The label is shifted on the screen by <see cref="X"/> less this.</para>
    /// <para>When to use: By the layer that draws the names.</para>
    /// <para>Expected outcome: Pixels from the view's left.</para>
    /// </remarks>
    public double OriginX { get; init; }

    /// <summary>The screen y of the thing that the name is attached to.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="OriginX"/>.</para>
    /// <para>When to use: By the layer that draws the names.</para>
    /// <para>Expected outcome: Pixels from the view's top.</para>
    /// </remarks>
    public double OriginY { get; init; }

    /// <summary>The name's box.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests and the last step treat a name as a box.</para>
    /// <para>When to use: In overlap tests.</para>
    /// <para>Expected outcome: The box.</para>
    /// </remarks>
    public PlaceNameBox Box => new(X, Y, Width, Height);

    /// <summary>The ink of the name.</summary>
    /// <remarks>
    /// <para>Purpose: A city name has its own ink, and the others follow their kind.</para>
    /// <para>When to use: When the name is painted.</para>
    /// <para>Expected outcome: The ink and halo.</para>
    /// </remarks>
    public PlaceNameInk Ink => Kind is { } kind ? PlaceNameColors.Of(kind) : PlaceNameColors.City;
}
