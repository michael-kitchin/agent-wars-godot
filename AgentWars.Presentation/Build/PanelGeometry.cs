using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Build;

/// <summary>The sizes and the place of a build panel, a small leaning signboard on two posts.</summary>
/// <remarks>
/// <para>Purpose: Every number of the panel's Dimension Reference, from the same radius as the pieces.</para>
/// <para>When to use: Wherever a panel is drawn, pressed or boxed on the screen.</para>
/// <para>Expected outcome: Lengths in world units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PanelGeometry
{
    /// <summary>The width of the board.</summary>
    public const double Width = 2.16 * PieceGeometry.Radius;

    /// <summary>The height of the board, along its leaning face.</summary>
    public const double Height = 0.64 * PieceGeometry.Radius;

    /// <summary>The thickness of the board.</summary>
    public const double Thickness = 0.06 * PieceGeometry.Radius;

    /// <summary>How far the board leans back from upright, in degrees.</summary>
    public const double LeanDegrees = 28.0;

    /// <summary>The height of the board's lower edge above the ground.</summary>
    public const double Clearance = 0.48 * PieceGeometry.Radius;

    /// <summary>The radius of a post.</summary>
    public const double PostRadius = 0.04 * PieceGeometry.Radius;

    /// <summary>How far each post stands in from the end of the board, as a share of its width.</summary>
    public const double PostInset = 1.0 / 7.0;

    /// <summary>The width of the border round the face, as a share of the board's height.</summary>
    public const double BorderShare = 0.04;

    /// <summary>The height of the icon, as a share of the board's height.</summary>
    public const double IconShare = 0.45;

    /// <summary>The height of capitals and digits, as a share of the board's height.</summary>
    public const double TextShare = 0.40;

    /// <summary>The distance from the hex center toward the camera, along the ground.</summary>
    public const double FromCenter = 1.5 * PieceGeometry.Radius;

    /// <summary>Gives a panel's place in its hex.</summary>
    /// <remarks>
    /// <para>Purpose: The panel stays between the hex center and the camera, facing it, at every turn of the camera.</para>
    /// <para>When to use: When the panel is made and when the camera turns.</para>
    /// <para>Expected outcome: The place and the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="centerX">The world X of the hex center.</param>
    /// <param name="centerZ">The world Z of the hex center.</param>
    /// <param name="cameraYawDegrees">The camera's turn.</param>
    public static PanelPlace Place(double centerX, double centerZ, double cameraYawDegrees)
    {
        (double x, double z) = CameraPose.Rotate(0.0, FromCenter, cameraYawDegrees);
        return new PanelPlace(centerX + x, centerZ + z, cameraYawDegrees);
    }

    /// <summary>Gives the four corners of the leaning face in the world.</summary>
    /// <remarks>
    /// <para>Purpose: A press and a screen box use the face that the player sees.</para>
    /// <para>When to use: For presses and for keeping other overlays clear.</para>
    /// <para>Expected outcome: The lower left, lower right, upper right and upper left corners, as the viewer sees them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The panel's place.</param>
    /// <param name="groundHeight">The height of the ground, or the water, under the panel.</param>
    public static ImmutableArray<(double X, double Y, double Z)> FaceCorners(PanelPlace place, double groundHeight)
    {
        double lean = LeanDegrees * Math.PI / 180.0;
        double run = Height * Math.Sin(lean);
        double rise = Height * Math.Cos(lean);
        double frontZ = Thickness / 2.0 * Math.Cos(lean);
        double frontY = Thickness / 2.0 * Math.Sin(lean);
        double bottom = groundHeight + Clearance;

        // The lower edge is nearer the camera than the upper one, and the face stands half a thickness in front of the board's middle.
        (double X, double Y, double Z) Corner(double x, double y, double z)
        {
            (double turnedX, double turnedZ) = CameraPose.Rotate(x, z + frontZ, place.YawDegrees);
            return (place.X + turnedX, y + frontY, place.Z + turnedZ);
        }

        return
        [
            Corner(-Width / 2.0, bottom, run / 2.0),
            Corner(Width / 2.0, bottom, run / 2.0),
            Corner(Width / 2.0, bottom + rise, -run / 2.0),
            Corner(-Width / 2.0, bottom + rise, -run / 2.0),
        ];
    }
}
