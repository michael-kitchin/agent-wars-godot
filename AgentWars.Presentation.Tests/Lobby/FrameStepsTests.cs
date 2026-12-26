using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the steps that run one a frame.</summary>
/// <remarks>
/// <para>Purpose: Proves the order, the dropping and the empty list.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FrameStepsTests
{
    /// <summary>One run is one step, in the order added.</summary>
    [Fact]
    public void EachRunTakesTheOldestStep()
    {
        var ran = new List<int>();
        var steps = new FrameSteps();
        steps.Add(() => ran.Add(1), () => ran.Add(2));
        steps.Add(() => ran.Add(3));

        steps.RunNext();
        Assert.Equal([1], ran);
        Assert.True(steps.HasMore);
        steps.RunNext();
        steps.RunNext();

        Assert.Equal([1, 2, 3], ran);
        Assert.False(steps.HasMore);
    }

    /// <summary>Dropped steps never run.</summary>
    [Fact]
    public void DroppedStepsDoNotRun()
    {
        var ran = new List<int>();
        var steps = new FrameSteps();
        steps.Add(() => ran.Add(1), () => ran.Add(2));
        steps.RunNext();

        steps.Drop();
        steps.RunNext();

        Assert.Equal([1], ran);
        Assert.False(steps.HasMore);
    }

    /// <summary>With no step there is nothing to do.</summary>
    [Fact]
    public void AnEmptyListDoesNothing()
    {
        var steps = new FrameSteps();

        steps.RunNext();

        Assert.False(steps.HasMore);
    }
}
