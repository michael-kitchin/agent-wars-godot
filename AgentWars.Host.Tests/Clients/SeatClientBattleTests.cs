using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests that a seat client delivers the battle updates and answers them.</summary>
/// <remarks>
/// <para>Purpose: The screen watches an all-AI battle through the client alone, so the offer, the beats and the end must reach it, and its answers must reach the host.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class SeatClientBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Balanced = new(AiOnlyBattles.Balanced, 30, HumanBattles.Off);

    private SessionTestHarness Harness(string seats) =>
        new(maps.Map, seats, turnLimit: 3, waitsForObserver: true, prepare: opening => BattleScenes.Contested(maps.Map, opening, Balanced, 1, 2));

    private static async Task<SeatClient> ConnectAsync(SessionTestHarness harness)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await harness.Session.AttachAsync(connection.HostEnd, harness.Token, true);
        return new SeatClient(connection.ClientEnd);
    }

    /// <summary>Waits for an update that a condition accepts, and keeps everything it read.</summary>
    private static async Task<TUpdate> WaitForAsync<TUpdate>(SessionTestHarness harness, SeatClient client, List<ClientUpdate> read, Func<TUpdate, bool> condition)
        where TUpdate : ClientUpdate
    {
        TUpdate? found = null;
        await harness.WaitUntilAsync(() =>
        {
            while (found is null && client.TryRead(out ClientUpdate? update))
            {
                read.Add(update!);
                if (update is TUpdate typed && condition(typed))
                {
                    found = typed;
                }
            }

            return found is not null;
        });
        return found!;
    }

    /// <summary>An observer takes the offer, readies a beat, gets the next one with a playback, exits and gets the end.</summary>
    [Fact]
    public async Task AnObserverWatchesABattleThroughTheClient()
    {
        await using SessionTestHarness harness = Harness("AA");
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];
        await client.ObserveAsync(null);
        await client.ReadyAsync(1, OrderSet.Empty);
        BattleOffered offer = await WaitForAsync<BattleOffered>(harness, client, read, _ => true);
        await client.ChooseBattleAsync(offer.TurnNumber, offer.Offered[0].Hex);
        await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Beat == 1);
        await client.ReadyBeatAsync(1);
        BattleArrived second = await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Beat == 2 || update.Notice?.Ended == true);
        if (second.Notice?.Ended != true)
        {
            Assert.NotNull(second.Playback);
            await client.ExitBattleAsync();
            await WaitForAsync<BattleArrived>(harness, client, read, update => update.Notice?.Ended == true);
        }

        Assert.Null(read.OfType<BattleArrived>().Last().View);
    }

    /// <summary>An observer who cannot see the hex gets a notice, and a view of the same beat after it changes to every side.</summary>
    [Fact]
    public async Task AnObserverWithoutSightGetsAViewAfterChangingToEverySide()
    {
        await using SessionTestHarness harness = Harness("AAA");
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];
        await client.ObserveAsync(new SeatId(3));
        await client.ReadyAsync(1, OrderSet.Empty);
        BattleOffered offer = await WaitForAsync<BattleOffered>(harness, client, read, _ => true);
        await client.ChooseBattleAsync(offer.TurnNumber, offer.Offered[0].Hex);
        BattleArrived notice = await WaitForAsync<BattleArrived>(harness, client, read, update => update.Notice is not null);
        Assert.Null(notice.View);

        await client.ObserveAsync(null);
        BattleArrived view = await WaitForAsync<BattleArrived>(harness, client, read, update => update.View is not null);

        Assert.Equal(1, view.View!.Beat);
    }
}
