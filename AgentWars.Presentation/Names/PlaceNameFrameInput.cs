using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Names;

/// <summary>Everything that one frame of names is worked out from.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="PlaceNameFrame.Work"/> to one parameter. Nothing in it is Godot's, so the whole frame is tested without an engine.</para>
/// <para>When to use: Built by the layer whenever the camera, the window, the level or the explored hexes change.</para>
/// <para>Expected outcome: Values that the frame only reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlaceNameFrameInput
{
    /// <summary>What the zoom shows.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the zoom and whether the detail view is on.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: The level of this frame.</para>
    /// </remarks>
    public required MapDetailLevel Level { get; init; }

    /// <summary>The size of the view in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Names keep 24 pixels from its edge.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: The window's size.</para>
    /// </remarks>
    public required PlaceNameView View { get; init; }

    /// <summary>The part of the world in view, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the features to the ones that may be in view.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: The footprint of the camera.</para>
    /// </remarks>
    public required GeographicView Geography { get; init; }

    /// <summary>The features of the pack.</summary>
    /// <remarks>
    /// <para>Purpose: The frame picks the candidates itself.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: All features, or the ones already cut by an index.</para>
    /// </remarks>
    public required IReadOnlyList<PlaceNameFeature> Features { get; init; }

    /// <summary>Gives the screen point of a latitude and longitude, or null when it must not be used.</summary>
    /// <remarks>
    /// <para>Purpose: A point behind the camera or outside a region's frame is null. On the global map it uses the copy of the land that is in view.</para>
    /// <para>When to use: Called for each anchor.</para>
    /// <para>Expected outcome: Pixels from the view's top left.</para>
    /// </remarks>
    public required Func<double, double, (double X, double Y)?> Project { get; init; }

    /// <summary>Gives the width of a text in a style, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The real one needs the fonts. The tests give a fixed width for each letter.</para>
    /// <para>When to use: Called for each name.</para>
    /// <para>Expected outcome: The width, with the letter spacing included.</para>
    /// </remarks>
    public required Func<string, PlaceNameStyle, double> MeasureText { get; init; }

    /// <summary>The explored named cells near the view, or none when city names are off.</summary>
    /// <remarks>
    /// <para>Purpose: City names go first, and a state named for one of them is not drawn.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: Empty outside the detail view.</para>
    /// </remarks>
    public required IReadOnlyList<CityNameSpot> Cities { get; init; }

    /// <summary>Boxes on the screen that place names must keep clear of.</summary>
    /// <remarks>
    /// <para>Purpose: Other layers' labels, such as the inspection labels, which the names must not cover.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: Empty for now.</para>
    /// </remarks>
    public required IReadOnlyList<PlaceNameBox> Reserved { get; init; }

    /// <summary>What the last frame remembers.</summary>
    /// <remarks>
    /// <para>Purpose: Names keep their anchor and shift.</para>
    /// <para>When to use: Read by the frame.</para>
    /// <para>Expected outcome: <see cref="PlaceNameMemory.Empty"/> or the last result's memory.</para>
    /// </remarks>
    public required PlaceNameMemory Memory { get; init; }
}
