using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Plays a battle twice, with only seat 3's hidden things changed, and compares what seats 1 and 2 receive.</summary>
/// <remarks>
/// <para>Purpose: The battle messages and the orders of a party before the beat resolves are the fields where a leak would be new and unlisted. Seats 1 and 2 must receive the same text whatever seat 3 holds, and whatever seat 3 orders in a battle that it fights.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: No difference for seats 1 and 2 up to the point where the beat is about to resolve, and a difference for seat 3, which proves that its changes took effect.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class HiddenStateBattleDifferenceTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>The two battles that are played.</summary>
    /// <remarks>
    /// <para>Purpose: Names the case of a battle between seats 1 and 2, and the case where seat 3 is a party against seat 1.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Two values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public enum Scene
    {
        /// <summary>Seats 1 and 2 fight, and seat 3 stays outside.</summary>
        OutsideBattle,

        /// <summary>Seats 1 and 3 fight, and seat 3 gives other orders for the same beat in the second run.</summary>
        PartyOrders,
    }

    public static TheoryData<Scene, bool> Runs => new() { { Scene.OutsideBattle, false }, { Scene.OutsideBattle, true }, { Scene.PartyOrders, false }, { Scene.PartyOrders, true } };

    private async Task<HiddenStateRecord[]> PlayAsync(Scene scene, bool changed, bool overSockets, List<string>? marks = null)
    {
        MatchState Prepare(MatchState opening)
        {
            MatchState state = opening with { Settings = opening.Settings with { FogOfWar = true } };
            state = BattleScenes.Contested(maps.Map, state, Every, 1, scene == Scene.OutsideBattle ? 2 : 3);
            if (!changed)
            {
                return state;
            }

            // A draft is delivered to its receiver when the turn starts to resolve, which is before the battle, so it is a message and not a hidden thing here. The first comparison covers it.
            MatchState hidden = HiddenStateDifferenceTests.ChangeSeatThree(state, true);
            marks?.AddRange(HiddenStateDifferenceTests.MarksOfSeatThree(hidden));
            return hidden with { Diplomacy = hidden.Diplomacy with { Drafts = [] } };
        }

        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, prepare: Prepare, topology: overSockets ? new SocketTopology() : null);
        TestClient three = await harness.ConnectSeatedClientAsync(3);
        await three.WaitForViewAsync(update => update.View.TurnNumber == 1);
        TestClient one = await harness.ConnectSeatedClientAsync(1);
        await one.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Count(status => status.Phase != SeatPhase.Vacant) == 2);
        TestClient two = await harness.ConnectSeatedClientAsync(2);
        await two.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.All(status => status.Phase != SeatPhase.Vacant));
        await one.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.All(status => status.Phase != SeatPhase.Vacant));
        await using (three)
        await using (one)
        await using (two)
        {
            await three.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await one.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
            await two.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await one.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
            await one.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            BattleOfferUpdate offer = await one.WaitForAsync<BattleOfferUpdate>(_ => true);
            await one.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
            BattleView opened = (await one.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!;
            TestClient party = scene == Scene.OutsideBattle ? two : three;
            await party.WaitForAsync<BattleUpdate>(update => update.View is not null);
            if (scene == Scene.PartyOrders && changed)
            {
                BattleUnitView own = opened.Units.First(unit => unit.Owner.Seat == new SeatId(3));
                BattleCellView target = opened.Cells.First(cell => cell.Terrain != TerrainKind.Water && HexGrid.Disk(own.Cell, 1).Contains(cell.Cell) && cell.Cell != own.Cell);
                await three.SendAsync(new BeatReadyRequest(opened.Beat, BeatOrders.None with { Moves = [new BeatMove(SubUnitId.TryParse(own.Id)!.Value, target.Cell)] }));
            }
            else if (scene == Scene.PartyOrders)
            {
                await three.SendAsync(new BeatReadyRequest(opened.Beat, BeatOrders.None));
            }

            // One seat acts at a time. A refused stale request is the answer that comes after everything that the host sent to that client before it, so each client is read up to there.
            foreach (TestClient client in new[] { three, one, two })
            {
                await client.SendAsync(new BeatUnreadyRequest(99));
                await client.WaitForAsync<RequestRejected>(_ => true);
            }

            return [HiddenStateRecord.Of(one.Received), HiddenStateRecord.Of(two.Received), HiddenStateRecord.Of(three.Received)];
        }
    }

    /// <summary>Seats 1 and 2 receive the same text in both runs, up to the point where the beat is about to resolve.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Runs with the host tests, in process and over sockets.</para>
    /// <para>Expected outcome: No difference for seats 1 and 2, and one for seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The battle that is played.</param>
    /// <param name="overSockets">Whether the clients connect over sockets.</param>
    [Theory]
    [MemberData(nameof(Runs))]
    public async Task ABattleIsTheSameWhateverSeatThreeHides(Scene scene, bool overSockets)
    {
        List<string> marks = [];
        HiddenStateRecord[] plain = await PlayAsync(scene, false, overSockets);
        HiddenStateRecord[] other = await PlayAsync(scene, true, overSockets, marks);

        Assert.True(plain[0].DifferenceFrom(other[0]) is null, plain[0].DifferenceFrom(other[0]));
        Assert.True(plain[1].DifferenceFrom(other[1]) is null, plain[1].DifferenceFrom(other[1]));
        Assert.NotNull(plain[2].DifferenceFrom(other[2]));
        Assert.Empty(HiddenStateDifferenceTests.UnpairedLeaks(plain, other, marks));
    }
}
