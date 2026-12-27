using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests which tab a starting match opens the console on.</summary>
/// <remarks>
/// <para>Purpose: Only a saved match that is played on opens on Command.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsoleLaunchTests
{
    /// <summary>A loaded, live match opens on Command, and a new, finished or empty one does not.</summary>
    [Fact]
    public void OnlyALoadedLiveMatchOpensOnCommand()
    {
        Assert.Equal(ConsoleTab.Command, ConsoleLaunch.TabFor(loaded: true, finished: false, hasHexes: true));
        Assert.Null(ConsoleLaunch.TabFor(loaded: false, finished: false, hasHexes: true));
        Assert.Null(ConsoleLaunch.TabFor(loaded: true, finished: true, hasHexes: true));
        Assert.Null(ConsoleLaunch.TabFor(loaded: true, finished: false, hasHexes: false));
    }

    /// <summary>Opening on a tab unfolds, never folds an unfolded console, and leaves a disabled tab alone.</summary>
    [Fact]
    public void OpeningOnATabNeverFolds()
    {
        ConsoleState opened = ConsoleState.Start.OpenedOn(ConsoleTab.Command);
        Assert.False(opened.IsFolded);
        Assert.Equal(ConsoleTab.Command, opened.Selected);
        Assert.Equal(opened, opened.OpenedOn(ConsoleTab.Command));
        Assert.Equal(ConsoleTab.Reports, opened.OpenedOn(ConsoleTab.Reports).Selected);
        Assert.False(opened.OpenedOn(ConsoleTab.Reports).IsFolded);
        Assert.Same(ConsoleState.Start, ConsoleState.Start.OpenedOn(ConsoleTab.Players));
    }
}
