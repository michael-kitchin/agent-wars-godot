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
public sealed record HintSpot(WorldPoint Point, double Yaw, double Scale, double Shade);
