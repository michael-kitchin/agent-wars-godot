using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Tests when a tip shows and hides.</summary>
/// <remarks>
/// <para>Purpose: Each rule of Electron's tips is proved.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TipTimingTests
{
    /// <summary>A control tip shows one second after arrival and moving does not restart the wait.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ControlTipWaitsFromArrival()
    {
        var timing = new TipTiming(TipKind.Control);
        timing.PointerMoved("a", 10, 10);
        timing.Advance(600);
        timing.PointerMoved("a", 40, 40);
        timing.Advance(399);
        Assert.False(timing.IsVisible);
        timing.Advance(1);
        Assert.True(timing.IsVisible);
    }

    /// <summary>A hex tip waits at rest and moving more than six pixels starts again.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexTipNeedsRest()
    {
        var timing = new TipTiming(TipKind.Hex);
        timing.PointerMoved("h", 10, 10);
        timing.Advance(900);
        timing.PointerMoved("h", 14, 14);
        timing.Advance(100);
        Assert.True(timing.IsVisible);
        var again = new TipTiming(TipKind.Hex);
        again.PointerMoved("h", 10, 10);
        again.Advance(900);
        again.PointerMoved("h", 17, 10);
        again.Advance(100);
        Assert.False(again.IsVisible);
        again.Advance(900);
        Assert.True(again.IsVisible);
    }

    /// <summary>An open tip follows the pointer and another target starts the wait again.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpenTipFollowsAndNewTargetRestarts()
    {
        var timing = new TipTiming(TipKind.Hex);
        timing.PointerMoved("h", 10, 10);
        timing.Advance(1000);
        timing.PointerMoved("h", 90, 70);
        Assert.True(timing.IsVisible);
        Assert.Equal(90, timing.X);
        Assert.Equal(70, timing.Y);
        timing.PointerMoved("other", 90, 70);
        Assert.False(timing.IsVisible);
        timing.Advance(999);
        Assert.False(timing.IsVisible);
        timing.Advance(1);
        Assert.True(timing.IsVisible);
    }

    /// <summary>Each way to hide a tip hides it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryHideHidesTheTip()
    {
        TipTiming Open(TipKind kind)
        {
            var timing = new TipTiming(kind);
            timing.PointerMoved("a", 1, 1);
            timing.Advance(1000);
            Assert.True(timing.IsVisible);
            return timing;
        }

        TipTiming press = Open(TipKind.Control);
        press.Press();
        Assert.False(press.IsVisible);
        TipTiming key = Open(TipKind.Control);
        key.Interrupt();
        Assert.False(key.IsVisible);
        TipTiming gone = Open(TipKind.Hex);
        gone.Clear();
        Assert.False(gone.IsVisible);
        Assert.Null(gone.Target);
        TipTiming blocked = Open(TipKind.Control);
        blocked.Blocked = true;
        Assert.False(blocked.IsVisible);
    }

    /// <summary>After a press the control's tip stays away until the pointer leaves.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PressKeepsAControlTipAwayUntilThePointerLeaves()
    {
        var timing = new TipTiming(TipKind.Control);
        timing.PointerMoved("a", 1, 1);
        timing.Press();
        timing.Advance(5000);
        Assert.False(timing.IsVisible);
        timing.PointerMoved(null, 0, 0);
        timing.PointerMoved("a", 1, 1);
        timing.Advance(1000);
        Assert.True(timing.IsVisible);
    }

    /// <summary>A key restarts the wait, and a block stops it until the block ends.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeyAndBlockRestartTheWait()
    {
        var timing = new TipTiming(TipKind.Control);
        timing.PointerMoved("a", 1, 1);
        timing.Advance(800);
        timing.Interrupt();
        timing.Advance(800);
        Assert.False(timing.IsVisible);
        timing.Blocked = true;
        timing.Advance(5000);
        Assert.False(timing.IsVisible);
        timing.Blocked = false;
        timing.Advance(999);
        Assert.False(timing.IsVisible);
        timing.Advance(1);
        Assert.True(timing.IsVisible);
    }

    /// <summary>Keyboard focus shows the tip at the control after the wait.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FocusShowsTheTipAtTheControl()
    {
        var timing = new TipTiming(TipKind.Control);
        timing.Focus("a");
        timing.Place(30, 40);
        timing.Advance(1000);
        Assert.True(timing.IsVisible);
        Assert.True(timing.FromKeyboard);
        Assert.Equal(30, timing.X);
    }

    /// <summary>An expired tip waits for the pointer to move before it shows again.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's blocked tip hides itself after the pointer stops, and shows again one wait after the pointer moves.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No wait runs while the pointer stands still, and a move starts the wait again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExpiredTipShowsAgainOnlyAfterTheNextMove()
    {
        var timing = new TipTiming(TipKind.Hex);
        timing.PointerMoved("hex", 10, 10);
        timing.Advance(TipTiming.DelayMilliseconds);
        Assert.True(timing.IsVisible);
        timing.Expire();
        Assert.False(timing.IsVisible);
        timing.PointerMoved("hex", 10, 10);
        timing.Advance(TipTiming.DelayMilliseconds * 3);
        Assert.False(timing.IsVisible);
        timing.PointerMoved("hex", 12, 10);
        timing.Advance(TipTiming.DelayMilliseconds - 1);
        Assert.False(timing.IsVisible);
        timing.Advance(1);
        Assert.True(timing.IsVisible);
    }
}
