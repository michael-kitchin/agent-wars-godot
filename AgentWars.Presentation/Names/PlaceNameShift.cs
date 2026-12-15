namespace AgentWars.Presentation.Names;

/// <summary>How far a name was moved from its anchor, in pixels.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>LabelNudge</c>. A name that meets another moves in steps, and keeps its shift while it still works.</para>
/// <para>When to use: In the nudge, the water placement and the memory of the last frame.</para>
/// <para>Expected outcome: Whole multiples of 12 in each direction, or zero.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Dx">The shift to the right.</param>
/// <param name="Dy">The shift down.</param>
public readonly record struct PlaceNameShift(double Dx, double Dy)
{
    /// <summary>The shift of a name that did not move.</summary>
    /// <remarks>
    /// <para>Purpose: <c>ZERO_NUDGE</c>.</para>
    /// <para>When to use: As the first try and the default.</para>
    /// <para>Expected outcome: Zero in both directions.</para>
    /// </remarks>
    public static PlaceNameShift None => default;

    /// <summary>The distance of the shift.</summary>
    /// <remarks>
    /// <para>Purpose: The offsets are tried from the nearest.</para>
    /// <para>When to use: By the ordering of the offsets.</para>
    /// <para>Expected outcome: The length in pixels.</para>
    /// </remarks>
    public double Length => Math.Sqrt((Dx * Dx) + (Dy * Dy));
}
