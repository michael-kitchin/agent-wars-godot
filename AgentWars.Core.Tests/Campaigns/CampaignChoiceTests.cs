using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Tests of the sea rules the land campaign needs, the last enemy's home, the posture choice and the campaign target override.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of <c>campaignSeaRules.test.ts</c>, <c>postureChoice.test.ts</c>, <c>campaignTargetOverride.test.ts</c> and the last-enemy home case of <c>campaignLastEnemyTarget.test.ts</c>.</para>
/// <para>When to use: Part of the campaign tests.</para>
/// <para>Expected outcome: Every case gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignChoiceTests
{
    /// <summary>Checks that a sea target expires only when nothing moves toward it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the expiry cases.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeaTargetExpiresOnlyWhenNothingMovesTowardIt()
    {
        var grid = new CampaignFixture();
        Campaign Sea(CampaignApproach? approach = CampaignApproach.Sea, int? launched = null) => new() { Target = grid.Cell("T"), Staging = null, Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = 10, Approach = approach, LiftLaunchedTurn = launched };
        Assert.True(CampaignSeaRules.TargetExpired(Sea(), 21, false, false));
        Assert.False(CampaignSeaRules.TargetExpired(Sea(), 20, false, false));
        Assert.False(CampaignSeaRules.TargetExpired(Sea(), 21, false, true));
        Assert.False(CampaignSeaRules.TargetExpired(Sea(), 21, true, false));
        Assert.False(CampaignSeaRules.TargetExpired(Sea(null), 21, false, false));
        Assert.False(CampaignSeaRules.TargetExpired(Sea(launched: 15), 21, false, false));
    }

    /// <summary>Checks the approach rule.</summary>
    /// <remarks>
    /// <para>Purpose: The approach is sea only with a sea route and no land route within the reach limit.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheApproachIsSeaOnlyWithARouteAndNoLandRouteWithinTheReachLimit()
    {
        Assert.Equal(CampaignApproach.Land, CampaignSeaRules.ApproachFor(12, 8));
        Assert.Equal(CampaignApproach.Land, CampaignSeaRules.ApproachFor(30, 8));
        Assert.Equal(CampaignApproach.Sea, CampaignSeaRules.ApproachFor(31, 8));
        Assert.Equal(CampaignApproach.Land, CampaignSeaRules.ApproachFor(13, null));
        Assert.Equal(CampaignApproach.Land, CampaignSeaRules.ApproachFor(null, null));
        Assert.Equal(CampaignApproach.Sea, CampaignSeaRules.ApproachFor(null, 8));
    }

    /// <summary>Checks which target is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: An expired target is skipped, an active skip carries and an old skip is gone.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's skips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExpiredTargetIsSkippedAndAnActiveSkipCarries()
    {
        var grid = new CampaignFixture();
        var expired = new Campaign { Target = grid.Cell("T"), Staging = null, Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = 10, Approach = CampaignApproach.Sea };
        Campaign carried = expired with { ChosenTurn = 28, Skipped = new CampaignSkip(grid.Cell("S"), 20) };
        Assert.Equal(new CampaignSkip(grid.Cell("T"), 30), CampaignSeaRules.SkipFor(expired, 30, false, false));
        Assert.Equal(new CampaignSkip(grid.Cell("S"), 20), CampaignSeaRules.SkipFor(carried, 30, false, false));
        Assert.Null(CampaignSeaRules.SkipFor(carried, 40, true, false));
        Assert.Null(CampaignSeaRules.SkipFor(null, 40, false, false));
    }

    /// <summary>Checks the posture hold.</summary>
    /// <remarks>
    /// <para>Purpose: The first posture is stored, a change inside the hold is dropped, a change on the sixth turn is stored, repeating keeps the turn, and a reply with no posture changes nothing.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADeclaredPostureIsStoredEchoedOrRefusedUntilTheHoldEnds()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        SeatId seat = workspace.Seat;
        MatchState At(MatchState state, int turn) => state with { TurnNumber = turn };
        StoredPosture? Held(ReplyChoiceResult result) => result.State.Seats.First(candidate => candidate.Id == seat).Memory.Posture;
        MatchState bare = workspace.State.WithSeat(seat, own => own with { Memory = own.Memory with { Posture = null } });

        ReplyChoiceResult first = PostureChoice.Apply(At(bare, 10), seat, Posture.Maritime);
        Assert.True(first.Applied);
        Assert.Empty(first.DropReasons);
        Assert.Equal(new StoredPosture(Posture.Maritime, 10), Held(first));
        Assert.Equal(new StoredPosture(Posture.Maritime, 10), Held(PostureChoice.Apply(At(first.State, 12), seat, Posture.Maritime)));
        ReplyChoiceResult early = PostureChoice.Apply(At(first.State, 15), seat, Posture.Blitz);
        Assert.False(early.Applied);
        Assert.Equal(["posture dropped: you set maritime on turn 10 and may change it from turn 16."], early.DropReasons);
        Assert.Equal(new StoredPosture(Posture.Maritime, 10), Held(early));
        Assert.Equal(new StoredPosture(Posture.Blitz, 16), Held(PostureChoice.Apply(At(first.State, 16), seat, Posture.Blitz)));
        ReplyChoiceResult overland = PostureChoice.Apply(At(bare, 10), seat, Posture.Overland);
        Assert.Equal(new StoredPosture(Posture.Overland, 10), Held(overland));
        Assert.Equal(["posture dropped: you set overland on turn 10 and may change it from turn 16."], PostureChoice.Apply(At(overland.State, 12), seat, Posture.Maritime).DropReasons);
        ReplyChoiceResult none = PostureChoice.ApplyReply(At(bare, 4), seat, null);
        Assert.True(none.Applied);
        Assert.Null(Held(none));
    }

    /// <summary>Checks the last enemy's home.</summary>
    /// <remarks>
    /// <para>Purpose: It is known only when exactly one enemy is left and the match is not scored by city hexes.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastEnemysHomeComesFromTheRosterAndTheRule()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        MatchState state = workspace.State;
        SeatId seat = workspace.Seat;
        SeatId[] others = [.. state.Seats.Select(candidate => candidate.Id).Where(id => id != seat)];
        Assert.True(others.Length >= 2);
        Assert.Null(CampaignLastEnemyTarget.HomeHexes(state, seat));
        MatchState Out(MatchState from, SeatId knocked) => from.WithSeat(knocked, own => own with { Knockout = new SeatKnockout(40, null, [SeatOutReason.NoCityHexes]) });
        MatchState left = others.Skip(1).Aggregate(state, Out);
        ImmutableArray<HexCell> home = state.Seats.First(candidate => candidate.Id == others[0]).Home.Hexes;
        Assert.Equal(home, CampaignLastEnemyTarget.HomeHexes(left, seat));
        MatchState byCityHexes = left with { Settings = left.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 50) } };
        Assert.Null(CampaignLastEnemyTarget.HomeHexes(byCityHexes, seat));
    }

    /// <summary>Checks the campaign target override.</summary>
    /// <remarks>
    /// <para>Purpose: A reachable enemy city is stored as the commander's own, an echo keeps the phase, and bad codes and own cities are dropped.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReachableEnemyCityIsStoredAnEchoKeepsThePhaseAndBadCodesAreDropped()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        GameMap map = workspace.Map;
        SeatId seat = workspace.Seat;
        MatchState state = ConsultPreparation.Prepare(map, workspace.State, seat, true);
        Campaign engine = state.Seats.First(candidate => candidate.Id == seat).Memory.Campaign ?? throw new InvalidOperationException("The seat has no campaign.");
        MapCodes codes = MapCodes.For(map);
        CampaignStateInputs inputs = CampaignObjectiveFlow.InputsFrom(CommanderView.For(map, state, seat));
        Dictionary<HexCell, int> fromForce = CampaignLand.Steps(map, inputs.GroundUnits.Select(unit => unit.Cell), CampaignRules.ReachLimitSteps);
        HexCell other = inputs.Cities.Select(city => city.Cell).Where(cell => cell != engine.Target && fromForce.ContainsKey(cell)).Order().First();

        ReplyChoiceResult chosen = CampaignTargetOverride.Apply(map, state, seat, codes.Code(other));
        Assert.True(chosen.Applied);
        Assert.Empty(chosen.DropReasons);
        Campaign stored = chosen.State.Seats.First(candidate => candidate.Id == seat).Memory.Campaign ?? throw new InvalidOperationException("Not stored.");
        Assert.Equal((other, CampaignSource.Commander, state.TurnNumber), (stored.Target, stored.Source, stored.ChosenTurn));
        Assert.Equal(stored.Staging is null ? CampaignPhase.Assault : CampaignPhase.Assemble, stored.Phase);

        MatchState assaulting = chosen.State.WithSeat(seat, own => own with { Memory = own.Memory with { Campaign = stored with { Phase = CampaignPhase.Assault } } });
        ReplyChoiceResult echo = CampaignTargetOverride.Apply(map, assaulting, seat, codes.Code(other));
        Assert.Empty(echo.DropReasons);
        Assert.Equal(CampaignPhase.Assault, echo.State.Seats.First(candidate => candidate.Id == seat).Memory.Campaign?.Phase);

        HexCell own = state.Control.Where(pair => pair.Value.Seat == seat && map.Hexes[pair.Key].Infrastructure.UrbanCells > 0).Select(pair => pair.Key).Order().First();
        string ownCode = codes.Code(own);
        Assert.Equal([$"campaignTarget dropped: {ownCode} is not a known enemy city."], CampaignTargetOverride.Apply(map, state, seat, ownCode).DropReasons);
        string missing = Enumerable.Range(0, 36 * 36).Select(index => $"{"ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[index / 36]}{"ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[index % 36]}").First(code => !codes.IsValid(code));
        Assert.Equal([$"campaignTarget dropped: {missing} is not a hex code on this map."], CampaignTargetOverride.Apply(map, state, seat, missing).DropReasons);
    }

    /// <summary>Checks that a city the force cannot walk to is dropped when the sea is not allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unreachable case, on the islands match.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's drop texts, for the land-only rule and for the lift rule while no lift route is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityTheForceCannotWalkToIsDropped()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("islands");
        GameMap map = workspace.Map;
        SeatId seat = workspace.Seat;
        MatchState state = workspace.State;
        CampaignStateInputs inputs = CampaignObjectiveFlow.InputsFrom(CommanderView.For(map, state, seat));
        Dictionary<HexCell, int> fromForce = CampaignLand.Steps(map, inputs.GroundUnits.Select(unit => unit.Cell), CampaignRules.ReachLimitSteps);
        HexCell cut = inputs.Cities.Select(city => city.Cell).Where(cell => !fromForce.ContainsKey(cell)).Order().First();
        Assert.Equal(["campaignTarget dropped: no ground unit of yours can reach X1 by land."], CampaignTargetOverride.ApplyTarget(map, state, seat, cut, "X1", false).DropReasons);
        Assert.Equal(["campaignTarget dropped: no ground unit of yours can reach X1 by land or by a campaign lift."], CampaignTargetOverride.ApplyTarget(map, state, seat, cut, "X1", true).DropReasons);
    }
}
