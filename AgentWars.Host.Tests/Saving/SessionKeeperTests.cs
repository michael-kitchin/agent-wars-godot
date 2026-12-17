using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests what the session writes to its store, and what a session made from a stored state brings back.</summary>
/// <remarks>
/// <para>Purpose: Proves that the keeper copies the commanders' settings, tallies, beat notes and waiting battles into the written state, that nothing is written while a turn is held, and that a new session starts from them.</para>
/// <para>When to use: Run it after a change to what the session stores.</para>
/// <para>Expected outcome: Each test passes. Each waits for a condition and never for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SessionKeeperTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly BattleSettings Everything = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static readonly ApiKey MadeUpKey = new("made-up-key-for-tests-only");

    private static readonly SeatId Second = new(2);

    private static FakeModelCalls Calls(ConcurrentQueue<string>? prompts = null) => new((_, request, _) =>
    {
        prompts?.Enqueue(string.Join('\n', request.Messages.Select(message => message["content"]?.GetValue<string>() ?? string.Empty)));
        return Task.FromResult(FakeModelCalls.Text(Orders));
    });

    private MatchState OpenBattle(MatchState opening) =>
        BattleSession.Start(maps.Map, BattleScenes.Contested(maps.Map, opening, Everything, 1, 2), BattleScenes.Hex(maps.Map), new SeededRandomSources()).State
        ?? throw new InvalidOperationException("The battle did not start.");

    /// <summary>The stored state names a battle that waits, and a new session from it fights that battle after the first.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the waiting battles are written and restored.</para>
    /// <para>When to use: Run it after a change to the keeper or to the battle queue.</para>
    /// <para>Expected outcome: The first stored state holds the waiting hex, and the battle at that hex starts after the first ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AWaitingBattleIsStoredAndFoughtAfterTheOpenOne()
    {
        HexCell other = BattleScenes.OtherHex(maps.Map);
        ModelSessionSetup setup = new()
        {
            TurnLimit = 2,
            WaitsForObserver = false,
            Prepare = opening => OpenBattle(BattleScenes.ContestedOn(opening, other, 1, 2)) with { ChosenBattles = [other] },
        };
        await using var harness = new ModelSessionHarness(maps.Map, "AA", Calls(), setup);

        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == other);

        Assert.Equal([other], harness.Store.States[0].ChosenBattles);
        Assert.Contains(harness.Store.States, state => state.Battle?.Hex == BattleScenes.Hex(maps.Map) && state.ChosenBattles.SequenceEqual([other]));
    }

    /// <summary>The stored state holds each model-led party's beat notes, and a new session passes them on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the notes are written after a beat and restored before the next consultation.</para>
    /// <para>When to use: Run it after a change to the keeper or to the battle consultations.</para>
    /// <para>Expected outcome: A stored state has a note for each seat, a new session writes the same notes at once, and its next battle consultation holds the note's strategy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BeatNotesAreStoredAndPassedToTheNextConsultation()
    {
        MatchState saved;
        await using (var first = new ModelSessionHarness(maps.Map, "AA", Calls(), new ModelSessionSetup { TurnLimit = 2, WaitsForObserver = false, Prepare = OpenBattle }))
        {
            await first.WaitUntilAsync(() => first.Store.States.Any(state => state.Battle is not null && state.Seats.All(seat => !seat.BattleNotes.IsDefaultOrEmpty)));
            saved = first.Store.States.First(state => state.Battle is not null && state.Seats.All(seat => !seat.BattleNotes.IsDefaultOrEmpty));
        }

        Assert.All(saved.Seats, seat => Assert.Contains(seat.BattleNotes, note => note.StrategyText == "Hold the line."));
        ConcurrentQueue<string> prompts = [];
        await using var second = new ModelSessionHarness(maps.Map, "AA", Calls(prompts), new ModelSessionSetup { TurnLimit = 2, WaitsForObserver = false, Prepare = _ => saved });

        await second.WaitUntilAsync(() => prompts.Any(prompt => prompt.Contains("tactical beat:", StringComparison.Ordinal)));

        Assert.Equal(saved.Seats.Select(seat => seat.BattleNotes), second.Store.States[0].Seats.Select(seat => seat.BattleNotes));
        Assert.Contains(prompts, prompt => prompt.Contains("tactical beat:", StringComparison.Ordinal) && prompt.Contains("Hold the line.", StringComparison.Ordinal));
    }

    /// <summary>The stored tally equals the board's, and a new session starts from it and adds to it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the board is seeded from the state and read back into it.</para>
    /// <para>When to use: Run it after a change to the keeper or to the status board.</para>
    /// <para>Expected outcome: The first state holds the seeded tally, and a later one holds more consultations and more thinking time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ATallyIsSeededFromTheStateAndStoredAgain()
    {
        var seeded = new CommanderTally(1.5, 3, TimeSpan.FromSeconds(10));
        var setup = new ModelSessionSetup { TurnLimit = 2, WaitsForObserver = false, News = new CommanderNews(), Prepare = opening => opening.WithSeat(Second, seat => seat with { Tally = seeded }) };
        await using var harness = new ModelSessionHarness(maps.Map, "AA", Calls(), setup);

        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Seats[1].Tally.Consultations > 3));

        Assert.Equal(seeded, harness.Store.States[0].Seats[1].Tally);
        CommanderTally later = harness.Store.States.First(state => state.Seats[1].Tally.Consultations > 3).Seats[1].Tally;
        Assert.Equal(1.5, later.CostUsd);
        Assert.True(later.ThinkTime >= seeded.ThinkTime);
    }

    /// <summary>A change of a commander's settings is stored, and a model ID that holds a key is not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the settings follow the roster and that a key never reaches the state.</para>
    /// <para>When to use: Run it after a change to the keeper or to the roster.</para>
    /// <para>Expected outcome: The stored settings show the new model, and then none when the model ID holds the made-up key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACommandersSettingsAreStoredAndAKeyIsLeftOut()
    {
        var first = new CommanderSetup(MadeUpKey, "first/model", null, ProviderSort.Throughput);
        var setup = new ModelSessionSetup { TurnLimit = 5, WaitsForObserver = false, News = new CommanderNews(), Setups = new Dictionary<SeatId, CommanderSetup> { [Second] = first } };
        await using var harness = new ModelSessionHarness(maps.Map, "AA", Calls(), setup);
        await harness.WaitUntilAsync(() => harness.Store.States.Count > 0);
        Assert.Equal(new SeatCommander("first/model", null, ProviderSort.Throughput), harness.Store.States[0].Seats[1].Commander);

        harness.Session.Commanders.Change(Second, new CommanderSetup(MadeUpKey, "second/model", "low", ProviderSort.Price));
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Seats[1].Commander?.ModelId == "second/model"));
        harness.Session.Commanders.Change(Second, new CommanderSetup(MadeUpKey, "vendor/" + "made-up-key-for-tests-only", null, ProviderSort.Price));
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Seats[1].Commander is null));

        SeatCommander changed = harness.Store.States.First(state => state.Seats[1].Commander?.ModelId == "second/model").Seats[1].Commander!;
        Assert.Equal(new SeatCommander("second/model", "low", ProviderSort.Price), changed);
        Assert.All(harness.Store.States, state => Assert.DoesNotContain("made-up-key-for-tests-only", state.Seats[1].Commander?.ModelId ?? string.Empty, StringComparison.Ordinal));
    }

    /// <summary>While battle offers are open, and until the turn ends, no state is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a file never holds a resolved turn that the recorder has not seen.</para>
    /// <para>When to use: Run it after a change to the keeper or to the turn cycle.</para>
    /// <para>Expected outcome: Nothing is stored between the offer and the end of the turn, and the first state after it is turn 2 with the battle open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NothingIsStoredWhileOffersAreOpenOrBeforeTheTurnEnds()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi), 1, 2));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => harness.Store.States.Count > 0);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        int before = harness.Store.States.Count;

        await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await harness.WaitUntilAsync(() => harness.Store.States.Count > before);

        Assert.All(harness.Store.States.Take(before), state => Assert.Equal(1, state.TurnNumber));
        MatchState next = harness.Store.States[before];
        Assert.Equal(2, next.TurnNumber);
        Assert.NotNull(next.Battle);
    }

    /// <summary>A battle between AI sides that the console accepts by itself is written only once the turn has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the same window for the console's own answer.</para>
    /// <para>When to use: Run it after a change to the keeper or to the turn cycle.</para>
    /// <para>Expected outcome: The first stored state of turn 2 already holds the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAiOnlyBattleTheConsoleAcceptsIsWrittenOnlyWithTheNextTurn()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, null, HumanBattles.Off), 1, 2));

        await harness.Running;

        IReadOnlyList<MatchState> stored = harness.Store.States;
        Assert.Contains(stored, state => state.Battle is not null);
        Assert.NotNull(stored.First(state => state.TurnNumber == 2).Battle);
    }

    /// <summary>A match that ends by its own victory rule is stored as ended, and one stopped by the run limit is not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the two ends differ in the file.</para>
    /// <para>When to use: Run it after a change to how a session ends.</para>
    /// <para>Expected outcome: The victory rule's end is the last stored state and is ended, and the run limit's last stored state is turn 4 in planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OnlyTheVictoryRulesEndIsStoredAsEnded()
    {
        await using var limited = new SessionTestHarness(maps.Map, "AA", turnLimit: 3);
        MatchState stopped = await limited.Running;
        await using var won = new SessionTestHarness(maps.Map, "AA", turnLimit: 10, prepare: opening => opening with { Settings = opening.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 2) } });
        MatchState finished = await won.Running;

        Assert.Equal(MatchPhase.Ended, stopped.Phase);
        Assert.Equal(4, limited.Store.States[^1].TurnNumber);
        Assert.Equal(MatchPhase.Planning, limited.Store.States[^1].Phase);
        Assert.Equal(MatchPhase.Ended, finished.Phase);
        Assert.Equal(MatchPhase.Ended, won.Store.States[^1].Phase);
    }
}
