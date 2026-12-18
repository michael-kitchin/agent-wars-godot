using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the order in which the writer gets the waiting steps and the waiting state.</summary>
/// <remarks>
/// <para>Purpose: Proves an older step never replaces a newer state in the file.</para>
/// <para>When to use: Run it after a change to the queue or to the writer's loop.</para>
/// <para>Expected outcome: Each test passes without a file or a thread.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoreQueueTests
{
    /// <summary>Makes a state on one turn.</summary>
    private static MatchState Turn(int turn) => StoredStates.TwoSeats() with { TurnNumber = turn };

    /// <summary>A state that came after a step is not given out before that step.</summary>
    /// <remarks>
    /// <para>Purpose: A step and then a state can arrive after the writer saw no step and before it asks for the state.</para>
    /// <para>When to use: Run it after a change to the queue.</para>
    /// <para>Expected outcome: No state while the step waits, and the state once the step is done.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateWaitsForAnOlderStep()
    {
        var queue = new StoreQueue();
        Assert.Null(queue.Head());
        queue.Append(new MatchStep(Turn(2), [], true));
        queue.Keep(Turn(3));

        Assert.Null(queue.TakeState());
        Assert.Equal(2, queue.Head()?.State.TurnNumber);
        queue.Done();

        Assert.Null(queue.Head());
        Assert.Equal(3, queue.TakeState()?.TurnNumber);
        Assert.Null(queue.TakeState());
    }

    /// <summary>A step drops the state that waited before it, also one that a failed write gives back.</summary>
    /// <remarks>
    /// <para>Purpose: The step's state is newer than both.</para>
    /// <para>When to use: Run it after a change to the queue.</para>
    /// <para>Expected outcome: Only the step is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStepReplacesAnOlderState()
    {
        var queue = new StoreQueue();
        queue.Keep(Turn(1));
        MatchState taken = queue.TakeState() ?? throw new InvalidOperationException("No state waited.");
        queue.Keep(Turn(2));
        queue.Append(new MatchStep(Turn(3), [], true));

        queue.Return(taken);
        queue.Done();

        Assert.Null(queue.TakeState());
    }
}
