namespace AgentWars.Presentation.Board;

/// <summary>The distance from a hex's center to its neighbors, as latitude and longitude.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>HexCenterSteps</c>, the size of one hex that framing pads by.</para>
/// <para>When to use: The result of <see cref="MapFraming.StepsOf"/>.</para>
/// <para>Expected outcome: Positive steps in degrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Latitude">The largest latitude gap to a neighbor.</param>
/// <param name="Longitude">The largest longitude gap to a neighbor.</param>
public readonly record struct HexSteps(double Latitude, double Longitude);
