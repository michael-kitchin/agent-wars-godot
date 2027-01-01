namespace AgentWars.Presentation.Map;

/// <summary>The blur that makes a tilted view look like a photo of a model.</summary>
/// <remarks>
/// <para>Purpose: The strength of the blur by the camera's tilt, and the numbers of its bands, apart from Godot so that they can be tested.</para>
/// <para>When to use: Each frame, with the pose's tilt.</para>
/// <para>Expected outcome: No blur where the camera looks down or nearly so, and the full blur from a little before the fullest tilt.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MiniatureLook
{
    /// <summary>The tilt, in degrees, from which up there is no blur. 90 looks straight down.</summary>
    public const double OffTiltDegrees = 70.0;

    /// <summary>The tilt, in degrees, from which down the blur is full.</summary>
    public const double FullTiltDegrees = 60.0;

    /// <summary>The share of the view's height that the blurred band at the top takes.</summary>
    public const double TopBand = 0.34;

    /// <summary>The share of the view's height that the blurred band at the bottom takes.</summary>
    public const double BottomBand = 0.30;

    /// <summary>The largest radius of the blur, at the edge of the screen, as a share of the view's height.</summary>
    public const double RadiusShare = 0.00275;

    /// <summary>The blur's strength at a tilt.</summary>
    /// <remarks>
    /// <para>Purpose: A miniature look fits a tilted view only, so the blur eases in as the camera tilts.</para>
    /// <para>When to use: With <see cref="Surface.CameraPose.Tilt"/>.</para>
    /// <para>Expected outcome: 0 at <see cref="OffTiltDegrees"/> and above, 1 at <see cref="FullTiltDegrees"/> and below, and smooth between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tiltDegrees">The camera's tilt in degrees.</param>
    /// <returns>The strength from 0 to 1.</returns>
    public static double Strength(double tiltDegrees)
    {
        double share = Math.Clamp((OffTiltDegrees - tiltDegrees) / (OffTiltDegrees - FullTiltDegrees), 0.0, 1.0);
        return share * share * (3.0 - (2.0 * share));
    }
}
