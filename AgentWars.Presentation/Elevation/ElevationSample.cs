namespace AgentWars.Presentation.Elevation;

/// <summary>One sampled point of the elevation grid.</summary>
/// <remarks>
/// <para>Purpose: Carries a height and how much of the point is water.</para>
/// <para>When to use: As the result of <see cref="ElevationSampler.SampleAt"/>.</para>
/// <para>Expected outcome: A value that compares by its two numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Meters">The height in meters. Sea is 0 and a lake keeps its own height.</param>
/// <param name="WaterShare">The share of the point that is water, from 0 to 1.</param>
public readonly record struct ElevationSample(double Meters, double WaterShare);
