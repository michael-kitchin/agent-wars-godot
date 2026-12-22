using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests that each flow that plans operations ignores an enemy unit that the seat does not see, and counts the same unit in sight.</summary>
/// <remarks>
/// <para>Purpose: The campaign lift, the sea routes of the campaign, the posture fit, the facts of a running operation and a model's air launch read only the units in sight. Each flow is tried with the defender hidden by fog, where the result equals the result with no defender, and with the defender in sight, where it does not.</para>
/// <para>When to use: Part of the operation tests. The candidate list and the engine's launch have their own tests in <see cref="OperationTurnFlowTests"/>.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnseenDefenderFlowTests
{
    private const int Defenders = 4;

    private static LiftArrangement Fogged(LiftArrangement source)
    {
        ImmutableSortedDictionary<HexCell, HexIntel> explored = source.Map.Hexes.Keys.ToImmutableSortedDictionary(cell => cell, _ => new HexIntel(false, 1));
        MatchState state = source.State with { Settings = source.State.Settings with { FogOfWar = true } };
        return source with { State = state.WithSeat(source.Seat, seat => seat with { Intel = seat.Intel with { Hexes = explored } }) };
    }

    private static LiftArrangement Arranged(bool defended, bool fog)
    {
        LiftArrangement bare = LiftArrangement.Build().WithCampaign();
        LiftArrangement arranged = defended ? bare.WithDefenders(bare.City, Defenders) : bare;
        return fog ? Fogged(arranged) : arranged;
    }

    /// <summary>A campaign lift is launched against a target whose defenders the seat cannot see, and not against one whose defenders it sees.</summary>
    /// <remarks>
    /// <para>Purpose: The lift counts the defenders within 2 hexes of its objective to size its force.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: With four defenders hidden the lift equals the lift against an empty city. With them in sight the lift is not launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACampaignLiftIgnoresDefendersOutOfSight()
    {
        LiftArrangement bare = Arranged(false, false);
        LiftArrangement hidden = Arranged(true, true);
        LiftArrangement seen = Arranged(true, false);
        Assert.DoesNotContain(hidden.View.Units, unit => unit.Cell == hidden.City);
        Assert.Contains(seen.View.Units, unit => unit.Cell == seen.City);

        Operation? without = CampaignLiftLaunch.ForSeat(bare.View, [], new HashSet<UnitId>());
        Operation? unseen = CampaignLiftLaunch.ForSeat(hidden.View, [], new HashSet<UnitId>());

        Assert.NotNull(without);
        Assert.NotNull(unseen);
        Assert.Equal(without.Units, unseen.Units);
        Assert.Equal(without.MinGroundUnits, unseen.MinGroundUnits);
        Assert.Null(CampaignLiftLaunch.ForSeat(seen.View, [], new HashSet<UnitId>()));
    }

    /// <summary>The sea routes of the campaign leave out a city whose defenders are in sight, and keep one whose defenders are not.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="CampaignSeaFlow.RoutesFor"/> sizes the lift and counts the defenders and reinforcers of each city from the units in sight.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The routes with the defenders hidden equal the routes with no defender, and the city has no route with them in sight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCampaignSeaRoutesIgnoreDefendersOutOfSight()
    {
        IReadOnlyDictionary<HexCell, CampaignSeaRoute> Routes(LiftArrangement arranged)
        {
            Dictionary<HexCell, int> fromForce = CampaignLand.Steps(arranged.Map, [arranged.InfantryHex], CampaignRules.ReachLimitSteps);
            return CampaignSeaFlow.RoutesFor(new CampaignSeaFlowInput
            {
                Map = arranged.Map,
                State = arranged.State,
                Seat = arranged.Seat,
                Cities = [.. CampaignObjectiveFlow.KnownCitiesFor(arranged.View, ImmutableHashSet<SeatId>.Empty)],
                LandStepsFromForce = fromForce,
                ForceLandStepsByCity = new Dictionary<HexCell, int>(),
            });
        }

        IReadOnlyDictionary<HexCell, CampaignSeaRoute> without = Routes(Arranged(false, false));
        IReadOnlyDictionary<HexCell, CampaignSeaRoute> hidden = Routes(Arranged(true, true));
        IReadOnlyDictionary<HexCell, CampaignSeaRoute> seen = Routes(Arranged(true, false));

        LiftArrangement city = Arranged(false, false);
        Assert.True(without.ContainsKey(city.City));
        Assert.Equal(without.OrderBy(pair => pair.Key).ToArray(), hidden.OrderBy(pair => pair.Key).ToArray());
        Assert.False(seen.ContainsKey(city.City));
    }

    /// <summary>The posture fit counts the enemy garrison in sight and not the one that fog hides.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing says how many ground units each enemy holds at home, which the seat must not learn from a unit it cannot see.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The garrison of the enemy is 0 with the four defenders hidden and 4 with them in sight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePostureFitCountsOnlyTheGarrisonInSight()
    {
        static int Garrison(LiftArrangement arranged) => PostureFit.Report(arranged.View).Rows.Single(row => row.Seat == arranged.Enemy).Facts.Garrison;

        Assert.Equal(0, Garrison(Arranged(true, true)));
        Assert.Equal(Defenders, Garrison(Arranged(true, false)));
    }

    /// <summary>The facts of a running lift do not change with a defender that is out of sight.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="OperationFactsBuilder.Build"/> reads the terrain and the units of the view to choose the landing and the port, so an unseen unit must change none of them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The facts with the defenders hidden equal the facts with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFactsOfARunningLiftIgnoreDefendersOutOfSight()
    {
        LiftArrangement bare = Arranged(false, false);
        Operation lift = CampaignLiftLaunch.ForSeat(bare.View, [], new HashSet<UnitId>())!;
        LiftArrangement hidden = Arranged(true, true);

        OperationFacts without = OperationFactsBuilder.Build(bare.View, lift);
        OperationFacts unseen = OperationFactsBuilder.Build(hidden.View, lift);

        Assert.Equal(without.ObjectiveHasEnemyUnit, unseen.ObjectiveHasEnemyUnit);
        Assert.Equal(without.ObjectiveIsEnemyCity, unseen.ObjectiveIsEnemyCity);
        Assert.Equal(without.UnitHex, unseen.UnitHex);
        Assert.Equal(without.ChooseLanding(lift.Objective, null), unseen.ChooseLanding(lift.Objective, null));
        Assert.Equal(without.ChooseReturnPort(bare.Port), unseen.ChooseReturnPort(bare.Port));
        Assert.False(unseen.ObjectiveHasEnemyUnit);
        Assert.True(OperationFactsBuilder.Build(Arranged(true, false).View, lift).ObjectiveHasEnemyUnit);
    }

    /// <summary>A model that names an air launch against a city with a hidden defender gets the launch, and against a seen defender gets the refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reply path of an air launch in step with the candidate list: it refuses a city only for a defender that the seat sees.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: With the defender hidden one launch is applied and no reason is given. With it in sight no launch is applied and the reason says the city is defended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirLaunchNamedByAModelAgainstAHiddenDefenderIsApplied()
    {
        AirOperationCandidatesTests.Field field = AirOperationCandidatesTests.Field.Build();
        HexCell[] cities = [.. HexGrid.Disk(field.Second, CombatValues.AirStrikeRange).Where(cell => field.Map.Hexes.ContainsKey(cell) && cell != field.Second && cell != field.Airport
            && HexRange.IsWithin(field.Second, cell, CombatValues.AirStrikeRange) && !HexRange.IsWithin(field.Airport, cell, CombatValues.AirStrikeRange)).Order().Prepend(field.FarCity)];
        foreach (HexCell city in cities)
        {
            (int appliedHidden, ImmutableArray<string> hiddenReasons, bool hiddenInSight) = Name(field, city, fog: true);
            if (hiddenInSight || appliedHidden == 0)
            {
                continue;
            }

            (int appliedSeen, ImmutableArray<string> seenReasons, bool seenInSight) = Name(field, city, fog: false);
            Assert.True(seenInSight);
            Assert.Equal(1, appliedHidden);
            Assert.Empty(hiddenReasons);
            Assert.Equal(0, appliedSeen);
            Assert.Contains("is defended, and an air drop needs an empty, unfortified city.", Assert.Single(seenReasons), StringComparison.Ordinal);
            return;
        }

        Assert.Fail("No city of the field is out of sight and open to an air drop.");
    }

    private static (int Applied, ImmutableArray<string> Reasons, bool InSight) Name(AirOperationCandidatesTests.Field field, HexCell city, bool fog)
    {
        MatchState state = field.Arrange(city, infantry: [field.Two], extraAirports: [field.Second], defenders: [city]);
        if (fog)
        {
            ImmutableSortedDictionary<HexCell, HexIntel> explored = field.Map.Hexes.Keys.ToImmutableSortedDictionary(cell => cell, _ => new HexIntel(false, 1));
            state = (state with { Settings = state.Settings with { FogOfWar = true } }).WithSeat(field.Seat, seat => seat with { Intel = seat.Intel with { Hexes = explored } });
        }
        else
        {
            state = state with { Settings = state.Settings with { FogOfWar = false } };
        }

        var workspace = new ConsultWorkspace(field.Map, ConsultPreparation.Prepare(field.Map, state, field.Seat, true), field.Seat);
        string code = workspace.View.Codes.Code(city);
        (int applied, ImmutableArray<string> reasons) = OperationCommandApplication.Apply(workspace, [new OperationCommand.LaunchObjective(code, OperationChoiceMethod.Air)], [], new HashSet<string>());
        return (applied, reasons, workspace.View.Units.Any(unit => unit.Owner.Seat != field.Seat && unit.Cell == city));
    }
}
