namespace AgentWars.Presentation.Lines;

/// <summary>A rectangle on the ground, in world units.</summary>
/// <remarks>
/// <para>Purpose: The ground that the camera sees, as a box, so that the tiles near it can be found.</para>
/// <para>When to use: Pass it to <see cref="LineTiles.Near"/>.</para>
/// <para>Expected outcome: A box whose X may lie past the map's width on a map that wraps.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MinX">The smallest X.</param>
/// <param name="MinZ">The smallest Z.</param>
/// <param name="MaxX">The largest X.</param>
/// <param name="MaxZ">The largest Z.</param>
public readonly record struct GroundRect(double MinX, double MinZ, double MaxX, double MaxZ);
