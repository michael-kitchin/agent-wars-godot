using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the draw-in, hold and fade of the sight line stage.</summary>
/// <remarks>
/// <para>Purpose: Ports the frame cases of the reference's <c>sightCueDrawModel.test.ts</c>, without reduced motion.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightFrameTests
{
    /// <summary>The three windows add up to one stage.</summary>
    /// <remarks>
    /// <para>Purpose: 300, 900 and 300 milliseconds, as in the reference.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A sum equal to the stage length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowsFillOneStage()
    {
        Assert.Equal((300d, 900d, 300d), (SightFrame.DrawInMs, SightFrame.HoldMs, SightFrame.FadeMs));
        Assert.Equal(PlaybackPhase.StageMs, SightFrame.DrawInMs + SightFrame.HoldMs + SightFrame.FadeMs);
    }

    /// <summary>The lines draw in first, and the ring waits for the hold.</summary>
    /// <remarks>
    /// <para>Purpose: The ring appears only once the lines are drawn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Progress 0 at the start and 0.5 at 150 ms, with no ring, and a half-grown ring in the middle of the hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LinesDrawInBeforeTheRingAppears()
    {
        SightFrame opening = SightFrame.At(0);
        Assert.Equal((0d, 1d, (double?)null), (opening.Progress, opening.Alpha, opening.RingProgress));
        SightFrame midDraw = SightFrame.At(150);
        Assert.Equal(0.5, midDraw.Progress);
        Assert.Null(midDraw.RingProgress);
        SightFrame hold = SightFrame.At(300 + 450);
        Assert.Equal((1d, 1d, (double?)0.5), (hold.Progress, hold.Alpha, hold.RingProgress));
    }

    /// <summary>The lines fade at the end.</summary>
    /// <remarks>
    /// <para>Purpose: The stage ends by fading and not by popping out.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Half the opacity in the middle of the fade, none at the end, and the ring fully grown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LinesFadeOut()
    {
        SightFrame fade = SightFrame.At(300 + 900 + 150);
        Assert.Equal((0.5, (double?)1d), (fade.Alpha, fade.RingProgress));
        Assert.Equal(0, SightFrame.At(1500).Alpha);
        Assert.Equal(0, SightFrame.At(5000).Alpha);
    }

    /// <summary>A time before the stage counts as its start.</summary>
    /// <remarks>
    /// <para>Purpose: A negative clock must not draw a negative line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The frame of time 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANegativeTimeIsTheStart() => Assert.Equal(SightFrame.At(0), SightFrame.At(-50));

    /// <summary>Reduced motion shows the finished lines during the hold and nothing outside it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's reduced branch of <c>sightCueFrameAt</c>.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Fully drawn with the ring in the hold, invisible before and after it, and the same hold bounds as full motion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReducedMotionDrawsTheFinishedLinesOnlyDuringTheHold()
    {
        Assert.Equal(new SightFrame(0, 0, null), SightFrame.At(0, true));
        Assert.Equal(new SightFrame(0, 0, null), SightFrame.At(299, true));
        Assert.Equal(new SightFrame(1, 1, 1), SightFrame.At(300, true));
        Assert.Equal(new SightFrame(1, 1, 1), SightFrame.At(1199, true));
        Assert.Equal(new SightFrame(0, 0, null), SightFrame.At(1200, true));
        Assert.Equal(new SightFrame(0, 0, null), SightFrame.At(1500, true));
    }
}
