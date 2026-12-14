using System.Collections.Concurrent;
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
            [new SeatId(3)] = new ModelSeat(new ModelCommander(calls, model, new ConsultSettings(Messages: false)), ConsultMode.EveryTurn),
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
            led,
            TimeProvider.System);

        consultations.Start(seats, TestContext.Current.CancellationToken);
        await consultations.WhenAllAsync();

        ConsultationSettled[] settled = [.. posted.OfType<ConsultationSettled>().OrderBy(row => row.Seat.Number)];
        Assert.Equal([2, 3], settled.Select(row => row.Seat.Number));
        Assert.Null(settled[0].Model!.Orders);
        Assert.Equal(new SeatId(2), settled[0].Model!.Planning.Seat);
        Assert.NotNull(settled[1].Model!.Orders);
    }
}
