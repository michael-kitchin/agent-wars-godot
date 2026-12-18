using AgentWars.Presentation.Battles.Entry;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests what a refusal does to a battle on screen.</summary>
/// <remarks>
/// <para>Purpose: Pins the refusals of an Exit and of a beat, and the ones that cross the battle's end.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleRefusalRuleTests
{
    /// <summary>No battle means no effect.</summary>
    [Fact]
    public void NoBattleMeansNoEffect() =>
        Assert.Equal(new BattleRefusal(false, false, false), BattleRefusalRule.Of(true, true, false, true, true, true));

    /// <summary>A refused Exit that did not cross the end gives the button back and says so.</summary>
    [Fact]
    public void ARefusedExitGivesTheButtonBack() =>
        Assert.Equal(new BattleRefusal(false, true, true), BattleRefusalRule.Of(false, false, true, true, true, false));

    /// <summary>A refusal of NotInBattle after an Exit or the end is swallowed and gives the beat's Ready back.</summary>
    [Fact]
    public void ARefusalThatCrossesTheEndIsSwallowed()
    {
        Assert.Equal(new BattleRefusal(true, false, true), BattleRefusalRule.Of(true, true, true, true, true, false));
        Assert.Equal(new BattleRefusal(true, false, true), BattleRefusalRule.Of(true, true, true, false, false, true));
    }

    /// <summary>A refused message gives nothing back and is shown.</summary>
    [Fact]
    public void ARefusedMessageIsShown() =>
        Assert.Equal(new BattleRefusal(false, false, false), BattleRefusalRule.Of(false, false, true, false, true, false));

    /// <summary>A stale or invalid beat gives Ready back and is shown.</summary>
    [Fact]
    public void ARefusedBeatGivesReadyBackAndIsShown() =>
        Assert.Equal(new BattleRefusal(true, false, false), BattleRefusalRule.Of(false, true, true, false, true, false));
}
