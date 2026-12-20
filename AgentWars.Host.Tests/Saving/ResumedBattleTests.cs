using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Loads a match from every saved moment of its battles and plays it on to the same end.</summary>
/// <remarks>
/// <para>Purpose: Proves that a load inside a battle, or while the sides plan the turn that a battle opened, ends where the uninterrupted match ended. The file holds no open offers, so a state between a turn's pause and its end is not stored, and this class checks that none of the points is such a state.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every loaded run ends equal to the uninterrupted one, apart from <see cref="ResumeDifferences.Allowed"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ResumedBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The battle options of a match in which a human fights an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Offers the human a battle against an AI seat and nothing between AI seats.</para>
    /// <para>When to use: In the opening of the human battle tests.</para>
    /// <para>Expected outcome: No AI-only battles, and human against AI battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleSettings HumanVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Checks what every run of this class must show about its stored states.</summary>
    /// <remarks>
    /// <para>Purpose: A file keeps no open offer, and the keeper writes nothing while a turn is held for its battle offers (see <c>SessionKeeperTests.NothingIsStoredWhileOffersAreOpenOrBeforeTheTurnEnds</c>), so no stored state may fall between the pause of a turn and its end. Such a state would hold a turn that was resolved up to melee, which no load could finish. A load also has to carry the battle notes and queues through the turns after the battle, which only shows when the match plays on.</para>
    /// <para>When to use: After recording a run that has a battle.</para>
    /// <para>Expected outcome: Every stored state is in planning, no turn number goes back, and the match played at least two turns past the last stored state that holds a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="run">The recorded run.</param>
    private static void CheckStoredStates(ResumedRun run)
    {
        int turn = 0;
        int lastBattle = 0;
        foreach (StoredOperation operation in run.Operations)
        {
            MatchState state = operation.State;
            Assert.Equal(MatchPhase.Planning, state.Phase);
            Assert.True(state.TurnNumber >= turn, "A stored state went back to an earlier turn.");
            turn = state.TurnNumber;
            if (InBattle(state))
            {
                lastBattle = turn;
            }
        }

        Assert.NotEqual(0, lastBattle);
        Assert.True(turn >= lastBattle + 2, $"The match played to turn {turn.ToString(System.Globalization.CultureInfo.InvariantCulture)}, less than two turns past its last battle on turn {lastBattle.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
    }

    /// <summary>Tells whether a stored state belongs to a battle that is open or waiting.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the points that lie in or around a battle.</para>
    /// <para>When to use: By the point lists of the tests.</para>
    /// <para>Expected outcome: True for an open battle, or for a battle that is chosen and waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The stored state.</param>
    private static bool InBattle(MatchState state) => state.Battle is not null || !state.ChosenBattles.IsDefaultOrEmpty;

    /// <summary>An AI-only battle is loaded at every beat, and while the sides plan the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the states that the host writes at each beat of an AI-only battle, and those with the turn's plans in them.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Points with an open battle at several beats, at least one with the plans of the turn, and no difference at any of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAiOnlyBattleResumesFromEveryBeat()
    {
        var script = new RunScript(maps.Map, "AAA", 3) { Prepare = opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off), 1, 2) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        CheckStoredStates(run);
        int[] points = [.. run.StoredStates().Where(point => run.Operations[point].State.Battle is not null)];

        Assert.True(points.Select(point => run.Operations[point].State.Battle!.Beat).Distinct().Count() >= 3, "The battle did not last three beats.");
        Assert.Contains(points, point => run.Operations[point].State.TurnPlans is not null);
        Assert.Contains(run.Operations, operation => operation.State.TurnNumber == 3);
        Assert.Empty(await run.ResumeAllAsync(points, TestContext.Current.CancellationToken));
    }

    /// <summary>Two humans each fight an AI seat, one at a port, so that one battle waits while the other is open, and the match is loaded at every state around them.</summary>
    /// <remarks>
    /// <para>Purpose: Covers orders in a battle, a cargo slot edit in a battle while the AI sides plan the turn that the battle opened, a second battle that waits, and the planning that follows the battles.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Points with an open battle, with an open battle and a waiting one, with a cargo edit stored, and after both, and no difference at any of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHumanBattleResumesFromEveryBeat()
    {
        MatchState start = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HHA"), 1, new AgentWars.Core.Randomness.SeededRandomSources()).State;
        HexCell port = BattleScenes.PortHex(maps.Map, start);
        HexCell other = BattleScenes.Hex(maps.Map);
        MatchState Prepare(MatchState opening)
        {
            MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = HumanVersusAi } }, port, 1, 3);
            state = BattleScenes.With(state, port, 1, UnitType.Naval, UnitType.Armor, UnitType.Infantry);
            state = BattleScenes.With(state, port, 3, UnitType.Armor);
            return BattleScenes.ContestedOn(state, other, 2, 3).WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 }).WithSeat(new SeatId(2), seat => seat with { Credits = 10_000 });
        }

        var script = new RunScript(maps.Map, "HHA", 5) { Prepare = Prepare, Battles = new PlayerOptions(true, FightUntilTurn: 1) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        CheckStoredStates(run);
        IReadOnlyList<int> stored = run.StoredStates();
        int first = stored.First(point => InBattle(run.Operations[point].State));
        int last = stored.Last(point => InBattle(run.Operations[point].State));
        int[] points = [.. stored.Where(point => point >= first && point <= last + 4)];

        Assert.Contains(points, point => run.Operations[point].State.Battle is not null);
        Assert.True(points.Any(point => run.Operations[point].State is { Battle: not null, ChosenBattles.IsDefaultOrEmpty: false }), string.Join(' ', points.Select(point => $"{point}:{run.Operations[point].State.TurnNumber}{(run.Operations[point].State.Battle is { } b ? "b" + b.Beat + b.Hex : "-")}c{run.Operations[point].State.ChosenBattles.Length}")));
        Assert.Contains(points, point => run.Operations[point].State.Battle?.SubUnits.Any(unit => unit.EmbarkedOn is not null) == true);
        Assert.Contains(points, point => run.Operations[point].State.Battle is null && point > last);
        Assert.Empty(await run.ResumeAllAsync(points, TestContext.Current.CancellationToken));
    }

    /// <summary>A human starts a battle during planning, and the match is loaded before it, inside it, and after it in the same planning.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the battle that a person starts from the map, which the host stores with the planning that came before it and carries on after it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Points before the battle, with it open, and after it ended on the same turn, and no difference at any of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleFromPlanningResumes()
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        var script = new RunScript(maps.Map, "HA", 5)
        {
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, HumanVersusAi, 1, 2).WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 }),
            Battles = new PlayerOptions(true, hex, FightUntilTurn: 1),
        };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        CheckStoredStates(run);
        IReadOnlyList<int> stored = run.StoredStates();
        int opened = stored.First(point => run.Operations[point].State.Battle is not null);
        int ended = stored.First(point => point > opened && run.Operations[point].State.Battle is null);
        int[] points = [.. stored.Where(point => point <= ended + 3 && run.Operations[point].State.TurnNumber == 1)];

        Assert.Contains(points, point => point < opened);
        Assert.True(points.Any(point => run.Operations[point].State is { Battle: not null, TurnNumber: 1 }), string.Join(' ', run.Operations.Select((operation, index) => $"{index}:{operation.State.TurnNumber}{(operation.State.Battle is { } b ? "b" + b.Beat : "-")}")));
        Assert.Contains(points, point => point >= ended);
        Assert.Empty(await run.ResumeAllAsync(points, TestContext.Current.CancellationToken));
    }

    /// <summary>A match is loaded, and the file that the loaded run wrote is loaded again, inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a file that a loaded run wrote loads again, as when a person saves, quits and comes back twice, and that the second load inside a battle still ends where the uninterrupted match ended.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both loads end equal to the uninterrupted run, apart from <see cref="ResumeDifferences.Allowed"/>, which now holds the first record after each load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AResumedMatchResumesAgain()
    {
        var script = new RunScript(maps.Map, "AAA", 3) { Prepare = opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off), 1, 2) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        CheckStoredStates(run);

        ResumeOutcome outcome = await run.ResumeTwiceAsync(0, state => state.Battle is { Beat: 2 }, TestContext.Current.CancellationToken);

        Assert.Empty(outcome.Differences);
        Assert.NotEqual(0, outcome.Compared);
        Assert.Contains(outcome.Trace, line => line.Contains("beat 3", StringComparison.Ordinal));
    }
}
