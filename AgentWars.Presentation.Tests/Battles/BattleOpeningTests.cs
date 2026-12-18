using AgentWars.Presentation.Battles.Entry;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests when a battle opens and which world views pass while it waits.</summary>
/// <remarks>
/// <para>Purpose: One test for each point of the rule: the turn plays first, a battle from a marker opens at once and a battle that never opened is dropped. An ordinary turn never reaches this code, because the host only asks while a battle is active or waiting.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleOpeningTests
{
    private static BattleOpeningInput Fight(int? newest = 4) => new(5, newest, false, false, false);

    /// <summary>A battle waits while the newest released view is older than its turn.</summary>
    [Fact]
    public void ABattleWaitsForItsTurn()
    {
        Assert.True(BattleOpening.Waiting(Fight()));
        Assert.Equal(BattleOpeningStep.Wait, BattleOpening.Decide(Fight()));
    }

    /// <summary>While it waits, a view up to the battle's turn passes and a later one is held.</summary>
    [Fact]
    public void WhileItWaitsOnlyViewsUpToItsTurnPass()
    {
        Assert.True(BattleOpening.Passes(Fight(), 5));
        Assert.True(BattleOpening.Passes(Fight(), 4));
        Assert.False(BattleOpening.Passes(Fight(), 6));
    }

    /// <summary>Once the turn was released the battle waits for the world to be idle, then begins.</summary>
    [Fact]
    public void OnceItsTurnWasReleasedItWaitsForAnIdleWorldThenBegins()
    {
        Assert.Equal(BattleOpeningStep.Wait, BattleOpening.Decide(Fight(5) with { WorldBusy = true }));
        Assert.Equal(BattleOpeningStep.Begin, BattleOpening.Decide(Fight(5)));
        Assert.False(BattleOpening.Passes(Fight(5), 5));
    }

    /// <summary>A battle from a marker, and a first view after a load, already have their turn.</summary>
    [Fact]
    public void ABattleFromAMarkerOrAfterALoadOpensAtOnce()
    {
        Assert.True(BattleOpening.HasItsTurn(Fight(5)));
        Assert.True(BattleOpening.HasItsTurn(Fight(null)));
        Assert.Equal(BattleOpeningStep.Begin, BattleOpening.Decide(Fight(null)));
    }

    /// <summary>A battle that has not opened is dropped when the match ends or its end notice arrives first, and its turn still passes.</summary>
    [Fact]
    public void ABattleThatNeverOpenedIsDroppedAndItsTurnStillPasses()
    {
        BattleOpeningInput over = Fight() with { MatchOver = true };
        BattleOpeningInput ended = Fight() with { EndNoticeFirst = true };

        Assert.Equal(BattleOpeningStep.Drop, BattleOpening.Decide(over));
        Assert.Equal(BattleOpeningStep.Drop, BattleOpening.Decide(ended));
        Assert.False(BattleOpening.Waiting(over));
        Assert.False(BattleOpening.Passes(ended, 5));
    }
}
