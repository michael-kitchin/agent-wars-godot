using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>What the match file holds of a seat that the stand-in plays, and what a load makes of it.</summary>
/// <remarks>
/// <para>Purpose: Proves that the host stores the stand-in's seat with its mark and its doctrine, and that a load turns the seat back into an open human seat with no commander, so that the player who left can claim it.</para>
/// <para>When to use: Run it after a change to the stand-in, the match file or the load.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class StandInSaveTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>A match file with the stand-in's seat opens as a human seat that nobody leads, and its doctrine and mark are gone.</summary>
    [Fact]
    public async Task ASavedStandInSeatOpensAsAnOpenHumanSeat()
    {
        var calls = new StandInModelCalls();
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        var setup = new StandInSetup(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Cautious);
        harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup
        {
            HostSeat = 1,
            TurnLimit = 4,
            LedSeats = new HashSet<int>(),
            StandIn = setup,
            WaitsForObserver = false,
            Prepare = state => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } },
        });
        using var folder = new TemporaryFolder();
        await using (harness)
        {
            TestClient host = await harness.ConnectSeatedClientAsync(1);
            TestClient other = await harness.ConnectSeatedClientAsync(2);
            await host.WaitForViewAsync(update => update.Seats.Length == 2);
            await other.DisposeAsync();
            await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
            await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
            await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Seats[1].IsStandIn));
            MatchState stored = harness.Store.States.Last(state => state.Seats[1].IsStandIn);
            MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
            database.Store(stored);
            await database.DisposeAsync();
            Assert.Equal(new SeatDoctrine(DoctrineChoice.Cautious, Doctrine.Cautious), stored.Seats[1].Doctrine);
        }

        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        MatchSeat seat = opened.State.Seats[1];
        await opened.Database.DisposeAsync();

        Assert.Equal(SeatKind.Human, seat.Kind);
        Assert.False(seat.IsStandIn);
        Assert.Null(seat.Commander);
        Assert.Null(seat.Doctrine);
    }
}
