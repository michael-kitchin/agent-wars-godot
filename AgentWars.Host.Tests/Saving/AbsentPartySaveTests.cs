using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Checks the file when an absent player is taken out of the battle that opened the turn while the AI sides plan.</summary>
/// <remarks>
/// <para>Purpose: While an asked side has not answered, the file holds the state from before the plans. A battle that ends because its absent party was given up must end in that state too, as it does when a player presses Exit Battle.</para>
/// <para>When to use: Run with the Host tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class AbsentPartySaveTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A battle whose dropped party the host gives standing orders ends in the stored state too.</summary>
    /// <remarks>
    /// <para>Purpose: Before the fix the file kept the battle open, so a load would have opened a battle that the match had ended.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The live match and the last stored state both have no battle, and the stored state still names no plan, because the AI sides have not answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task GivingUpAnAbsentPartyEndsTheStoredBattle()
    {
        var calls = new OpeningCalls();
        calls.Hold(2);
        calls.Hold(3);
        ModelSessionSetup scene = OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 3 }, HostSeat = 4 });
        ModelSessionSetup setup = scene with
        {
            Prepare = opening =>
            {
                MatchState fighting = scene.Prepare!(opening);
                return fighting with { Settings = fighting.Settings with { Humans = fighting.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } };
            },
        };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAAH", calls, setup);
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient host = await harness.ConnectSeatedClientAsync(4);
        await fighter.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.UntilAsync(harness, calls, "both sides to be asked", () => calls.AskedForTurn(2, 1) == 1 && calls.AskedForTurn(3, 1) == 1);
        BattleId left = harness.Match.State.Battle!.Id;

        await fighter.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);
        await host.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));
        await OpeningScene.UntilAsync(harness, calls, "the battle to end in the file", () => harness.Match.State.Battle is null && harness.Store.States.Count > 0 && harness.Store.States[^1].Battle?.Id != left);

        MatchState stored = harness.Store.States[^1];
        Assert.Null(stored.Battle);
        Assert.NotNull(stored.TurnPlans);
        Assert.Empty(stored.TurnPlans.Seats);
    }
}
