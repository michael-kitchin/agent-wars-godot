using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the state machine of a replay.</summary>
/// <remarks>
/// <para>Purpose: Ports the playing loop of <c>replayPlayback.ts</c>. The sequence is passed elapsed milliseconds, so no test waits.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplaySequenceTests
{
    /// <summary>Plays 14 steps from the first with every step loading at once.</summary>
    /// <remarks>
    /// <para>Purpose: Playing visits each step once, with or without an animation, and stops on the last one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Steps 1 to 13 in order, not playing, and Play off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayingVisitsEachStepOnceAndStopsOnTheLast()
    {
        var sequence = new ReplaySequence(14, 0);
        sequence.Play();
        List<int> shown = [];
        double elapsed = 0;
        for (int tick = 0; tick < 10_000 && sequence.Position.IsPlaying; tick++)
        {
            if (sequence.WantedStep is { } wanted)
            {
                Note(shown, sequence.StepLoaded(wanted, hasAnimation: wanted % 2 == 0));
            }

            Note(shown, sequence.Tick(100));
            elapsed += 100;
            if (sequence.IsAnimating)
            {
                sequence.AnimationEnded();
            }
        }

        Assert.Equal(Enumerable.Range(1, 13), shown);
        Assert.False(sequence.Position.IsPlaying);
        Assert.Equal(13, sequence.Position.Index);
        Assert.False(sequence.Position.CanPlay);
        Assert.Null(sequence.WantedStep);
        Assert.True(elapsed >= 13 * ReplaySequence.HoldMs);
    }

    /// <summary>A step that puts up a popup stays long enough to be read, and no longer than that.</summary>
    /// <remarks>
    /// <para>Purpose: Beats with nothing to animate would otherwise pass before their update or messages could be read.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The next step waits for the reading time, the animation into the shown one included. A stop does not wait for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStepWithAPopupStaysToBeRead()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        sequence.StepLoaded(1, hasAnimation: false);
        Assert.True(sequence.Tick(ReplaySequence.HoldMs).IsChange);
        sequence.PopupShown();
        sequence.StepLoaded(2, hasAnimation: true);
        Assert.False(sequence.Tick(ReplaySequence.ReadMs - 1).IsChange);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Animate, 2), sequence.Tick(1));

        // Time in the animation counts: after a long one only the usual hold is left.
        sequence.PopupShown();
        sequence.Tick(ReplaySequence.ReadMs);
        sequence.AnimationEnded();
        sequence.StepLoaded(3, hasAnimation: false);
        Assert.True(sequence.Tick(ReplaySequence.HoldMs).IsChange);

        sequence.PopupShown();
        sequence.RequestStop();
        sequence.Tick(ReplaySequence.HoldMs);
        Assert.False(sequence.Position.IsPlaying);
    }

    /// <summary>Each turn is held for half a second before the next one shows, also without an animation.</summary>
    /// <remarks>
    /// <para>Purpose: The hold comes first. A turn with nothing to animate still gets its hold after it shows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing at 499 ms, the change at 500 ms, and the same again for the next step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachTurnIsHeldHalfASecond()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        Assert.Equal(1, sequence.WantedStep);
        Assert.False(sequence.StepLoaded(1, hasAnimation: false).IsChange);
        Assert.False(sequence.Tick(499).IsChange);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Show, 1), sequence.Tick(1));
        Assert.Equal(2, sequence.WantedStep);
        sequence.StepLoaded(2, hasAnimation: true);
        Assert.False(sequence.Tick(499).IsChange);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Animate, 2), sequence.Tick(1));
        Assert.True(sequence.IsAnimating);
        Assert.False(sequence.Tick(5000).IsChange);
        sequence.AnimationEnded();
        Assert.Equal(3, sequence.WantedStep);
        Assert.False(sequence.Tick(499).IsChange);
    }

    /// <summary>A hold that ends before the load waits for it.</summary>
    /// <remarks>
    /// <para>Purpose: A slow read must not skip the step.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing after the hold, and the change as soon as the step loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHoldThatEndsBeforeTheLoadWaitsForIt()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        Assert.False(sequence.Tick(900).IsChange);
        Assert.Equal(0, sequence.Position.Index);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Animate, 1), sequence.StepLoaded(1, hasAnimation: true));
        Assert.Equal(1, sequence.Position.Index);
    }

    /// <summary>A stop during a hold ends playing when the hold ends.</summary>
    /// <remarks>
    /// <para>Purpose: Pause says "Stop after this turn." The next turn does not show.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Still playing at 499 ms, then not playing, on the same step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStopDuringAHoldEndsWithTheHold()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        sequence.StepLoaded(1, hasAnimation: true);
        sequence.RequestStop();
        Assert.False(sequence.Tick(499).IsChange);
        Assert.True(sequence.Position.IsPlaying);
        Assert.False(sequence.Tick(1).IsChange);
        Assert.False(sequence.Position.IsPlaying);
        Assert.Equal(0, sequence.Position.Index);
        Assert.Null(sequence.WantedStep);
    }

    /// <summary>A stop during an animation ends playing when the animation ends.</summary>
    /// <remarks>
    /// <para>Purpose: The running animation is never cut short.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Playing until the animation ends, then stopped on the step it led to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStopDuringAnAnimationEndsWithTheAnimation()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        sequence.StepLoaded(1, hasAnimation: true);
        sequence.Tick(500);
        sequence.RequestStop();
        Assert.True(sequence.Position.IsPlaying);
        sequence.AnimationEnded();
        Assert.False(sequence.Position.IsPlaying);
        Assert.Equal(1, sequence.Position.Index);
        Assert.Null(sequence.WantedStep);
    }

    /// <summary>A stop after a step without animation ends playing after its hold.</summary>
    /// <remarks>
    /// <para>Purpose: A stop that comes while the step shows is honored at the end of the next hold.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Stopped on step 1 after its hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStopAfterAStepWithoutAnimationEndsAfterItsHold()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        sequence.StepLoaded(1, hasAnimation: false);
        sequence.Tick(500);
        sequence.RequestStop();
        sequence.Tick(500);
        Assert.False(sequence.Position.IsPlaying);
        Assert.Equal(1, sequence.Position.Index);
    }

    /// <summary>A step that fails to load while playing ends playing on the step before it.</summary>
    /// <remarks>
    /// <para>Purpose: The last good turn stays on screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Not playing, nothing wanted, and the index unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailedStepEndsPlayingOnTheStepBefore()
    {
        var sequence = new ReplaySequence(5, 0);
        sequence.Play();
        sequence.StepLoaded(1, hasAnimation: false);
        sequence.Tick(500);
        sequence.Tick(100);
        sequence.StepFailed(2);
        Assert.False(sequence.Position.IsPlaying);
        Assert.Equal(1, sequence.Position.Index);
        Assert.Null(sequence.WantedStep);
        Assert.False(sequence.Tick(1000).IsChange);
    }

    /// <summary>A request to go to a step is ignored while playing or while a load is wanted.</summary>
    /// <remarks>
    /// <para>Purpose: Stepping and jumping are off during play and during a load.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The wanted step stays the first one, and the position is busy until it loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GoToIsIgnoredWhilePlayingOrBusy()
    {
        var playing = new ReplaySequence(9, 0);
        playing.Play();
        playing.GoTo(5);
        playing.Preview(5);
        Assert.Equal(1, playing.WantedStep);
        var idle = new ReplaySequence(9, 0);
        idle.GoTo(3);
        idle.GoTo(4);
        Assert.Equal(3, idle.WantedStep);
        Assert.True(idle.Position.IsBusy);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Show, 3), idle.StepLoaded(3, hasAnimation: true));
        Assert.False(idle.Position.IsBusy);
        idle.GoTo(3);
        Assert.Null(idle.WantedStep);
        idle.GoTo(99);
        idle.GoTo(-1);
        Assert.Null(idle.WantedStep);
    }

    /// <summary>A result for a step that is no longer wanted is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: A slider preview moves on while an earlier read runs. Asking for the shown step takes the wanted step back.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the latest wanted step shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStaleResultIsIgnored()
    {
        var sequence = new ReplaySequence(9, 2);
        sequence.Preview(4);
        sequence.Preview(6);
        Assert.False(sequence.StepLoaded(4, hasAnimation: false).IsChange);
        Assert.Equal(2, sequence.Position.Index);
        sequence.StepFailed(4);
        Assert.Equal(6, sequence.WantedStep);
        Assert.Equal(new ReplayChange(ReplayChangeKind.Show, 6), sequence.StepLoaded(6, hasAnimation: false));
        sequence.Preview(8);
        sequence.Preview(6);
        Assert.Null(sequence.WantedStep);
        Assert.False(sequence.StepLoaded(8, hasAnimation: false).IsChange);
        Assert.Equal(6, sequence.Position.Index);
    }

    /// <summary>Play does not start on the last step and does not start over.</summary>
    /// <remarks>
    /// <para>Purpose: Electron disables Play there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Not playing, nothing wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayDoesNotStartOnTheLastStep()
    {
        var sequence = new ReplaySequence(3, 2);
        sequence.Play();
        Assert.False(sequence.Position.IsPlaying);
        Assert.Null(sequence.WantedStep);
    }

    /// <summary>Bad arguments are refused.</summary>
    /// <remarks>
    /// <para>Purpose: A replay has at least one step and starts on one of them.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An exception for each bad pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadArgumentsAreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReplaySequence(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReplaySequence(3, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReplaySequence(3, -1));
    }

    /// <summary>A step that could not be shown goes back to the one on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's scene can fail after its frame was read, also while playing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The position is the step on screen and playing has ended. A step outside the list changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailedShowGoesBackAndEndsPlaying()
    {
        var sequence = new ReplaySequence(3, 0);
        sequence.Play();
        sequence.StepLoaded(1, true);
        sequence.Tick(ReplaySequence.HoldMs);

        sequence.ShowFailed(0);

        Assert.Equal(0, sequence.Position.Index);
        Assert.False(sequence.Position.IsPlaying);
        Assert.Null(sequence.WantedStep);

        sequence.ShowFailed(7);

        Assert.Equal(0, sequence.Position.Index);
    }

    /// <summary>Notes the step of a change.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the steps that the screen would show.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The step is added for a change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The list.</param>
    /// <param name="change">The change.</param>
    private static void Note(List<int> shown, ReplayChange change)
    {
        if (change.IsChange)
        {
            shown.Add(change.Step);
        }
    }
}
