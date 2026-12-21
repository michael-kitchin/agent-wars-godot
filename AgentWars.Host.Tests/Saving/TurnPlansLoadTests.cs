using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests what a load does with the AI sides' plans of a turn that opens with a battle.</summary>
/// <remarks>
/// <para>Purpose: A load in such a battle must apply each side's builds and hires once, find every moment of the opening, take the plans out of its state, and never ask a listed seat again.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every test passes, and none waits for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class TurnPlansLoadTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes the reply of a seat that builds and hires in its plan.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the plan something that applying twice would change: a build queue and a mercenary hire.</para>
    /// <para>When to use: As the reply of the fake model, for the turn's orders.</para>
    /// <para>Expected outcome: A reply with a queue row and a raise row on hexes of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="calls">The call log, which holds the opening state.</param>
    /// <param name="seat">The seat's number.</param>
    private string Producing(OpeningCalls calls, int seat)
    {
        MatchState state = calls.State!;
        var id = new SeatId(seat);
        var workspace = new ConsultWorkspace(maps.Map, state, id);
        HexCell[] owned = [.. state.Control.Where(pair => pair.Value == Owner.Of(id)).Select(pair => pair.Key)];
        HexCell build = owned.First(cell => BuildRules.AvailableItems(maps.Map, state, cell).Contains(QueueItem.Infantry));
        string rows = $"{{\"action\":\"set_build_queue\",\"hex\":\"{workspace.View.Codes.Code(build)}\",\"unitType\":\"infantry\",\"count\":2}}";
        foreach (HexCell cell in owned)
        {
            if (HireRules.Evaluate(maps.Map, state, id, cell, AgentWars.Core.Fog.SeatPerspective.For(maps.Map, state, id)) is { RaiseBlocked: null } hire && hire.RaiseOptions.Any(option => option.Type == UnitType.Infantry))
            {
                rows += $",{{\"action\":\"raise_mercenaries\",\"hex\":\"{workspace.View.Codes.Code(cell)}\",\"unitType\":\"infantry\",\"count\":1}}";
                break;
            }
        }

        return $"{{\"strategy\":\"Build up.\",\"propaganda\":\"\",\"orders\":[],\"productionOrders\":[{rows}]}}";
    }

    /// <summary>Reads what applying a plan twice would change.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the builds, the hires and the credits of two states.</para>
    /// <para>When to use: In an assertion.</para>
    /// <para>Expected outcome: One text for the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static string Fingerprint(MatchState state) =>
        string.Join('|', state.Seats.Select(seat => $"{seat.Id.Number}:{seat.Credits}:{string.Join(',', seat.HireOrders.Select(order => $"{order.Cell}{order.Kind}{order.Type}{order.Count}{order.ReservedCredits}"))}"))
        + "#" + string.Join(';', state.Production.Select(pair => $"{pair.Key}:{pair.Value.StoredPoints}:{string.Join(',', pair.Value.Queue.Select(entry => entry.ToString()))}"));

    /// <summary>Plays a match to the second beat of its opening battle, and then to the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the file state of a battle at its second beat with both plans in it, and the state that an uninterrupted match reaches at the next turn.</para>
    /// <para>When to use: By the tests that load.</para>
    /// <para>Expected outcome: The state at beat 2 with both plans listed and the first state of turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task<(MatchState AtBeatTwo, MatchState NextTurn)> RecordAsync()
    {
        var calls = new OpeningCalls();
        calls.Reply = (seat, kind) => kind == "turn-orders" ? Producing(calls, seat) : null;
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, OpeningScene.Setup(maps, calls, credits: 1000));
        await OpeningScene.UntilAsync(harness, calls, "the second beat", () => harness.Store.States.Any(state => state.Battle?.Beat == 2 && state.TurnPlans is { Seats.Length: 2 }));
        await OpeningScene.UntilAsync(harness, calls, "the next turn", () => harness.Store.States.Any(state => state.TurnNumber == 2));
        return (harness.Store.States.First(state => state.Battle?.Beat == 2 && state.TurnPlans is { Seats.Length: 2 }), harness.Store.States.First(state => state.TurnNumber == 2));
    }

    /// <summary>A load at the second beat applies each side's builds and hires once and asks nobody.</summary>
    /// <remarks>
    /// <para>Purpose: The file holds the plans' hires and builds in its state, so asking again would apply them twice.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No call for the turn, every stored state of the turn holds the same builds, hires and credits as the loaded one, and the next turn starts with the credits and queues of the match that was not loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadInABattleAppliesHiresAndBuildsOnce()
    {
        (MatchState saved, MatchState uninterrupted) = await RecordAsync();
        Assert.Contains(saved.Seats, seat => !seat.HireOrders.IsDefaultOrEmpty);
        var calls = new OpeningCalls();
        calls.Reply = (seat, kind) => kind == "turn-orders" ? Producing(calls, seat) : null;
        MatchState prepared = LoadedStates.Prepare(maps.Map, saved, [], []);
        ModelSessionSetup setup = new() { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { calls.State = opening; return prepared; } };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, setup);

        await OpeningScene.UntilAsync(harness, calls, "the next turn", () => harness.Store.States.Any(state => state.TurnNumber == 2));
        MatchState[] turnOne = [.. harness.Store.States.Where(state => state.TurnNumber == 1 && state.Battle is not null)];

        Assert.Equal(0, calls.TurnCalls.Count(call => call.Turn == 1));
        Assert.NotEmpty(turnOne);
        Assert.All(turnOne, state => Assert.Equal(Fingerprint(saved), Fingerprint(state)));
        Assert.Equal(uninterrupted.Seats.Select(seat => seat.Credits), harness.Store.States.First(state => state.TurnNumber == 2).Seats.Select(seat => seat.Credits));
    }

    /// <summary>The loaded state holds no plans, and the next writes hold them again only while the rule says so.</summary>
    /// <remarks>
    /// <para>Purpose: A comparison of final states must never see the key, and a save made after the load must still carry the plans while the battle is open.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The live state has no plans. A state stored in the battle after the load lists both seats, and a state of the next turn has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheLoadedStateHoldsNoPlans()
    {
        (MatchState saved, _) = await RecordAsync();
        var calls = new OpeningCalls();
        MatchState prepared = LoadedStates.Prepare(maps.Map, saved, [], []);
        ModelSessionSetup setup = new() { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { calls.State = opening; return prepared; } };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, setup);

        await OpeningScene.UntilAsync(harness, calls, "the next turn", () => harness.Store.States.Any(state => state.TurnNumber == 2));

        Assert.Null(harness.Match.State.TurnPlans);
        Assert.Contains(harness.Store.States, state => state.TurnNumber == 1 && state.Battle is not null && state.TurnPlans is { Seats.Length: 2 });
        Assert.All(harness.Store.States.Where(state => state.TurnNumber == 2), state => Assert.Null(state.TurnPlans));
    }

    /// <summary>A key of another turn is dropped, and so is the entry of a seat that changes hands at the load.</summary>
    /// <remarks>
    /// <para>Purpose: The plan of a stale turn or of a seat that a person now leads must not be played.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: With a key for turn 5, both seats are asked for the turn. With seat 1 handed over at the load, only seat 2's entry is kept, so seat 1 is asked once and seat 2 not at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="handOver">Whether seat 1 goes to the AI at the load, with the key of the right turn.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APlanOfAnotherTurnOrAHandedSeatIsDropped(bool handOver)
    {
        (MatchState saved, _) = await RecordAsync();
        MatchState changed = handOver
            ? LoadedStates.Prepare(maps.Map, saved.WithSeat(new SeatId(1), seat => seat with { Kind = SeatKind.Human }), [new SeatId(1)], [])
            : LoadedStates.Prepare(maps.Map, saved with { TurnPlans = saved.TurnPlans! with { Turn = 5 } }, [], []);
        var calls = new OpeningCalls();
        ModelSessionSetup setup = new() { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { calls.State = opening; return changed; } };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, setup);

        await OpeningScene.UntilAsync(harness, calls, "the next turn", () => harness.Store.States.Any(state => state.TurnNumber == 2));

        Assert.Equal(handOver ? 0 : 1, calls.AskedForTurn(2, 1));
        Assert.Equal(1, calls.AskedForTurn(1, 1));
    }

    /// <summary>A load asks the seats without a plan in the way that fits the moment of the file.</summary>
    /// <remarks>
    /// <para>Purpose: A battle at a later beat, no battle at all and a battle that cannot be restored each need their own way of asking, and none may hang, ask a listed seat or leave a seat without a plan.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Beat played: seat 2 is asked once, after the battle, and seat 1 not at all. No battle: seat 2 is asked once at the start, seat 1 not. Not restorable: the key is ignored and both are asked once. Each turn is played to the next one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moment">The moment: beat-played, no-battle or not-restorable.</param>
    [Theory]
    [InlineData("beat-played")]
    [InlineData("no-battle")]
    [InlineData("not-restorable")]
    public async Task ALoadFindsEveryMomentOfTheOpening(string moment)
    {
        (MatchState saved, _) = await RecordAsync();
        MatchState listedOne = saved with { TurnPlans = saved.TurnPlans! with { Seats = [saved.TurnPlans.Seats[0]] } };
        MatchState file = moment switch
        {
            "beat-played" => listedOne,
            "no-battle" => listedOne with { Battle = null, TransportBaseline = null, CallbackStash = null },
            _ => listedOne with { Battle = saved.Battle! with { StrategicTurn = 9 } },
        };
        var calls = new OpeningCalls();
        MatchState prepared = LoadedStates.Prepare(maps.Map, file, [], []);
        ModelSessionSetup setup = new() { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { calls.State = opening; return prepared; } };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, setup);

        await OpeningScene.UntilAsync(harness, calls, "the next turn", () => harness.Store.States.Any(state => state.TurnNumber == 2));

        bool keyKept = moment != "not-restorable";
        Assert.Equal(keyKept ? 0 : 1, calls.AskedForTurn(1, 1));
        Assert.Equal(1, calls.AskedForTurn(2, 1));
        if (moment == "beat-played")
        {
            Assert.All(calls.TurnCalls.Where(call => call.Turn == 1), call => Assert.Null(call.Beat));
        }

        Assert.False(calls.Overlapped);
    }
}
