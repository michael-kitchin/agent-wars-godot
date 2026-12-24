using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests how the host starts the consultations of a turn.</summary>
/// <remarks>
/// <para>Purpose: Proves that a seat whose consultation cannot be opened does not stop the match or the other seats.</para>
/// <para>When to use: Runs with the host tests. A fake service answers, so no test reaches a model.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class AiConsultationsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts two consultations, of which one cannot be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Opening runs on the session's loop, where an exception would end the match.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both seats settle. The faulty one has no orders, so it plays its standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWhoseConsultationCannotBeOpenedSettlesWithNoOrders()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text("""{"strategy":"","propaganda":"","orders":[]}""")));
        var model = new SeatModel(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);
        SeatList seats = SessionTestHarness.SeatsFor("HAA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        Dictionary<SeatId, ModelSeat> led = new()
        {
            // Missing settings stand in for any fault while a consultation is opened.
            [new SeatId(2)] = new ModelSeat(new ModelCommander(calls, model, null!), ConsultMode.EveryTurn),
            [new SeatId(3)] = new ModelSeat(new ModelCommander(calls, model, new ConsultSettings { Messages = false }), ConsultMode.EveryTurn),
        };
        ConcurrentQueue<SessionEvent> posted = new();
        var consultations = new AiConsultations(
            new CommanderPool(new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromSeconds(20)),
            match,
            posting =>
            {
                posted.Enqueue(posting);
                return Task.CompletedTask;
            },
            new AgentWars.Host.Commanders.CommanderRoster(led, null, null, AgentWars.Core.Consultations.ConsultMode.Events, true),
            TimeProvider.System);

        consultations.Start(seats, TestContext.Current.CancellationToken);
        await consultations.WhenAllAsync();

        ConsultationSettled[] settled = [.. posted.OfType<ConsultationSettled>().OrderBy(row => row.Seat.Number)];
        Assert.Equal([2, 3], settled.Select(row => row.Seat.Number));
        Assert.Null(settled[0].Model!.Orders);
        Assert.Equal(new SeatId(2), settled[0].Model!.Planning.Seat);
        Assert.NotNull(settled[1].Model!.Orders);
    }

    /// <summary>Starts a consultation that is decided but fails when its workspace is made.</summary>
    /// <remarks>
    /// <para>Purpose: The evaluation and the opening are two steps, and a fault in the second must cost only that seat its orders, as one in the first does.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both seats settle. The seat whose workspace failed has no orders and its own planning, and the other seat is consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWhoseWorkspaceCannotBeMadeSettlesWithNoOrdersAndTheOtherIsConsulted()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text("""{"strategy":"","propaganda":"","orders":[]}""")));
        var model = new SeatModel(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);
        SeatList seats = SessionTestHarness.SeatsFor("HAA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        Dictionary<SeatId, ModelSeat> led = new()
        {
            // An array that was never made passes the evaluation, which does not read it, and fails when the tools are listed for the workspace.
            [new SeatId(2)] = new ModelSeat(new ModelCommander(calls, model, new ConsultSettings { EnabledGroups = default(ImmutableArray<string>), Messages = false }), ConsultMode.EveryTurn),
            [new SeatId(3)] = new ModelSeat(new ModelCommander(calls, model, new ConsultSettings { Messages = false }), ConsultMode.EveryTurn),
        };
        ConcurrentQueue<SessionEvent> posted = new();
        var consultations = new AiConsultations(
            new CommanderPool(new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromSeconds(20)),
            match,
            posting =>
            {
                posted.Enqueue(posting);
                return Task.CompletedTask;
            },
            new AgentWars.Host.Commanders.CommanderRoster(led, null, null, AgentWars.Core.Consultations.ConsultMode.Events, true),
            TimeProvider.System);

        consultations.Start(seats, TestContext.Current.CancellationToken);
        await consultations.WhenAllAsync();

        ConsultationSettled[] settled = [.. posted.OfType<ConsultationSettled>().OrderBy(row => row.Seat.Number)];
        Assert.Equal([2, 3], settled.Select(row => row.Seat.Number));
        Assert.Null(settled[0].Model!.Orders);
        Assert.Equal(new SeatId(2), settled[0].Model!.Planning.Seat);
        Assert.NotNull(settled[1].Model!.Orders);
    }

    /// <summary>Lets the built-in commander answer after a model took its seat.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in commander's answer has no attempt, and it must not be committed for a seat that a model now leads.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The answer is taken while no model leads the seat, and dropped once one does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheBuiltInAnswerIsDroppedOnceAModelLeadsTheSeat()
    {
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        ConcurrentQueue<SessionEvent> posted = new();
        var roster = new AgentWars.Host.Commanders.CommanderRoster(null, null, new FakeModelCalls((_, _, _) => Task.FromException<ChatResult>(new InvalidOperationException("No call is expected."))), ConsultMode.Events, false);
        var consultations = new AiConsultations(
            new CommanderPool(new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromSeconds(20)),
            match,
            posting =>
            {
                posted.Enqueue(posting);
                return Task.CompletedTask;
            },
            roster,
            TimeProvider.System);
        consultations.Start(seats, TestContext.Current.CancellationToken);
        await consultations.WhenAllAsync();
        ConsultationSettled answer = Assert.Single(posted.OfType<ConsultationSettled>());

        var seat = new SeatId(2);
        roster.Want(seat, new AgentWars.Host.Commanders.CommanderSetup(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput));
        roster.Apply(seat);

        Assert.Null(consultations.Take(answer));
        roster.Want(seat, new AgentWars.Host.Commanders.CommanderSetup(null, null, null, ProviderSort.Throughput));
        roster.Apply(seat);
        Assert.Same(answer, consultations.Take(answer));
    }
}
