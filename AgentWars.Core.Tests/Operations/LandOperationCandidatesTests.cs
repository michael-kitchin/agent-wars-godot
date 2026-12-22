using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the land rows the campaign could turn to, ported from the reference's land candidate tests.</summary>
/// <remarks>
/// <para>Purpose: Proves that the menu lists other cities inside the scoring pool and leaves the current target out, and how the rows fall back to the nearest unit. The matches are the Western Europe start of the exported commander matches.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LandOperationCandidatesTests
{
    /// <summary>A seat with no ground unit gets no land row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the empty case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithNoGroundUnitGetsNoLandRow()
    {
        Placement placed = Placement.Build();
        MatchState bare = placed.State with { Units = [.. placed.State.Units.Where(unit => unit.Owner.Seat != placed.Seat)] };

        Assert.Empty(placed.List(bare, null));
    }

    /// <summary>The menu lists two other cities inside the scoring pool and can still name the current target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the menu case: the current target is left out of the menu, every row is a near city, a far city is never listed, and a named city is listed only when the force reaches it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two land rows, then the named current city, then nothing for the far city.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheMenuListsTwoOtherCitiesAndCanStillNameTheCurrentTarget()
    {
        Placement placed = Placement.Build();
        HexCell current = placed.Near[0];
        MatchState state = placed.WithCampaign(placed.State, current, CampaignApproach.Land);

        ImmutableArray<OperationCandidate> listed = placed.List(state, null);

        Assert.Equal(2, listed.Length);
        Assert.All(listed, row =>
        {
            Assert.Equal(OperationChoiceMethod.Land, row.Method);
            Assert.NotEqual(current, row.Objective);
            Assert.True(row.EtaTurns <= CampaignTargetSelection.MaxLandSteps);
            Assert.Contains(row.Objective, placed.Near);
            Assert.NotEqual(placed.Far, row.Objective);
        });
        Assert.Equal([current], placed.List(state, current).Select(row => row.Objective));
        Assert.Empty(placed.List(state, placed.Far));
    }

    /// <summary>With no city half the force can reach, the rows fall back to the nearest unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fallback case: one unit stands near the cities, so the rows are the cities that unit reaches.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Rows, all of them near cities.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithNoCityHalfTheForceCanReachTheRowsFallBackToTheNearestUnit()
    {
        Placement placed = Placement.Build();

        ImmutableArray<OperationCandidate> listed = placed.List(placed.State, null);

        Assert.NotEmpty(listed);
        Assert.All(listed, row => Assert.Contains(row.Objective, placed.Near));
    }

    /// <summary>With a sea target stored, the rows do not fall back to the nearest unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sea target case: the engine picks a sea target over the fallback when a sea route exists, so the menu must not offer cities one unit can reach.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithASeaTargetStoredTheRowsDoNotFallBackToTheNearestUnit()
    {
        Placement placed = Placement.Build();
        MatchState state = placed.WithCampaign(placed.State, placed.Far, CampaignApproach.Sea);

        Assert.Empty(placed.List(state, null));
    }

    /// <summary>A city only one unit can walk to is not listed when half the force can reach other cities.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the straggler case: with all but one unit at the anchor, the straggler's own reach does not add a city.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Rows that are all near cities, and none for the far city when it is named.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACityOnlyOneUnitCanWalkToIsNotListedWhenHalfTheForceCanReachOthers()
    {
        Placement placed = Placement.Build();
        Dictionary<HexCell, int> nearFar = CampaignLand.Steps(placed.Map, [placed.Far], CampaignRules.ReachLimitSteps);
        HexCell standAt = nearFar.Where(pair => pair.Value <= CampaignTargetSelection.MaxLandSteps).Select(pair => pair.Key).Order()
            .First(cell => placed.Terrain(placed.State).LandUnitCanOccupy(cell));
        HexCell anchor = placed.Anchor;
        MatchUnit[] ground = Placement.Ground(placed.State, placed.Seat);
        Assert.True(ground.Length >= 3, "expected at least three ground units");
        MatchUnit straggler = ground[^1];
        MatchState moved = placed.State with
        {
            Units = [.. placed.State.Units.Select(unit => unit.Id == straggler.Id ? unit with { Cell = standAt } : ground.Any(row => row.Id == unit.Id) ? unit with { Cell = anchor } : unit)],
        };

        ImmutableArray<OperationCandidate> listed = placed.List(moved, null);

        Assert.NotEmpty(listed);
        Assert.All(listed, row => Assert.Contains(row.Objective, placed.Near));
        Assert.Empty(placed.List(moved, placed.Far));
    }

    /// <summary>A force on a hex within the menu range of three enemy cities and the reach limit of a fourth.</summary>
    /// <remarks>
    /// <para>Purpose: The fixture of <c>forceNearThreeCities</c>: one unit of the first seat stands where three cities are inside the scoring pool and one more is farther than the menu cap and inside the reach limit.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The moved state, the near cities and the far city.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no hex fits.</para>
    /// </remarks>
    private sealed record Placement(GameMap Map, MatchState State, SeatId Seat, HexCell Anchor, ImmutableArray<HexCell> Near, HexCell Far)
    {
        /// <summary>Moves one ground unit of the first seat to a hex that has three cities in the menu range and a fourth beyond it.</summary>
        /// <remarks>
        /// <para>Purpose: Searches the exported europe start, with the seat's ground units taken off every city's reach, for a hex that suits the case.</para>
        /// <para>When to use: Called at the start of the case.</para>
        /// <para>Expected outcome: The moved state, the near cities and the far city.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">No hex has three cities in range and another beyond it.</exception>
        public static Placement Build()
        {
            (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
            MatchSeat own = start.Seats[0];
            MatchState bare = start;
            HashSet<HexCell> citySteps = [.. CampaignObjectiveFlow.InputsFrom(CommanderView.For(map, bare, own.Id)).Cities.SelectMany(city => CampaignLand.Steps(map, [city.Cell], CampaignRules.ReachLimitSteps).Keys)];
            HexCell elsewhere = map.Hexes.Values.Where(hex => hex.Terrain != TerrainKind.Water && !citySteps.Contains(hex.Cell)).Select(hex => hex.Cell).Order().First();
            bare = start with { Units = [.. start.Units.Select(unit => unit.Owner.Seat == own.Id && LiftRules.IsGround(unit.Type) && unit.Carrier is null ? unit with { Cell = elsewhere } : unit)] };
            CampaignStateInputs inputs = CampaignObjectiveFlow.InputsFrom(CommanderView.For(map, bare, own.Id));
            List<(HexCell City, Dictionary<HexCell, int> Steps)> fromCities = [.. inputs.Cities.Select(city => (city.Cell, CampaignLand.Steps(map, [city.Cell], CampaignRules.ReachLimitSteps)))];
            HexCell? anchor = null;
            foreach (HexCell hex in fromCities.SelectMany(row => row.Steps.Keys).Distinct().Order())
            {
                int near = 0;
                bool beyond = false;
                foreach ((HexCell _, Dictionary<HexCell, int> steps) in fromCities)
                {
                    if (!steps.TryGetValue(hex, out int distance))
                    {
                        continue;
                    }

                    if (distance <= CampaignTargetSelection.MaxLandSteps)
                    {
                        near++;
                    }
                    else
                    {
                        beyond = true;
                    }
                }

                if (near >= 3 && beyond && new LiftTerrain(AirOperationCandidatesTests.NoUnits(CommanderView.For(map, bare, own.Id))).LandUnitCanOccupy(hex))
                {
                    anchor = hex;
                    break;
                }
            }

            HexCell placedAt = anchor ?? throw new InvalidOperationException("No hex is within 12 of three cities and 13 to 30 of another.");
            MatchState moved = Move(bare, own, placedAt);
            CampaignStateInputs movedInputs = CampaignObjectiveFlow.InputsFrom(CommanderView.For(map, moved, own.Id));
            Dictionary<HexCell, int> reach = CampaignLand.Steps(map, movedInputs.GroundUnits.Select(unit => unit.Cell), CampaignRules.ReachLimitSteps);
            ImmutableArray<HexCell> nearCities = [.. movedInputs.Cities.Select(city => city.Cell).Where(cell => reach.TryGetValue(cell, out int d) && d <= CampaignTargetSelection.MaxLandSteps)];
            HexCell far = movedInputs.Cities.Select(city => city.Cell).First(cell => reach.TryGetValue(cell, out int d) && d > CampaignTargetSelection.MaxLandSteps && d <= CampaignRules.ReachLimitSteps);
            return new Placement(map, moved, own.Id, placedAt, nearCities, far);
        }

        /// <summary>Makes the lift terrain for the seat's own units.</summary>
        /// <remarks>
        /// <para>Purpose: Candidates are listed against that terrain.</para>
        /// <para>When to use: Called by <see cref="List"/>.</para>
        /// <para>Expected outcome: A terrain over the seat's view and units.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The state to read.</param>
        public LiftTerrain Terrain(MatchState state)
        {
            CommanderView view = CommanderView.For(Map, state, Seat);
            return new LiftTerrain(view with { Perspective = view.Perspective with { Units = [.. state.Units.Where(unit => unit.Owner.Seat == Seat)] } });
        }

        /// <summary>Lists the land operation candidates of the seat.</summary>
        /// <remarks>
        /// <para>Purpose: Runs the search from the seat's view.</para>
        /// <para>When to use: Called by the cases to see the rows.</para>
        /// <para>Expected outcome: The candidates, limited to one objective when one is given.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The state to search.</param>
        /// <param name="only">A single objective, or null for all.</param>
        public ImmutableArray<OperationCandidate> List(MatchState state, HexCell? only) =>
            LandOperationCandidates.List(CommanderView.For(Map, state, Seat), Terrain(state), only);

        /// <summary>Stores an assault campaign on a target.</summary>
        /// <remarks>
        /// <para>Purpose: A case checks how a stored campaign changes the candidates.</para>
        /// <para>When to use: Called before <see cref="List"/>.</para>
        /// <para>Expected outcome: A copy of the state with an engine campaign on the target, chosen this turn with the given approach.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The state.</param>
        /// <param name="target">The campaign target.</param>
        /// <param name="approach">The approach of the campaign.</param>
        public MatchState WithCampaign(MatchState state, HexCell target, CampaignApproach approach) =>
            state.WithSeat(Seat, seat => seat with
            {
                Memory = seat.Memory with { Campaign = new Campaign { Target = target, Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = state.TurnNumber, Approach = approach } },
            });

        /// <summary>Lists the ground units of a seat that are not aboard.</summary>
        /// <remarks>
        /// <para>Purpose: The cases move and count the units that can march.</para>
        /// <para>When to use: Called by <see cref="Move"/>.</para>
        /// <para>Expected outcome: The seat's ground units without a carrier.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The state.</param>
        /// <param name="seat">The seat.</param>
        public static MatchUnit[] Ground(MatchState state, SeatId seat) =>
            [.. state.Units.Where(unit => unit.Owner.Seat == seat && LiftRules.IsGround(unit.Type) && unit.Carrier is null)];

        /// <summary>Moves the seat's first ground unit to a hex.</summary>
        /// <remarks>
        /// <para>Purpose: One unit is enough to place a force for the candidate search.</para>
        /// <para>When to use: Called when building the placement.</para>
        /// <para>Expected outcome: A copy of the state with the unit on the hex.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">The seat has no ground unit.</exception>
        /// <param name="state">The state.</param>
        /// <param name="own">The seat.</param>
        /// <param name="cell">The hex to move to.</param>
        public static MatchState Move(MatchState state, MatchSeat own, HexCell cell)
        {
            MatchUnit unit = Ground(state, own.Id)[0];
            return state with { Units = state.Units.Replace(unit, unit with { Cell = cell }) };
        }
    }
}
