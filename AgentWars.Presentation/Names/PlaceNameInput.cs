namespace AgentWars.Presentation.Names;

/// <summary>What the placement of one set of names needs to know.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>LabelPlacementInput</c>. The projection and the measuring are given by the caller, so the placement knows nothing of Godot or of fonts.</para>
/// <para>When to use: One for the land names and one for the water names of a frame.</para>
/// <para>Expected outcome: A set of values that the placement only reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlaceNameInput
{
    /// <summary>The candidate features.</summary>
    /// <remarks>
    /// <para>Purpose: The features that may show, in any order.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: The features that meet the view.</para>
    /// </remarks>
    public required IReadOnlyList<PlaceNameFeature> Features { get; init; }

    /// <summary>The kinds that the view shows.</summary>
    /// <remarks>
    /// <para>Purpose: A feature of another kind is not a candidate.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: A list from <see cref="PlaceNameRules"/>.</para>
    /// </remarks>
    public required IReadOnlyCollection<PlaceNameKind> Kinds { get; init; }

    /// <summary>The map's zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Tests of room and of fragments use it.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: The value of <c>MapZoom</c>.</para>
    /// </remarks>
    public required double Zoom { get; init; }

    /// <summary>The size of the view in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Anchors must lie inside its margin.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: The window's size.</para>
    /// </remarks>
    public required PlaceNameView View { get; init; }

    /// <summary>Gives the screen point of a latitude and longitude, or null when it cannot be used.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>project</c>. A point behind the camera or outside a region's frame has no place.</para>
    /// <para>When to use: Called for each anchor.</para>
    /// <para>Expected outcome: Pixels from the view's top left, or null.</para>
    /// </remarks>
    public required Func<double, double, (double X, double Y)?> Project { get; init; }

    /// <summary>Gives the size of a feature's text in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>measure</c>. The real one needs the fonts; the tests give a fixed width for each letter.</para>
    /// <para>When to use: Called once for each candidate.</para>
    /// <para>Expected outcome: The text's width and height.</para>
    /// </remarks>
    public required Func<PlaceNameFeature, (double Width, double Height)> Measure { get; init; }

    /// <summary>The anchor each name had in the last frame.</summary>
    /// <remarks>
    /// <para>Purpose: A name keeps its anchor while it still works, so names do not jump.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: Anchor indexes by feature id, empty at the start.</para>
    /// </remarks>
    public required IReadOnlyDictionary<string, int> PreviousAnchors { get; init; }
}
