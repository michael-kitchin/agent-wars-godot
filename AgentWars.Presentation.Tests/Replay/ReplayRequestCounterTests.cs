using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the numbering of a client's replay requests.</summary>
/// <remarks>
/// <para>Purpose: Proves that only the newest request's answer is taken, once.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayRequestCounterTests
{
    /// <summary>The numbers rise from one.</summary>
    [Fact]
    public void NumbersRise()
    {
        var counter = new ReplayRequestCounter();
        Assert.Equal(1, counter.Next());
        Assert.Equal(2, counter.Next());
    }

    /// <summary>An answer to the newest request is taken once.</summary>
    [Fact]
    public void TheNewestAnswerIsTakenOnce()
    {
        var counter = new ReplayRequestCounter();
        int request = counter.Next();
        Assert.True(counter.Waiting);
        Assert.True(counter.IsAwaited(request));
        Assert.False(counter.Waiting);
        Assert.False(counter.IsAwaited(request));
    }

    /// <summary>An answer to an older request is stale.</summary>
    [Fact]
    public void AnOlderAnswerIsStale()
    {
        var counter = new ReplayRequestCounter();
        int first = counter.Next();
        int second = counter.Next();
        Assert.False(counter.IsAwaited(first));
        Assert.True(counter.IsAwaited(second));
    }

    /// <summary>A request that is given up takes no answer.</summary>
    [Fact]
    public void ADroppedRequestTakesNoAnswer()
    {
        var counter = new ReplayRequestCounter();
        int request = counter.Next();
        counter.Drop();
        Assert.False(counter.Waiting);
        Assert.False(counter.IsAwaited(request));
    }
}
