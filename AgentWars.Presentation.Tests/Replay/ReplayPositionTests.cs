using System.Collections.Immutable;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests which controls of the replay work where.</summary>
/// <remarks>
/// <para>Purpose: Ports the position cases of the reference's <c>replayNavigation.test.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayPositionTests
{
    /// <summary>The step buttons follow the position and the busy flag.</summary>
    /// <remarks>
    /// <para>Purpose: The first step cannot go back, the last cannot go forward, and a load turns both off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StepButtonsFollowThePositionAndTheBusyFlag()
    {
        var first = new ReplayPosition(5, 0, false, false);
        var middle = new ReplayPosition(5, 2, false, false);
        var last = new ReplayPosition(5, 4, false, false);
        Assert.Equal((false, true), (first.CanStepBack, first.CanStepForward));
        Assert.Equal((true, true), (middle.CanStepBack, middle.CanStepForward));
        Assert.Equal((true, false), (last.CanStepBack, last.CanStepForward));
        var busy = middle with { IsBusy = true };
        Assert.Equal((false, false), (busy.CanStepBack, busy.CanStepForward));
    }

    /// <summary>Play works only when a later step exists, or while it runs as Pause.</summary>
    /// <remarks>
    /// <para>Purpose: Play is off on the last step and does not start over.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayNeedsALaterStepOrIsPause()
    {
        var middle = new ReplayPosition(5, 2, false, false);
        Assert.False((middle with { Index = 4 }).CanPlay);
        Assert.True(middle.CanPlay);
        Assert.True((middle with { IsPlaying = true }).CanPlay);
        Assert.True((middle with { IsPlaying = true, Index = 4 }).CanPlay);
        Assert.False((middle with { IsBusy = true }).CanPlay);
    }

    /// <summary>Stepping and seeking are off while playing, and seeking stays on while a step loads.</summary>
    /// <remarks>
    /// <para>Purpose: A drag can go on while a preview loads.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeekingStaysOnWhileAStepLoads()
    {
        var playing = new ReplayPosition(5, 2, false, true);
        Assert.Equal((false, false, false), (playing.CanStepBack, playing.CanStepForward, playing.CanSeek));
        Assert.True((playing with { IsPlaying = false }).CanSeek);
        Assert.True((playing with { IsPlaying = false, IsBusy = true }).CanSeek);
    }

    /// <summary>A recording with one step has nothing to step to or play.</summary>
    /// <remarks>
    /// <para>Purpose: All four step buttons and Play are off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every rule is false except seeking.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneStepCanDoNothing()
    {
        var only = new ReplayPosition(1, 0, false, false);
        Assert.Equal((false, false, false), (only.CanStepBack, only.CanStepForward, only.CanPlay));
        ReplayPanelModel model = ReplayPanelModel.Of(only, [7], false);
        Assert.Equal((false, false, false), (model.CanStepBack, model.CanStepForward, model.CanPlay));
    }

    /// <summary>Play holds each step for half a second.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>REPLAY_PLAYBACK_DWELL_MS</c>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayHoldsEachStepHalfASecond() => Assert.Equal(500, ReplaySequence.HoldMs);
}
