namespace AgentWars.Godot.Terrain;

/// <summary>How a line's pattern moves along it.</summary>
/// <remarks>
/// <para>Purpose: Groups the two numbers that the line shader needs for a flowing line, so a material has one motion argument.</para>
/// <para>When to use: When an order or playback line material is made.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Speed">How fast the pattern moves toward the target, in world units a second, or 0 for a still line.</param>
/// <param name="BandPeriod">The distance between the pale bands of a solid line, or 0 for no band.</param>
internal readonly record struct LineMotion(float Speed, float BandPeriod = 0f)
{
    /// <summary>The motion of a march line or ferry draft whose dashes flow, at half the reach outline's speed.</summary>
    public static LineMotion Dashes { get; } = new(OrderLineLook.FlowSpeed / 2f);

    /// <summary>The motion of a solid march line or ferry draft, whose pale band flows at the same speed.</summary>
    public static LineMotion Band { get; } = new(OrderLineLook.FlowSpeed / 2f, 6f);

    /// <summary>The motion of the casing under a flowing line, which has no band.</summary>
    /// <remarks>
    /// <para>Purpose: The casing carries the pattern's speed but never the band.</para>
    /// <para>When to use: When the casing's material is made.</para>
    /// <para>Expected outcome: The same speed with no band.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LineMotion WithoutBand() => this with { BandPeriod = 0f };
}
