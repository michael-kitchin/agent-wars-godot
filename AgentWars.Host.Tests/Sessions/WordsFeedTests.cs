using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Memories;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the broadcasts and strategy notes that every human client receives.</summary>
/// <remarks>
/// <para>Purpose: Checks that every human client has each commander line once, whether its player is in, out or only watches, that a replaced text is sent again, that a late connection gets the whole history and that parts stay small.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WordsFeedTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Sets what a commander has written.</summary>
    /// <remarks>
    /// <para>Purpose: Gives an AI seat a memory with notes and broadcasts, without a model.</para>
    /// <para>When to use: As the harness's prepare step, or on the live match.</para>
    /// <para>Expected outcome: The seat's memory holds the notes and the broadcasts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number.</param>
    /// <param name="notes">The turn notes.</param>
    /// <param name="broadcasts">The broadcasts.</param>
    private static Func<MatchState, MatchState> Wrote(int seat, TurnNote[] notes, Broadcast[] broadcasts) =>
        state => state.WithSeat(new SeatId(seat), own => own with { Memory = own.Memory with { TurnNotes = [.. notes], Broadcasts = [.. broadcasts] } });

    /// <summary>Lists the updates a client has had.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the words feed sent.</para>
    /// <para>When to use: After a barrier.</para>
    /// <para>Expected outcome: The updates in the order sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static CommanderWordsUpdate[] Updates(TestClient client) => [.. client.Received.OfType<CommanderWordsUpdate>()];

    /// <summary>The first flush sends the whole history, with only the strategy text of a note.</summary>
    /// <remarks>
    /// <para>Purpose: Every human reads every commander, and no loss summary or message text of a note goes out.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both humans have the same two lines in one restart part, a bystander has none, and the text of the note that is not strategy is in no line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryHumanGetsEveryLineOnceAndAClientWithNoRoleGetsNothing()
    {
        TurnNote[] notes = [new TurnNote(1, "strategy 3-1") { MessageText = "private message text", OwnLossJson = "{\"private\":1}" }, new TurnNote(2, "strategy 3-2")];
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: state => Wrote(4, [], [new Broadcast(2, "broadcast 4-2")])(Wrote(3, notes, [new Broadcast(1, "broadcast 3-1")])(state)));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient bystander = await harness.ConnectClientAsync();
        await first.BarrierAsync(3);
        await second.BarrierAsync(3);
        await bystander.BarrierAsync(3);

        CommanderWordsUpdate[] one = Updates(first);
        Assert.Equal([true], one.Select(update => update.IsRestart));
        Assert.Equal([new CommanderWords(new SeatId(3), 1, "broadcast 3-1", "strategy 3-1"), new CommanderWords(new SeatId(3), 2, null, "strategy 3-2"), new CommanderWords(new SeatId(4), 2, "broadcast 4-2", null)], one[0].Lines);
        Assert.Equal(one[0].Lines, Assert.Single(Updates(second)).Lines);
        Assert.Empty(Updates(bystander));
        string json = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(one[0]));
        Assert.DoesNotContain("private", json, StringComparison.Ordinal);
    }

    /// <summary>A second consultation in a turn replaces that turn's text.</summary>
    /// <remarks>
    /// <para>Purpose: The feed compares texts, not counts.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The client gets one line, not a restart, and nothing for a line that did not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALaterTextReplacesTheEarlierAndIsSentAgain()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Wrote(3, [new TurnNote(1, "first plan")], [new Broadcast(1, "same words")]));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.BarrierAsync(3);
        harness.Match.ChangeOptions(Wrote(3, [new TurnNote(1, "second plan")], [new Broadcast(1, "same words")]));

        TestClient joiner = await harness.ConnectSeatedClientAsync(2);
        await joiner.WaitForViewAsync(_ => true);
        await joiner.BarrierAsync(3);
        await first.BarrierAsync(3);

        CommanderWordsUpdate[] one = Updates(first);
        Assert.Equal([true, false], one.Select(update => update.IsRestart));
        Assert.Equal(new CommanderWords(new SeatId(3), 1, "same words", "second plan"), Assert.Single(one[1].Lines));
        CommanderWordsUpdate late = Assert.Single(Updates(joiner));
        Assert.True(late.IsRestart);
        Assert.Equal(new CommanderWords(new SeatId(3), 1, "same words", "second plan"), Assert.Single(late.Lines));
    }

    /// <summary>A reconnection.</summary>
    /// <remarks>
    /// <para>Purpose: A client that left and returns has lost its list.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The returning client gets a restart with every line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientThatComesBackStartsWithTheWholeHistory()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Wrote(3, [new TurnNote(1, "plan one"), new TurnNote(2, "plan two")], []));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectSeatedClientAsync(2);
        await first.BarrierAsync(3);
        await first.DisposeAsync();
        // The claim is refused while the host still holds the seat for the old connection, so wait until another seat sees it vacant.
        await bystander.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        TestClient again = await harness.ConnectSeatedClientAsync(1);
        await again.WaitForViewAsync(_ => true);
        await again.BarrierAsync(3);

        CommanderWordsUpdate whole = Assert.Single(Updates(again));
        Assert.True(whole.IsRestart);
        Assert.Equal(["plan one", "plan two"], whole.Lines.Select(line => line.Strategy));
    }

    /// <summary>Players who are out or only watch.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rule: every human client gets every commander's words.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A knocked-out human who observes, and the observer of an all-AI match, both have the lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanAndAnObserverGetThemToo()
    {
        Func<MatchState, MatchState> fallen = state => KnockoutConsequences.Apply(state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(1));
        await using (var humans = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, waitsForObserver: true, prepare: state => Wrote(2, [new TurnNote(1, "plan of two")], [])(fallen(state))))
        {
            TestClient out1 = await humans.ConnectSeatedClientAsync(1);
            await out1.SendAsync(new ObserveRequest(null));
            await out1.WaitForAsync<ObserverViewUpdate>(_ => true);
            await out1.BarrierAsync(2);
            Assert.Equal("plan of two", Assert.Single(Updates(out1).SelectMany(update => update.Lines)).Strategy);
        }

        await using var allAi = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true, prepare: Wrote(3, [new TurnNote(1, "plan of three")], [new Broadcast(1, "three speaks")]));
        TestClient watcher = await allAi.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await watcher.BarrierAsync(3);
        CommanderWords line = Assert.Single(Updates(watcher).SelectMany(update => update.Lines));
        Assert.Equal(("plan of three", "three speaks"), (line.Strategy, line.Broadcast));
    }

    /// <summary>Parts stay small.</summary>
    /// <remarks>
    /// <para>Purpose: A socket line is limited to a megabyte.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Two hundred and fifty short lines come in parts of 100, 100 and 50, and three long notes come in parts under the character cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PartsHoldAtMostAHundredLinesAndTheCharacterCap()
    {
        TurnNote[] many = [.. Enumerable.Range(1, 250).Select(turn => new TurnNote(turn, $"plan {turn}"))];
        await using (var shortHistory = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Wrote(3, many, [])))
        {
            TestClient client = await shortHistory.ConnectSeatedClientAsync(1);
            await client.BarrierAsync(3);
            CommanderWordsUpdate[] parts = Updates(client);
            Assert.Equal([100, 100, 50], parts.Select(part => part.Lines.Length));
            Assert.Equal([true, false, false], parts.Select(part => part.IsRestart));
            Assert.Equal(Enumerable.Range(1, 250), parts.SelectMany(part => part.Lines).Select(line => line.TurnNumber));
        }

        TurnNote[] longNotes = [.. Enumerable.Range(1, 3).Select(turn => new TurnNote(turn, new string('x', 120_000)))];
        await using var big = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Wrote(3, longNotes, []));
        TestClient reader = await big.ConnectSeatedClientAsync(1);
        await reader.BarrierAsync(3);
        CommanderWordsUpdate[] sent = Updates(reader);
        Assert.Equal([2, 1], sent.Select(part => part.Lines.Length));
        Assert.All(sent, part => Assert.True(part.Lines.Sum(line => line.Strategy!.Length) <= WordsFeed.PartCharacters));
    }

    /// <summary>The wire form.</summary>
    /// <remarks>
    /// <para>Purpose: The update crosses a socket as JSON.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The same value comes back, with the kind named commanderWords.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUpdateRoundTripsThroughTheCodec()
    {
        var update = new CommanderWordsUpdate(true, [new CommanderWords(new SeatId(3), 2, "speaks", null), new CommanderWords(new SeatId(4), 1, null, "plans"), new CommanderWords(new SeatId(4), 1, "in battle", null) { Battle = "tb-x-1-1", Beat = 2 }]);

        string text = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update));
        var back = (CommanderWordsUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(text));

        Assert.Contains("\"kind\":\"commanderWords\"", text, StringComparison.Ordinal);
        Assert.True(back.IsRestart);
        Assert.Equal(update.Lines, back.Lines);
    }

    /// <summary>A battle beat's broadcast and strategy reach every human, tagged with the battle and the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's pool shows a commander's words after each beat it planned, so the message window opens during a battle.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One line for each beat that said something, beside the turn's line, and none for a beat with no words.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleBeatsWordsReachEveryHumanWithTheirBeat()
    {
        var battle = new AgentWars.Core.Battles.BattleId("tb-test-1-1");
        BattleBeatEntry[] beats =
        [
            new BattleBeatEntry(battle, 1, "beat plan", "beat broadcast") { StrategicTurn = 1 },
            new BattleBeatEntry(battle, 2, null, "  ") { StrategicTurn = 1 },
        ];
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, prepare: state => state.WithSeat(new SeatId(2), own => own with { Memory = own.Memory with { Broadcasts = [new Broadcast(1, "turn broadcast")], BattleBeats = [.. beats] } }));
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await human.BarrierAsync(3);

        CommanderWords[] lines = [.. Updates(human).SelectMany(update => update.Lines)];

        Assert.Equal(
            [new CommanderWords(new SeatId(2), 1, "turn broadcast", null), new CommanderWords(new SeatId(2), 1, "beat broadcast", "beat plan") { Battle = battle.Value, Beat = 1 }],
            lines);
    }

    /// <summary>A beat keeps the words it had when a new battle clears them from the commander's memory.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a battle clears earlier strategies and drops beats with no broadcast, and the players must not be sent those beats again as changed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The cleared strategy and the dropped beat stay, a newer text replaces an older one, and a new beat comes last.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ABeatKeepsTheWordsThatANewBattleClears()
    {
        var first = new AgentWars.Core.Battles.BattleId("tb-a-1-1");
        var second = new AgentWars.Core.Battles.BattleId("tb-b-2-1");
        List<BattleBeatEntry> kept = [];
        WordsFeed.MergeBeats(kept, [new BattleBeatEntry(first, 1, "plan one", "speech one"), new BattleBeatEntry(first, 2, "plan two", "")]);

        WordsFeed.MergeBeats(kept, [new BattleBeatEntry(first, 1, null, "speech one"), new BattleBeatEntry(second, 1, "plan three", "speech three")]);
        WordsFeed.MergeBeats(kept, [new BattleBeatEntry(second, 1, "plan four", "speech three")]);

        Assert.Equal(
            [new BattleBeatEntry(first, 1, "plan one", "speech one"), new BattleBeatEntry(first, 2, "plan two", ""), new BattleBeatEntry(second, 1, "plan four", "speech three")],
            kept);
    }

    /// <summary>A stand-in's beat strategy reaches only the seat's own player, and its broadcast every player.</summary>
    /// <remarks>
    /// <para>Purpose: A beat's strategy follows the same privacy as a turn's.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The seat's own client has the beat's strategy and the other client only its broadcast.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AStandInsBeatStrategyReachesOnlyTheSeatsOwnPlayer()
    {
        var battle = new AgentWars.Core.Battles.BattleId("tb-test-1-1");
        BattleBeatEntry beat = new(battle, 1, "stand-in beat plan", "stand-in beat speech") { StrategicTurn = 1 };
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: state => state.WithSeat(new SeatId(1), own => own with { Memory = own.Memory with { BattleBeats = [beat] } }));
        TestClient own = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await own.BarrierAsync(3);
        await other.BarrierAsync(3);

        Assert.Equal(new CommanderWords(new SeatId(1), 1, "stand-in beat speech", "stand-in beat plan") { Battle = battle.Value, Beat = 1 }, Assert.Single(Updates(own).SelectMany(update => update.Lines)));
        Assert.Equal(new CommanderWords(new SeatId(1), 1, "stand-in beat speech", null) { Battle = battle.Value, Beat = 1 }, Assert.Single(Updates(other).SelectMany(update => update.Lines)));
    }

    /// <summary>A player who has the seat back reads what the stand-in planned for it, and nobody else does.</summary>
    /// <remarks>
    /// <para>Purpose: The notes of a stand-in stay private to the seat whose units it led.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The seat's own client has the strategy line and the other client only the public line.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task TheSeatsOwnPlayerReadsTheNotesOfTheStandIn()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Wrote(1, [new TurnNote(1, "stand-in plan")], [new Broadcast(1, "stand-in speaks")]));
        TestClient own = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await own.BarrierAsync(3);
        await other.BarrierAsync(3);

        Assert.Equal(new CommanderWords(new SeatId(1), 1, "stand-in speaks", "stand-in plan"), Assert.Single(Updates(own).SelectMany(update => update.Lines)));
        Assert.Equal(new CommanderWords(new SeatId(1), 1, "stand-in speaks", null), Assert.Single(Updates(other).SelectMany(update => update.Lines)));
    }
}
