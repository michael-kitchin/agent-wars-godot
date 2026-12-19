using System.Text;
using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
            HostMessage[] received = [.. transports[index].Received];
            int ending = received.Count(message => message is StatisticsUpdate { IsRestart: true }) >= 2 ? Array.FindLastIndex(received, message => message is StatisticsUpdate { IsRestart: true }) : received.Length;
            string[] texts = [.. received.Take(ending).Where(message => message is not MatchEnded).Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
            SecretWord toMe = words.Single(word => word.To.Number == index + 1);
            Assert.Contains(texts, text => text.Contains(toMe.Text, StringComparison.Ordinal));
            IReadOnlyList<string> leaks = HiddenStateCheck.Leaks(new SeatId(index + 1), texts, states, words, fogOn);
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
}
