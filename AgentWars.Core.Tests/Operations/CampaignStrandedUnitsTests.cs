using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the units a campaign lift may carry and the raid reserve, ported from the reference's stranded unit tests.</summary>
/// <remarks>
/// <para>Purpose: Proves which ground units cannot walk to the campaign and when the campaign needs room for its lifts. The two pieces of land are two islands of the Caribbean start.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignStrandedUnitsTests
{
    /// <summary>Units that cannot walk to the campaign are stranded.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the plain case: the home unit walks to the target and the units abroad do not.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The two infantry units and the armor unit abroad.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnitsThatCannotWalkToTheCampaignAreStranded()
    {
        Lands lands = Lands.Build();

        IReadOnlySet<UnitId> stranded = lands.Stranded(lands.Objective, [], new HashSet<UnitId>());

        Assert.Equal(lands.Abroad.Select(unit => unit.Id).Order(), stranded.Order());
    }

    /// <summary>A unit aboard, in an operation, or protected is not stranded.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the exclusion case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No unit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AUnitAboardInAnOperationOrProtectedIsNotStranded()
    {
        Lands lands = Lands.Build();
        MatchUnit aboard = lands.Abroad[0] with { Carrier = lands.Ship.Id };
        lands = lands with { State = lands.State with { Units = lands.State.Units.Replace(lands.Abroad[0], aboard) } };
        Operation naming = new()
        {
            Id = "opponent-op1",
            Method = OperationMethod.Sea,
            Objective = lands.Home,
            Muster = lands.Home,
            Units = [lands.Abroad[1].Id],
            Phase = OperationPhase.Muster,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };

        IReadOnlySet<UnitId> stranded = lands.Stranded(lands.Objective, [naming], new HashSet<UnitId> { lands.Abroad[2].Id });

        Assert.Empty(stranded);
    }

    /// <summary>The staging hex is the waypoint while the campaign assembles.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the staging case: with the staging hex on the island abroad, the home unit is the stranded one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the home unit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheStagingHexIsTheWaypointWhileTheCampaignAssembles()
    {
        Lands lands = Lands.Build();
        Campaign assembling = lands.Objective with { Phase = CampaignPhase.Assemble, Staging = lands.Abroad[0].Cell };

        IReadOnlySet<UnitId> stranded = lands.Stranded(assembling, [], new HashSet<UnitId>());

        Assert.Equal([lands.HomeUnit.Id], stranded);
    }

    /// <summary>No stored campaign means no reserve.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no objective case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoStoredCampaignMeansNoReserve()
    {
        Lands lands = Lands.Build();

        Assert.False(CampaignStrandedUnits.ReserveApplies(lands.View(lands.State), lands.State.Units, [], new HashSet<UnitId>()));
    }

    /// <summary>Two stranded units reserve room for a campaign lift and one does not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reserve case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True with three stranded units, false when two of them are protected.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TwoStrandedUnitsReserveRoomForACampaignLiftAndOneDoesNot()
    {
        Lands lands = Lands.Build();
        MatchState stored = lands.WithCampaign(lands.Objective);

        Assert.True(CampaignStrandedUnits.ReserveApplies(lands.View(stored), stored.Units, [], new HashSet<UnitId>()));
        Assert.False(CampaignStrandedUnits.ReserveApplies(lands.View(stored), stored.Units, [], new HashSet<UnitId> { lands.Abroad[1].Id, lands.Abroad[2].Id }));
    }

    /// <summary>A recent lift cancel holds the reserve off.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cooldown case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False one turn after the cancel, true once the cooldown has passed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARecentLiftCancelHoldsTheReserveOff()
    {
        Lands lands = Lands.Build();
        MatchState recent = lands.WithCampaign(lands.Objective with { LiftCancelledTurn = lands.State.TurnNumber - 1 });
        MatchState old = lands.WithCampaign(lands.Objective with { LiftCancelledTurn = lands.State.TurnNumber - CampaignSeaConstants.LiftCancelCooldownTurns });

        Assert.False(CampaignStrandedUnits.ReserveApplies(lands.View(recent), recent.Units, [], new HashSet<UnitId>()));
        Assert.True(CampaignStrandedUnits.ReserveApplies(lands.View(old), old.Units, [], new HashSet<UnitId>()));
    }

    /// <summary>One unit at home, three units and a ship abroad, and a campaign on a hex at home.</summary>
    /// <remarks>
    /// <para>Purpose: The fixture of the two lands case of the reference.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The units, the objective and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record Lands(GameMap Map, MatchState State, SeatId Seat, HexCell Home, MatchUnit HomeUnit, ImmutableArray<MatchUnit> Abroad, MatchUnit Ship, Campaign Objective)
    {
        /// <summary>Builds the state with one unit at home, three units and a ship abroad, and a campaign on a hex beside home.</summary>
        /// <remarks>
        /// <para>Purpose: Starts from the lift arrangement and replaces its units, so each case works on a known split between home and abroad.</para>
        /// <para>When to use: Called at the start of each case.</para>
        /// <para>Expected outcome: The map, the state at turn 20, the units and an assault campaign chosen by the commander.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">The map has no suitable hexes.</exception>
        public static Lands Build()
        {
            LiftArrangement arranged = LiftArrangement.Build();
            MatchSeat own = arranged.State.Seats.First(seat => seat.Id == arranged.Seat);
            HexCell home = arranged.InfantryHex;
            HexCell abroad = arranged.City;
            MatchUnit homeUnit = LiftArrangement.Placed(own, UnitType.Infantry, 1, home);
            ImmutableArray<MatchUnit> away =
            [
                LiftArrangement.Placed(own, UnitType.Infantry, 2, abroad),
                LiftArrangement.Placed(own, UnitType.Infantry, 3, abroad),
                LiftArrangement.Placed(own, UnitType.Armor, 4, abroad),
            ];
            MatchUnit ship = LiftArrangement.Placed(own, UnitType.Naval, 5, abroad);
            HexCell target = HexGrid.Disk(home, 1).Order().First(cell => cell != home && arranged.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water && CampaignLand.Steps(arranged.Map, [home], 2).ContainsKey(cell));
            Campaign objective = new() { Target = target, Phase = CampaignPhase.Assault, Source = CampaignSource.Commander, ChosenTurn = 1 };
            MatchState state = arranged.State with { Units = [homeUnit, .. away, ship], TurnNumber = 20 };
            return new Lands(arranged.Map, state, arranged.Seat, home, homeUnit, away, ship, objective);
        }

        /// <summary>Finds the units stranded away from a campaign.</summary>
        /// <remarks>
        /// <para>Purpose: Calls the rule with the arranged map, units and seat.</para>
        /// <para>When to use: Called by the cases with different campaigns and active operations.</para>
        /// <para>Expected outcome: The ids of the stranded units.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="objective">The campaign.</param>
        /// <param name="active">The operations that are running.</param>
        /// <param name="protectedIds">Units the rule must leave alone.</param>
        public IReadOnlySet<UnitId> Stranded(Campaign objective, ImmutableArray<Operation> active, IReadOnlySet<UnitId> protectedIds) =>
            CampaignStrandedUnits.StrandedUnitIds(Map, State.Units, Seat, objective, active, protectedIds);

        /// <summary>Stores a campaign in the seat's memory.</summary>
        /// <remarks>
        /// <para>Purpose: A case changes the campaign without rebuilding the units.</para>
        /// <para>When to use: Called before reading the view.</para>
        /// <para>Expected outcome: A copy of the state with the campaign stored.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="objective">The campaign to store.</param>
        public MatchState WithCampaign(Campaign objective) =>
            State.WithSeat(Seat, seat => seat with { Memory = seat.Memory with { Campaign = objective } });

        /// <summary>Makes the seat's view of a state.</summary>
        /// <remarks>
        /// <para>Purpose: The reserve rule reads a view, not the state.</para>
        /// <para>When to use: Called with the states the cases build.</para>
        /// <para>Expected outcome: The view of the arranged map for the seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The state to view.</param>
        public CommanderView View(MatchState state) => CommanderView.For(Map, state, Seat);
    }
}
