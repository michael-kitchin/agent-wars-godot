using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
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
    /// <summary>A model's reply that gives a strategy and no orders.</summary>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Everything = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>A made-up key for these tests only.</summary>
    private static readonly ApiKey MadeUpKey = new("made-up-key-for-tests-only");

    /// <summary>The second seat.</summary>
    private static readonly SeatId Second = new(2);

    /// <summary>Makes a model that always gives the same reply, and keeps the prompts when asked to.</summary>
    private static FakeModelCalls Calls(ConcurrentQueue<string>? prompts = null) => new((_, request, _) =>
    {
        prompts?.Enqueue(string.Join('\n', request.Messages.Select(message => message["content"]?.GetValue<string>() ?? string.Empty)));
        return Task.FromResult(FakeModelCalls.Text(Orders));
    });

    /// <summary>Makes a state with an open battle between the first two seats.</summary>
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

        // The second battle can end before the match is looked at, so the test waits for what was stored.
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Battle?.Hex == other));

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

    /// <summary>Changes before and after a battle that was started during planning are all in the file.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the planning base and the battle do not undo each other.</para>
    /// <para>When to use: Run it after a change to the keeper, the planning base or a battle's end.</para>
    /// <para>Expected outcome: The open battle is stored with the earlier change, and the state after it holds both changes, on the same turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChangesAroundABattleOfThePlanningAreAllStored()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", hostSeat: 1, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new StageMessageRequest(1, new SeatId(2), "Before the battle."));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Diplomacy.Drafts.Any(draft => draft.Text == "Before the battle."));
        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Battle is not null);
        Assert.Contains(harness.Store.States[^1].Diplomacy.Drafts, draft => draft.Text == "Before the battle.");
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Battle is null);
        await client.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
        await harness.WaitUntilAsync(() => !harness.Store.States[^1].Settings.Diplomacy.AiMessages);

        MatchState stored = harness.Store.States[^1];
        Assert.Equal(1, stored.TurnNumber);
        Assert.Contains(stored.Diplomacy.Drafts, draft => draft.Text == "Before the battle.");
        Assert.Equal(harness.Match.State.Units.Select(unit => unit.Id), stored.Units.Select(unit => unit.Id));
    }

    /// <summary>A hire that a person places during planning is in the file.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a hire order takes the same way into the file as a build does, so a load brings it back.</para>
    /// <para>When to use: Run it after a change to the keeper or to the edit request.</para>
    /// <para>Expected outcome: The stored state of the same turn holds the hire order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHireOfThePlanningIsStored()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", hostSeat: 1, prepare: state => state.WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 }));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);
        MatchState opening = harness.Match.State;
        AgentWars.Core.Edits.PlaceHireEdit hire = opening.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key)
            .Select(cell => new AgentWars.Core.Edits.PlaceHireEdit(AgentWars.Core.Mercenaries.HireKind.Raise, cell, AgentWars.Core.Units.UnitType.Infantry, 1, null))
            .First(edit => AgentWars.Core.Edits.SeatEdits.Apply(maps.Map, opening, new SeatId(1), edit).Refusal is null);

        await client.SendAsync(new EditRequest(1, hire));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Seats[0].HireOrders.Length == 1);

        Assert.Equal(1, harness.Store.States[^1].TurnNumber);
    }

    /// <summary>A unit that a person puts aboard a ship during planning is aboard in the file, and after a load.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a cargo edit takes the same way into the file as a build or a hire, and that a loaded session shows it to its seat.</para>
    /// <para>When to use: Run it after a change to the keeper, to the units table or to the edit request.</para>
    /// <para>Expected outcome: The stored state of the same turn has the unit aboard. After it was written to a file and read back, the seat's first view has it aboard too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACargoEditOfThePlanningIsStoredAndLoaded()
    {
        MatchState Docked(MatchState opening)
        {
            MatchUnit home = opening.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)));
            HexCell harbor = maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
                .First(cell => HexGrid.Disk(cell, 1).Any(near => maps.Map.Hexes.TryGetValue(near, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water));
            MatchUnit At(UnitType type, int ordinal) => new(new UnitId(opening.Seats[0].Code, type, ordinal), home.Owner, harbor, home.Origin, ordinal);
            return opening with { Units = [.. opening.Units, At(UnitType.Naval, 90), At(UnitType.Infantry, 80)] };
        }

        MatchState stored;
        UnitId ship;
        UnitId passenger;
        await using (var harness = new SessionTestHarness(maps.Map, "HA", hostSeat: 1, prepare: Docked))
        {
            ship = new UnitId(harness.Match.State.Seats[0].Code, UnitType.Naval, 90);
            passenger = new UnitId(harness.Match.State.Seats[0].Code, UnitType.Infantry, 80);
            TestClient client = await harness.ConnectSeatedClientAsync(1);
            await client.WaitForViewAsync(_ => true);

            await client.SendAsync(new EditRequest(1, new AgentWars.Core.Edits.SetCargoSlotEdit(ship, 1, passenger)));
            await harness.WaitUntilAsync(() => harness.Store.States[^1].Units.Any(unit => unit.Id == passenger && unit.Carrier == ship));
            stored = harness.Store.States[^1];
        }

        Assert.Equal(1, stored.TurnNumber);
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(stored);
        await database.DisposeAsync();
        MatchState loaded = MatchStateReader.Read(database.FilePath, maps.Map);
        await using var again = new SessionTestHarness(maps.Map, "HA", hostSeat: 1, isLoaded: true, prepare: _ => loaded);
        TestClient returned = await again.ConnectSeatedClientAsync(1);
        SeatViewUpdate view = await returned.WaitForViewAsync(_ => true);
        Assert.Equal(ship, view.View.Own.Units.Single(unit => unit.Id == passenger).Carrier);
    }
}
