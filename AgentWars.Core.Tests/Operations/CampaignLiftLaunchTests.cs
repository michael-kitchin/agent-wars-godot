using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the campaign lift the engine launches, ported from the reference's lift launch tests.</summary>
/// <remarks>
/// <para>Purpose: Proves which ground units the engine ships to a campaign they cannot walk to, with how much force, and what blocks it.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes. The cases that need the turn flow, a cancel command, a posture change or an agreement are in the tests of those parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignLiftLaunchTests
{
    /// <summary>An undefended city gets a lift of four troops on one ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the plain launch case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A sea campaign lift to the city with four units, one ship and a minimum of two.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnUndefendedCityGetsALiftOfFourTroopsOnOneShip()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();

        Operation? lift = Launch(arranged);

        Assert.NotNull(lift);
        Assert.Equal(OperationMethod.Sea, lift.Method);
        Assert.Equal(OperationPurpose.Campaign, lift.Purpose);
        Assert.Equal(arranged.City, lift.Objective);
        Assert.Equal(4, lift.Units.Length);
        Assert.Single(lift.Carriers);
        Assert.Equal(2, lift.MinGroundUnits);
        Assert.Equal(OperationPhase.Muster, lift.Phase);
        Assert.Equal(LiftArrangement.Turn, lift.LaunchedTurn);
    }

    /// <summary>One defender at the target still allows a lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the one-defender case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lift.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OneDefenderAtTheTargetStillAllowsALift() =>
        Assert.NotNull(Launch(LiftArrangement.Build().WithDefenders(LiftArrangement.Build().City, 1).WithCampaign()));

    /// <summary>Enemy units beyond the reinforcer window do not block a lift, and units inside it do.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two reinforcer window cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lift for four units one hop past the window and none for four units on the edge of it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ReinforcersBlockALiftOnlyInsideTheWindow()
    {
        LiftArrangement baseline = LiftArrangement.Build();
        int window = CampaignSeaConstants.LiftReinforcerWindowTurns;

        Assert.NotNull(Launch(baseline.WithDefenders(baseline.RingHex(window + 1), 4).WithCampaign()));
        Assert.Null(Launch(baseline.WithDefenders(baseline.RingHex(window), 4).WithCampaign()));
    }

    /// <summary>A target that needs more than the lift can carry launches nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the heavy target case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No lift for four defenders on the city.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATargetThatNeedsMoreThanTheLiftCanCarryLaunchesNothing()
    {
        LiftArrangement baseline = LiftArrangement.Build();

        Assert.Null(Launch(baseline.WithDefenders(baseline.City, 4).WithCampaign()));
    }

    /// <summary>A recent cancel holds the lift off until the cooldown has passed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cooldown case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No lift one turn short of the cooldown and one lift at it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACancelHoldsOffTheNextLiftUntilTheCooldownHasPassed()
    {
        int cooldown = CampaignSeaConstants.LiftCancelCooldownTurns;

        Assert.Null(Launch(LiftArrangement.Build().WithCampaign(liftCancelledTurn: LiftArrangement.Turn - (cooldown - 1))));
        Assert.NotNull(Launch(LiftArrangement.Build().WithCampaign(liftCancelledTurn: LiftArrangement.Turn - cooldown)));
    }

    /// <summary>No stored campaign launches no lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no objective case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No lift.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoStoredCampaignLaunchesNoLift() => Assert.Null(Launch(LiftArrangement.Build()));

    /// <summary>A stored raid does not use the campaign lift slot.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the raid slot case: a raid that names two infantry units and a ship leaves the other units free for the lift.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One campaign lift that does not name the raid's units.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStoredRaidDoesNotUseTheCampaignLiftSlot()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        ImmutableArray<UnitId> raidUnits = [.. arranged.State.Units.Where(unit => unit.Type == UnitType.Infantry && unit.Owner.Seat == arranged.Seat).Take(2).Select(unit => unit.Id)];
        ImmutableArray<UnitId> raidShip = [.. arranged.State.Units.Where(unit => unit.Type == UnitType.Naval && unit.Owner.Seat == arranged.Seat).Take(1).Select(unit => unit.Id)];
        Operation raid = new()
        {
            Id = "opponent-raid",
            Method = OperationMethod.Sea,
            Objective = arranged.City,
            Muster = arranged.InfantryHex,
            Units = raidUnits,
            Carriers = raidShip,
            Phase = OperationPhase.Muster,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };

        Operation? lift = CampaignLiftLaunch.ForSeat(arranged.View, [raid], new HashSet<UnitId>());

        Assert.NotNull(lift);
        Assert.Equal(OperationPurpose.Campaign, lift.Purpose);
        Assert.Empty(lift.Units.Intersect(raidUnits));
        Assert.Empty(lift.Carriers.Intersect(raidShip));
    }

    /// <summary>A landing hex the seat holds near the target is a campaign lift landing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the landings case: held coastal hexes near the target join the usual landing hexes and nothing else does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The beachhead is listed, and every landing is the beachhead or a usual landing.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHeldHexNearTheTargetIsACampaignLiftLanding()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        var terrain = new LiftTerrain(arranged.View, arranged.State.Units);
        HashSet<HexCell> own = [.. terrain.LandingHexes(arranged.City)];
        Dictionary<HexCell, int> near = CampaignLand.Steps(arranged.Map, [arranged.City], CampaignSeaConstants.LiftLandingMaxSteps);
        HexCell beachhead = near.Keys.Order().First(cell => !own.Contains(cell) && terrain.DebarkLegal(cell) && terrain.ShipCanEnter(cell));
        LiftArrangement held = arranged with { State = arranged.State with { Control = arranged.State.Control.SetItem(beachhead, Owner.Of(arranged.Seat)) } };

        ImmutableArray<HexCell> landings = CampaignLiftLaunch.Landings(held.View, new LiftTerrain(held.View, held.State.Units), arranged.City);

        Assert.Contains(beachhead, landings);
        Assert.All(landings, hex => Assert.True(hex == beachhead || own.Contains(hex)));
    }

    /// <summary>Units that other rules withheld this turn are not shipped by the campaign lift.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the withheld set keeps units out of the lift, as in the reference, where a unit freed from an operation by a new order of its own stays out of every launch of the same turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lift when nothing is withheld, and none when every ground unit of the seat is withheld.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithheldUnitsAreNotShippedByTheCampaignLift()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        HashSet<UnitId> everyGroundUnit = [.. arranged.State.Units.Where(unit => unit.Owner.Seat == arranged.Seat && LiftRules.IsGround(unit.Type)).Select(unit => unit.Id)];

        Assert.NotNull(CampaignLiftLaunch.ForSeat(arranged.View, [], new HashSet<UnitId>()));
        Assert.Null(CampaignLiftLaunch.ForSeat(arranged.View, [], everyGroundUnit));
    }

    /// <summary>An engine target that belongs to a pact partner gets no lift, and a commander target does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports both pact cases of the reference: a city that the partner holds, and one that the seat knows only as the home of the partner.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No lift for the engine and one for the commander, in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="held">True when the partner holds the city.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APactPartnersCityGetsALiftOnlyWhenTheCommanderChoseIt(bool held)
    {
        LiftArrangement pact = LiftArrangement.Build().WithPactOverUnseenCity();
        Assert.DoesNotContain(pact.View.Perspective.Explored, cell => cell == pact.City);
        pact = held ? pact with { State = pact.State with { Control = pact.State.Control.SetItem(pact.City, Owner.Of(pact.Enemy)) } } : pact;

        Assert.Null(Launch(pact.WithCampaign()));
        Assert.NotNull(Launch(pact.WithCampaign(CampaignSource.Commander)));
    }

    /// <summary>Asks for a campaign lift with no operations active and nothing withheld.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases only need the launch result for the plain arrangement.</para>
    /// <para>When to use: Called by the cases.</para>
    /// <para>Expected outcome: The lift operation, or null when none is launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement to launch from.</param>
    private static Operation? Launch(LiftArrangement arranged) => CampaignLiftLaunch.ForSeat(arranged.View, [], new HashSet<UnitId>());
}
