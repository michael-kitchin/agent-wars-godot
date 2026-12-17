using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Memories;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Starting a battle in a match, and keeping a saved one only while it fits.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's session tests for the start of a battle, and its restore checks.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleSessionTests
{
    /// <summary>Moves every unit of both seats into the human seat's home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a hex that both sides stand in, which is what a battle needs.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A state in which the hex holds units of both seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    private static MatchState Contested(BattleWorld world) =>
        world.State with { Units = [.. world.State.Units.Select(unit => unit with { Cell = world.Hex })] };

    /// <summary>Starting a battle sets it and counts it.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that a started battle is on the state with the next id of the turn, counted, and with every human party marked as having fought.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartingABattleSetsItAndCountsIt()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);

        BattleStartResult result = BattleSession.Start(world.Map, state, world.Hex, new SeededRandomSources());

        MatchState started = Assert.IsType<MatchState>(result.State);
        Assert.Equal(BattleId.For(world.Hex, state.TurnNumber, 1), started.Battle?.Id);
        Assert.Equal(1, started.BattlesThisTurn);
        Assert.Contains(new SeatId(1), started.FoughtThisTurn);
        Assert.DoesNotContain(new SeatId(2), started.FoughtThisTurn);
    }

    /// <summary>A second start is refused while a battle runs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a start while a battle is active is refused with the reference's text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASecondStartIsRefusedWhileABattleRuns()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState started = Assert.IsType<MatchState>(BattleSession.Start(world.Map, Contested(world), world.Hex, new SeededRandomSources()).State);

        BattleStartResult second = BattleSession.Start(world.Map, started, world.Hex, new SeededRandomSources());

        Assert.Null(second.State);
        Assert.Equal(BattleSession.AlreadyRunning, second.Refusal);
    }

    /// <summary>A failed placement gives the references text.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that a hex that two sides do not contest is refused with the placement's text, and the state is unchanged.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailedPlacementGivesTheReferencesText()
    {
        BattleWorld world = BattleWorld.Start();

        BattleStartResult result = BattleSession.Start(world.Map, world.State, world.Core[0], new SeededRandomSources());

        Assert.Null(result.State);
        Assert.Equal(BattleStart.NotStrategic, result.Refusal);
    }

    /// <summary>The ai partys callbacks are stashed and cleared for the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the opposing AI seat's callbacks are put away at the start, and that a human lead is not stashed.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAiPartysCallbacksAreStashedAndClearedForTheBattle()
    {
        BattleWorld world = BattleWorld.Start();
        CallbackSubscription callback = new("unit_destroyed", "{}", 1);
        MatchState state = Contested(world).WithSeat(new SeatId(2), seat => seat with { Memory = seat.Memory with { Callbacks = [callback] } });

        MatchState started = Assert.IsType<MatchState>(BattleSession.Start(world.Map, state, world.Hex, new SeededRandomSources()).State);

        SeatCallbacks stashed = Assert.Single(started.CallbackStash?.Seats ?? []);
        Assert.Equal(new SeatId(2), stashed.Seat);
        Assert.Equal([callback], stashed.Callbacks);
        Assert.Empty(started.Seats.First(seat => seat.Id == new SeatId(2)).Memory.Callbacks);
    }

    /// <summary>The cargo links of the fighting parents are captured.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the transport baseline: a link is kept when either its cargo or its carrier is a parent in the battle.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCargoLinksOfTheFightingParentsAreCaptured()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);
        MatchUnit ship = state.Units.First(unit => unit.Owner == world.Human && unit.Id.Type == UnitType.Naval);
        MatchUnit cargo = state.Units.First(unit => unit.Owner == world.Human && unit.Id.Type == UnitType.Infantry);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == cargo.Id ? unit with { Carrier = ship.Id } : unit)] };

        MatchState started = Assert.IsType<MatchState>(BattleSession.Start(world.Map, state, world.Hex, new SeededRandomSources()).State);

        Assert.Contains(new TransportLink(cargo.Id, ship.Id), started.TransportBaseline ?? []);
    }

    /// <summary>A saved battle is kept only while it fits the strategic state.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's restore checks: a saved battle is kept in planning, in its own turn, with every parent present.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASavedBattleIsKeptOnlyWhileItFitsTheStrategicState()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState started = Assert.IsType<MatchState>(BattleSession.Start(world.Map, Contested(world), world.Hex, new SeededRandomSources()).State);
        UnitId parent = started.Battle?.SubUnits[0].Id.Parent ?? default;

        Assert.Same(started.Battle, BattleSession.RestoreIfConsistent(started).Battle);
        Assert.Null(BattleSession.RestoreIfConsistent(started with { TurnNumber = started.TurnNumber + 1 }).Battle);
        Assert.Null(BattleSession.RestoreIfConsistent(started with { Phase = MatchPhase.Resolving }).Battle);
        MatchState missing = BattleSession.RestoreIfConsistent(started with { Units = [.. started.Units.Where(unit => unit.Id != parent)] });
        Assert.Null(missing.Battle);
        Assert.Null(missing.TransportBaseline);
        Assert.Null(missing.CallbackStash);
    }
}
