using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The one compass angle that the blocks and streets of a strategic hex share.</summary>
/// <remarks>
/// <para>Purpose: A city reads as built-up land when its blocks face the same way. The angle is a little off north, so it never lines up with hex edges.</para>
/// <para>When to use: Wherever a city's blocks or streets are turned, on the world map and in a battle.</para>
/// <para>Expected outcome: The same angle for a hex on every machine and in every match, read from its id alone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityTurn
{
    /// <summary>The angles in degrees from north, where a positive angle is east of north.</summary>
    public static readonly IReadOnlyList<double> Choices = [-24.0, -11.0, 9.0, 21.0];

    /// <summary>How far north of a hex's middle its north is measured, in degrees of latitude.</summary>
    private const double NorthStep = 0.01;

    /// <summary>Picks a hex's angle.</summary>
    /// <remarks>
    /// <para>Purpose: A stable hash of the hex's id, so that every player sees one turn.</para>
    /// <para>When to use: By <see cref="YawOf"/>.</para>
    /// <para>Expected outcome: One of <see cref="Choices"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    public static double DegreesOf(HexCell hex) =>
        Choices[Math.Clamp((int)(HintPlacement.Unit($"{hex}:cityTurn", 0, 0) * Choices.Count), 0, Choices.Count - 1)];

    /// <summary>Gives the yaw that turns a square's edge to a hex's angle on a frame.</summary>
    /// <remarks>
    /// <para>Purpose: North is not one world direction on every projection, so it is measured at the hex's middle through the frame. A yaw takes +X toward -Z (<see cref="Surface.HintSpot.Yaw"/>), so seen from above it grows against the clock, and an angle east of north, which runs with the clock, is taken from the yaw of north.</para>
    /// <para>When to use: When a hex's blocks or streets are prepared, with the map's frame or the battle's.</para>
    /// <para>Expected outcome: A yaw in radians.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="frame">The frame.</param>
    public static double YawOf(HexCell hex, SurfaceFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        LatLng middle = HexGrid.Center(hex);
        WorldPoint from = frame.WorldAt(middle);
        WorldPoint north = frame.WorldAt(middle with { Latitude = middle.Latitude + NorthStep });
        double x = north.X - from.X;
        if (frame.Wraps)
        {
            x -= frame.WorldWidth * Math.Round(x / frame.WorldWidth);
        }

        double northYaw = Math.Atan2(-(north.Z - from.Z), x);
        return northYaw - (DegreesOf(hex) * Math.PI / 180.0);
    }
}
