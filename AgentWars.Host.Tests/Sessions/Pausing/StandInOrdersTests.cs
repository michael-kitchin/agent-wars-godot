using AgentWars.Core.Geometry;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>The orders that the stand-in commander gives for a seat.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stand-in's orders are checked and applied as an AI commander's, and that what its player committed before it took the seat is applied as a person's.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class StandInOrdersTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>Makes the setup of the stand-in.</summary>
    private static StandInSetup Setup() => new(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Balanced);

    /// <summary>Starts a match of two humans in which seat 2 has a ship and a passenger in a harbor, with the host asked about a dropped player.</summary>
    private ModelSessionHarness Start(StandInModelCalls calls)
    {
        (HexCell harbor, _) = CargoScenes.Harbor(maps.Map);
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup
        {
            HostSeat = 1,
            TurnLimit = 4,
            LedSeats = new HashSet<int>(),
            StandIn = Setup(),
            WaitsForObserver = false,
            Prepare = opening =>
            {
                MatchState loaded = CargoScenes.WithLoadedShip(opening, 1, harbor, aboard: false);
                return loaded with { Settings = loaded.Settings with { Humans = loaded.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } };
            },
        });
        return harness;
    }

    /// <summary>A boarding order of the stand-in is applied when the next turn opens, as an AI commander's is.</summary>
    [Fact]
    public async Task TheStandInBoardsAShipWithAnOrderRow()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        UnitId ship = CargoScenes.ShipOf(harness.Match.State, 1);
        UnitId passenger = CargoScenes.PassengerOf(harness.Match.State, 1);
        calls.Rows[2] = $$"""{"action":"embark","unitId":"{{passenger}}","navalUnitId":"{{ship}}"}""";
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2 && update.Seats.First(seat => seat.Seat.Number == 2).Phase == SeatPhase.Ready);
        Assert.Null(harness.Match.State.Units.First(unit => unit.Id == passenger).Carrier);

        await host.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 3);

        Assert.Equal(ship, harness.Match.State.Units.First(unit => unit.Id == passenger).Carrier);
        Assert.True(harness.Match.State.Seats[1].IsStandIn);
    }

    /// <summary>A boarding that the dropped player committed is applied as the person's, and the stand-in takes the seat after it.</summary>
    [Fact]
    public async Task ABoardingThatThePlayerCommittedBeforeDroppingIsAppliedBeforeTheHandOver()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        UnitId ship = CargoScenes.ShipOf(harness.Match.State, 1);
        UnitId passenger = CargoScenes.PassengerOf(harness.Match.State, 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Boardings = [new BoardingOrder(passenger, ship)] }));
        await other.WaitForViewAsync(update => update.Seats.First(seat => seat.Seat.Number == 2).Phase == SeatPhase.Ready);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2 && update.Seats.First(seat => seat.Seat.Number == 2).IsStandIn);

        Assert.Equal(ship, harness.Match.State.Units.First(unit => unit.Id == passenger).Carrier);
    }
}
