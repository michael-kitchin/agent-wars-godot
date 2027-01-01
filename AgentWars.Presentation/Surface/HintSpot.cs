namespace AgentWars.Presentation.Surface;

/// <summary>Where one hint stands and how it looks.</summary>
/// <remarks>
/// <para>Purpose: The placement's answer for one model: its point, turn, size and shade, all from the hash of its hex and number, so a hex looks the same every time.</para>
/// <para>When to use: Returned by <see cref="HintPlacement.Place"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Point">The world position.</param>
/// <param name="Yaw">The turn around the vertical axis, in radians.</param>
/// <param name="Scale">The main size of the model in world units, from the kind's size range.</param>
/// <param name="Shade">The change of the model's value, from -0.08 to 0.08.</param>
public sealed record HintSpot(WorldPoint Point, double Yaw, double Scale, double Shade)
{
    /// <summary>The level's factor on the model's height (<see cref="HintStep.HeightShare"/>).</summary>
    public double Height { get; init; } = 1.0;

    /// <summary>The level's factor on the model's footprint (<see cref="HintStep.WidthShare"/>).</summary>
    public double Width { get; init; } = 1.0;

    /// <summary>The heap shape of rubble (<see cref="HintMeshData.Rubble"/>), 1 for a block with a stepped top (<see cref="HintMeshData.SteppedVariant"/>), and 0 otherwise.</summary>
    public int Variant { get; init; }

    /// <summary>The squash of a heap along its own X axis.</summary>
    public double StretchX { get; init; } = 1.0;

    /// <summary>The squash of a heap along its own Z axis.</summary>
    public double StretchZ { get; init; } = 1.0;

    /// <summary>Whether the model starts at the lowest ground under it and keeps its roof at the height that it has over its middle, as a merged block does, which is wide enough to span a slope.</summary>
    public bool OnLowestGround { get; init; }
}
