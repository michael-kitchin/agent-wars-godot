using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Checks the cases of the reference's tests that need a pact partner.</summary>
/// <remarks>
/// <para>Purpose: Pins who counts as a pact partner and what the campaign, the operations and the posture lines do about one.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case gives the reference's result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PactPartnerTests
{
    /// <summary>The commander of the made-up pact rows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat that records each agreement.</para>
    /// <para>When to use: In every case that builds agreements.</para>
    /// <para>Expected outcome: The first AI seat of a four-seat match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Own = new(2);

    /// <summary>The counterpart of the made-up pact rows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat that the commander agrees with.</para>
    /// <para>When to use: In every case that builds agreements.</para>
    /// <para>Expected outcome: The second AI seat of a four-seat match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Partner = new(3);

    /// <summary>Builds a match on turn 10 that holds the given agreements.</summary>
    /// <remarks>
    /// <para>Purpose: The partner cases share the turn and the seats.</para>
    /// <para>When to use: By the partner cases.</para>
    /// <para>Expected outcome: A four-seat match with the agreements stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The agreements.</param>
    private static MatchState StateWith(params SideAgreement[] rows)
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        return state with { TurnNumber = 10, Diplomacy = state.Diplomacy with { Agreements = [.. rows] } };
    }

    /// <summary>Builds one active non-aggression agreement from the commander to the partner, ending on turn 20.</summary>
    /// <remarks>
    /// <para>Purpose: Each case changes only the fields that decide whether the row is a pact.</para>
    /// <para>When to use: By the partner cases.</para>
    /// <para>Expected outcome: The row, with the changes applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">The change to the row, or null.</param>
    private static SideAgreement Row(Func<SideAgreement, SideAgreement>? change = null)
    {
        var row = new SideAgreement(1, Own, Partner, AgreementKind.NonAggression, 1, 20) { Status = AgreementStatus.Active, Intent = AgreementIntent.Keep };
        return change is null ? row : change(row);
    }

    /// <summary>An active pact or ceasefire makes its counterpart a partner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first two cases of the reference's partner tests.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Both pact kinds give one partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnActivePactOrCeasefireMakesTheCounterpartAPartner()
    {
        Assert.Equal([Partner], CampaignPactPartners.PartnersOf(StateWith(Row()), Own));
        Assert.Equal([Partner], CampaignPactPartners.PartnersOf(StateWith(Row(row => row with { Kind = AgreementKind.CeasefireInPlace })), Own));
    }

    /// <summary>Other kinds, proposals, expired pacts, inactive counterparts and the other side's rows make no partner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the reference's partner tests, and adds the rule that only the commander's own record counts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Every variation gives no partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherKindsProposalsExpiredPactsAndGoneCounterpartsAreNotPartners()
    {
        Assert.Empty(CampaignPactPartners.PartnersOf(StateWith(Row(row => row with { Kind = AgreementKind.JointAction })), Own));
        Assert.Empty(CampaignPactPartners.PartnersOf(StateWith(Row(row => row with { Status = AgreementStatus.Proposed })), Own));
        Assert.Empty(CampaignPactPartners.PartnersOf(StateWith(Row(row => row with { EndTurn = 9 })), Own));
        Assert.Empty(CampaignPactPartners.PartnersOf(DiplomacyMatches.KnockOut(StateWith(Row()), Partner), Own));
        Assert.Empty(CampaignPactPartners.PartnersOf(StateWith(Row(row => row with { Seat = Partner, Counterpart = Own })), Own));
    }

    /// <summary>A stored pact makes a partner only while the talk stage and the agreements are on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the talk switch case of the reference's partner tests, with the agreement options added.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The partner is there with talk on, and gone with talk off or with the AI messages option off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredPactMakesAPartnerOnlyWhileTalkAndAgreementsAreOn()
    {
        MatchState state = StateWith(Row());
        Assert.Equal([Partner], CampaignPactPartners.PartnersOf(state, Own, true));
        Assert.Empty(CampaignPactPartners.PartnersOf(state, Own, false));
        Assert.Empty(CampaignPactPartners.PartnersOf(DiplomacyMatches.With(state, new DiplomacySettings { AiMessages = false }), Own, true));
    }

    /// <summary>A city held by a partner is marked and another city is not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the target selection case that marks a partner's city.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The city of the partner has the mark, and the other does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityHeldByAPactPartnerIsMarked()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> cities = CampaignTargetSelection.KnownCities(new KnownCitiesInput(
            new HashSet<SeatId> { Own, Partner },
            [new CityRow(grid.Cell("a"), 5, 0), new CityRow(grid.Cell("b"), 5, 0)],
            new Dictionary<HexCell, SeatId> { [grid.Cell("a")] = Own, [grid.Cell("b")] = Partner },
            new HashSet<HexCell>(grid.Cells("a", "b")),
            new Dictionary<HexCell, SeatId>(),
            new HashSet<SeatId> { Own }));
        Assert.Equal([true, false], cities.Select(city => city.HeldByPactPartner));
    }

    /// <summary>A city that the commander knows only as a partner's home counts as held by the partner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two cases about a target that the seat knows only as the home of a pact partner: the engine gets no lift and no raid for it, until talk is off or the commander chose the target itself.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: An unexplored hex in the home of an active partner is marked and has that partner as its holder. With no pact, or with talk off, it has no holder that matters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityKnownOnlyAsAPartnersHomeCountsAsHeldByThePartner()
    {
        var grid = new CampaignFixture();
        ImmutableArray<CampaignCity> cities = CampaignTargetSelection.KnownCities(new KnownCitiesInput(
            new HashSet<SeatId> { Own, Partner },
            [new CityRow(grid.Cell("a"), 5, 0)],
            new Dictionary<HexCell, SeatId>(),
            new HashSet<HexCell>(),
            new Dictionary<HexCell, SeatId> { [grid.Cell("a")] = Partner },
            new HashSet<SeatId> { Partner }));
        Assert.True(Assert.Single(cities).HeldByPactPartner);

        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        MatchState state = ConsultPreparation.Prepare(workspace.Map, workspace.State, workspace.Seat, true);
        CommanderView view = CommanderView.For(workspace.Map, state, workspace.Seat);
        MatchSeat other = state.Seats.First(seat => seat.Id != workspace.Seat && seat.IsActive && seat.Home.Hexes.Any(cell => !view.Perspective.Explored.Contains(cell)));
        HexCell home = other.Home.Hexes.First(cell => !view.Perspective.Explored.Contains(cell));
        var pact = new SideAgreement(1, workspace.Seat, other.Id, AgreementKind.NonAggression, 1, state.TurnNumber + 10) { Status = AgreementStatus.Active, Intent = AgreementIntent.Keep };
        MatchState pacted = state with { Diplomacy = state.Diplomacy with { Agreements = [pact] } };

        Assert.Equal(other.Id, CampaignObjectiveSection.HolderOf(view, home));
        Assert.True(CampaignPactPartners.HeldByPartner(CommanderView.For(workspace.Map, pacted, workspace.Seat), home));
        Assert.False(CampaignPactPartners.HeldByPartner(view, home));
        Assert.False(CampaignPactPartners.HeldByPartner(CommanderView.For(workspace.Map, DiplomacyMatches.With(pacted, new DiplomacySettings { AiMessages = false }), workspace.Seat), home));
    }

    /// <summary>The objective resolution leaves a partner's city alone unless the commander chose it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the four pact cases of the reference's objective resolution tests.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The engine skips and drops a partner's city, keeps the commander's choice, and chooses nothing when only a partner's city is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEngineSkipsAndDropsAPartnersCityAndAKeptCommanderTargetStays()
    {
        var grid = new CampaignFixture();
        HexCell[] ground = grid.Cells("3:0", "4:0", "5:0", "6:0", "7:0", "5:1");
        CampaignCity Plain(string name) => grid.City(name, 10);
        CampaignCity Pact(string name) => grid.City(name, 20) with { HeldByPactPartner = true };
        Dictionary<HexCell, int> both = grid.Steps(("9:9", 3), ("8:8", 3));
        Campaign? Resolve(Campaign? stored, int turn, params CampaignCity[] cities) => CampaignObjectiveResolution.Resolve(new ObjectiveResolutionInput
        {
            Stored = stored,
            TurnNumber = turn,
            Cities = [.. cities],
            LandStepsFromForce = both,
            ForceLandStepsByCity = both,
            OwnControlledLandHexes = [],
            LandStepsFromTarget = _ => new Dictionary<HexCell, int>(),
            GroundUnitCells = ground,
            HopDistance = grid.Hops,
            AssaultMinUnits = CampaignRules.AssaultMinUnits,
            SeaSteps = new Dictionary<HexCell, int>(),
            LiftRunning = false,
            Skip = null,
            LastEnemyHome = null,
        });

        Assert.Equal(grid.Cell("8:8"), Resolve(null, 4, Pact("9:9"), Plain("8:8"))?.Target);
        var engine = new Campaign { Target = grid.Cell("9:9"), Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = 3 };
        Campaign? next = Resolve(engine, 8, Pact("9:9"), Plain("8:8"));
        Assert.Equal((grid.Cell("8:8"), 8), (next?.Target, next?.ChosenTurn));
        Campaign commander = engine with { Source = CampaignSource.Commander };
        Assert.Equal(commander, Resolve(commander, 8, Pact("9:9"), Plain("8:8")));
        Assert.Null(Resolve(null, 4, Pact("9:9")));
    }

    /// <summary>The engine does not launch an operation against a partner's city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the four cases of the reference's operation rules tests.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A clear row launches, a held row launches at or under the limit, and a partner's city never launches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEngineNeverLaunchesAgainstAPartnersCity()
    {
        var grid = new CampaignFixture();
        OperationCandidate Candidate(bool clear, int defenders) => new()
        {
            Method = OperationChoiceMethod.Sea, Objective = grid.Cell("o"), Muster = grid.Cell("m"), Landing = grid.Cell("l"), Units = [], Carriers = [],
            EtaTurns = 2, UrbanCells = 5, InEnemyHome = false, KnownFortifiedCount = 0, Defenders = defenders, Reinforcers = 0, Clear = clear,
        };
        Assert.True(OperationRules.EngineMayLaunch(Candidate(true, 9), 2, false));
        Assert.True(OperationRules.EngineMayLaunch(Candidate(false, 2), 2, false));
        Assert.False(OperationRules.EngineMayLaunch(Candidate(false, 3), 2, false));
        Assert.False(OperationRules.EngineMayLaunch(Candidate(true, 0), 2, true));
        Assert.False(OperationRules.EngineMayLaunch(Candidate(false, 1), 2, true));
        Assert.True(OperationRules.EngineMayLaunch(Candidate(true, 0), 2, CampaignPactPartners.HeldByPartner(StateWith(Row()), Own, null)));
    }

    /// <summary>A partner's home and a single unit use their own wording in the fit line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the posture fit case with a pact partner.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The line names the active pact and counts one ground unit in the singular.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APactPartnerAndASingleUnitUseTheirOwnWording()
    {
        var facts = new PostureFitFacts(3, 1, false, 1, 0);
        var row = new PostureFitRow(Partner, "Western Europe", true, facts, PostureFit.FitsFor(facts));
        Assert.Equal("- Fit, Western Europe (active pact): 1 of your ground units is 3 land steps from its home. Its home holds 1 ground unit. Fits: overland, or blitz while its home is this lightly held.", PostureFit.Line(row));
    }

    /// <summary>A partner's campaign target is kept, blocks the lift and says that marching breaks the pact.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the pact cases of the target override, the campaign lift and the objective section tests, on an exported situation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: An engine target held by a partner is stored as the commander's choice when echoed, gets no lift, and is named in the section. A commander target gets a lift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEngineTargetHeldByAPartnerIsRecordedAsTheCommandersAndGetsNoLift()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        GameMap map = workspace.Map;
        SeatId seat = workspace.Seat;
        MatchState state = ConsultPreparation.Prepare(map, workspace.State, seat, true);
        Campaign engine = state.Seats.First(candidate => candidate.Id == seat).Memory.Campaign ?? throw new InvalidOperationException("The seat has no campaign.");
        SeatId holder = CampaignObjectiveSection.HolderOf(CommanderView.For(map, state, seat), engine.Target) ?? throw new InvalidOperationException("Nobody holds the target.");
        var pact = new SideAgreement(1, seat, holder, AgreementKind.NonAggression, 1, state.TurnNumber + 10) { Status = AgreementStatus.Active, Intent = AgreementIntent.Keep };
        MatchState pacted = state with { Diplomacy = state.Diplomacy with { Agreements = [pact] } };

        Assert.True(CampaignPactPartners.HeldByPartner(pacted, seat, holder));
        Assert.False(CampaignPactPartners.HeldByPartner(state, seat, holder));
        Assert.Equal("engine target held by a pact partner", CampaignStrandedUnits.ObjectiveBlock(CommanderView.For(map, pacted, seat), engine));
        Assert.NotEqual("engine target held by a pact partner", CampaignStrandedUnits.ObjectiveBlock(CommanderView.For(map, pacted, seat), engine with { Source = CampaignSource.Commander }));
        ReplyChoiceResult echoed = CampaignTargetOverride.Apply(map, pacted, seat, MapCodes.For(map).Code(engine.Target));
        Assert.Equal(CampaignSource.Commander, echoed.State.Seats.First(candidate => candidate.Id == seat).Memory.Campaign?.Source);
        CommanderView view = CommanderView.For(map, pacted, seat);
        string section = CampaignObjectiveSection.Build(view, CampaignObjectiveFlow.PlanFor(view) ?? throw new InvalidOperationException("No plan."));
        Assert.Contains("breaks that pact", section, StringComparison.Ordinal);
    }
}
