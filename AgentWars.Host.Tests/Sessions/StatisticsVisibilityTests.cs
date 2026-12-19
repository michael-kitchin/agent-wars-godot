using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests which side statistics a client may see.</summary>
/// <remarks>
/// <para>Purpose: A hidden human's numbers must stay on the host during a match, and every side is shown to an observer and after the end.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class StatisticsVisibilityTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Opens a match and adds three captures at turn 2.</summary>
    /// <remarks>
    /// <para>Purpose: The captures name each pair of seats, so a case can see which of them a seat is shown.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The opening state with its turn 1 side rows and the three captures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The seat kinds, one letter per seat: H for human and A for AI.</param>
    private MatchState Open(string kinds)
    {
        MatchState state = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor(kinds), 7, new SeededRandomSources()).State;
        return state with
        {
            Statistics = state.Statistics
                .Put(new HexesTaken(2, new SeatId(2), new SeatId(1), 1))
                .Put(new HexesTaken(2, new SeatId(1), new SeatId(2), 2))
                .Put(new HexesTaken(2, new SeatId(3), new SeatId(1), 3)),
        };
    }

    /// <summary>Lists the seats that have side rows in a history.</summary>
    /// <remarks>
    /// <para>Purpose: The cases compare seat numbers, not whole rows.</para>
    /// <para>When to use: After the history is filtered for a seat.</para>
    /// <para>Expected outcome: The distinct seat numbers in order of first appearance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="history">The history.</param>
    private static int[] Seats(StatisticsHistory history) => [.. history.Sides.Select(row => row.Seat.Number).Distinct()];

    /// <summary>One human and two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The human sees every side.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneHumanAndTwoAiSidesSeeEverything()
    {
        MatchState state = Open("HAA");

        StatisticsHistory seen = StatisticsVisibility.For(state, new SeatId(1), false);

        Assert.Equal(state.Statistics.Sides, seen.Sides);
        Assert.Equal(state.Statistics.Taken, seen.Taken);
    }

    /// <summary>Two humans and one AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Each human gets its own records and the AI's, and not the other human's, until the match ends.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The other human's side and its captures are left out, and all come back at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOfTwoHumansLacksTheOthersRecordsUntilTheMatchEnds()
    {
        MatchState state = Open("HHA");

        Assert.Equal([1, 3], Seats(StatisticsVisibility.For(state, new SeatId(1), false)));
        Assert.Equal([2, 3], Seats(StatisticsVisibility.For(state, new SeatId(2), false)));
        Assert.Equal([1, 2, 3], Seats(StatisticsVisibility.For(state with { Phase = MatchPhase.Ended }, new SeatId(1), false)));
    }

    /// <summary>An observer.</summary>
    /// <remarks>
    /// <para>Purpose: An observer sees every side, even while humans are in the match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverSeesEverything()
    {
        MatchState state = Open("HHA");

        StatisticsHistory seen = StatisticsVisibility.For(state, null, true);

        Assert.Equal(state.Statistics.Sides, seen.Sides);
        Assert.Equal(state.Statistics.Taken, seen.Taken);
    }

    /// <summary>The captures of a hidden human.</summary>
    /// <remarks>
    /// <para>Purpose: A capture by a hidden human would give away its play.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Only the captures whose taker the client may see stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexesTakenByAHiddenHumanAreLeftOut()
    {
        MatchState state = Open("HHA");

        StatisticsHistory seen = StatisticsVisibility.For(state, new SeatId(1), false);

        Assert.Equal([1, 3], seen.Taken.Select(row => row.By.Number));
    }

    /// <summary>A stand-in seat while the match runs.</summary>
    /// <remarks>
    /// <para>Purpose: An observer sees every side except the one that the stand-in plays, and sees it again once the match ends.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The stand-in's rows and captures are missing during the match and back at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverDoesNotSeeTheRowsOfAStandInWhileTheMatchRuns()
    {
        MatchState state = Open("HHA");
        state = state.WithSeat(new SeatId(2), seat => seat with { Kind = SeatKind.Ai, IsStandIn = true });

        StatisticsHistory seen = StatisticsVisibility.For(state, null, true);
        StatisticsHistory after = StatisticsVisibility.For(state with { Phase = MatchPhase.Ended }, null, true);

        Assert.DoesNotContain(2, Seats(seen));
        Assert.DoesNotContain(seen.Taken, row => row.By == new SeatId(2));
        Assert.Contains(2, Seats(after));
    }
}
