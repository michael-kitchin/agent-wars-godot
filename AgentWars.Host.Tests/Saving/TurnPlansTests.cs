using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that a match file keeps the AI sides' plans of a turn that opens with a battle.</summary>
/// <remarks>
/// <para>Purpose: A load in such a battle must not ask the sides again, and must not apply their plans twice.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnPlansTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static bool IsBattleCall(ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    private static MatchState Contested(MapFixture maps, MatchState opening) =>
        BattleSession.Start(maps.Map, BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2), BattleScenes.Hex(maps.Map), new SeededRandomSources()).State
        ?? throw new InvalidOperationException("The battle did not start.");

    /// <summary>Plays a fresh match to the point where both sides have planned, and returns what its file held then.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the stored states of a turn that opened with a battle: one while the sides plan, one after.</para>
    /// <para>When to use: By the tests that load.</para>
    /// <para>Expected outcome: The file states in write order, and the number of turn calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task<(MatchState Waiting, MatchState Planned)> RecordAsync()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int turnCalls = 0;
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (IsBattleCall(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            Interlocked.Increment(ref turnCalls);
            await release.Task.WaitAsync(token);
            return FakeModelCalls.Text(Orders);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, new ModelSessionSetup { Messages = false, TurnLimit = 2, WaitsForObserver = false, Prepare = opening => Contested(maps, opening) });
        await harness.WaitUntilAsync(() => Volatile.Read(ref turnCalls) >= 2);
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.TurnPlans is not null));
        MatchState waiting = harness.Store.States.First(state => state.TurnPlans is not null);
        release.SetResult();
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.TurnPlans is { Seats.Length: 2 } && state.TurnNumber == 1));
        return (waiting, harness.Store.States.First(state => state.TurnPlans is { Seats.Length: 2 } && state.TurnNumber == 1));
    }

    /// <summary>The file holds the state from before the plans while the battle waits, and the plans after.</summary>
    /// <remarks>
    /// <para>Purpose: Each moment is written by the rule that a seat is listed exactly when the written state holds its plan.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An empty list first, with a battle open, then both seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachMomentOfTheTurnIsWrittenByTheRule()
    {
        (MatchState waiting, MatchState planned) = await RecordAsync();

        Assert.Empty(waiting.TurnPlans!.Seats);
        Assert.NotNull(waiting.Battle);
        Assert.Equal(1, waiting.TurnPlans.Turn);
        Assert.Equal([new SeatId(1), new SeatId(2)], planned.TurnPlans!.Seats.Select(entry => entry.Seat));
        Assert.All(planned.TurnPlans.Seats, entry => Assert.True(entry.Model));
    }

    /// <summary>A load in the battle asks no listed seat, and plays the turn on.</summary>
    /// <remarks>
    /// <para>Purpose: A listed seat has its plan back, so no call for the turn is made before the next turn.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Two calls for the turn, both of the next turn. The key is gone from the loaded state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadInABattleAsksNoListedSeat()
    {
        (_, MatchState planned) = await RecordAsync();
        int turnCalls = 0;
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (!IsBattleCall(request))
            {
                Interlocked.Increment(ref turnCalls);
            }

            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        MatchState prepared = LoadedStates.Prepare(maps.Map, planned, [], []);

        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, new ModelSessionSetup { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = _ => prepared });
        await harness.Running.WaitAsync(harness.Token);

        Assert.Equal(2, Volatile.Read(ref turnCalls));
        Assert.Null(harness.Match.State.TurnPlans);
    }

    /// <summary>A load asks the seat that is not listed at once, behind the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: The battle is at its first beat, so the unlisted seat is asked with the gate closed, and the listed seat is not.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The battle waits until the one call for the turn is answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadAsksAnUnlistedSeatBehindTheBattle()
    {
        (_, MatchState planned) = await RecordAsync();
        MatchState back = planned with { Battle = planned.Battle! with { Beat = 1 } };
        MatchState prepared = LoadedStates.Prepare(maps.Map, back with { TurnPlans = back.TurnPlans! with { Seats = [back.TurnPlans.Seats[0]] } }, [], []);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int turnCalls = 0;
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (IsBattleCall(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            Interlocked.Increment(ref turnCalls);
            await release.Task.WaitAsync(token);
            return FakeModelCalls.Text(Orders);
        });

        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, new ModelSessionSetup { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = _ => prepared });
        await harness.WaitUntilAsync(() => Volatile.Read(ref turnCalls) >= 1);

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(1, Volatile.Read(ref turnCalls));
        release.SetResult();
        await harness.WaitUntilAsync(() => harness.Session.Opening.PlanningOpenings >= 1);
    }

    /// <summary>A file without the key loads as before: the sides plan after the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A file from before this key, or one whose battle started in planning, has no plans to bring back.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No call for the turn is made while the battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileWithoutTheKeyLoadsAsBefore()
    {
        (MatchState waiting, _) = await RecordAsync();
        MatchState prepared = LoadedStates.Prepare(maps.Map, waiting with { TurnPlans = null }, [], []);
        bool askedWithBattleOpen = false;
        ModelSessionHarness? holder = null;
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (!IsBattleCall(request) && Volatile.Read(ref holder)?.Match.State.Battle is not null)
            {
                askedWithBattleOpen = true;
            }

            return Task.FromResult(FakeModelCalls.Text(Orders));
        });

        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, new ModelSessionSetup { Messages = false, TurnLimit = 2, WaitsForObserver = false, IsLoaded = true, Prepare = _ => prepared });
        Volatile.Write(ref holder, harness);
        await harness.Running.WaitAsync(harness.Token);

        Assert.False(askedWithBattleOpen);
    }
}
