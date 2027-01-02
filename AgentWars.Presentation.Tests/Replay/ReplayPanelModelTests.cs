using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests what the panel shows.</summary>
/// <remarks>
/// <para>Purpose: Ports the label case of <c>replayNavigation.test.ts</c> and checks the names, tips and enabled states of <c>replayPanel.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayPanelModelTests
{
    /// <summary>The label names the place of the shown step, counted from 1, and the number of steps.</summary>
    [Fact]
    public void TheLabelNamesTheShownStepAndTheCount()
    {
        ReplayPanelModel model = ReplayPanelModel.Of(new ReplayPosition(60, 11, false, false), false);

        Assert.Equal("Replay · Step 12 of 60", model.Label);
        Assert.Equal("12", model.StepText);
        Assert.Equal((59, 11), (model.SliderMax, model.SliderValue));
    }

    /// <summary>The thumb and the field stay on the chosen step while it loads.</summary>
    [Fact]
    public void TheThumbStaysOnTheChosenStepWhileItLoads()
    {
        ReplayPanelModel model = ReplayPanelModel.Of(new ReplayPosition(4, 0, true, false), true, thumb: 2);

        Assert.Equal((2, "3"), (model.SliderValue, model.StepText));
        Assert.Equal("Replay · Step 1 of 4", model.Label);
        Assert.True(model.CanSeek);
    }

    /// <summary>Playing shows Pause and stops the other controls.</summary>
    [Fact]
    public void PlayingShowsPause()
    {
        ReplayPanelModel idle = ReplayPanelModel.Of(new ReplayPosition(3, 0, false, false), false);
        ReplayPanelModel playing = ReplayPanelModel.Of(new ReplayPosition(3, 2, false, true), false);

        Assert.Equal(("Play", "Play the steps forward with their animations.", false), (idle.PlayName, idle.PlayTip, idle.ShowsPause));
        Assert.Equal(("Pause", "Stop after this step.", true), (playing.PlayName, playing.PlayTip, playing.ShowsPause));
        Assert.True(playing.CanPlay);
        Assert.False(playing.CanSeek);
        Assert.False(playing.CanStepBack);
    }

    /// <summary>Every name and tip of the panel says step.</summary>
    [Fact]
    public void TheNamesAndTipsSayStep()
    {
        ReplayPosition position = new(3, 1, false, false);
        ReplayPanelModel closed = ReplayPanelModel.Of(position, false);
        ReplayPanelModel open = ReplayPanelModel.Of(position, true);

        Assert.Equal(("Show the step slider", "Show the slider and the step field."), (closed.ExpandName, closed.ExpandTip));
        Assert.Equal(("Hide the step slider", "Hide the slider and the step field."), (open.ExpandName, open.ExpandTip));
        Assert.Equal("Drag to a step. The map follows the thumb.", ReplayPanelModel.SliderTip);
        Assert.Equal("Type a step number and press Enter to go to that step.", ReplayPanelModel.StepFieldTip);
        Assert.Equal(("Step back", "Go back one step."), (ReplayPanelModel.StepBackName, ReplayPanelModel.StepBackTip));
        Assert.Equal("Fit the map to the visible units on every step. Click again to stop.", ReplayPanelModel.FollowTip);
        Assert.Equal("Go to the last step.", ReplayPanelModel.FastForwardTip);
    }

    /// <summary>With no step the label still reads.</summary>
    [Fact]
    public void NoStepsStillGiveALabel() => Assert.Equal("Replay · Step 0 of 0", ReplayPanelModel.Of(new ReplayPosition(0, 0, false, false), false).Label);

    /// <summary>The result shows only with the last step of a match that has one.</summary>
    [Fact]
    public void TheResultShowsOnlyWithTheLastStep()
    {
        Assert.True(ReplayPanelModel.ShowsResult(3, 4, hasResult: true));
        Assert.All([0, 1, 2], index => Assert.False(ReplayPanelModel.ShowsResult(index, 4, hasResult: true)));
        Assert.False(ReplayPanelModel.ShowsResult(3, 4, hasResult: false));
        Assert.False(ReplayPanelModel.ShowsResult(-1, 0, hasResult: true));
    }
}
