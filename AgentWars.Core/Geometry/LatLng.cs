namespace AgentWars.Core.Geometry;

/// <summary>A point on the Earth, in degrees.</summary>
/// <remarks>
/// <para>Purpose: Carries a coordinate in the reference's units, so that no caller handles radians or the H3 library's own type.</para>
/// <para>When to use: Wherever geometry takes or returns a center, a boundary vertex or a point to look up.</para>
/// <para>Expected outcome: A value that compares by its two numbers. It is not checked here, and <see cref="HexGrid.CellAt"/> rejects values that are not finite.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Latitude">The latitude, in degrees north.</param>
/// <param name="Longitude">The longitude, in degrees east.</param>
public readonly record struct LatLng(double Latitude, double Longitude);
