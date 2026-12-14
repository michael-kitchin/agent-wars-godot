using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the combat estimate's rules and of the Odds column.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of <c>combatEstimation</c>, its fortification soak, <c>rangedTargetOdds</c> and <c>bestOptionsOdds</c>, on a real map and state.</para>
/// <para>When to use: Part of the commander tool tests.</para>
/// <para>Expected outcome: The maths and the refusals equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EstimateRulesTests
{
    /// <summary>The tolerance for comparing probabilities.</summary>
    /// <remarks>
    /// <para>Purpose: The odds are sums and products of doubles, so the asserts allow a rounding error far below any real difference.</para>
    /// <para>When to use: As the precision of <c>Assert.Equal</c> on double values.</para>
    /// <para>Expected outcome: 1e-12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Epsilon = 1e-12;

    /// <summary>Calls estimate_combat with arguments written as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By each test that needs an answer.</para>
    /// <para>Expected outcome: The answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace.</param>
    /// <param name="arguments">The arguments as JSON text.</param>
    private static JsonObject Estimate(ConsultWorkspace workspace, string arguments) =>
        EstimateCombatTool.Run(JsonNode.Parse(arguments.Replace("TARGET", workspace.View.Codes.Code(workspace.View.Units.First(unit => unit.Owner.Seat == workspace.Seat).Cell), StringComparison.Ordinal)), workspace);

    /// <summary>Checks the names of the assessments.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testGetAssessmentCategory</c>.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The five labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AssessmentNamesFollowTheChances()
    {
        Assert.Equal("strongly_favorable", EngagementOdds.Category(0.8, 0.2));
        Assert.Equal("strongly_unfavorable", EngagementOdds.Category(0.2, 0.8));
        Assert.Equal("even", EngagementOdds.Category(0.5, 0.5));
        Assert.Equal("favorable", EngagementOdds.Category(0.6, 0.35));
        Assert.Equal("unfavorable", EngagementOdds.Category(0.35, 0.6));
    }

    /// <summary>Checks the distribution of hits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testPoissonBinomialPMF</c>.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No dice, one coin and two unequal coins give the exact chances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HitDistributionIsExact()
    {
        Assert.Equal([1.0], EngagementOdds.PoissonBinomial([]));
        double[] coin = EngagementOdds.PoissonBinomial([0.5]);
        Assert.Equal(2, coin.Length);
        Assert.Equal(0.5, coin[0], Epsilon);
        Assert.Equal(0.5, coin[1], Epsilon);
        double[] pair = EngagementOdds.PoissonBinomial([1.0 / 6, 3.0 / 6]);
        double none = 5.0 / 6 * (3.0 / 6);
        double both = 1.0 / 6 * (3.0 / 6);
        Assert.Equal(none, pair[0], Epsilon);
        Assert.Equal(1 - none - both, pair[1], Epsilon);
        Assert.Equal(both, pair[2], Epsilon);
    }

    /// <summary>Checks that fortifications soak hits before units fall.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first two cases of the fortification test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Two sure hits and a soak of 2 remove no unit, and one coin against two defenders is a hit and not a wipe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SoakAbsorbsHitsBeforeLosses()
    {
        EngagementPrediction soaked = EngagementOdds.Predict([1, 1], [], 2, 1, 2);
        Assert.Equal(0, soaked.DefenderLossesExpected);
        Assert.Equal(1, soaked.AttackerHitsExpected);
        Assert.Equal(0, soaked.ProbabilityDefenderEliminated);
        Assert.Equal(1, soaked.ProbabilityAtLeastOneHit);
        EngagementPrediction coin = EngagementOdds.Predict([0.5], [], 1, 2, 0);
        Assert.Equal(0.5, coin.ProbabilityAtLeastOneHit);
        Assert.Equal(0, coin.ProbabilityDefenderEliminated);
    }

    /// <summary>Checks the exact odds of one armor against one infantry in melee.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testExactCombatProbabilities</c>. The roles are random, so the answer averages two cases.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 17/40 and 1/4 overall, and the two role cases of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeleeOddsAreExact()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        JsonObject answer = Estimate(workspace, """{"engagementType":"melee","attackers":{"assumed":[{"type":"armor","count":1}]},"defenders":{"assumed":[{"type":"infantry","count":1}]},"targetHex":"TARGET"}""");
        Assert.Equal("ok", answer["status"]?.GetValue<string>());
        JsonObject prediction = answer["prediction"]!.AsObject();
        Assert.Equal(17.0 / 40, prediction["probabilityDefenderEliminated"]!.GetValue<double>(), Epsilon);
        Assert.Equal(1.0 / 4, prediction["probabilityAttackerLosesUnit"]!.GetValue<double>(), Epsilon);
        Assert.Equal(17.0 / 40, prediction["defenderLossesExpected"]!.GetValue<double>(), Epsilon);
        Assert.Equal(1.0 / 4, prediction["attackerLossesExpected"]!.GetValue<double>(), Epsilon);
        Assert.Equal("even", prediction["assessment"]!.GetValue<string>());
        JsonObject roles = answer["meleeRoleOutcomes"]!.AsObject();
        JsonObject attack = roles["attackersRollAttack"]!.AsObject();
        JsonObject defense = roles["attackersRollDefense"]!.AsObject();
        Assert.Equal(1.0 / 2, attack["probabilityDefenderEliminated"]!.GetValue<double>(), Epsilon);
        Assert.Equal(7.0 / 20, attack["probabilityAttackerLosesUnit"]!.GetValue<double>(), Epsilon);
        Assert.Equal(7.0 / 20, defense["probabilityDefenderEliminated"]!.GetValue<double>(), Epsilon);
        Assert.Equal(3.0 / 20, defense["probabilityAttackerLosesUnit"]!.GetValue<double>(), Epsilon);
        Assert.Equal((attack["probabilityAtLeastOneHit"]!.GetValue<double>() + defense["probabilityAtLeastOneHit"]!.GetValue<double>()) / 2, prediction["probabilityAtLeastOneHit"]!.GetValue<double>(), Epsilon);
    }

    /// <summary>Checks a ranged attack on a hex where nobody defends.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testExecuteEstimateCombatUncontested</c>.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No defenders and an uncontested prediction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedAttackOnAnEmptyHexIsUncontested()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        MatchUnit armor = workspace.View.Units.First(unit => unit.Owner.Seat == workspace.Seat && unit.Type == UnitType.Armor);
        JsonObject answer = EstimateCombatTool.Run(JsonNode.Parse($$"""{"engagementType":"ranged","attackers":{"units":["{{armor.Id}}"]},"targetHex":"{{workspace.View.Codes.Code(armor.Cell)}}"}"""), workspace);
        Assert.Equal("ok", answer["status"]?.GetValue<string>());
        Assert.Equal(0, answer["defenderSummary"]!["totalUnits"]!.GetValue<int>());
        Assert.Equal("uncontested", answer["prediction"]!["assessment"]!.GetValue<string>());
    }

    /// <summary>Checks the refusals of the estimate.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unit-not-found, invalid-hex and malformed-side cases. A side's units that are not a list are ignored, and an assumed count is cut to a whole number.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's texts and counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadArgumentsGetTheReferencesAnswers()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        Assert.Equal("Unit not found: nonexistent", Estimate(workspace, """{"engagementType":"ranged","attackers":{"units":["nonexistent"]},"targetHex":"TARGET"}""")["error"]?.GetValue<string>());
        Assert.Equal("estimate_combat requires engagementType (\"ranged\"|\"melee\"), attackers, and targetHex (briefing hex code).", Estimate(workspace, """{"engagementType":"melee","attackers":{"assumed":[{"type":"armor","count":1}]}}""")["error"]?.GetValue<string>());
        Assert.Equal("attackers must have units (string[]) or assumed ({ type, count }[])", Estimate(workspace, """{"engagementType":"melee","attackers":{},"targetHex":"TARGET"}""")["error"]?.GetValue<string>());
        JsonObject malformed = Estimate(workspace, """{"engagementType":"melee","attackers":{"units":"opponent-armor-1","assumed":[{"type":"armor","count":2.7}]},"targetHex":"TARGET"}""");
        Assert.Equal("ok", malformed["status"]?.GetValue<string>());
        Assert.Equal(2, malformed["attackerSummary"]!["totalUnits"]!.GetValue<int>());
    }

    /// <summary>Checks how a prediction is written as odds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testFormatRoundsHundredthsAndDashesTheRest</c>.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Whole percents, and a dash for anything without odds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OddsAreRoundedAndTheRestIsADash()
    {
        Assert.Equal("Kill: 62%, Hurt: 80%, Loss: 19%", BestOptionsOdds.Format(JsonNode.Parse("""{"probabilityDefenderEliminated":0.62,"probabilityAtLeastOneHit":0.8,"probabilityAttackerLosesUnit":0.19}""")));
        Assert.Equal(BestOptionsOdds.Empty, BestOptionsOdds.Format(null));
        Assert.Equal(BestOptionsOdds.Empty, BestOptionsOdds.Format(JsonNode.Parse("""{"assessment":"uncontested"}""")));
        Assert.Equal(BestOptionsOdds.Empty, BestOptionsOdds.Format(JsonNode.Parse("""{"probabilityDefenderEliminated":0.62,"probabilityAttackerLosesUnit":0.19}""")));
    }

    /// <summary>Checks which rows have odds and that a repeated fight is priced once.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>testAirStrikeSkipsAndCacheCollapses</c>. An air strike row has no odds, and the same units in another order give the same cell.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A dash for the air strike, and equal cells for the reordered rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirStrikesHaveNoOddsAndReorderedRowsAgree()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        MatchUnit[] own = [.. workspace.View.Units.Where(unit => unit.Owner.Seat == workspace.Seat && unit.Type == UnitType.Armor).Take(2)];
        var odds = new BestOptionsOdds(workspace);
        string[] ids = [.. own.Select(unit => unit.Id.ToString())];
        Assert.Equal(BestOptionsOdds.Empty, odds.Resolve("air strike", ids, own[0].Cell));
        string first = odds.Resolve("move/melee", ids, own[0].Cell);
        Assert.Equal(first, odds.Resolve("move/melee", ids.Reverse(), own[0].Cell));
        Assert.Equal(BestOptionsOdds.Empty, first);
    }
}
