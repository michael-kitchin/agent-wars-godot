using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Tests how a consultation ends.</summary>
/// <remarks>
/// <para>Purpose: Proves a commander's orders, a timeout, a failure and the caller's cancellation are each handled as the contract says.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderPoolTests
{
    /// <summary>A short deadline so the timeout test is quick.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the timeout test quick.</para>
    /// <para>When to use: In tests where the deadline must pass.</para>
    /// <para>Expected outcome: 50 ms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ShortDeadline = TimeSpan.FromMilliseconds(50);

    /// <summary>The view every consultation in these tests receives.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every consultation a seat and a turn that its envelope must repeat.</para>
    /// <para>When to use: As the input of each consultation.</para>
    /// <para>Expected outcome: Seat 2 on turn 4, with no units, because the pool does not look at them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatView View = new(new SeatId(2), 4, 12, [], [], null);

    /// <summary>The orders a well-behaved test commander returns.</summary>
    /// <remarks>
    /// <para>Purpose: Is the answer the pool must pass on unchanged.</para>
    /// <para>When to use: In the test of a commander that answers.</para>
    /// <para>Expected outcome: One order. The pool does not check whether it is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<MoveOrder> Orders = [new MoveOrder("seat2-unit1", 7)];

    /// <summary>A commander's orders come back in an envelope for the view's seat and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An envelope with the commander's orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReturnsTheCommandersOrders()
    {
        var pool = new CommanderPool(new TestCommander(() => Task.FromResult(Orders)), TimeSpan.FromSeconds(5));

        OrderEnvelope envelope = await pool.ConsultAsync(View, CancellationToken.None);

        Assert.Equal((new SeatId(2), 4), (envelope.Seat, envelope.TurnNumber));
        Assert.Equal(Orders, envelope.Orders);
    }

    /// <summary>A commander that never finishes gives an empty envelope at the deadline.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a stuck commander cannot stall a match even when it ignores its token.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An empty envelope.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NeverFinishingCommanderGivesNoOrders()
    {
        TaskCompletionSource<ImmutableArray<MoveOrder>> never = new();
        var pool = new CommanderPool(new TestCommander(() => never.Task), ShortDeadline);

        OrderEnvelope envelope = await pool.ConsultAsync(View, CancellationToken.None);

        Assert.Empty(envelope.Orders);
    }

    /// <summary>A commander that throws gives an empty envelope.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a failing commander cannot stop a match.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An empty envelope for the right seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThrowingCommanderGivesNoOrders()
    {
        var pool = new CommanderPool(new TestCommander(() => throw new InvalidOperationException("fault")), TimeSpan.FromSeconds(5));

        OrderEnvelope envelope = await pool.ConsultAsync(View, CancellationToken.None);

        Assert.Empty(envelope.Orders);
        Assert.Equal(new SeatId(2), envelope.Seat);
    }

    /// <summary>The caller's own cancellation is thrown and not hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a shutdown reaches the consultation.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An OperationCanceledException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CallerCancellationIsThrown()
    {
        TaskCompletionSource<ImmutableArray<MoveOrder>> never = new();
        var pool = new CommanderPool(new TestCommander(() => never.Task), TimeSpan.FromSeconds(30));
        using var cancellation = new CancellationTokenSource();

        Task<OrderEnvelope> consultation = pool.ConsultAsync(View, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consultation);
    }

    /// <summary>A commander whose answer a test supplies.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test make a commander answer, fail or hang.</para>
    /// <para>When to use: Built by the tests above.</para>
    /// <para>Expected outcome: Calls the given function for each consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">Produces the answer.</param>
    private sealed class TestCommander(Func<Task<ImmutableArray<MoveOrder>>> plan) : ICommander
    {
        /// <summary>Returns the task from the supplied function, ignoring the token on purpose.</summary>
        /// <remarks>
        /// <para>Purpose: Proves the pool does not depend on a commander honoring its token.</para>
        /// <para>When to use: Only the pool calls it.</para>
        /// <para>Expected outcome: The supplied function's task.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="view">The view, ignored.</param>
        /// <param name="cancellationToken">The token, ignored.</param>
        public Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken) => plan();
    }
}
