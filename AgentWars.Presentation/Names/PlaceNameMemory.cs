namespace AgentWars.Presentation.Names;

/// <summary>What one frame of names remembers for the next.</summary>
/// <remarks>
/// <para>Purpose: A name keeps its anchor and its shift while they still work, so names do not jump when the camera moves a little.</para>
/// <para>When to use: Passed from the result of a frame into the next one.</para>
/// <para>Expected outcome: Empty at the start of a match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlaceNameMemory
{
    /// <summary>The memory of a first frame.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is remembered.</para>
    /// <para>When to use: For the first frame, and after a map change.</para>
    /// <para>Expected outcome: Four empty maps.</para>
    /// </remarks>
    public static PlaceNameMemory Empty { get; } = new();

    /// <summary>The anchor index of each name, by feature id.</summary>
    /// <remarks>
    /// <para>Purpose: <c>previousAnchors</c> of the reference.</para>
    /// <para>When to use: Read by the placement.</para>
    /// <para>Expected outcome: Only names of the last frame.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, int> Anchors { get; init; } = new Dictionary<string, int>();

    /// <summary>The shift of each land name, by feature id.</summary>
    /// <remarks>
    /// <para>Purpose: <c>previousNudges</c> of the reference.</para>
    /// <para>When to use: Read by <see cref="PlaceNameNudge"/>.</para>
    /// <para>Expected outcome: The shifts of the last frame.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, PlaceNameShift> LandShifts { get; init; } = new Dictionary<string, PlaceNameShift>();

    /// <summary>The shift of each water name, by feature id.</summary>
    /// <remarks>
    /// <para>Purpose: <c>previousWaterNudges</c> of the reference.</para>
    /// <para>When to use: Read by <see cref="WaterNamePlacement"/>.</para>
    /// <para>Expected outcome: The shifts of the last frame.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, PlaceNameShift> WaterShifts { get; init; } = new Dictionary<string, PlaceNameShift>();

    /// <summary>The shift that the last step gave each name, by feature id.</summary>
    /// <remarks>
    /// <para>Purpose: The last step of the frame moves names off city names and reserved boxes, and tries the same shift first next time.</para>
    /// <para>When to use: Read by <see cref="PlaceNameFrame"/>.</para>
    /// <para>Expected outcome: The shifts of the last frame.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, PlaceNameShift> ClearanceShifts { get; init; } = new Dictionary<string, PlaceNameShift>();
}
