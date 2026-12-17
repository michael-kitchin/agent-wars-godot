using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the result sentences, the end rules and the small decisions of the battle screen.</summary>
/// <remarks>
/// <para>Purpose: Every row of the reference's tables, plus the guards against a locked match.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleTextsTests
{
    /// <summary>Each reason has its sentence, and a Neutral winner is named like any other.</summary>
    [Theory]
    [InlineData(BattleEndReason.Elimination, "Gaul", false, "Gaul wins the battle.")]
    [InlineData(BattleEndReason.Elimination, "Garrison", false, "Garrison wins the battle.")]
    [InlineData(BattleEndReason.Elimination, null, false, "All units destroyed.")]
    [InlineData(BattleEndReason.Mutual, null, false, "All units destroyed.")]
    [InlineData(BattleEndReason.Exit, null, false, "Disengaged: both commanders left the battle.")]
    [InlineData(BattleEndReason.Quiet, null, false, "Disengaged: 3 beats passed with no fighting.")]
    [InlineData(BattleEndReason.Idle, null, false, "The battle ended with no orders left to carry out.")]
    [InlineData(BattleEndReason.BeatLimit, null, false, "The battle reached its maximum of 7 beats.")]
    [InlineData(null, null, true, "The battle was left.")]
    [InlineData(null, null, false, null)]
    public void EachReasonHasItsSentence(BattleEndReason? reason, string? winner, bool left, string? expected) =>
        Assert.Equal(expected, BattleResultTexts.Of(reason, winner, 7, left));

    /// <summary>Each row of the end table.</summary>
    [Theory]
    [InlineData(BattleEndReason.BeatLimit, false, false, BattleEndStep.WaitForOk)]
    [InlineData(BattleEndReason.BeatLimit, true, false, BattleEndStep.TimedNotice)]
    [InlineData(BattleEndReason.Exit, true, false, BattleEndStep.TimedNotice)]
    [InlineData(BattleEndReason.Quiet, true, false, BattleEndStep.TimedNotice)]
    [InlineData(BattleEndReason.Quiet, false, false, BattleEndStep.WaitForOk)]
    [InlineData(BattleEndReason.Elimination, false, false, BattleEndStep.WaitForOk)]
    [InlineData(BattleEndReason.Elimination, true, false, BattleEndStep.LeaveNow)]
    [InlineData(BattleEndReason.Mutual, true, false, BattleEndStep.LeaveNow)]
    [InlineData(BattleEndReason.Idle, true, false, BattleEndStep.LeaveNow)]
    [InlineData(null, false, true, BattleEndStep.WaitForOk)]
    [InlineData(null, true, true, BattleEndStep.LeaveNow)]
    [InlineData(null, false, false, BattleEndStep.LeaveNow)]
    [InlineData(null, true, false, BattleEndStep.LeaveNow)]
    public void EachRowOfTheEndTable(BattleEndReason? reason, bool auto, bool left, BattleEndStep expected) =>
        Assert.Equal(expected, BattleEndRules.For(reason, auto, left));

    /// <summary>The timed notice closes after three seconds, once, and stays when the checkbox was cleared during the wait.</summary>
    [Fact]
    public void ATimedNoticeStaysWhenTheCheckboxWasCleared()
    {
        var clock = new BattleNoticeClock();
        clock.Start(1000);
        Assert.False(clock.Update(3999, true));
        Assert.True(clock.Update(4000, true));
        Assert.False(clock.Update(9000, true));

        clock.Start(0);
        Assert.False(clock.Update(1000, false));
        Assert.False(clock.Update(9000, true));
    }

    /// <summary>Ready follows the stage, the planning cards and the press, and only an enabled state presses a beat.</summary>
    [Theory]
    [InlineData(BattleStage.Opening, 0, false, false, ReadyMode.Playback)]
    [InlineData(BattleStage.Playing, 0, false, false, ReadyMode.Playback)]
    [InlineData(BattleStage.Result, 0, false, false, ReadyMode.Playback)]
    [InlineData(BattleStage.Closing, 0, false, false, ReadyMode.Playback)]
    [InlineData(BattleStage.Planning, 1, false, false, ReadyMode.AiThinking)]
    [InlineData(BattleStage.Planning, 0, true, false, ReadyMode.AiThinking)]
    [InlineData(BattleStage.Planning, 0, false, true, ReadyMode.NextTurn)]
    public void ReadyFollowsTheStage(BattleStage stage, int planning, bool pressed, bool enabled, ReadyMode mode)
    {
        ReadyState state = BattleReady.Of(new BattleReadyInput(stage, planning, pressed, 30));

        Assert.Equal(mode, state.Mode);
        Assert.Equal(enabled, state.IsEnabled);
        Assert.Equal(enabled ? ReadyPress.NextBeat : ReadyPress.None, state.Press);
    }

    /// <summary>The automatic press asks once for each beat, and needs the checkbox and an enabled button.</summary>
    [Fact]
    public void TheAutomaticPressAsksOnceForEachBeat()
    {
        ReadyState on = BattleReady.Of(new BattleReadyInput(BattleStage.Planning, 0, false, 0));
        ReadyState off = BattleReady.Of(new BattleReadyInput(BattleStage.Playing, 0, false, 0));

        Assert.True(BattleAutoAdvance.ShouldPress(on, true, false, "tb-1", 2, null));
        Assert.True(BattleAutoAdvance.ShouldPress(on, true, false, "tb-1", 3, ("tb-1", 2)));
        Assert.False(BattleAutoAdvance.ShouldPress(on, true, false, "tb-1", 2, ("tb-1", 2)));
        Assert.False(BattleAutoAdvance.ShouldPress(on, false, false, "tb-1", 2, null));
        Assert.False(BattleAutoAdvance.ShouldPress(on, true, true, "tb-1", 2, null));
        Assert.False(BattleAutoAdvance.ShouldPress(off, true, false, "tb-1", 2, null));
    }

    /// <summary>A world-map Ready never gives or accepts a beat press.</summary>
    [Fact]
    public void AWorldMapNeverGivesABeatPress()
    {
        var battle = new ReadyState(ReadyMode.NextTurn, "Ready", null, true, ReadyPress.NextBeat);

        Assert.False(AutoAdvance.ShouldPress(battle, true, 3, 2));
        Assert.NotEqual(ReadyPress.NextBeat, ReadyState.Of(new ReadyInput { Seats = [], Viewer = null }).Press);
    }

    /// <summary>Exit Battle is enabled only while planning and hidden while the result shows.</summary>
    [Theory]
    [InlineData(BattleStage.Opening, false, true)]
    [InlineData(BattleStage.Planning, true, true)]
    [InlineData(BattleStage.Playing, false, true)]
    [InlineData(BattleStage.Result, false, false)]
    [InlineData(BattleStage.Closing, false, true)]
    public void ExitFollowsTheStage(BattleStage stage, bool enabled, bool visible)
    {
        Assert.Equal(enabled, BattleExit.IsEnabled(stage));
        Assert.Equal(visible, BattleExit.IsVisible(stage));
    }

    /// <summary>An observer fights the first offered hex, and anyone else declines.</summary>
    [Fact]
    public void AnObserverFightsTheFirstOfferedHex()
    {
        ImmutableArray<HexCell> offered = [BattleSamples.Cells[1], BattleSamples.Cells[2]];

        Assert.Equal(BattleSamples.Cells[1], BattleOfferAnswer.For(offered, true));
        Assert.Null(BattleOfferAnswer.For(offered, false));
        Assert.Null(BattleOfferAnswer.For([], true));
    }

    /// <summary>The side comes back once, and a battle viewed as every side remembers nothing.</summary>
    [Fact]
    public void TheViewedSideComesBackOnce()
    {
        var view = new ViewAsDuringBattle();

        Assert.False(view.OnNoticeOnly(null));
        Assert.Null(view.OnClosed());
        Assert.True(view.OnNoticeOnly(new SeatId(3)));
        Assert.True(view.OnNoticeOnly(new SeatId(3)));
        Assert.Equal(new SeatId(3), view.OnClosed());
        Assert.Null(view.OnClosed());
    }
}
