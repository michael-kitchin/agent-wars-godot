using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the camera glides: their ends, their anchors, the short way round and the limits.</summary>
/// <remarks>
/// <para>Purpose: A glide must start where the camera is, end exactly where it was sent, never overshoot, keep the pointer's ground in place and take the short way across the seam of a wrapping map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraGlideTests
{
    /// <summary>The wrapping world's width, as the global map's.</summary>
    private const double Width = 479.0;

    /// <summary>The number of moments checked in a glide.</summary>
    private const int Samples = 20;

    /// <summary>Limits of a wrapping map.</summary>
    private static readonly CameraLimits Wrapping = new(Width, 240.0, true, 16.0 / 9.0);

    /// <summary>Limits of a map that does not wrap.</summary>
    private static readonly CameraLimits Flat = new(300.0, 200.0, false, 16.0 / 9.0);

    /// <summary>The start and the end are exact.</summary>
    /// <remarks>
    /// <para>Purpose: A glide at 0 is the pose it started from, and at or after its duration it is the pose it was sent to.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The poses equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEndsAreExact()
    {
        CameraPose from = new(10, 20, 80, 30);
        CameraPose to = new(-40, 35, 40, 90);
        CameraGlide glide = CameraGlide.Between(from, to, 0.45, CameraEase.EaseInOut, Flat);

        Assert.Equal(from, glide.At(0.0, Flat));
        Assert.Equal(to, glide.At(0.45, Flat));
        Assert.Equal(to, glide.At(5.0, Flat));
        Assert.True(glide.IsDone(0.45));
        Assert.False(glide.IsDone(0.2));
    }

    /// <summary>The distance moves one way with no overshoot.</summary>
    /// <remarks>
    /// <para>Purpose: Both curves rise from 0 to 1 and never pass 1, so a zoom in never goes closer than its end.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each distance is between the ends and the series never turns back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ease">The curve.</param>
    /// <param name="seconds">The duration.</param>
    [Theory]
    [InlineData(CameraEase.EaseOut, CameraGlide.WheelSeconds)]
    [InlineData(CameraEase.EaseInOut, CameraGlide.FitSeconds)]
    public void TheDistanceNeverOvershoots(CameraEase ease, double seconds)
    {
        CameraPose from = new(0, 0, 200, 0);
        CameraPose to = new(30, 10, 50, 0);
        CameraGlide glide = CameraGlide.Between(from, to, seconds, ease, Flat);
        double last = from.Distance;
        for (int i = 1; i <= Samples; i++)
        {
            double distance = glide.At(seconds * i / Samples, Flat).Distance;
            Assert.InRange(distance, to.Distance, last);
            last = distance;
        }
    }

    /// <summary>The anchor stays under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The ground at an anchor, seen from the pose at each moment, stays at the anchor. At a fixed tilt the ground a pixel shows lies from the target in proportion to the distance, so the pixel that showed the anchor at the start shows <c>target + d / d0 * (anchor - from target)</c> later.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: That point equals the anchor within 1e-9, at 20 moments, also after a shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shift">Whether the glide is shifted first.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheAnchorStaysUnderThePointer(bool shift)
    {
        CameraPose from = new(10, 5, 120, 40);
        CameraGlide glide = CameraGlide.ZoomAround(from, 120 / CameraPose.WheelFactor, 22, 14, CameraGlide.WheelSeconds, Flat);
        if (shift)
        {
            glide = glide.Shifted(3, -2);
        }

        (double ax, double az) = glide.Anchor!.Value;
        for (int i = 0; i <= Samples; i++)
        {
            CameraPose pose = glide.At(CameraGlide.WheelSeconds * i / Samples, Flat);
            double ratio = pose.Distance / glide.From.Distance;
            Assert.Equal(ax, pose.TargetX + (ratio * (ax - glide.From.TargetX)), 9);
            Assert.Equal(az, pose.TargetZ + (ratio * (az - glide.From.TargetZ)), 9);
        }
    }

    /// <summary>A wheel glide ends where one zoom step does.</summary>
    /// <remarks>
    /// <para>Purpose: The glide only spreads the same step over time.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The end equals <c>ZoomedAt</c> for one step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEndOfAWheelGlideIsOneZoomStep()
    {
        CameraPose from = new(10, 5, 120, 40);
        CameraPose step = from.ZoomedAt(-1, Flat, 22, 14);
        CameraPose end = CameraGlide.ZoomAround(from, from.Distance / CameraPose.WheelFactor, 22, 14, CameraGlide.WheelSeconds, Flat).At(1.0, Flat);

        Assert.Equal(step.Distance, end.Distance, 9);
        Assert.Equal(step.TargetX, end.TargetX, 9);
        Assert.Equal(step.TargetZ, end.TargetZ, 9);
    }

    /// <summary>A glide across the seam takes the short way.</summary>
    /// <remarks>
    /// <para>Purpose: From X 230 to X -230 on a world 479 wide, the way across the seam is 19 units, not 460.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each step is small, and the middle is at the seam.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWrappingGlideTakesTheShortWay()
    {
        CameraPose from = new(230, 0, 100, 0);
        CameraPose to = new(-230, 0, 100, 0);
        CameraGlide glide = CameraGlide.Between(from, to, 0.45, CameraEase.EaseInOut, Wrapping);

        Assert.True(Math.Abs(glide.To.TargetX - glide.From.TargetX) <= Width / 2.0);
        double last = from.TargetX;
        for (int i = 1; i <= Samples; i++)
        {
            double x = glide.At(0.45 * i / Samples, Wrapping).TargetX;
            double step = Math.Abs(x - last);
            Assert.True(Math.Min(step, Width - step) < 5.0, $"step {step} at {i}");
            last = x;
        }

        Assert.Equal(to.TargetX, last, 9);
    }

    /// <summary>A turn takes the shorter arc.</summary>
    /// <remarks>
    /// <para>Purpose: From 350 degrees to 10, the glide turns 20 degrees and not 340.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The midpoint is at 0 degrees, and the end at 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnTakesTheShorterArc()
    {
        CameraGlide glide = CameraGlide.Between(new CameraPose(0, 0, 100, 350), new CameraPose(0, 0, 100, 10), 1.0, CameraEase.EaseInOut, Flat);

        double middle = glide.At(0.5, Flat).RotationDegrees;
        Assert.True(middle < 1e-6 || middle > 360.0 - 1e-6, $"middle {middle}");
        Assert.Equal(10.0, glide.At(1.0, Flat).RotationDegrees, 9);
    }

    /// <summary>Shifting and turning move both ends.</summary>
    /// <remarks>
    /// <para>Purpose: A console that folds, or a turn key, must move the glide and not fight it.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The ends and the anchor move by the amounts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftedAndRotatedMoveBothEnds()
    {
        CameraGlide glide = CameraGlide.ZoomAround(new CameraPose(0, 0, 100, 0), 50, 10, 10, 0.18, Flat).Shifted(4, 5).Rotated(15);

        Assert.Equal(4.0, glide.From.TargetX);
        Assert.Equal(5.0, glide.From.TargetZ);
        Assert.Equal((14.0, 15.0), glide.Anchor!.Value);
        Assert.Equal(15.0, glide.From.RotationDegrees);
        Assert.Equal(15.0, glide.To.RotationDegrees);
        Assert.Equal(CameraPose.MinDistance, CameraGlide.ZoomAround(new CameraPose(0, 0, 100, 0), 1, 0, 0, 0.18, Flat).EndDistance);
    }

    /// <summary>A glide of no duration, and a window that shrank, stay inside the limits.</summary>
    /// <remarks>
    /// <para>Purpose: A duration of 0 gives the end at once, and limits whose widest distance is below the end keep every pose inside them.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every distance is at most the widest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LimitsAreKept()
    {
        CameraPose to = new(5, 5, 90, 0);
        Assert.Equal(to, CameraGlide.Between(new CameraPose(0, 0, 50, 0), to, 0.0, CameraEase.EaseOut, Flat).At(0.0, Flat));

        CameraLimits tight = new(300.0, 200.0, false, 0.5);
        CameraGlide glide = CameraGlide.Between(new CameraPose(0, 0, 21, 0), new CameraPose(0, 0, Flat.MaxDistance, 0), 0.45, CameraEase.EaseInOut, Flat);
        for (int i = 0; i <= Samples; i++)
        {
            Assert.True(glide.At(0.45 * i / Samples, tight).Distance <= tight.MaxDistance + 1e-9);
        }
    }
}
