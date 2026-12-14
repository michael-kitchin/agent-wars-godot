using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the schedule of slider previews.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>replaySliderPreview.test.ts</c>, with time passed in and no timers.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SliderPreviewTests
{
    /// <summary>The first request starts at once.</summary>
    /// <remarks>
    /// <para>Purpose: A drag shows its first preview without waiting.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step at time 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstRequestStartsAtOnce()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(3);
        Assert.Equal(3, preview.Next(0));
        Assert.True(preview.IsRunning);
    }

    /// <summary>Requests within the interval collapse to the latest, which starts when the interval ends.</summary>
    /// <remarks>
    /// <para>Purpose: At most one start every 250 ms.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing before 250 ms, then the latest step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RequestsWithinTheIntervalCollapseToTheLatest()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(1);
        Assert.Equal(1, preview.Next(0));
        preview.Finished();
        preview.Move(2);
        preview.Move(3);
        preview.Move(4);
        Assert.Null(preview.Next(50));
        Assert.Null(preview.Next(249));
        Assert.Equal(4, preview.Next(250));
    }

    /// <summary>A request made while a preview runs starts after it finishes, and only the latest.</summary>
    /// <remarks>
    /// <para>Purpose: The running preview is never interrupted, and two never run together.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing while it runs, even after the interval, then the latest step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestWhileAPreviewRunsWaitsForIt()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(1);
        Assert.Equal(1, preview.Next(0));
        preview.Move(2);
        preview.Move(5);
        Assert.Null(preview.Next(300));
        preview.Finished();
        Assert.Equal(5, preview.Next(300));
    }

    /// <summary>A request for the step last shown or last requested does nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A step is not previewed twice in a row.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No start for the shown step, and one start for a step requested twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RepeatedRequestsDoNothing()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(2);
        Assert.Equal(2, preview.Next(0));
        preview.Finished();
        preview.Move(2);
        Assert.Null(preview.Next(300));
        preview.Move(3);
        preview.Move(4);
        preview.Move(4);
        Assert.Equal(4, preview.Next(300));
        preview.Finished();
        Assert.Null(preview.Next(900));
        preview.Move(3);
        preview.Move(4);
        Assert.Null(preview.Next(1200));
    }

    /// <summary>Letting go drops the waiting preview and keeps the running one to finish.</summary>
    /// <remarks>
    /// <para>Purpose: The release waits for the running preview and then shows the chosen turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chosen step, a wait flag while one runs, and no start from the dropped request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LettingGoDropsTheWaitingPreview()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(3);
        Assert.Equal(3, preview.Next(0));
        preview.Move(6);
        SliderRelease release = preview.Release();
        Assert.Equal(new SliderRelease(6, true), release);
        Assert.False(preview.IsDragging);
        preview.Finished();
        Assert.Null(preview.Next(5000));
    }

    /// <summary>A press without a move changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Clicking the thumb must not reload the turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No step on release or on cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APressWithoutAMoveChangesNothing()
    {
        var preview = new SliderPreview();
        preview.Press(4);
        Assert.Equal(new SliderRelease(null, false), preview.Release());
        preview.Press(4);
        Assert.Equal(new SliderRelease(null, false), preview.Cancel());
    }

    /// <summary>A drag that comes back to where it began shows that turn again.</summary>
    /// <remarks>
    /// <para>Purpose: A preview showed another turn, so the start turn must be shown again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The start step on release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADragBackToItsStartShowsItAgain()
    {
        var preview = new SliderPreview();
        preview.Press(5);
        preview.Move(7);
        Assert.Equal(7, preview.Next(0));
        preview.Finished();
        preview.Move(5);
        Assert.Equal(new SliderRelease(5, false), preview.Release());
    }

    /// <summary>A cancelled drag shows the turn where it began.</summary>
    /// <remarks>
    /// <para>Purpose: Cancelling must not leave a previewed turn on the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The start step on cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACancelledDragShowsTheStartTurn()
    {
        var preview = new SliderPreview();
        preview.Press(2);
        preview.Move(9);
        Assert.Equal(9, preview.Next(0));
        Assert.Equal(new SliderRelease(2, true), preview.Cancel());
    }

    /// <summary>After a release the next request starts at once, also for the same step.</summary>
    /// <remarks>
    /// <para>Purpose: A new drag starts from a clean schedule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step starts at once in the next drag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReleaseForgetsTheSchedule()
    {
        var preview = new SliderPreview();
        preview.Press(0);
        preview.Move(1);
        Assert.Equal(1, preview.Next(0));
        preview.Finished();
        preview.Release();
        preview.Press(0);
        preview.Move(1);
        Assert.Equal(1, preview.Next(10));
    }

    /// <summary>Rapid moves over 14 steps start at most one preview every 250 ms and end on the last position.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the schedule and the sequence together on a fake clock: the thumb moves every 10 ms, each preview takes 120 ms to load, and the drag lasts 3 s.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Starts at least 250 ms apart, never two at once, and the release names the last thumb position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RapidMovesStartOneLoadEvery250Ms()
    {
        var preview = new SliderPreview();
        var sequence = new ReplaySequence(14, 0);
        List<double> starts = [];
        double finishAt = double.MaxValue;
        int thumb = 0;
        preview.Press(0);
        for (double now = 0; now < 3000; now += 10)
        {
            thumb = (int)((now / 10 * 5) % 14);
            preview.Move(thumb);
            if (now >= finishAt)
            {
                Assert.True(preview.IsRunning);
                if (sequence.WantedStep is { } loaded)
                {
                    sequence.StepLoaded(loaded, hasAnimation: false);
                }

                preview.Finished();
                finishAt = double.MaxValue;
            }

            if (preview.Next(now) is { } started)
            {
                Assert.Equal(double.MaxValue, finishAt);
                starts.Add(now);
                sequence.Preview(started);
                finishAt = now + 120;
            }
        }

        Assert.True(starts.Count >= 10);
        Assert.All(starts.Zip(starts.Skip(1)), pair => Assert.True(pair.Second - pair.First >= SliderPreview.IntervalMs));
        Assert.Equal(thumb, preview.Release().Step);
    }
}
