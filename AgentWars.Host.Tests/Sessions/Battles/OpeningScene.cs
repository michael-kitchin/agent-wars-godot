using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Builds the matches of the tests that open a turn with an offered battle.</summary>
/// <remarks>
/// <para>Purpose: Gives every such test the same opening: a battle between seats 1 and 2 on the first hex, and, when asked, a second one that waits on another hex.</para>
/// <para>When to use: By the turn opening tests, handover tests and plan tests.</para>
/// <para>Expected outcome: A setup and a running harness whose call log reads the live board.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OpeningScene
{
    /// <summary>Settings that offer every battle with a human.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a human start and fight battles.</para>
    /// <para>When to use: In every scene.</para>
    /// <para>Expected outcome: A fixed value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Builds the setup of a scene.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a battle at the start, notes the opening state for the log and, when asked, queues a second battle.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A setup with no observer wait and the given options.</para>
    /// <para>Exceptions: Invalid operation when the battle does not start.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="second">Whether a second battle waits behind the first, between the same two seats.</param>
    /// <param name="turnLimit">The turn limit.</param>
    /// <param name="template">A setup to take the other values from, or null.</param>
    /// <param name="fighters">The seats of the opening battle, or null for the first two.</param>
    /// <param name="credits">The credits that every seat starts with, so that a plan can hire.</param>
    /// <param name="restored">Whether the opening state is a loaded one whose key says that the battle opened the turn, with no plan yet.</param>
    public static ModelSessionSetup Setup(MapFixture maps, OpeningCalls calls, bool second = false, int turnLimit = 2, ModelSessionSetup? template = null, int[]? fighters = null, bool restored = false, int credits = 0)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(calls);
        HexCell other = BattleScenes.OtherHex(maps.Map);
        return (template ?? new ModelSessionSetup()) with
        {
            Messages = template?.Messages ?? false,
            TurnLimit = turnLimit,
            WaitsForObserver = false,
            Prepare = opening =>
            {
                opening = credits > 0 ? opening with { Seats = [.. opening.Seats.Select(seat => seat with { Credits = credits })] } : opening;
                calls.State = opening;
                MatchState contested = BattleScenes.Contested(maps.Map, opening, Every, fighters ?? [1, 2]);
                if (second)
                {
                    contested = BattleScenes.ContestedOn(contested, other, fighters ?? [1, 2]);
                }

                MatchState fighting = BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State
                    ?? throw new InvalidOperationException("The battle did not start.");
                fighting = restored ? fighting with { TurnPlans = new TurnPlans(1, []) } : fighting;
                calls.InitialBeat = fighting.Battle?.Beat;
                return second ? fighting with { ChosenBattles = [other] } : fighting;
            },
        };
    }

    /// <summary>Starts a harness for a scene and connects its log to the live board.</summary>
    /// <remarks>
    /// <para>Purpose: Saves each test the wiring of the log.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A running harness.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    /// <param name="seatCode">The seats, as H and A letters.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="setup">The setup.</param>
    public static ModelSessionHarness Start(MapFixture maps, string seatCode, OpeningCalls calls, ModelSessionSetup setup)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(calls);
        ModelSessionHarness? holder = null;
        calls.Live = () => Volatile.Read(ref holder) is { } harness ? (harness.Match.State.TurnNumber, harness.Match.State.Battle?.Beat) : (1, calls.InitialBeat);
        var created = new ModelSessionHarness(maps.Map, seatCode, calls.Calls, setup);
        Volatile.Write(ref holder, created);
        return created;
    }

    /// <summary>Waits for a condition, and says what the session was doing when it does not come.</summary>
    /// <remarks>
    /// <para>Purpose: A test that never gets its condition would otherwise hang for minutes without a word.</para>
    /// <para>When to use: In the place of a plain wait in the opening tests.</para>
    /// <para>Expected outcome: Returns when the condition holds.</para>
    /// <para>Exceptions: Timeout exception, with the call log and the battle's state, after twenty seconds.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="what">What the test waits for.</param>
    /// <param name="condition">The condition.</param>
    /// <param name="more">Adds what the test knows, read only when the wait fails.</param>
    public static async Task UntilAsync(ModelSessionHarness harness, OpeningCalls calls, string what, Func<bool> condition, Func<string>? more = null)
    {
        ArgumentNullException.ThrowIfNull(harness);
        ArgumentNullException.ThrowIfNull(calls);
        try
        {
            await harness.WaitUntilAsync(condition).WaitAsync(TimeSpan.FromSeconds(20));
        }
        catch (TimeoutException)
        {
            throw new TimeoutException($"Waiting for {what}. Calls: {string.Join(", ", calls.Log)}. Battle beat: {harness.Match.State.Battle?.Beat}. Turn: {harness.Match.State.TurnNumber}. Planning openings: {harness.Session.Opening.PlanningOpenings}. Gate closed: {harness.Session.Opening.WaitsForTurnPlans}. {more?.Invoke()}");
        }
    }
}
