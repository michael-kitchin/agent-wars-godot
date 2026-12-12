using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>A way to flatten the globe.</summary>
/// <remarks>
/// <para>Purpose: Contract of the projections that the map can be drawn in. All of them work on a globe of radius 1.</para>
/// <para>When to use: By surface frames, pickers and routes, which take a projection as a parameter.</para>
/// <para>Expected outcome: Implementations are immutable and safe to use from any thread.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IMapProjection
{
    /// <summary>The largest latitude that the projection can show.</summary>
    /// <remarks>
    /// <para>Contract: Cylindrical projections clamp a latitude beyond this value to it.</para>
    /// <para>When to use: When choosing the extent of a global frame.</para>
    /// <para>Expected outcome: Degrees, from 0 to 90.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    double MaxAbsLatitude { get; }

    /// <summary>Whether the projection puts longitude on the X axis in a straight line.</summary>
    /// <remarks>
    /// <para>Contract: Cylindrical frames align a longitude to the frame's middle before projecting, and may wrap around the world.</para>
    /// <para>When to use: When deciding whether a longitude needs aligning.</para>
    /// <para>Expected outcome: True for Web Mercator and Miller, false for the azimuthal projection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool IsCylindrical { get; }

    /// <summary>Flattens a point.</summary>
    /// <remarks>
    /// <para>Contract: The result does not wrap the longitude, so a longitude of 190 degrees lands east of 180.</para>
    /// <para>When to use: For every point that is drawn.</para>
    /// <para>Expected outcome: The plane point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The latitude and longitude in degrees.</param>
    PlanePoint Project(LatLng point);

    /// <summary>Puts a plane point back on the globe.</summary>
    /// <remarks>
    /// <para>Contract: The inverse of <see cref="Project"/>, with the longitude from -180 to 180.</para>
    /// <para>When to use: When picking, and when laying out texels.</para>
    /// <para>Expected outcome: The latitude and longitude in degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The plane point.</param>
    LatLng Unproject(PlanePoint point);
}
