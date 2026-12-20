using System.Text;
using AgentWars.Core.Battles;
using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Saving;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Plays three human seats with real orders, fights and messages, and checks what each client received against the host's own states.</summary>
/// <remarks>
/// <para>Purpose: The criterion of hidden state needs a match that has sightings, battles, losses and words in it, in process and over sockets, with fog on and off.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: No client received a unit, an amount of credits or a direct message that it may not know.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class HiddenStatePlayTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The credits that each seat starts with, which no other seat has.</summary>
    /// <remarks>
    /// <para>Purpose: Makes each seat's amounts findable in a message.</para>
    /// <para>When to use: In the opening of every match here.</para>
    /// <para>Expected outcome: A number of seven digits for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] StartingCredits = [7_100_001, 7_200_002, 7_300_003];

    /// <summary>Gets the ways to run the match.</summary>
    /// <remarks>
    /// <para>Purpose: Fog on and off, in process and over sockets.</para>
    /// <para>When to use: As data of the test.</para>
    /// <para>Expected outcome: Four rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<bool, bool> Runs => new() { { true, false }, { true, true }, { false, false }, { false, true } };

    /// <summary>The list of public fields agrees with the types.</summary>
    /// <remarks>
    /// <para>Purpose: A field that is added to a public record must be allowed in one place.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePublicFieldListAgreesWithTheTypes() => Assert.Empty(HiddenStateCheck.PublicFieldProblems());

    /// <summary>Three humans play eight turns, and no client receives what it may not know.</summary>
    /// <remarks>
    /// <para>Purpose: The real-play check of the hidden state of units, credits and words.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A sighting, a battle, a direct message and a standing order happened, and every client's messages pass the rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fogOn">Whether fog of war is on.</param>
    /// <param name="overSockets">Whether the clients connect over sockets.</param>
    [Theory]
    [MemberData(nameof(Runs))]
    public async Task NoClientReceivesWhatItMayNotKnow(bool fogOn, bool overSockets)
    {
        MatchState Prepare(MatchState opening)
        {
            MatchState state = BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
            for (int index = 0; index < 3; index++)
            {
                state = state.WithSeat(new SeatId(index + 1), seat => seat with { Credits = StartingCredits[index] });
            }

            return state with { Settings = state.Settings with { FogOfWar = fogOn } };
        }

        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 8, prepare: Prepare, topology: overSockets ? new SocketTopology() : null);
        var transports = new List<RecordingTransport>();
        List<Task> players = [];
        List<SecretWord> words = [];
        for (int number = 1; number <= 3; number++)
        {
            var recording = new RecordingTransport(await harness.ConnectAsync());
            transports.Add(recording);
            SeatId me = new(number);
            SeatId partner = new(number % 3 + 1);
            string word = $"SECRETWORD{number}TO{partner.Number}";
            words.Add(new SecretWord(word, me, partner));
            players.Add(Task.Run(() => ResumablePlayer.PlayAsync(recording, me, maps.Map, harness.Token, new PlayerOptions(true, null, word, partner)), harness.Token));
        }

        await harness.Running;
        await Task.WhenAll(players);

        IReadOnlyList<MatchState> states = harness.Store.States;
        Assert.Contains(states, state => state.Battle is not null);
        Assert.Contains(states, state => !state.StandingOrders.IsEmpty);
        Assert.Contains(states, state => state.Seats.Any(seat => !seat.HireOrders.IsDefaultOrEmpty));
        Assert.Contains(transports.SelectMany(transport => transport.Received), message => message is SeatViewUpdate { View.OtherUnits.IsEmpty: false });
        Assert.Contains(states, state => state.Seats.Any(seat => seat.LastTurn is { } turn && (!turn.Combat.OwnLosses.IsDefaultOrEmpty || !turn.Combat.EnemyLosses.IsDefaultOrEmpty)));
        for (int index = 0; index < 3; index++)
        {
            // By design the whole history of the numbers is sent again when the match ends, and the final view shows everything. The strict rules apply to every message before them.
            IReadOnlyList<HostMessage> received = HiddenStateCheck.BeforeTheEnd([.. transports[index].Received]);
            string[] texts = [.. received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
            SecretWord toMe = words.Single(word => word.To.Number == index + 1);
            Assert.Contains(texts, text => text.Contains(toMe.Text, StringComparison.Ordinal));
            SeatId seat = new(index + 1);
            List<string> leaks = [.. HiddenStateCheck.Leaks(seat, texts, states, words, fogOn), .. HiddenStateCheck.UnitFactLeaks(seat, texts, states)];
            leaks.AddRange(HiddenStateCheck.StatisticsLeaks(seat, [.. received.OfType<StatisticsUpdate>()], states[^1]));
            int played = 0;
            foreach (TurnPlayed turn in received.OfType<TurnPlayed>())
            {
                MatchState? before = states.LastOrDefault(state => state.TurnNumber == turn.Playback.TurnNumber);
                MatchState? after = states.FirstOrDefault(state => state.TurnNumber == turn.Playback.TurnNumber + 1);
                if (before is not null && after is not null)
                {
                    leaks.AddRange(HiddenStateCheck.PlaybackLeaks(maps.Map, seat, turn.Playback, before, after));
                    played++;
                }
            }

            Assert.True(played > 0, "No turn playback was compared.");
            if (seat.Number == 3)
            {
                // The battle is between seats 1 and 2. Seat 3 may see its hex only if fog lets it, and a seat that never does gets a notice at the start and at the end.
                string[] fought = [.. states.Where(state => state.Battle is not null).Select(state => state.Battle!.Id.ToString()).Distinct(StringComparer.Ordinal)];
                bool sees = states.Where(state => state.Battle is not null).Any(state => AgentWars.Core.Fog.SeatPerspective.For(maps.Map, state, seat).Visible.Contains(state.Battle!.Hex));
                BattleUpdate[] updates = [.. received.OfType<BattleUpdate>()];
                Assert.NotEmpty(fought);
                Assert.True(!fogOn || !sees, "With fog on seat 3 was expected not to see the battle hex, so that the rule for a seat outside the battle applies.");
                if (!sees)
                {
                    Assert.NotEmpty(updates);
                    leaks.AddRange(HiddenStateCheck.BattleLeaks(seat, updates, fought.Length));
                }
            }

            Assert.True(leaks.Count == 0, string.Join("\n", leaks));
        }
    }

    /// <summary>The rules find a leak that a made-up message holds.</summary>
    /// <remarks>
    /// <para>Purpose: A check that cannot fail proves nothing, so each implemented rule gets one message that breaks it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One leak for the unit, one for the credits and one for the word, and none for an allowed unit or an own amount.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRulesFindWhatAMadeUpMessageLeaks()
    {
        var seats = SessionTestHarness.SeatsFor("HHH");
        MatchState opening = new HostedMatch(maps.Map, seats, 1, new AgentWars.Core.Randomness.SeededRandomSources()).State
            .WithSeat(new SeatId(2), seat => seat with { Credits = 7_200_002 });
        string foreign = opening.Units.First(unit => unit.Owner == AgentWars.Core.State.Owner.Of(new SeatId(2))).Id.ToString();
        var word = new SecretWord("WORDBETWEENTWOANDTHREE", new SeatId(2), new SeatId(3));

        Assert.Single(HiddenStateCheck.Leaks(new SeatId(1), [$$"""{"otherUnits":[{"id":"{{foreign}}"}]}"""], [opening], [], true), leak => leak.Contains(foreign, StringComparison.Ordinal));
        Assert.Empty(HiddenStateCheck.Leaks(new SeatId(2), [$$"""{"units":[{"id":"{{foreign}}"}]}"""], [opening], [], true));
        Assert.Single(HiddenStateCheck.Leaks(new SeatId(1), ["""{"credits":7200002}"""], [opening], [], true), leak => leak.Contains("7200002", StringComparison.Ordinal));
        Assert.Empty(HiddenStateCheck.Leaks(new SeatId(2), ["""{"credits":7200002}"""], [opening], [], true));
        Assert.Single(HiddenStateCheck.Leaks(new SeatId(1), ["""{"text":"WORDBETWEENTWOANDTHREE"}"""], [opening], [word], true));
        Assert.Empty(HiddenStateCheck.Leaks(new SeatId(3), ["""{"text":"WORDBETWEENTWOANDTHREE"}"""], [opening], [word], true));
    }

    /// <summary>Feeds each new rule one made-up message that breaks it, and one that does not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the rules for facts about a unit, the turn playback, a battle outside sight and the statistics can fail: a rule that never fires would pass every match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each broken message gives one leak that names the problem, and the same message to its owner gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNewRulesFindWhatAMadeUpMessageLeaks()
    {
        var seats = SessionTestHarness.SeatsFor("HHA");
        MatchState opening = new HostedMatch(maps.Map, seats, 1, new AgentWars.Core.Randomness.SeededRandomSources()).State;
        opening = opening with { Settings = opening.Settings with { FogOfWar = true } };
        var two = new SeatId(2);
        var one = new SeatId(1);
        MatchUnit foreignUnit = opening.Units.First(unit => unit.Owner == AgentWars.Core.State.Owner.Of(two));
        string foreign = foreignUnit.Id.ToString();

        string cargo = $$"""{"otherUnits":[{"id":"{{foreign}}","cargo":["h2-i1"]}]}""";
        Assert.Single(HiddenStateCheck.UnitFactLeaks(one, [cargo], [opening]), leak => leak.Contains("cargo", StringComparison.Ordinal));
        Assert.Empty(HiddenStateCheck.UnitFactLeaks(two, [cargo], [opening]));
        Assert.Single(HiddenStateCheck.UnitFactLeaks(one, [$$"""{"unit":"{{foreign}}","isMercenary":true}"""], [opening]));
        Assert.Empty(HiddenStateCheck.UnitFactLeaks(one, [$$"""{"unit":"{{foreign}}","formedTurn":2,"isMercenary":true}"""], [opening]));
        Assert.Empty(HiddenStateCheck.UnitFactLeaks(one, [$$"""{"unit":"{{foreign}}","aboard":[]}"""], [opening]));

        var hidden = new TurnPlayback(1) { Moves = [new PlaybackMove(foreignUnit.Id, foreignUnit.Owner, foreignUnit.Cell, foreignUnit.Cell, [foreignUnit.Cell])] };
        IReadOnlyList<string> playback = HiddenStateCheck.PlaybackLeaks(maps.Map, one, hidden, opening, opening);
        Assert.Contains(playback, leak => leak.Contains(foreign, StringComparison.Ordinal));
        Assert.Empty(HiddenStateCheck.PlaybackLeaks(maps.Map, two, hidden, opening, opening));

        var notice = new BattleUpdate(null, new BattleNotice(AgentWars.Core.State.Owner.Of(one), AgentWars.Core.State.Owner.Of(two), [], false), null);
        var beat = new BattleUpdate(null, null, new AgentWars.Core.Battles.Beats.BeatPlayback());
        Assert.Empty(HiddenStateCheck.BattleLeaks(new SeatId(3), [notice, notice], 1));
        Assert.Single(HiddenStateCheck.BattleLeaks(new SeatId(3), [notice, beat], 1));
        Assert.Single(HiddenStateCheck.BattleLeaks(new SeatId(3), [notice, notice, notice], 1));

        var humanRow = new SideStatistics { Seat = two, TurnNumber = 1, BuiltUnits = new UnitTally(0, 0, 0, 0, 0), MercenaryUnits = new UnitTally(0, 0, 0, 0, 0), Hexes = 1, ProductionPerTurn = 0, StoredPoints = 0, Treasury = 0, UpkeepPerTurn = 0, CostUsd = 0, IsOut = false };
        var rows = new StatisticsUpdate(false) { Sides = [humanRow] };
        Assert.Single(HiddenStateCheck.StatisticsLeaks(one, [rows], opening));
        Assert.Empty(HiddenStateCheck.StatisticsLeaks(two, [rows], opening));
        Assert.Single(HiddenStateCheck.StatisticsLeaks(one, [new StatisticsUpdate(false) { Taken = [new HexesTaken(1, two, one, 1)] }], opening));
    }

    /// <summary>Two humans play beside an AI seat that a fake model leads, and no human receives what the model was told or wrote.</summary>
    /// <remarks>
    /// <para>Purpose: The prompt of a model-led seat, its memory and the direct message that a human wrote to it stay on the host. A human client gets the AI side's public facts only.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The model was asked, wrote a memory and read the human's word, and neither human received a marker of the prompt, the memory or the other human's message to the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoHumanReceivesWhatAModelWasToldOrWrote()
    {
        string memory = "keep production moving";
        string promptMark = "## Unit Status and Threats";
        var prompts = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var calls = new FakeModelCalls((_, request, _) =>
        {
            prompts.Enqueue(string.Join('\n', request.Messages.Select(message => message["content"]?.GetValue<string>() ?? string.Empty)));
            return Task.FromResult(ModelReplies.Answer(request));
        });
        MatchState Prepare(MatchState opening)
        {
            MatchState state = BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
            for (int index = 0; index < 3; index++)
            {
                state = state.WithSeat(new SeatId(index + 1), seat => seat with { Credits = StartingCredits[index] });
            }

            return state with { Settings = state.Settings with { FogOfWar = true } };
        }

        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 5, prepare: Prepare, models: new ModelPlay(calls, new HashSet<int> { 3 }, ConsultMode.EveryTurn, true));
        var transports = new List<RecordingTransport>();
        List<Task> players = [];
        List<SecretWord> words = [new(memory, new SeatId(3), new SeatId(3)), new(promptMark, new SeatId(3), new SeatId(3))];
        for (int number = 1; number <= 2; number++)
        {
            var recording = new RecordingTransport(await harness.ConnectAsync());
            transports.Add(recording);
            SeatId me = new(number);
            SeatId partner = new(number + 1);
            string word = $"SECRETWORD{number}TO{partner.Number}";
            words.Add(new SecretWord(word, me, partner));
            players.Add(Task.Run(() => ResumablePlayer.PlayAsync(recording, me, maps.Map, harness.Token, new PlayerOptions(true, null, word, partner)), harness.Token));
        }

        await harness.Running;
        await Task.WhenAll(players);

        string[] asked = [.. prompts];
        Assert.NotEmpty(asked);
        Assert.Contains(asked, prompt => prompt.Contains(promptMark, StringComparison.Ordinal));
        Assert.Contains(asked, prompt => prompt.Contains("SECRETWORD2TO3", StringComparison.Ordinal));
        Assert.Contains(harness.Store.States, state => state.Seats.First(seat => seat.Id.Number == 3).Memory.Entries.Any(entry => entry.Content.Contains(memory, StringComparison.Ordinal)));
        for (int index = 0; index < 2; index++)
        {
            IReadOnlyList<HostMessage> received = HiddenStateCheck.BeforeTheEnd([.. transports[index].Received]);
            string[] texts = [.. received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
            IReadOnlyList<string> leaks = HiddenStateCheck.Leaks(new SeatId(index + 1), texts, harness.Store.States, words, true);
            Assert.True(leaks.Count == 0, string.Join("\n", leaks));
        }
    }
}
