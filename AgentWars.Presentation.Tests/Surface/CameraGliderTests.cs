using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the holder of the camera's running glide.</summary>
/// <remarks>
/// <para>Purpose: A glide must run to its end and stop, add up quick wheel steps, and be droppable.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraGliderTests
{
    /// <summary>The limits.</summary>
    private static readonly CameraLimits Limits = new(300.0, 200.0, false, 16.0 / 9.0);

    /// <summary>A glide runs to its end and then stops.</summary>
    /// <remarks>
    /// <para>Purpose: After the duration the pose is the end pose and the holder passes later poses through.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The end pose, then the pose given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGlideRunsToItsEndAndStops()
    {
        CameraGlider glider = new();
        CameraPose from = new(0, 0, 100, 0);
        CameraPose to = new(20, 10, 60, 0);
        glider.Start(CameraGlide.Between(from, to, 0.45, CameraEase.EaseInOut, Limits));

        Assert.Equal(from.Distance, glider.Step(from, 0.0, 0.0, Limits).Distance, 9);
        Assert.Equal(to, glider.Step(from, 1.0, 0.0, Limits));
        CameraPose elsewhere = new(1, 1, 90, 0);
        Assert.Equal(elsewhere, glider.Step(elsewhere, 0.1, 0.0, Limits));
    }

    /// <summary>An instant glider reaches the end on its first step.</summary>
    /// <remarks>
    /// <para>Purpose: Reduced motion makes the camera's glides jump.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The end pose after a step of no time at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInstantGlideJumpsToItsEnd()
    {
        CameraGlider glider = new() { IsInstant = () => true };
        CameraPose from = new(0, 0, 100, 0);
        CameraPose to = new(20, 10, 60, 0);
        glider.Start(CameraGlide.Between(from, to, 0.45, CameraEase.EaseInOut, Limits));

        Assert.Equal(to, glider.Step(from, 0.0, 0.0, Limits));
    }

    /// <summary>Quick wheel steps add up, and a dropped glide is gone.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="CameraGlider.ZoomEnd"/> is the end distance of a wheel glide only, and null after <see cref="CameraGlider.Cancel"/>.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The end distance, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WheelGlidesReportWhereTheyAreGoing()
    {
        CameraGlider glider = new();
        Assert.Null(glider.ZoomEnd);
        glider.Start(CameraGlide.ZoomAround(new CameraPose(0, 0, 100, 0), 50, 5, 5, CameraGlide.WheelSeconds, Limits));
        Assert.Equal(50.0, glider.ZoomEnd);
        glider.Start(CameraGlide.Between(new CameraPose(0, 0, 100, 0), new CameraPose(1, 1, 50, 0), 0.45, CameraEase.EaseInOut, Limits));
        Assert.Null(glider.ZoomEnd);
        glider.Start(CameraGlide.ZoomAround(new CameraPose(0, 0, 100, 0), 50, 5, 5, CameraGlide.WheelSeconds, Limits));
        glider.Cancel();
        Assert.Null(glider.ZoomEnd);
    }
}
