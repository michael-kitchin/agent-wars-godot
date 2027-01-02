using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Commanders;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Writes match files with contested hexes for trials of the client.</summary>
/// <remarks>
/// <para>Purpose: A trial of battles between computers needs matches that start with two sides on one hex. This test writes them into the folder that <c>AGENT_WARS_SAMPLE_BATTLES</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: Set the variable to a scratch folder and run the test by name. Open a file with the client's <c>load=</c> option.</para>
/// <para>Expected outcome: The history files <c>battle-history</c> and <c>battle-history-finished</c> are played through a session, with a battle picked after Ready, one from a marker, and in the first an open third one. The other files are stored states. All are match files on the Western Europe map that start in April, when the battle hex has no snow, so a picture of a battle shows its terrain. In the first, seat 2 and the AI side of seat 3 share a hex. In the second, seats 1 and 2 share one, and seat 3 has a unit on the next hex, so it sees the battle. In the third, seat 3 is too far away to see it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleBattleMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const int April = 4;

    /// <summary>Writes the sample files.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: By hand with the variable set.</para>
    /// <para>Expected outcome: Each file reads back as a match with its battle's two sides on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WritesTheSampleFiles()
    {
        string? target = Environment.GetEnvironmentVariable("AGENT_WARS_SAMPLE_BATTLES");
        Assert.SkipUnless(!string.IsNullOrEmpty(target), "AGENT_WARS_SAMPLE_BATTLES names no folder.");
        Directory.CreateDirectory(target!);
        HexCell hex = BattleScenes.Hex(maps.Map);
        HexCell near = HexGrid.Disk(hex, 1).First(cell => cell != hex && maps.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain != TerrainKind.Water);
        var humans = new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every) { HumanBeatLimit = 20 };
        var againstAi = new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

        var aiOnly = new BattleSettings(AiOnlyBattles.Balanced, null, HumanBattles.Off);
        await WriteAsync(target!, "ai-only", "AAA", state => BattleScenes.Contested(maps.Map, state, aiOnly, 2, 3));
        await WriteAsync(target!, "human-vs-ai", "HHA", state => BattleScenes.Contested(maps.Map, state, againstAi, 2, 3));
        await WriteAsync(target!, "two-humans-seen", "HHH", state => BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, state, humans, 1, 2), near, 3));
        await WriteAsync(target!, "two-humans-unseen", "HHH", state => BattleScenes.Contested(maps.Map, state, humans, 1, 2));
        await WriteAsync(target!, "two-humans-timer", "HHH", state => TimedAtTwoMinutes(BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, state, humans, 1, 2), near, 3)));
        await WriteAsync(target!, "two-humans-ask-timer", "HHH", state => AskingHostWithTimer(BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, state, humans, 1, 2), near, 3)));
        await WriteAsync(target!, "two-humans-ends-own-view", "HHH", state => EndingWithThirdOut(state, KnockedOutSee.OwnView));
        await WriteAsync(target!, "two-humans-ends-every-side", "HHH", state => EndingWithThirdOut(state, KnockedOutSee.EverySide));
        await WriteAsync(target!, "two-humans-ends-ai-out", "HHA", state => EndingWithThirdOut(state, KnockedOutSee.OwnView));
        await PlayHistoryAsync(target!, "battle-history", false);
        await PlayHistoryAsync(target!, "battle-history-finished", true);
        await WriteAsync(target!, "two-humans-ask", "HHH", state => AskingHost(BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, state, humans, 1, 2), near, 3)));
    }

    /// <summary>Makes the match ask the host what a dropped player's seat does.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a trial of a player who drops in a battle see the question and the pause.</para>
    /// <para>When to use: By <see cref="WritesTheSampleFiles"/>.</para>
    /// <para>Expected outcome: The same state with the option set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static MatchState AskingHost(MatchState state) => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } };

    /// <summary>Makes the match ask the host about a dropped player, with the shortest turn timer.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a trial see a dropped player's question and the beat clock in the same battle.</para>
    /// <para>When to use: By <see cref="WritesTheSampleFiles"/>.</para>
    /// <para>Expected outcome: The same state with both options set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static MatchState AskingHostWithTimer(MatchState state) => TimedAtTwoMinutes(AskingHost(state));

    /// <summary>Gives the match the shortest turn timer.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a trial see the turn, offer and beat clocks run out, with a beat of 30 seconds.</para>
    /// <para>When to use: By <see cref="WritesTheSampleFiles"/>.</para>
    /// <para>Expected outcome: The same state with a two-minute turn timer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static MatchState TimedAtTwoMinutes(MatchState state) => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { TurnTimerMinutes = 2 } } };

    /// <summary>Makes a match whose last planned turn is the turn limit, with the third seat already out.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a trial play a match to its real end with two people, and see what a knocked-out third person is shown.</para>
    /// <para>When to use: By <see cref="WritesTheSampleFiles"/>.</para>
    /// <para>Expected outcome: Turn 30 of a 30-turn match, so the first resolved turn ends it, and seat 3 knocked out under the given rule for what it sees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="sees">What a knocked-out person sees.</param>
    private static MatchState EndingWithThirdOut(MatchState state, KnockedOutSee sees)
    {
        MatchState out3 = KnockoutConsequences.Apply(state.WithSeat(new SeatId(3), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(3));
        return out3 with
        {
            TurnNumber = 30,
            Settings = out3.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30), Humans = out3.Settings.Humans with { KnockedOutSee = sees } },
        };
    }

    /// <summary>Plays a match with a history of turns and battles, for the trials of playback.</summary>
    /// <remarks>
    /// <para>Purpose: A stored state has no history, so this match is played: a marker battle in turn 1, a battle picked after its Ready, quiet turns, a move that brings two sides together, and a marker battle that is left open or, for the finished file, left before the turn limit ends the match.</para>
    /// <para>When to use: By <see cref="WritesTheSampleFiles"/>.</para>
    /// <para>Expected outcome: The file named, with at least five turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The target folder.</param>
    /// <param name="name">The file name without its ending.</param>
    /// <param name="finish">Whether the match is played to its result.</param>
    private async Task PlayHistoryAsync(string folder, string name, bool finish)
    {
        const int MeetingTurn = 5;
        var battles = new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every) { HumanBeatLimit = 20 };
        HexCell first = BattleScenes.Hex(maps.Map);
        HexCell second = BattleScenes.OtherHex(maps.Map);
        HexCell target = maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Plains).Select(hex => hex.Cell).Order().ElementAt(65);
        HexCell start = HexGrid.Disk(target, 1).First(cell => cell != target && maps.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain == TerrainKind.Plains);
        MatchState Prepare(MatchState opening)
        {
            MatchState state = BattleScenes.With(opening, first, 1, UnitType.Infantry, UnitType.Infantry);
            state = BattleScenes.With(state with { Units = [.. state.Units] }, second, 1, UnitType.Infantry, UnitType.Infantry);
            state = BattleScenes.ContestedOn(BattleScenes.ContestedOn(state, first, 2, 2), second, 2, 2);
            state = BattleScenes.With(state, start, 1, UnitType.Infantry, UnitType.Infantry, UnitType.Infantry, UnitType.Armor);
            state = BattleScenes.ContestedOn(state, target, 2, 2, 2);
            return state with { Settings = state.Settings with { Battles = battles, Bonuses = state.Settings.Bonuses with { StartMonth = April }, Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, finish ? MeetingTurn + 1 : 100) } };
        }

        CancellationToken token = TestContext.Current.CancellationToken;
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, maps.Map, token);
        await using (var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 100, seed: 3, store: database, commander: new IdleCommander(), prepare: Prepare))
        {
            await using TestClient client = await harness.ConnectSeatedClientAsync(1);
            await client.WaitForViewAsync(_ => true);
            await FightAsync(harness, client, first, 2);
            for (int turn = 1; turn <= MeetingTurn; turn++)
            {
                ImmutableArray<UnitMove> moves = turn == MeetingTurn
                    ? [.. harness.Match.State.Units.Where(unit => unit.Cell == start && unit.Owner == Owner.Of(harness.Match.State.Seats[0].Id)).Select(unit => new UnitMove(unit.Id, target))]
                    : [];
                await client.SendAsync(new ReadyRequest(turn, OrderSet.Empty with { Moves = moves }));
                await AnswerOffersAsync(harness, client, turn, turn == 1 ? second : null);
            }

            await FightAsync(harness, client, target, 1, !finish);
            if (finish)
            {
                // A last turn that waits for offer answers is not written to the file, so the last turn offers none.
                await client.SendAsync(new OfferBattlesRequest(false));
                await client.SendAsync(new ReadyRequest(MeetingTurn + 1, OrderSet.Empty));
                await harness.Running;
            }
        }

        await database.DisposeAsync();
        string path = Path.Combine(folder, name + ".sqlite");
        File.Copy(database.FilePath, path, true);
        File.Delete(database.FilePath);
    }

    /// <summary>Starts a battle as a marker does, plays some beats and leaves it, or leaves it open.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a marker battle in the history.</para>
    /// <para>When to use: By the history sample.</para>
    /// <para>Expected outcome: The battle has its beats, and is left unless it should stay open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static async Task FightAsync(SessionTestHarness harness, TestClient client, HexCell hex, int beats, bool leaveOpen = false)
    {
        await client.SendAsync(new StartBattleRequest(hex));
        BattleUpdate update = await client.WaitForAsync<BattleUpdate>(found => found.View is not null);
        await PlayBeatsAsync(client, update, beats);
        if (!leaveOpen)
        {
            await client.SendAsync(new ExitBattleRequest());
            await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        }
    }

    /// <summary>Holds each beat of the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a battle its beats.</para>
    /// <para>When to use: While a battle is open.</para>
    /// <para>Expected outcome: The beats are resolved, or the battle ended sooner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static async Task PlayBeatsAsync(TestClient client, BattleUpdate update, int beats)
    {
        for (int played = 0; played < beats && update.View is not null; played++)
        {
            int beat = update.View.Beat;
            await client.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
            update = await client.WaitForAsync<BattleUpdate>(found => found.View?.Beat == beat + 1 || found.Notice is { Ended: true });
        }
    }

    /// <summary>Answers the offers after a turn's Ready, fighting the battle on one hex and ignoring the rest, and waits for the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that waits for offer answers goes on only after them.</para>
    /// <para>When to use: After each Ready.</para>
    /// <para>Expected outcome: The next turn or the end of the match has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static async Task AnswerOffersAsync(SessionTestHarness harness, TestClient client, int turn, HexCell? fight)
    {
        bool fought = false;
        while (true)
        {
            HostMessage message = await client.WaitForAsync<HostMessage>(found => found is BattleOfferUpdate || (found is SeatViewUpdate view && view.View.TurnNumber > turn) || found is MatchEnded);
            if (message is not BattleOfferUpdate offer)
            {
                return;
            }

            HexCell? chosen = !fought && fight is { } hex && offer.Offered.Any(offered => offered.Hex == hex) ? hex : null;
            await client.SendAsync(new BattleChoiceRequest(offer.TurnNumber, chosen));
            if (chosen is not null)
            {
                fought = true;
                BattleUpdate update = await client.WaitForAsync<BattleUpdate>(found => found.View is not null);
                await PlayBeatsAsync(client, update, 1);
                await client.SendAsync(new ExitBattleRequest());
                await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
            }
        }
    }

    /// <summary>Gives no order, so the AI side stays where the sample put it.</summary>
    private sealed class IdleCommander : ICommander
    {
        /// <summary>Gives a plan with no order.</summary>
        /// <remarks>
        /// <para>Purpose: A scripted commander would move the sides apart.</para>
        /// <para>When to use: Whenever the AI side plans.</para>
        /// <para>Expected outcome: An empty plan.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken) => Task.FromResult(new CommanderPlan([], OrderSet.Empty));
    }

    private async Task WriteAsync(string folder, string name, string seatCode, Func<MatchState, MatchState> contest)
    {
        MatchState dealt = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor(seatCode), 1, new SeededRandomSources()).State;
        MatchState opening = dealt with { Settings = dealt.Settings with { Bonuses = dealt.Settings.Bonuses with { StartMonth = April } } };
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, maps.Map, TestContext.Current.CancellationToken);
        database.Store(contest(opening));
        await database.DisposeAsync();
        string target = Path.Combine(folder, name + ".sqlite");
        File.Copy(database.FilePath, target, true);
        File.Delete(database.FilePath);
    }
}
