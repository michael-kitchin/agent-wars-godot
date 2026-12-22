using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>What the stand-in commander is told, read from the requests that the host sends to its model.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stand-in never reads a Public line or a direct message to or from a person, whoever wrote it and whenever, and that it still reads what it was sent to do its work.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class StandInPromptTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>The texts that three people stage in the first turn.</summary>
    private static readonly string[] Staged = ["PUBLIC-LINE-FROM-ONE", "DIRECT-ONE-TO-TWO", "DIRECT-THREE-TO-TWO", "DIRECT-TWO-TO-ONE"];

    /// <summary>The stand-in's own broadcast, which every seat may read, so that it may end up in its own prompt.</summary>
    private static StandInSetup Setup() => new(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Balanced);

    /// <summary>Stages one message and waits until the host holds the draft.</summary>
    private static async Task StageAsync(ModelSessionHarness harness, TestClient client, SeatId? to, string text)
    {
        await client.SendAsync(new StageMessageRequest(1, to, text));
        await harness.WaitUntilAsync(() => harness.Match.State.Diplomacy.Drafts.Any(draft => draft.Text == text));
    }

    /// <summary>A stand-in's prompts hold none of the Public lines and direct messages that people wrote before and after it took the seat.</summary>
    [Fact]
    public async Task TheStandInReadsNoPublicLineAndNoDirectMessageOfAPerson()
    {
        var calls = new StandInModelCalls();
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, "HHH", calls, new ModelSessionSetup
        {
            HostSeat = 1,
            TurnLimit = 4,
            Messages = true,
            LedSeats = new HashSet<int>(),
            StandIn = Setup(),
            WaitsForObserver = false,
            Prepare = state => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } },
        });
        await using (harness)
        {
            TestClient host = await harness.ConnectSeatedClientAsync(1);
            TestClient second = await harness.ConnectSeatedClientAsync(2);
            TestClient third = await harness.ConnectSeatedClientAsync(3);
            await host.WaitForViewAsync(update => update.Seats.Length == 3 && update.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
            await StageAsync(harness, host, null, Staged[0]);
            await StageAsync(harness, host, new SeatId(2), Staged[1]);
            await StageAsync(harness, third, new SeatId(2), Staged[2]);
            await StageAsync(harness, second, new SeatId(1), Staged[3]);
            await second.DisposeAsync();
            await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
            await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
            await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await host.WaitForViewAsync(update => update.View.TurnNumber == 2);
            await harness.WaitUntilAsync(() => calls.Of(StandInModel).Any(call => call.Seat == 2));
            await host.SendAsync(new StageMessageRequest(2, new SeatId(2), "DIRECT-ONE-TO-STAND-IN"));
            await host.SendAsync(new ReadyRequest(2, OrderSet.Empty));
            await third.SendAsync(new ReadyRequest(2, OrderSet.Empty));
            await host.WaitForViewAsync(update => update.View.TurnNumber == 3);
            await harness.WaitUntilAsync(() => calls.Of(StandInModel).Count(call => call.Seat == 2) >= 2);

            StandInModelCalls.Call[] asked = calls.Of(StandInModel);
            Assert.Contains(harness.Match.State.Diplomacy.Messages, message => message.Text == Staged[0]);
            Assert.All(asked, call => Assert.All(Staged.Append("DIRECT-ONE-TO-STAND-IN"), text => Assert.DoesNotContain(text, call.Prompt, StringComparison.Ordinal)));
        }
    }
}
