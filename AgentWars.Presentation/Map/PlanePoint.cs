namespace AgentWars.Presentation.Map;

/// <summary>A point on a map projection's plane.</summary>
/// <remarks>
/// <para>Purpose: Carries a position in plane units, on a globe of radius 1, where X runs east and Y runs north.</para>
/// <para>When to use: As the input and output of an <see cref="IMapProjection"/>.</para>
/// <para>Expected outcome: A value that compares by its two numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The distance east of the projection's origin.</param>
/// <param name="Y">The distance north of the projection's origin.</param>
public readonly record struct PlanePoint(double X, double Y);
