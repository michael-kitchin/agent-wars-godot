using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests when the beat clock's request is answered with the drafted orders.</summary>
/// <remarks>
/// <para>Purpose: A beat that ran out of time takes the drafts once, also while playback is on.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TimedDraftsTests
{
    /// <summary>Only a beat that is being planned and was not answered sends its drafts.</summary>
    /// <param name="stage">The live battle's stage without playback.</param>
    /// <param name="pressed">Whether Ready was pressed.</param>
    /// <param name="sends">Whether the drafts go.</param>
    [Theory]
    [InlineData(BattleStage.Planning, false, true)]
    [InlineData(BattleStage.Planning, true, false)]
    [InlineData(BattleStage.Playing, false, false)]
    [InlineData(BattleStage.Opening, false, false)]
    [InlineData(BattleStage.Result, false, false)]
    public void ADraftGoesOnlyToAPlanningBeatThatWasNotAnswered(BattleStage stage, bool pressed, bool sends) =>
        Assert.Equal(sends, TimedDrafts.Sends(stage, pressed));
}
