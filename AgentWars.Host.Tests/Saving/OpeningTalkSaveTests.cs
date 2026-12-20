using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Checks that a load in a turn that opened with a battle doubles no message of the AI sides.</summary>
/// <remarks>
/// <para>Purpose: The sides talk before they plan. A file that holds their talks without their plans would have a load ask them again and double what they said.</para>
/// <para>When to use: Run with the Host tests.</para>
/// <para>Expected outcome: While an asked side has not answered, the file holds the state from before the talks, also after a player left the battle. A file from after the plans holds one round of talks, and a load adds no second one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class OpeningTalkSaveTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The message that the led seats send to the human in each round of talks.</summary>
    private const string Greeting = "A word before the battle.";

    /// <summary>Makes calls whose talks send one message to the human.</summary>
    /// <remarks>
    /// <para>Purpose: A round of talks that runs twice is then visible as a doubled message.</para>
    /// <para>When to use: For the first run and for the load.</para>
    /// <para>Expected outcome: The calls, with nothing held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static OpeningCalls Talkers()
    {
        var calls = new OpeningCalls();
        calls.Reply = (_, kind) => kind == "turn-talk" ? $$"""{"messages":[{"to":"{{calls.State!.Seats[0].Code}}","text":"{{Greeting}}"}],"stances":[]}""" : null;
        return calls;
    }

    /// <summary>Counts the greetings that a seat sent.</summary>
    /// <remarks>
    /// <para>Purpose: One greeting is right for one turn.</para>
    /// <para>When to use: On a stored or a live state of turn 1.</para>
    /// <para>Expected outcome: The number of greetings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int Greetings(MatchState state, int seat) =>
        state.Diplomacy.Messages.Count(message => message.From.Number == seat && message.TurnNumber == 1 && message.Text == Greeting);

    /// <summary>A load after the exit asks every side once and doubles no message.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the exit with both sides still asked, the exit after one has answered, and a battle that waits behind the one that was left.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The stored state names no plan and holds no greeting, its battle is the one that is open now, and the load leaves one greeting from each side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="second">Whether another battle waits.</param>
    /// <param name="oneAnswered">Whether seat 2 answers before the exit.</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task ALoadAfterTheExitDoublesNoMessage(bool second, bool oneAnswered)
    {
        OpeningCalls calls = Talkers();
        calls.Hold(2);
        calls.Hold(3);
        var led = new HashSet<int> { 2, 3 };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAA", calls, OpeningScene.Setup(maps, calls, second, template: new ModelSessionSetup { LedSeats = led, Messages = true }));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.UntilAsync(harness, calls, "both sides to be asked", () => calls.AskedForTurn(2, 1) == 1 && calls.AskedForTurn(3, 1) == 1);
        BattleId left = harness.Match.State.Battle!.Id;
        if (oneAnswered)
        {
            calls.Release(2);
            await OpeningScene.UntilAsync(harness, calls, "seat 2 to answer", () => calls.Log.Contains("-turn-orders 2"));
        }

        await client.SendAsync(new ExitBattleRequest());
        await OpeningScene.UntilAsync(harness, calls, "the exit to be stored", () => harness.Match.State.Battle?.Id != left && harness.Store.States[^1].Battle?.Id != left);
        MatchState stored = harness.Store.States[^1];
        MatchState live = harness.Match.State;
        Assert.Equal(1, Greetings(live, 2));
        Assert.Equal(second, live.Battle is not null);
        Assert.Equal(live.Battle?.Id, stored.Battle?.Id);
        Assert.Equal(live.Battle?.SubUnits.Select(unit => (unit.Id, unit.Cell)), stored.Battle?.SubUnits.Select(unit => (unit.Id, unit.Cell)));
        Assert.Equal(live.BattlesThisTurn, stored.BattlesThisTurn);
        Assert.Equal(live.Units, stored.Units);
        Assert.Equal(0, Greetings(stored, 2));
        Assert.NotNull(stored.TurnPlans);
        Assert.Empty(stored.TurnPlans.Seats);

        OpeningCalls again = Talkers();
        MatchState prepared = LoadedStates.Prepare(maps.Map, stored, [], []);
        ModelSessionSetup setup = new() { LedSeats = led, Messages = true, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { again.State = opening; return prepared; } };
        await using ModelSessionHarness loaded = OpeningScene.Start(maps, "HAA", again, setup);
        await OpeningScene.UntilAsync(loaded, again, "the plans after the load", () => again.Log.Contains("-turn-orders 2") && again.Log.Contains("-turn-orders 3"));
        MatchState planned = loaded.Match.State;
        Assert.All([2, 3], seat => Assert.Equal(1, Greetings(planned, seat)));
        Assert.All([2, 3], seat => Assert.Equal(1, again.AskedForTurn(seat, 1)));
    }

    /// <summary>When the stored copy cannot take the exit, the file keeps the battle open and a load doubles no message.</summary>
    /// <remarks>
    /// <para>Purpose: The live state already holds the talks, so writing it without the plans would have a load play them a second time.</para>
    /// <para>When to use: Run with the Host tests. A stash without its list makes the end of the battle fail, and only the live state gets its list back before the exit.</para>
    /// <para>Expected outcome: The stored state still has the battle that the player left, names no plan and no greeting, and lists the battle that followed as waiting. The load leaves one greeting from each side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="second">Whether another battle waits.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ACopyThatRefusesTheExitStaysInTheFile(bool second)
    {
        OpeningCalls calls = Talkers();
        calls.Hold(2);
        calls.Hold(3);
        var led = new HashSet<int> { 2, 3 };
        CallbackStash? whole = null;
        ModelSessionSetup scene = OpeningScene.Setup(maps, calls, second, template: new ModelSessionSetup { LedSeats = led, Messages = true });
        ModelSessionSetup broken = scene with
        {
            Prepare = opening =>
            {
                MatchState fighting = scene.Prepare!(opening);
                whole = fighting.CallbackStash;
                return fighting with { CallbackStash = new CallbackStash(default) };
            },
        };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAA", calls, broken);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.UntilAsync(harness, calls, "both sides to be asked", () => calls.AskedForTurn(2, 1) == 1 && calls.AskedForTurn(3, 1) == 1);
        BattleId left = harness.Match.State.Battle!.Id;
        await OpeningScene.AdoptAsync(harness, client, state => state with { CallbackStash = whole });
        int before = harness.Store.States.Count;

        await client.SendAsync(new ExitBattleRequest());
        await OpeningScene.UntilAsync(harness, calls, "the exit to be stored", () => harness.Match.State.Battle?.Id != left && harness.Store.States.Count > before);
        MatchState stored = harness.Store.States[^1];
        Assert.Equal(1, Greetings(harness.Match.State, 2));
        Assert.Equal(second, harness.Match.State.Battle is not null);
        Assert.Equal(left, stored.Battle?.Id);
        Assert.Equal(second ? [BattleScenes.OtherHex(maps.Map)] : [], stored.ChosenBattles);
        Assert.Equal(0, Greetings(stored, 2));
        Assert.NotNull(stored.TurnPlans);
        Assert.Empty(stored.TurnPlans.Seats);

        OpeningCalls again = Talkers();
        MatchState prepared = LoadedStates.Prepare(maps.Map, stored with { CallbackStash = whole }, [], []);
        ModelSessionSetup setup = new() { LedSeats = led, Messages = true, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = opening => { again.State = opening; return prepared; } };
        await using ModelSessionHarness loaded = OpeningScene.Start(maps, "HAA", again, setup);
        await OpeningScene.UntilAsync(loaded, again, "the plans after the load", () => again.Log.Contains("-turn-orders 2") && again.Log.Contains("-turn-orders 3"));
        MatchState planned = loaded.Match.State;
        Assert.Equal(left, planned.Battle?.Id);
        Assert.All([2, 3], seat => Assert.Equal(1, Greetings(planned, seat)));
    }

    /// <summary>A load that asks one side again holds no second round of talks.</summary>
    /// <remarks>
    /// <para>Purpose: A side can lose its plan after the talks, such as when the player gives it another model. The file then holds the live state with the talks and the other sides' plans.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The side without a plan is asked for its orders, nobody talks, and each side's greeting is there once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadAfterTheTalksHoldsNoSecondRound()
    {
        OpeningCalls calls = Talkers();
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AAA", calls, OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { Messages = true }));
        await OpeningScene.UntilAsync(harness, calls, "the plans", () => harness.Store.States.Any(state => state.TurnPlans is { Seats.Length: 3 }));
        MatchState stored = harness.Store.States.First(state => state.TurnPlans is { Seats.Length: 3 });
        Assert.Equal(1, Greetings(stored, 3));

        MatchState unlisted = stored with { Battle = null, TransportBaseline = null, CallbackStash = null, TurnPlans = stored.TurnPlans! with { Seats = stored.TurnPlans.Seats[..2] } };
        OpeningCalls again = Talkers();
        MatchState prepared = LoadedStates.Prepare(maps.Map, unlisted, [], []);
        ModelSessionSetup setup = new() { Messages = true, TurnLimit = 2, WaitsForObserver = true, IsLoaded = true, Prepare = opening => { again.State = opening; return prepared; } };
        await using ModelSessionHarness loaded = OpeningScene.Start(maps, "AAA", again, setup);
        await OpeningScene.UntilAsync(loaded, again, "the plan after the load", () => again.Log.Contains("-turn-orders 3"));
        Assert.All([2, 3], seat => Assert.Equal(1, Greetings(loaded.Match.State, seat)));
        Assert.Equal(0, again.Started("turn-talk", 3));
        Assert.Equal([3], again.TurnCalls.Where(call => call.Turn == 1).Select(call => call.Seat));
    }
}
