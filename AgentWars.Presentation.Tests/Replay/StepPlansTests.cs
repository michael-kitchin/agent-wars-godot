using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests which parts run on the way into a step.</summary>
/// <remarks>
/// <para>Purpose: Fixes the camera and animation rules of the timeline.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepPlansTests
{
    /// <summary>A recorded turn with its animation, to which each test adds the battle facts that it needs.</summary>
    private static readonly Lazy<ReplayFrame> Turn = new(() => ReplayFrameBuilder.Build(ReplayFrameBuilderTests.InputOf(ReplayFrameBuilderTests.SecondTurn())));

    /// <summary>A battle board that holds only its ID.</summary>
    private static BattleView Board(string id) => new(id, default, 1, 1, default, default, default!, [], []);

    /// <summary>Makes the frame of a turn or of a beat.</summary>
    private static ReplayFrame Frame(string? battle, bool playsTurn = false, bool hasBefore = false, string? ended = null) => Turn.Value with
    {
        Step = new TimelineStep(2, battle, battle is null ? 0 : 1),
        PlaysTurn = playsTurn,
        Battle = battle is null ? null : new BattleFrame(Board(battle), hasBefore ? Board(battle) : null, hasBefore ? new BeatPlayback() : null),
        BattleEnd = ended is null ? null : new BattleEndFrame(Board(ended), new BeatPlayback(), null),
    };

    /// <summary>Each move between the world map and battles has its parts.</summary>
    [Fact]
    public void TheCameraFollowsWhereTheStepIs()
    {
        Assert.Equal([StepPart.Show], StepPlans.For(Frame(null), null, false, false, false).Parts);
        Assert.Equal([StepPart.EnterBattle, StepPart.Show], StepPlans.For(Frame("a"), null, false, false, false).Parts);
        Assert.Equal([StepPart.LeaveBattle, StepPart.Show], StepPlans.For(Frame(null), "a", false, false, false).Parts);
        Assert.Equal([StepPart.LeaveBattle, StepPart.EnterBattle, StepPart.Show], StepPlans.For(Frame("b"), "a", false, false, false).Parts);
        Assert.Equal([StepPart.Show], StepPlans.For(Frame("a", hasBefore: true), "a", false, false, false).Parts);
        Assert.Equal([StepPart.PlayBeat, StepPart.Show], StepPlans.For(Frame("a", hasBefore: true), "a", true, false, false).Parts);
    }

    /// <summary>Play from the last beat of one battle into the next shows the end first and then enters the other.</summary>
    [Fact]
    public void PlayRunsTheBattlesEndBeforeTheNextBattle()
    {
        StepPlan plan = StepPlans.For(Frame("b", ended: "a"), "a", true, false, false);

        Assert.Equal([StepPart.PlayBattleEnd, StepPart.LeaveBattle, StepPart.EnterBattle, StepPart.Show], plan.Parts);
        Assert.True(plan.TakesTime);
    }

    /// <summary>A battle that ends the timeline shows its own end, and only Play animates it. Any other beat leaves the end to the next step.</summary>
    [Fact]
    public void TheLastStepShowsHowItsOwnBattleEnded()
    {
        ReplayFrame frame = Frame("a") with { OwnBattleEnd = new BattleEndFrame(Board("a"), new BeatPlayback(), null) };

        StepPlan played = StepPlans.For(frame, "a", true, false, isLast: true);
        StepPlan stepped = StepPlans.For(frame, "a", false, false, isLast: true);

        Assert.Equal([StepPart.Show, StepPart.PlayOwnEnd, StepPart.ShowOwnEnd], played.Parts);
        Assert.True(played.TakesTime);
        Assert.Equal([StepPart.Show, StepPart.ShowOwnEnd], stepped.Parts);
        Assert.False(stepped.TakesTime);
        Assert.Equal([StepPart.Show], StepPlans.For(frame, "a", true, false, isLast: false).Parts);
        Assert.Equal([StepPart.Show], StepPlans.For(Frame("a"), "a", true, false, isLast: true).Parts);
    }

    /// <summary>A turn's step after its Ready battle leaves the battle and plays no turn.</summary>
    [Fact]
    public void ATurnAfterItsReadyBattlePlaysNoTurn() =>
        Assert.Equal([StepPart.LeaveBattle, StepPart.Show], StepPlans.For(Frame(null), "a", true, false, false).Parts);

    /// <summary>Play runs the turn's lead-in on the world map, and before the battle when the step is a beat. A drag shows no animation.</summary>
    [Fact]
    public void OnlyPlayRunsTheTurnsLeadIn()
    {
        Assert.Equal([StepPart.PlayTurn, StepPart.Show], StepPlans.For(Frame(null, playsTurn: true), null, true, false, false).Parts);
        Assert.Equal([StepPart.LeaveBattle, StepPart.PlayTurn, StepPart.EnterBattle, StepPart.Show], StepPlans.For(Frame("b", playsTurn: true), "a", true, false, false).Parts);
        Assert.Equal([StepPart.Show], StepPlans.For(Frame(null, playsTurn: true), null, false, false, false).Parts);
    }

    /// <summary>A drag and reduced motion cut, so a return to the world map takes no time.</summary>
    [Fact]
    public void ACutBackToTheWorldMapTakesNoTime()
    {
        StepPlan cut = StepPlans.For(Frame(null), "a", false, cuts: true, isLast: false);
        StepPlan glide = StepPlans.For(Frame(null), "a", false, cuts: false, isLast: false);

        Assert.True(cut.Cuts);
        Assert.False(cut.TakesTime);
        Assert.True(glide.TakesTime);
        Assert.True(StepPlans.For(Frame("a"), null, false, cuts: true, isLast: false).TakesTime);
    }
}
