using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Tests how a consultation ends.</summary>
/// <remarks>
/// <para>Purpose: Proves a commander's plan, a timeout, a failure and the caller's cancellation are each handled as the contract says.</para>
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
    /// <para>Purpose: Gives every consultation a seat and a turn, because the pool only logs them.</para>
    /// <para>When to use: As the input of each consultation.</para>
    /// <para>Expected outcome: The first seat's view of a fresh two-seat match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly MatchView View = MatchViewProjection.For(FogFixture.Map, FogFixture.Start([SeatKind.Human, SeatKind.Ai]), new SeatId(1));

    /// <summary>The plan a well-behaved test commander returns.</summary>
    /// <remarks>
    /// <para>Purpose: Is the answer the pool must pass on unchanged.</para>
    /// <para>When to use: In the test of a commander that answers.</para>
    /// <para>Expected outcome: A plan with one keep-building edit. The pool does not check whether it is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly CommanderPlan Plan = new([new AgentWars.Core.Edits.KeepBuildingEdit(View.Own.Units[0].Cell, true)], OrderSet.Empty);

    /// <summary>A commander's plan comes back unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: The commander's plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReturnsTheCommandersPlan()
    {
        var pool = new CommanderPool(new TestCommander(() => Task.FromResult(Plan)), TimeSpan.FromSeconds(5));

        CommanderPlan plan = await pool.ConsultAsync(View, FogFixture.Map, CancellationToken.None);

        Assert.Same(Plan, plan);
    }

    /// <summary>A commander that never finishes gives an empty plan at the deadline.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a stuck commander cannot stall a match even when it ignores its token.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NeverFinishingCommanderGivesNoPlan()
    {
        TaskCompletionSource<CommanderPlan> never = new();
        var pool = new CommanderPool(new TestCommander(() => never.Task), ShortDeadline);

        CommanderPlan plan = await pool.ConsultAsync(View, FogFixture.Map, CancellationToken.None);

        Assert.Same(CommanderPlan.Empty, plan);
    }

    /// <summary>A commander that throws gives an empty plan.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a failing commander cannot stop a match.</para>
    /// <para>When to use: Run it after a change to how a consultation ends.</para>
    /// <para>Expected outcome: An empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThrowingCommanderGivesNoPlan()
    {
        var pool = new CommanderPool(new TestCommander(() => throw new InvalidOperationException("fault")), TimeSpan.FromSeconds(5));

        CommanderPlan plan = await pool.ConsultAsync(View, FogFixture.Map, CancellationToken.None);

        Assert.Same(CommanderPlan.Empty, plan);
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
        TaskCompletionSource<CommanderPlan> never = new();
        var pool = new CommanderPool(new TestCommander(() => never.Task), TimeSpan.FromSeconds(30));
        using var cancellation = new CancellationTokenSource();

        Task<CommanderPlan> consultation = pool.ConsultAsync(View, FogFixture.Map, cancellation.Token);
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
    private sealed class TestCommander(Func<Task<CommanderPlan>> plan) : ICommander
    {
        /// <summary>Returns the task from the supplied function, ignoring the token on purpose.</summary>
        /// <remarks>
        /// <para>Purpose: Proves the pool does not depend on a commander honoring its token.</para>
        /// <para>When to use: Only the pool calls it.</para>
        /// <para>Expected outcome: The supplied function's task.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="view">The view, ignored.</param>
        /// <param name="map">The map, ignored.</param>
        /// <param name="cancellationToken">The token, ignored.</param>
        public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken) => plan();
    }
}
