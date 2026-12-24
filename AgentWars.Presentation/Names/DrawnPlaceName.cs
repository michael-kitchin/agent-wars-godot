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
    /// <para>Purpose: Lets the client keep one label for each name across frames, so labels are not made again every frame.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name. The Godot client's <c>PlaceNameLabels</c> and <c>PlaceNameLayer</c> find or make the label by it, and the layer looks a city up by the part after <c>city:</c>.</para>
    /// <para>Expected outcome: The feature's id for a place name, or <c>city:</c> and the city's key for a city name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Key { get; init; }

    /// <summary>The kind of place that the name is for, or null for a city name.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the name's ink through <see cref="Ink"/>.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> from the placed name's kind, and to null by <see cref="CityNamePlacement.Place"/> for a city name.</para>
    /// <para>Expected outcome: A <see cref="PlaceNameKind"/>, such as a country or a sea. Null uses <see cref="PlaceNameColors.City"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameKind? Kind { get; init; }

    /// <summary>The text to write.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the words that the label shows.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name, and written into the label by the Godot client's <c>PlaceNameLabels</c>.</para>
    /// <para>Expected outcome: A place name in capitals for the kinds that use them, otherwise as stored. A city name as the city's spot gives it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>The x of the middle of the name's box, in pixels from the view's left.</summary>
    /// <remarks>
    /// <para>Purpose: Places the name on the screen after the placement moved it clear of other names.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name. The Godot client's <c>PlaceNameLabels</c> shifts the label by this less <see cref="OriginX"/>, and <see cref="Box"/> uses it.</para>
    /// <para>Expected outcome: Screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double X { get; init; }

    /// <summary>The y of the middle of the name's box, in pixels from the view's top.</summary>
    /// <remarks>
    /// <para>Purpose: Places the name on the screen after the placement moved it clear of other names.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name. The Godot client's <c>PlaceNameLabels</c> shifts the label by this less <see cref="OriginY"/>, and <see cref="Box"/> uses it.</para>
    /// <para>Expected outcome: Screen pixels, growing downward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Y { get; init; }

    /// <summary>The width of the name's text, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the name's box its width for overlap tests.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name, from the measured text, and read through <see cref="Box"/>.</para>
    /// <para>Expected outcome: Screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Width { get; init; }

    /// <summary>The height of the name's text, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the name's box its height for overlap tests.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> for a place name and by <see cref="CityNamePlacement.Place"/> for a city name, to the font size of the name's style, and read through <see cref="Box"/>.</para>
    /// <para>Expected outcome: Screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Height { get; init; }

    /// <summary>The type style to write the name in.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the font, size, weight and halo of the label, which depend on the kind and the zoom.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> with <see cref="PlaceNameRules.StyleForView"/> for a place name, and by <see cref="CityNamePlacement.Place"/> from the city's span for a city name. The Godot client's <c>PlaceNameLabels</c> picks the font, the font size and the outline from it.</para>
    /// <para>Expected outcome: A <see cref="PlaceNameStyle"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameStyle Style { get; init; }

    /// <summary>The opacity of the name's ink, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Fades a kind of name in and out with the zoom.</para>
    /// <para>When to use: Set by <see cref="PlaceNameFrame"/> with <see cref="PlaceNameRules.KindOpacity"/> for a place name, and to 1 by <see cref="CityNamePlacement.Place"/> for a city name. The Godot client's <c>PlaceNameLabels</c> multiplies the ink and the halo by it.</para>
    /// <para>Expected outcome: 0 is invisible and 1 is fully drawn.</para>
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
