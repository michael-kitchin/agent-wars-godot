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
}
