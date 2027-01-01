using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests when a battle opens a popup, and which press of Escape leaves a watched one.</summary>
/// <remarks>
/// <para>Purpose: A popup must not open while a beat plays or waits, and closing one must not close the watched battle.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleWatcherPopupTests
{
    /// <summary>Only a live beat that stands still, with no Ready sent, opens a popup.</summary>
    /// <param name="playing">Whether a beat plays back.</param>
    /// <param name="replaying">Whether a past beat shows.</param>
    /// <param name="waiting">Whether a party sent Ready.</param>
    /// <param name="held">Whether no popup opens.</param>
    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, true, true)]
    public void APopupOpensOnlyOnAStillLiveBeat(bool playing, bool replaying, bool waiting, bool held) =>
        Assert.Equal(held, BattlePopups.Held(playing, replaying, waiting));

    /// <summary>A press that closed a popup does not leave the battle, and the next press does.</summary>
    [Fact]
    public void ThePressThatClosedAPopupDoesNotLeave()
    {
        var escape = new WatchEscape();
        Assert.False(escape.Take(false, true, true));

        // The popup closed on the key's event, so this frame finds nothing open.
        Assert.False(escape.Take(true, true, false));
        Assert.False(escape.Take(true, true, false));
        Assert.False(escape.Take(false, true, false));
        Assert.True(escape.Take(true, true, false));
        Assert.False(escape.Take(true, true, false));
    }

    /// <summary>A press that something else used, and a press by a client that does not watch, do nothing.</summary>
    [Fact]
    public void AUsedPressAndAPartysPressDoNothing()
    {
        var escape = new WatchEscape();
        escape.Used();
        Assert.False(escape.Take(true, true, false));
        Assert.False(escape.Take(false, true, false));
        Assert.False(escape.Take(true, false, false));
    }
}
