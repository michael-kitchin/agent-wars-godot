using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests that a seat can switch the list of battles off.</summary>
/// <remarks>
/// <para>Purpose: Unticking "Offer tactical battles" must change nothing but the list: Ready then resolves every melee as Ignore does, and a battle can still be started from a marker.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatClientOfferTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumanVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private SessionTestHarness Harness() =>
        new(maps.Map, "HA", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, HumanVersusAi, 1, 2));

    /// <summary>Connects a client that holds seat 1.</summary>
    /// <param name="harness">The harness.</param>
    private static async Task<SeatClient> ConnectAsync(SessionTestHarness harness)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await harness.Session.AttachAsync(connection.HostEnd, harness.Token, true);
        var client = new SeatClient(connection.ClientEnd);
        await client.ClaimAsync(new SeatId(1));
        return client;
    }

    /// <summary>Plays two turns with empty orders, answering each offer with Ignore, and writes down what came.</summary>
    /// <param name="offersOn">Whether the seat keeps its offers on.</param>
    /// <param name="offers">Receives every offer.</param>
    private async Task<List<string>> PlayAsync(bool offersOn, List<BattleOffered> offers)
    {
        await using SessionTestHarness harness = Harness();
        await using SeatClient client = await ConnectAsync(harness);
        if (!offersOn)
        {
            await client.OfferBattlesAsync(false);
        }

        List<string> turns = [];
        int turn = 1;
        bool ready = false;
        await harness.WaitUntilAsync(() =>
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                switch (update)
                {
                    case ViewArrived arrived when arrived.View.TurnNumber == turn && !ready:
                        client.ReadyAsync(turn, OrderSet.Empty).GetAwaiter().GetResult();
                        ready = true;
                        break;
                    case BattleOffered offer:
                        offers.Add(offer);
                        client.ChooseBattleAsync(offer.TurnNumber, null).GetAwaiter().GetResult();
                        break;
                    case ViewArrived arrived when arrived.View.TurnNumber == turn + 1:
                        turns.Add(Encoding.UTF8.GetString(MessageCodec.Encode(arrived.View)) + Encoding.UTF8.GetString(MessageCodec.Encode(arrived.Playback!)));
                        turn++;
                        ready = false;
                        if (turn == 3)
                        {
                            return true;
                        }

                        client.ReadyAsync(turn, OrderSet.Empty).GetAwaiter().GetResult();
                        ready = true;
                        break;
                    default:
                        break;
                }
            }

            return false;
        });
        return turns;
    }

    /// <summary>With the seat's offers off no offer comes, and every turn equals the one that Ignore gave.</summary>
    [Fact]
    public async Task OffersOffGiveTheTurnsThatIgnoreGives()
    {
        List<BattleOffered> offered = [];
        List<BattleOffered> none = [];

        List<string> ignored = await PlayAsync(true, offered);
        List<string> unticked = await PlayAsync(false, none);

        Assert.NotEmpty(offered);
        Assert.Empty(none);
        Assert.Equal(ignored, unticked);
    }

    /// <summary>A battle can still be started while the seat's offers are off.</summary>
    [Fact]
    public async Task ABattleStartsWhileOffersAreOff()
    {
        await using SessionTestHarness harness = Harness();
        await using SeatClient client = await ConnectAsync(harness);
        await client.OfferBattlesAsync(false);
        BattleArrived? arrived = null;

        await client.StartBattleAsync(BattleScenes.Hex(maps.Map));
        await harness.WaitUntilAsync(() =>
        {
            while (arrived is null && client.TryRead(out ClientUpdate? update))
            {
                arrived = update as BattleArrived is { View.Beat: 1 } found ? found : null;
            }

            return arrived is not null;
        });

        Assert.NotNull(arrived);
    }
}
