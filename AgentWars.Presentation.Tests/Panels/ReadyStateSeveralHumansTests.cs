using AgentWars.Core.Seats;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the Ready button when several people, stand-ins and absent seats play.</summary>
/// <remarks>
/// <para>Purpose: Checks the Ready button when several people, stand-ins and absent seats play.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReadyStateSeveralHumansTests
{
    /// <summary>Builds a seat's readiness.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A present seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SeatReadiness Seat(int number, SeatKind kind, bool ready = false) => new(new SeatId(number), kind, ready, false);

    /// <summary>Builds an input for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An input whose viewer is seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ReadyInput Input(params SeatReadiness[] seats) => new() { Seats = [.. seats], Viewer = new SeatId(1) };

    /// <summary>The viewer waits on a stand-in like on an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer waits on a stand-in like on an AI commander.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInSeatCountsAsACommanderThatPlansAndNotAHumanWhoHasYetToPressReady()
    {
        ReadyState state = ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Human) with { IsStandIn = true }) with { Planning = new PlanningClock(1, 3) });
        Assert.Equal(ReadyMode.AiThinking, state.Mode);
        Assert.Equal("AI: 00:03 (x1)", state.Label);
        Assert.False(state.IsEnabled);
    }

    /// <summary>Only present people count in "of humans".</summary>
    /// <remarks>
    /// <para>Purpose: Only present people count in "of humans".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCountOfReadyHumansLeavesOutStandInsAndAbsentSeats()
    {
        ReadyState state = ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Human, true), Seat(3, SeatKind.Human) with { IsStandIn = true, IsReady = true }, Seat(4, SeatKind.Human) with { Presence = SeatPresence.Away }, Seat(5, SeatKind.Human) with { Presence = SeatPresence.Vacant }));
        Assert.Equal(ReadyMode.Ready, state.Mode);
        Assert.Equal("1 of 2 ready", state.SecondLine);
    }

    /// <summary>After the viewer is ready only people who are there are waited for.</summary>
    /// <remarks>
    /// <para>Purpose: After the viewer is ready only people who are there are waited for.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAwaySeatDoesNotHoldUpTheViewerAfterReady()
    {
        ReadyState away = ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Human) with { Presence = SeatPresence.Away }));
        Assert.Equal(ReadyMode.Resolving, away.Mode);
        ReadyState present = ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Human), Seat(3, SeatKind.Human)));
        Assert.Equal(ReadyMode.Unready, present.Mode);
        Assert.Equal("Waiting on 2", present.SecondLine);
    }

    /// <summary>An observer can start the turn once the stand-in is done and the absent seat is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: An observer can start the turn once the stand-in is done and the absent seat is ignored.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverWaitsForAStandInAndNotForAnAbsentPerson()
    {
        ReadyInput waiting = new() { Seats = [Seat(1, SeatKind.Human) with { IsStandIn = true }, Seat(2, SeatKind.Human) with { Presence = SeatPresence.Vacant }], Planning = new PlanningClock(1, 0) };
        Assert.Equal(ReadyMode.AiThinking, ReadyState.Of(waiting).Mode);
        ReadyInput done = new() { Seats = [Seat(1, SeatKind.Human, true) with { IsStandIn = true }, Seat(2, SeatKind.Human) with { Presence = SeatPresence.Vacant }] };
        Assert.Equal(ReadyMode.NextTurn, ReadyState.Of(done).Mode);
        Assert.True(ReadyState.Of(done).IsEnabled);
    }

    /// <summary>One human and AI seats give the old words.</summary>
    /// <remarks>
    /// <para>Purpose: One human and AI seats give the old words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASoloMatchReadsAsBefore()
    {
        ReadyState state = ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai, true)) with { Planning = new PlanningClock(1, 0) });
        Assert.Equal(ReadyMode.AiThinking, state.Mode);
        ReadyState ready = ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai, true)));
        Assert.Equal(ReadyMode.Ready, ready.Mode);
        Assert.Null(ready.SecondLine);
    }
}
