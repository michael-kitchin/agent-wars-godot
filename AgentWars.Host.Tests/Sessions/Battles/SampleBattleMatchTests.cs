using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Writes match files with contested hexes for trials of the client.</summary>
/// <remarks>
/// <para>Purpose: A trial of battles between computers needs matches that start with two sides on one hex. This test writes them into the folder that <c>AGENT_WARS_SAMPLE_BATTLES</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: Set the variable to a scratch folder and run the test by name. Open a file with the client's <c>load=</c> option.</para>
/// <para>Expected outcome: Match files on the Western Europe map that start in April, when the battle hex has no snow, so a picture of a battle shows its terrain. In the first, seat 2 and the AI side of seat 3 share a hex. In the second, seats 1 and 2 share one, and seat 3 has a unit on the next hex, so it sees the battle. In the third, seat 3 is too far away to see it.</para>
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
