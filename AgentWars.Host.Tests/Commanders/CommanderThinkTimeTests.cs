using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks the consultations and thinking time that the status board counts.</summary>
/// <remarks>
/// <para>Purpose: The end-of-match standings show each AI seat's consultations and thinking time, worked out from status changes.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Ready counts one consultation and its time, a time-out counts only after a cost, and a stop, a knockout or the built-in commander count nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderThinkTimeTests
{
    /// <summary>The seat that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: One AI seat.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Seat = new(2);

    /// <summary>A board with a clock the test moves, and its queue.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each test read what a client would read.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board, its clock and its queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Rig
    {
        /// <summary>The clock.</summary>
        public ManualTimeProvider Clock { get; } = new();

        /// <summary>The queue.</summary>
        public CommanderNews News { get; } = new();

        /// <summary>The board under test.</summary>
        public CommanderStatusBoard Board { get; }

        /// <summary>Makes the board.</summary>
        public Rig() => Board = new CommanderStatusBoard(News, Clock);

        /// <summary>Reads the newest status of the seat that the queue holds.</summary>
        public CommanderStatus Latest()
        {
            CommanderStatus? last = null;
            while (News.TryRead(out CommanderNewsItem? item))
            {
                if (item!.Kind == CommanderNewsKind.Status && item.Seat == Seat)
                {
                    last = item.Status;
                }
            }

            return last!;
        }
    }

    /// <summary>A planning that ends in Ready counts once, with its time.</summary>
    /// <remarks>
    /// <para>Purpose: The common case.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 1 consultation and 1:30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyCountsOneConsultationAndItsTime()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(90));
        rig.Board.Set(Seat, CommanderState.Ready, true);

        CommanderStatus status = rig.Latest();
        Assert.Equal((1, TimeSpan.FromSeconds(90)), (status.Consultations, status.ThinkTime));
    }

    /// <summary>A time-out with no cost adds time but no consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts a failure only when it cost money.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 0 consultations and the time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATimeOutWithNoCostCountsNoConsultation()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        rig.Board.Set(Seat, CommanderState.TimedOut, true, (3, TimeSpan.FromSeconds(30)));

        CommanderStatus status = rig.Latest();
        Assert.Equal((0, TimeSpan.FromSeconds(30)), (status.Consultations, status.ThinkTime));
    }

    /// <summary>A time-out after a cost counts one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The model was paid, so the consultation happened.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 1 consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATimeOutAfterACostCountsOneConsultation()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Board.AddCost(Seat, 0.05);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        rig.Board.Set(Seat, CommanderState.TimedOut, true, (3, TimeSpan.FromSeconds(10)));

        Assert.Equal(1, rig.Latest().Consultations);
    }

    /// <summary>A stop counts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A player's stop adds no thinking time, as in the reference.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 0 and zero time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStopCountsNothing()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(20));
        rig.Board.Set(Seat, CommanderState.StandingOrders, true);

        CommanderStatus status = rig.Latest();
        Assert.Equal((0, TimeSpan.Zero), (status.Consultations, status.ThinkTime));
    }

    /// <summary>Setting Planning again keeps the first start.</summary>
    /// <remarks>
    /// <para>Purpose: The time must not be counted twice.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The time runs from the first Planning only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanningSetTwiceCountsFromTheFirstStart()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(40));
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(20));
        rig.Board.Set(Seat, CommanderState.Ready, true);

        CommanderStatus status = rig.Latest();
        Assert.Equal((1, TimeSpan.FromSeconds(60)), (status.Consultations, status.ThinkTime));
    }

    /// <summary>Two finished consultations add up.</summary>
    /// <remarks>
    /// <para>Purpose: The counts grow over turns.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 2 consultations and the sum of the times.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ConsultationsAddUp()
    {
        var rig = new Rig();
        foreach (int seconds in new[] { 30, 45 })
        {
            rig.Board.Set(Seat, CommanderState.Planning, true);
            rig.Clock.Advance(TimeSpan.FromSeconds(seconds));
            rig.Board.Set(Seat, CommanderState.Ready, true);
        }

        CommanderStatus status = rig.Latest();
        Assert.Equal((2, TimeSpan.FromSeconds(75)), (status.Consultations, status.ThinkTime));
    }

    /// <summary>A scripted seat that goes to Ready counts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in commander never plans with a model.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: 0 and zero time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABuiltInSeatCountsNothing()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.BuiltIn, false);
        rig.Clock.Advance(TimeSpan.FromSeconds(20));
        rig.Board.Set(Seat, CommanderState.Ready, false);

        CommanderStatus status = rig.Latest();
        Assert.Equal((0, TimeSpan.Zero), (status.Consultations, status.ThinkTime));
    }

    /// <summary>A knockout during planning counts nothing and forgets the starting cost.</summary>
    /// <remarks>
    /// <para>Purpose: No entry may outlive its planning.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Nothing counted for the knockout, and a later time-out counts only its own cost rise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutCountsNothingAndALaterPlanningCountsItsOwnCost()
    {
        var rig = new Rig();
        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Board.AddCost(Seat, 0.10);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        rig.Board.Set(Seat, CommanderState.Out, true);
        Assert.Equal(0, rig.Latest().Consultations);

        rig.Board.Set(Seat, CommanderState.Planning, true);
        rig.Clock.Advance(TimeSpan.FromSeconds(5));
        rig.Board.Set(Seat, CommanderState.TimedOut, true, (4, TimeSpan.FromSeconds(5)));

        Assert.Equal(0, rig.Latest().Consultations);
    }
}
