using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the campaign lift through the turn flow, ported from the reference's lift launch tests.</summary>
/// <remarks>
/// <para>Purpose: Proves that the flow stores a lift and records its turn on the campaign, that the next consultation keeps the sea target the lift serves, that a second lift waits while one is stored, that a posture change leaves it running, and that only a lift for the stored target keeps a waiting target from expiring.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes. The cases that need a commander's cancel or a pact are ported with those parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignLiftFlowTests
{
    /// <summary>Runs the operation flow for the seat on a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the match to the turn and lets the operation flow act, as the host does each turn.</para>
    /// <para>When to use: Called once for each simulated turn.</para>
    /// <para>Expected outcome: The state after the flow ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="state">The state to advance.</param>
    /// <param name="turn">The turn number to set first.</param>
    private static MatchState Tick(LiftArrangement arranged, MatchState state, int turn) =>
        OperationTurnFlow.AdvanceForSeat(arranged.Map, state with { TurnNumber = turn }, arranged.Seat);

    /// <summary>Lists the stored campaign lifts of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Cases count how many lifts the flow stored.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: The seat's operations whose purpose is a campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="state">The state to read.</param>
    private static ImmutableArray<Operation> Lifts(LiftArrangement arranged, MatchState state) =>
        [.. state.Seats.First(seat => seat.Id == arranged.Seat).Memory.Operations.Where(operation => operation.PurposeOrRaid == OperationPurpose.Campaign)];

    /// <summary>Reads the campaign stored in the seat's memory.</summary>
    /// <remarks>
    /// <para>Purpose: Cases check what the flow wrote on the campaign, such as the lift's turn.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: The campaign, or null when none is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="state">The state to read.</param>
    private static Campaign? Stored(LiftArrangement arranged, MatchState state) => state.Seats.First(seat => seat.Id == arranged.Seat).Memory.Campaign;

    /// <summary>An undefended city gets a lift of four troops on one ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's lift launch tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One sea lift to the city, and the launch turn on the campaign.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnUndefendedCityGetsALiftOfFourTroopsOnOneShip()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();

        MatchState after = Tick(arranged, arranged.State, LiftArrangement.Turn);

        Operation lift = Assert.Single(Lifts(arranged, after));
        Assert.Equal(OperationMethod.Sea, lift.Method);
        Assert.Equal(arranged.City, lift.Objective);
        Assert.Equal(4, lift.Units.Length);
        Assert.Single(lift.Carriers);
        Assert.Equal(2, lift.MinGroundUnits);
        Assert.Equal(LiftArrangement.Turn, Stored(arranged, after)?.LiftLaunchedTurn);
    }

    /// <summary>The consultation after a launch keeps the sea target the lift serves.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's lift launch tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The campaign names the city, approaches by sea and holds the launch turn.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheConsultationAfterALaunchKeepsTheSeaTargetTheLiftServes()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        MatchState after = Tick(arranged, arranged.State, LiftArrangement.Turn);
        Assert.Single(Lifts(arranged, after));

        Campaign? resolved = Stored(arranged, CampaignObjectiveFlow.ResolveForSeat(arranged.Map, after, arranged.Seat));

        Assert.Equal(arranged.City, resolved?.Target);
        Assert.Equal(CampaignApproach.Sea, resolved?.Approach);
        Assert.Equal(LiftArrangement.Turn, resolved?.LiftLaunchedTurn);
    }

    /// <summary>A second lift is not launched while one is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's lift launch tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One lift after two ticks.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASecondLiftIsNotLaunchedWhileOneIsStored()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();

        MatchState second = Tick(arranged, Tick(arranged, arranged.State, LiftArrangement.Turn), LiftArrangement.Turn + 1);

        Assert.Single(Lifts(arranged, second));
    }

    /// <summary>A posture change leaves a stored campaign lift running.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's lift launch tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same lift with the same units and ships after the posture changed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APostureChangeLeavesAStoredCampaignLiftRunning()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        MatchState launched = Tick(arranged, arranged.State, LiftArrangement.Turn);
        Operation lift = Assert.Single(Lifts(arranged, launched));
        int changeTurn = Postures.MinHoldTurns + 1;

        ReplyChoiceResult change = PostureChoice.Apply(launched with { TurnNumber = changeTurn }, arranged.Seat, Posture.Strangle);

        Assert.True(change.Applied);
        Assert.Equal(Posture.Strangle, change.State.Seats.First(seat => seat.Id == arranged.Seat).Memory.Posture?.Posture);
        Operation kept = Assert.Single(Lifts(arranged, Tick(arranged, change.State, changeTurn)), candidate => candidate.Id == lift.Id);
        Assert.Equal(lift.Units, kept.Units);
        Assert.Equal(lift.Carriers, kept.Carriers);
        Assert.Equal(OperationPurpose.Campaign, kept.Purpose);
    }

    /// <summary>Only a campaign lift for the stored target keeps a waiting sea target from expiring.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's lift launch tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The target stays with a lift for it and goes with a lift for another hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnlyACampaignLiftForTheStoredTargetKeepsAWaitingSeaTargetFromExpiring()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        MatchState waiting = arranged.State with { TurnNumber = LiftArrangement.Turn + 20 };
        Operation Lift(HexCell objective) => new()
        {
            Id = "opponent-op9",
            Method = OperationMethod.Sea,
            Purpose = OperationPurpose.Campaign,
            Objective = objective,
            Muster = arranged.Port,
            Landing = null,
            Units = [new UnitId(arranged.State.Seats[0].Code, UnitType.Infantry, 999)],
            Carriers = [new UnitId(arranged.State.Seats[0].Code, UnitType.Naval, 999)],
            Phase = OperationPhase.Transit,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };
        MatchState WithLift(Operation operation) => waiting.WithSeat(arranged.Seat, seat => seat with { Memory = seat.Memory with { Operations = [operation] } });

        Campaign? kept = Stored(arranged, CampaignObjectiveFlow.ResolveForSeat(arranged.Map, WithLift(Lift(arranged.City)), arranged.Seat));
        Campaign? dropped = Stored(arranged, CampaignObjectiveFlow.ResolveForSeat(arranged.Map, WithLift(Lift(arranged.InfantryHex)), arranged.Seat));

        Assert.Equal(arranged.City, kept?.Target);
        Assert.NotEqual(arranged.City, dropped?.Target);
    }
}
