using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests the turn lifecycle.</summary>
/// <remarks>
/// <para>Purpose: Covers each allowed and refused change, the knockout of a seat, and whole matches of four human seats.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The phases, turn numbers, places and results.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnLifecycleTests
{
    /// <summary>Starts a match of human seats on the test map.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the small size and the given rule.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The map and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State) Start(int seats = 4, VictorySettings? victory = null)
    {
        GameMap map = TestMaps.Create();
        var request = new NewMatchRequest(
            new MatchSettings(GameSize.Small, victory ?? new VictorySettings(VictoryRule.LastSideStanding, null), false), [.. Enumerable.Repeat(new SeatRequest(SeatKind.Human), seats)], 9);
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()));
    }

    /// <summary>Hands every hex of one home to another seat.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for the movement and combat that will do it.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The state with changed control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Hand(MatchState state, int from, int to) => state with
    {
        Control = state.Control.ToImmutableSortedDictionary(pair => pair.Key, pair => state.Seats[from - 1].Home.Hexes.Contains(pair.Key) ? Owner.Of(new SeatId(to)) : pair.Value),
    };

    /// <summary>Plays one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Begins resolution, lets the given change happen, and finishes.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The state after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Turn(MatchState state, GameMap map, Func<MatchState, MatchState>? change = null) =>
        TurnLifecycle.FinishTurn(change is null ? TurnLifecycle.BeginResolution(state) : change(TurnLifecycle.BeginResolution(state)), map);

    /// <summary>Checks the phase and turn number of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the checks of mixed types short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A failed assertion when the phase or the turn differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to check.</param>
    /// <param name="phase">The expected phase.</param>
    /// <param name="turn">The expected turn number.</param>
    private static void Expect(MatchState state, MatchPhase phase, int turn)
    {
        Assert.Equal(phase, state.Phase);
        Assert.Equal(turn, state.TurnNumber);
    }

    /// <summary>A new match plans on turn 1, and a turn without changes goes to the next.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the allowed changes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Planning, Resolving, Planning on turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithoutChangesGoesToTheNext()
    {
        (GameMap map, MatchState state) = Start();

        MatchState resolving = TurnLifecycle.BeginResolution(state);
        MatchState next = TurnLifecycle.FinishTurn(resolving, map);

        Expect(state, MatchPhase.Planning, 1);
        Expect(resolving, MatchPhase.Resolving, 1);
        Expect(next, MatchPhase.Planning, 2);
        Assert.Null(next.Result);
        Assert.All(next.Seats, seat => Assert.True(seat.IsActive));
    }

    /// <summary>Each change from the wrong phase is refused and the message names the phase.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the refused changes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: InvalidOperationException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangesFromTheWrongPhaseAreRefused()
    {
        (GameMap map, MatchState state) = Start();
        MatchState resolving = TurnLifecycle.BeginResolution(state);
        MatchState ended = TurnLifecycle.EndByHost(state);

        Assert.Contains("Resolving", Assert.Throws<InvalidOperationException>(() => TurnLifecycle.BeginResolution(resolving)).Message, StringComparison.Ordinal);
        Assert.Contains("Planning", Assert.Throws<InvalidOperationException>(() => TurnLifecycle.FinishTurn(state, map)).Message, StringComparison.Ordinal);
        Assert.Contains("Resolving", Assert.Throws<InvalidOperationException>(() => TurnLifecycle.EndByHost(resolving)).Message, StringComparison.Ordinal);
        Assert.Contains("Ended", Assert.Throws<InvalidOperationException>(() => TurnLifecycle.BeginResolution(ended)).Message, StringComparison.Ordinal);
        Assert.Contains("Ended", Assert.Throws<InvalidOperationException>(() => TurnLifecycle.FinishTurn(ended, map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A map that is not the match's is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The match names its map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherMapIsRefused()
    {
        (GameMap map, MatchState state) = Start();

        Assert.Throws<ArgumentException>(() => TurnLifecycle.FinishTurn(TurnLifecycle.BeginResolution(state), map with { Profile = map.Profile with { Id = "other" } }));
    }

    /// <summary>A seat whose home goes to a rival is knocked out in seat order and its units turn Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the knockout case through the lifecycle.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 4 out on turn 1 by seat 1 in place 4, with Neutral units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutRunsThroughFinishTurn()
    {
        (GameMap map, MatchState state) = Start();

        MatchState next = Turn(state, map, running => Hand(running, 4, 1));

        MatchSeat fallen = next.Seats[3];
        Assert.False(fallen.IsActive);
        Assert.Equal(1, fallen.Knockout?.Turn);
        Assert.Equal(4, fallen.Place);
        Assert.Equal(new SeatId(1), fallen.Knockout?.By);
        Assert.Equal([SeatOutReason.HomeControl, SeatOutReason.NoCityHexes], fallen.Knockout?.Reasons);
        Assert.All(next.Units.Where(unit => unit.Id.Side == fallen.Code), unit => Assert.Equal(Owner.Neutral, unit.Owner));
        Assert.All(next.Seats.Take(3), seat => Assert.True(seat.IsActive));
        Expect(next, MatchPhase.Planning, 2);
    }

    /// <summary>A whole match of four human seats runs until the last seat wins.</summary>
    /// <remarks>
    /// <para>Purpose: Hands one home after another to a rival.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Places 4, 3, 2 and 1, turn numbers 2, 3, 4, and a win on turn 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAllHumanMatchEndsWithTheLastSeat()
    {
        (GameMap map, MatchState state) = Start();

        state = Turn(state, map, running => Hand(running, 4, 1));
        Expect(state, MatchPhase.Planning, 2);
        Assert.Equal(4, state.Seats[3].Place);
        state = Turn(state, map, running => Hand(running, 3, 2));
        Expect(state, MatchPhase.Planning, 3);
        Assert.Equal(3, state.Seats[2].Place);
        state = Turn(state, map, running => Hand(running, 2, 1));

        Expect(state, MatchPhase.Ended, 4);
        Assert.Equal(new MatchResult(GameEndReason.LastSideStanding, new SeatId(1)), state.Result);
        Assert.Equal([null, 2, 3, 4], state.Seats.Select(seat => seat.Knockout is null ? (int?)null : seat.Place));
        Assert.Equal(1, state.Seats[0].Place);
        Assert.Equal([3, 2, 1], state.Seats.Skip(1).Select(seat => seat.Knockout?.Turn));
    }

    /// <summary>Two seats can fall on the same turn and share a place.</summary>
    /// <remarks>
    /// <para>Purpose: Hands two homes away at once.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both in place 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSeatsFallOnOneTurnAndShareAPlace()
    {
        (GameMap map, MatchState state) = Start();

        MatchState next = Turn(state, map, running => Hand(Hand(running, 3, 1), 4, 2));

        Assert.Equal([3, 3], [next.Seats[2].Place, next.Seats[3].Place]);
        Assert.Equal([next.Seats[2].Knockout?.Turn, next.Seats[3].Knockout?.Turn], [1, 1]);
        Assert.Null(next.Result);
    }

    /// <summary>Under the turn limit rule a limit of 20 ends the match when turn 20 is finished.</summary>
    /// <remarks>
    /// <para>Purpose: Plays 20 quiet turns.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ended on turn 21 with a tie for first and no winner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALimitOfTwentyEndsWhenTurnTwentyIsFinished()
    {
        (GameMap map, MatchState state) = Start(victory: new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 20));

        for (int turn = 1; turn < 20; turn++)
        {
            state = Turn(state, map);
            Assert.Equal(MatchPhase.Planning, state.Phase);
        }

        state = Turn(state, map);

        Expect(state, MatchPhase.Ended, 21);
        Assert.Equal(new MatchResult(GameEndReason.TurnLimit, null), state.Result);
        Assert.All(state.Seats, seat => Assert.Equal(1, seat.Place));
    }

    /// <summary>A host that ends the match ranks the active seats and keeps the turn number.</summary>
    /// <remarks>
    /// <para>Purpose: Gives seat 1 one more city hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ended on turn 1 by EndedByHuman, seat 1 the winner, and places 1, 3 and 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostEndsAMatchWithoutKnockouts()
    {
        (_, MatchState state) = Start(3);
        MatchState ahead = Hand(state, 2, 1);

        MatchState ended = TurnLifecycle.EndByHost(ahead);

        Expect(ended, MatchPhase.Ended, 1);
        Assert.Equal(new MatchResult(GameEndReason.EndedByHuman, new SeatId(1)), ended.Result);
        Assert.Equal([1, 3, 2], ended.Seats.Select(seat => seat.Place));
        Assert.All(ended.Seats, seat => Assert.True(seat.IsActive));
    }
}
