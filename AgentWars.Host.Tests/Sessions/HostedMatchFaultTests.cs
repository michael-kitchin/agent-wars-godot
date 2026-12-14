using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that a faulty plan of one model-led seat stops neither the match nor the turn.</summary>
/// <remarks>
/// <para>Purpose: Plans are applied and gathered on the session's loop, where an exception would end the match for every seat.</para>
/// <para>When to use: Runs with the host tests. No test reaches a model.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostedMatchFaultTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a match whose second seat a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: The start of each test.</para>
    /// <para>When to use: First in each test.</para>
    /// <para>Expected outcome: A match on turn 1 and the planning of the led seat with more credits than the live state has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (HostedMatch Match, SeatId Led, SeatPlanning Planning) Start()
    {
        SeatId led = new(2);
        var match = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources());
        match.SetLedSeats([led]);
        return (match, led, SeatPlanning.Of(match.State, match.State, led) with { Credits = 12345 });
    }

    /// <summary>A plan that cannot be put into the live state leaves that state as it was.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no part of a faulty plan stays. The missing list of dismissals stands in for any fault, and it is read last.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The same state, and a turn that still resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlanThatCannotBeAppliedChangesNothing()
    {
        (HostedMatch match, SeatId led, SeatPlanning planning) = Start();
        MatchState before = match.State;

        OrderSet committed = match.ApplyAiPlan(led, new ModelPlan(OrderSet.Empty, planning with { Dismissed = default }));

        Assert.Same(before, match.State);
        Assert.Equal(OrderSet.Empty, committed);
        match.Resolve(new Dictionary<SeatId, OrderSet>());
        Assert.Equal(2, match.State.TurnNumber);
    }

    /// <summary>Orders that cannot be gathered cost the seat its orders and not the match its turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the gather at the start of a turn and the step of the operations at its end. A stored operation without a list of units stands in for any fault.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turn resolves, and the rest of the seat's plan is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrdersThatCannotBeGatheredDoNotStopTheTurn()
    {
        (HostedMatch match, SeatId led, SeatPlanning planning) = Start();
        MatchUnit carrier = match.State.Units.First(unit => unit.Owner.Seat == led);
        Operation faulty = new()
        {
            Id = "faulty",
            Method = OperationMethod.Air,
            Objective = carrier.Cell,
            Muster = carrier.Cell,
            Units = default,
            Carriers = [carrier.Id],
            Phase = OperationPhase.Transit,
            Source = OperationSource.Commander,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };

        match.ApplyAiPlan(led, new ModelPlan(OrderSet.Empty, planning with { Memory = planning.Memory with { Operations = [faulty] } }));
        Assert.Equal(12345, match.State.Seats[1].Credits);
        match.Resolve(new Dictionary<SeatId, OrderSet>());

        Assert.Equal(2, match.State.TurnNumber);
    }
}
