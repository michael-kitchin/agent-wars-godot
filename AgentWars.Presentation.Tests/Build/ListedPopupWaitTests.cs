using AgentWars.Core.Geometry;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks the wait that holds a listed popup until the camera has settled.</summary>
/// <remarks>
/// <para>Purpose: A popup opened from a list must open once, after the glide, and never after a drop.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The step comes out once, when the glide is over.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ListedPopupWaitTests
{
    /// <summary>The step comes out once after the least time and a still point.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null while waiting, the step once, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStepComesOutOnceWhenTheGlideIsOver()
    {
        HexCell cell = HexCell.TryParse("831f9afffffffff")!.Value;
        var step = new BuildStep(BuildStepKind.OneHex, cell, [cell], null, null);
        var wait = new ListedPopupWait(0.4);
        wait.Begin(step);
        Assert.Null(wait.Poll((10, 10), 0.2));
        Assert.Null(wait.Poll((10, 10), 0.1));
        Assert.Equal(step, wait.Poll((10, 10), 0.2));
        Assert.Null(wait.Waiting);
        Assert.Null(wait.Poll((10, 10), 0.2));
    }

    /// <summary>A dropped step never comes out.</summary>
    /// <remarks>
    /// <para>Purpose: A marker press or a close cancels the wait.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing waits after a drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADroppedStepNeverComesOut()
    {
        HexCell cell = HexCell.TryParse("831f9afffffffff")!.Value;
        var wait = new ListedPopupWait(0.1);
        wait.Begin(new BuildStep(BuildStepKind.OneHex, cell, [cell], null, null));
        wait.Drop();
        Assert.Null(wait.Waiting);
        Assert.Null(wait.Poll((1, 1), 1));
        Assert.Null(wait.Poll((1, 1), 1));
    }

    /// <summary>A view that drops a waiting hex starts the wait again for the hexes left.</summary>
    /// <remarks>
    /// <para>Purpose: A popup must not open at once, at a stale point, when a view arrives during the glide.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step chosen from the remaining hexes waits, with the time waited at zero, and comes out after the glide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APrunedViewStartsTheWaitAgainForTheHexesLeft()
    {
        HexCell first = HexCell.TryParse("831f9afffffffff")!.Value;
        HexCell second = HexCell.TryParse("831f9dfffffffff")!.Value;
        HexCell third = HexCell.TryParse("831f98fffffffff")!.Value;
        var selection = new BuildSelection();
        var wait = new ListedPopupWait(0.4);
        wait.Begin(selection.Choose([first, second, third]));
        Assert.Null(wait.Poll((10, 10), 0.3));
        BuildStep? pruned = selection.Prune(cell => cell != first);
        Assert.True(wait.Follow(pruned, true, selection.Choose));
        BuildStep again = Assert.IsType<BuildStep>(wait.Waiting);
        Assert.Equal(BuildStepKind.ManyHexes, again.Kind);
        Assert.Equal([second, third], again.Hexes);
        Assert.Equal(second, again.Seed);
        Assert.Null(wait.Poll((10, 10), 0.3));
        Assert.Null(wait.Poll((10, 10), 0.05));
        Assert.Equal(again, wait.Poll((10, 10), 0.1));
    }

    /// <summary>A view that keeps every hex leaves the wait alone, and one out of planning or with no hex left ends it.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the other answers of the view rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True and the same step for no loss, false and nothing waiting otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewKeepsOrEndsTheWait()
    {
        HexCell cell = HexCell.TryParse("831f9afffffffff")!.Value;
        var step = new BuildStep(BuildStepKind.OneHex, cell, [cell], null, null);
        var wait = new ListedPopupWait(0.1);
        Assert.False(wait.Follow(null, true, _ => step));
        wait.Begin(step);
        Assert.True(wait.Follow(null, true, _ => throw new InvalidOperationException("Nothing was lost.")));
        Assert.Equal(step, wait.Waiting);
        Assert.False(wait.Follow(null, false, _ => step));
        Assert.Null(wait.Waiting);
        wait.Begin(step);
        Assert.False(wait.Follow(new BuildStep(BuildStepKind.Close, null, [], null, null), true, _ => step));
        Assert.Null(wait.Waiting);
    }
}
