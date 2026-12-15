using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks when the preview loads and how a start takes its map.</summary>
/// <remarks>
/// <para>Purpose: A choice settles for 400 ms, another choice cancels a load, and a start reuses the loaded or running map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The decisions follow the clock that the tests feed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PreviewChoiceTests
{


    /// <summary>The load begins once, 400 ms after the choice.</summary>
    /// <remarks>
    /// <para>Purpose: Quick changes must not load every map on the way.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing before 400 ms, one load at 400 ms, and nothing after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChoiceLoadsOnlyAfterItHasSettled()
    {
        var choice = new PreviewChoice();
        choice.Choose("a", 1000);
        Assert.Null(choice.Tick(1399).Load);
        Assert.Equal("a", choice.Tick(1400).Load);
        Assert.Null(choice.Tick(1500).Load);
    }

    /// <summary>A different choice cancels the load that runs and waits again.</summary>
    /// <remarks>
    /// <para>Purpose: Only the last map of a quick series loads.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step asks for a cancel, and the new map loads 400 ms after its own choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherChoiceCancelsTheRunningLoadAndRestartsTheWait()
    {
        var choice = new PreviewChoice();
        choice.Choose("a", 0);
        Assert.Equal("a", choice.Tick(400).Load);
        PreviewStep step = choice.Choose("b", 450);
        Assert.True(step.Cancel);
        Assert.Null(choice.Tick(800).Load);
        Assert.Equal("b", choice.Tick(850).Load);
    }

    /// <summary>Ten changes within the settle time load the last map once.</summary>
    /// <remarks>
    /// <para>Purpose: The preview must not load ten maps.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One load is asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TenQuickChangesLoadOnce()
    {
        var choice = new PreviewChoice();
        int loads = 0;
        for (int index = 0; index < 10; index++)
        {
            choice.Choose("map" + index, index * 50);
            loads += choice.Tick(index * 50).Load is null ? 0 : 1;
        }

        Assert.Equal(0, loads);
        Assert.Equal("map9", choice.Tick(450 + 400).Load);
    }

    /// <summary>Choosing the map that is loaded loads nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Switching back and forth to the map on screen costs nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No load and no cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChoiceOfTheLoadedMapNeedsNoLoad()
    {
        var choice = new PreviewChoice();
        choice.Choose("a", 0);
        choice.Tick(400);
        choice.Finished("a");
        choice.Choose("a", 1000);
        Assert.Null(choice.Tick(2000).Load);
        Assert.Equal("a", choice.Loaded);
    }

    /// <summary>A start takes the loaded map or the running load of its map.</summary>
    /// <remarks>
    /// <para>Purpose: One load runs at a time and a start never loads the same map twice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The three kinds follow the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStartReusesTheLoadedOrRunningMap()
    {
        var choice = new PreviewChoice();
        choice.Choose("a", 0);
        Assert.Equal(PreviewStartKind.LoadNow, choice.Start("a"));
        choice.Tick(400);
        Assert.Equal(PreviewStartKind.UseRunning, choice.Start("a"));
        Assert.Equal(PreviewStartKind.LoadNow, choice.Start("b"));
        choice.Finished("a");
        Assert.Equal(PreviewStartKind.UseLoaded, choice.Start("a"));
        choice.Released();
        Assert.Equal(PreviewStartKind.LoadNow, choice.Start("a"));
    }
}
