namespace AgentWars.Presentation.Names;

/// <summary>One place where a name may be written.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelAnchor</c>. A feature that is split in pieces has one anchor for each piece.</para>
/// <para>When to use: Read from <see cref="PlaceNameFeature"/>.</para>
/// <para>Expected outcome: A point and the radius of the largest circle that fits the piece there.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Latitude">The latitude in degrees.</param>
/// <param name="Longitude">The longitude in degrees.</param>
/// <param name="RadiusMeters">The radius of the piece in meters, which says how much room the name has.</param>
public readonly record struct PlaceNameAnchor(double Latitude, double Longitude, double RadiusMeters);
