using AgentWars.Presentation.Battles.Entry;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the rule for the Ready that the game presses after a battle.</summary>
/// <remarks>
/// <para>Purpose: Each row of the rule, their order, that a press is made once, that it waits through a second battle of the turn, and that new views do not drop it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AutomaticReadyTests
{
    private static AutomaticReadyInput Ready() => new() { ShownTurn = 3, CurrentTurn = 3, ButtonPressable = true };

    /// <summary>A match end, a closed connection or a lost seat drops the press.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ALostMatchConnectionOrSeatDrops(int which)
    {
        AutomaticReadyInput input = which switch
        {
            0 => Ready() with { MatchEnded = true },
            1 => Ready() with { ConnectionClosed = true },
            _ => Ready() with { SeatLost = true },
        };

        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(input));
    }

    /// <summary>A busy screen, or a first view that is not shown yet, waits.</summary>
    [Fact]
    public void ABusyScreenOrAnUnshownViewWaits()
    {
        Assert.Equal(AutomaticReadyStep.Wait, AutomaticReady.Decide(Ready() with { Busy = true }));
        Assert.Equal(AutomaticReadyStep.Wait, AutomaticReady.Decide(Ready() with { ShownTurn = null }));
    }

    /// <summary>A turn that moved on, a seat that is Ready, an open offer and a player who took over drop the press.</summary>
    [Fact]
    public void AMovedOnTurnAReadySeatAnOfferAndATakeoverDrop()
    {
        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(Ready() with { CurrentTurn = 4 }));
        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(Ready() with { AlreadyReady = true }));
        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(Ready() with { OfferOpen = true }));
        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(Ready() with { TakenOver = true }));
    }

    /// <summary>An enabled button presses, even when commanders wait for Start.</summary>
    [Fact]
    public void AnEnabledButtonPresses()
    {
        Assert.Equal(AutomaticReadyStep.Press, AutomaticReady.Decide(Ready()));
        Assert.Equal(AutomaticReadyStep.Press, AutomaticReady.Decide(Ready() with { CommandersWait = true }));
    }

    /// <summary>A disabled button drops when commanders wait for Start, and otherwise tells once and waits.</summary>
    [Fact]
    public void ADisabledButtonDropsForStartOrTellsOnceAndWaits()
    {
        AutomaticReadyInput planning = Ready() with { ButtonPressable = false };

        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(planning with { CommandersWait = true }));
        Assert.Equal(AutomaticReadyStep.TellAndWait, AutomaticReady.Decide(planning));
        Assert.Equal(AutomaticReadyStep.Wait, AutomaticReady.Decide(planning with { Told = true }));
    }

    /// <summary>The first row that fits counts.</summary>
    [Fact]
    public void TheRowsApplyInOrder()
    {
        AutomaticReadyInput everything = Ready() with { MatchEnded = true, Busy = true, CurrentTurn = 9, TakenOver = true };

        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(everything));
        Assert.Equal(AutomaticReadyStep.Wait, AutomaticReady.Decide(everything with { MatchEnded = false }));
        Assert.Equal(AutomaticReadyStep.Drop, AutomaticReady.Decide(everything with { MatchEnded = false, Busy = false }));
    }

    /// <summary>A press is made once, and the toast is told once.</summary>
    [Fact]
    public void APressIsMadeOnceAndTheToastIsToldOnce()
    {
        var arm = new AutomaticReadyArm();
        arm.Arm();
        AutomaticReadyInput planning = Ready() with { ButtonPressable = false };

        Assert.Equal(AutomaticReadyStep.TellAndWait, arm.Step(planning));
        Assert.Equal(AutomaticReadyStep.Wait, arm.Step(planning));
        Assert.Equal(AutomaticReadyStep.Press, arm.Step(Ready()));
        Assert.False(arm.IsArmed);
        Assert.Equal(AutomaticReadyStep.Wait, arm.Step(Ready()));
    }

    /// <summary>A second battle of the same turn makes the press wait and then be made, and new views drop nothing.</summary>
    [Fact]
    public void ASecondBattleMakesThePressWaitAndNewViewsDropNothing()
    {
        var arm = new AutomaticReadyArm();
        arm.Arm();

        Assert.Equal(AutomaticReadyStep.Wait, arm.Step(Ready() with { Busy = true }));
        Assert.Equal(AutomaticReadyStep.Wait, arm.Step(Ready() with { Busy = true }));
        Assert.True(arm.IsArmed);
        Assert.Equal(AutomaticReadyStep.TellAndWait, arm.Step(Ready() with { ButtonPressable = false }));
        Assert.Equal(AutomaticReadyStep.Press, arm.Step(Ready()));
    }
}
