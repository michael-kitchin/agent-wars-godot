using System.Collections.Immutable;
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
    /// <summary>The label names the shown turn and the last one.</summary>
    /// <remarks>
    /// <para>Purpose: Turns are recorded numbers, not positions.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "Replay · Turn 12 of 30" for the third step of 1, 2, 12 and 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLabelNamesTheShownTurnAndTheLastOne()
    {
        ReplayPanelModel model = ReplayPanelModel.Of(new ReplayPosition(4, 2, false, false), [1, 2, 12, 30], false);
        Assert.Equal("Replay · Turn 12 of 30", model.Label);
        Assert.Equal("12", model.TurnText);
        Assert.Equal((3, 2), (model.SliderMax, model.SliderValue));
    }

    /// <summary>The thumb and the field stay on the chosen turn while it loads.</summary>
    /// <remarks>
    /// <para>Purpose: A held key must go on from where it moved the thumb, and the label must not name a turn that is not on screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The slider and the field follow the choice, and the label does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheThumbStaysOnTheChosenTurnWhileItLoads()
    {
        ReplayPanelModel model = ReplayPanelModel.Of(new ReplayPosition(4, 0, true, false), [1, 2, 12, 30], true, thumb: 2);
        Assert.Equal((2, "12"), (model.SliderValue, model.TurnText));
        Assert.Equal("Replay · Turn 1 of 30", model.Label);
        Assert.True(model.CanSeek);
    }

    /// <summary>Playing turns Play into Pause with its own tip.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's texts. Pause stays enabled on the last step and the step buttons go off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented names and states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayingShowsPause()
    {
        ReplayPanelModel idle = ReplayPanelModel.Of(new ReplayPosition(3, 0, false, false), [1, 2, 3], false);
        Assert.Equal(("Play", "Play the turns forward with their animations.", false), (idle.PlayName, idle.PlayTip, idle.ShowsPause));
        ReplayPanelModel playing = ReplayPanelModel.Of(new ReplayPosition(3, 2, false, true), [1, 2, 3], false);
        Assert.Equal(("Pause", "Stop after this turn.", true), (playing.PlayName, playing.PlayTip, playing.ShowsPause));
        Assert.True(playing.CanPlay);
        Assert.False(playing.CanSeek);
        Assert.False(playing.CanStepBack);
    }

    /// <summary>The expand button and the slider use Electron's texts, and the slider drops the dialogs.</summary>
    /// <remarks>
    /// <para>Purpose: The only text that differs is the slider's tip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TextsFollowElectron()
    {
        ReplayPosition position = new(3, 1, false, false);
        ReplayPanelModel closed = ReplayPanelModel.Of(position, [1, 2, 3], false);
        ReplayPanelModel open = ReplayPanelModel.Of(position, [1, 2, 3], true);
        Assert.Equal(("Show the turn slider", "Show the slider and the turn field."), (closed.ExpandName, closed.ExpandTip));
        Assert.Equal(("Hide the turn slider", "Hide the slider and the turn field."), (open.ExpandName, open.ExpandTip));
        Assert.Equal("Drag to a turn. The map follows the thumb.", ReplayPanelModel.SliderTip);
        Assert.Equal("Fit the map to the visible units on every step. Click again to stop.", ReplayPanelModel.FollowTip);
        Assert.Equal("Go to the last turn.", ReplayPanelModel.FastForwardTip);
    }

    /// <summary>A replay without turns gives a label and never throws.</summary>
    /// <remarks>
    /// <para>Purpose: The panel draws before a recording is read.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Turn 0 of 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoTurnsStillGiveALabel() => Assert.Equal("Replay · Turn 0 of 0", ReplayPanelModel.Of(new ReplayPosition(1, 0, false, false), default, false).Label);

    /// <summary>The result shows only with the last turn.</summary>
    /// <remarks>
    /// <para>Purpose: The result belongs to the last turn, whether it is reached by a step, a jump, an animation or a preview, and no other turn shows it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True for the last turn with a result, false for every other turn, for a last turn without a result and for no turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheResultShowsOnlyWithTheLastTurn()
    {
        ImmutableArray<int> turns = [1, 2, 3, 4];
        Assert.True(ReplayPanelModel.ShowsResult(4, turns, hasResult: true));
        Assert.All([1, 2, 3], turn => Assert.False(ReplayPanelModel.ShowsResult(turn, turns, hasResult: true)));
        Assert.False(ReplayPanelModel.ShowsResult(4, turns, hasResult: false));
        Assert.False(ReplayPanelModel.ShowsResult(4, [], hasResult: true));
    }

    /// <summary>Inside a battle the label, the field and the slider say Beat, and the buttons keep their names.</summary>
    [Fact]
    public void BeatsChangeTheLabelAndTheFieldNameOnly()
    {
        ReplayPanelModel beats = ReplayPanelModel.Of(new ReplayPosition(5, 1, false, false), [1, 2, 3, 4, 5], false, noun: ReplayNoun.Beat);
        ReplayPanelModel turns = ReplayPanelModel.Of(new ReplayPosition(5, 1, false, false), [1, 2, 3, 4, 5], false);

        Assert.Equal("Replay · Beat 2 of 5", beats.Label);
        Assert.Equal("Beat", beats.FieldName);
        Assert.Equal("Turn", turns.FieldName);
        Assert.Equal(turns.PlayName, beats.PlayName);
        Assert.Equal(turns.ExpandName, beats.ExpandName);
        Assert.Equal(ReplayPanelModel.StepBackName, "Step back one turn");
    }
}
