using System.Collections.Immutable;
using AgentWars.Core.Strength;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>What the combat estimate expects of one engagement.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>EngagementPrediction</c>. The expected hits and losses of both sides and three chances.</para>
/// <para>When to use: By the combat estimate.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record EngagementPrediction
{
    /// <summary>The hits that the attackers land on average, each count capped at the number of defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander how much damage its attack is likely to do before fortifications absorb any of it.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/>, which writes it as <c>attackerHitsExpected</c> in the combat estimate's answer.</para>
    /// <para>Expected outcome: A mean number of hits from 0 to the number of defenders; 0 when no attacker can hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AttackerHitsExpected { get; init; }

    /// <summary>The hits that the defenders land on average when they fire back, each count capped at the number of attackers.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander how much return fire to expect; it is the same number as the expected attacker losses.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/>, which writes it as <c>defenderHitsExpected</c>.</para>
    /// <para>Expected outcome: A mean number of hits from 0 to the number of attackers; 0 when the defenders cannot fire back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double DefenderHitsExpected { get; init; }

    /// <summary>The number of attackers lost on average.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the losses in the estimate's reasoning sentence and in each melee role case.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/>, <see cref="EstimateCombatTool.Case"/> and <see cref="EstimateCombatTool.Expected"/>.</para>
    /// <para>Expected outcome: A mean count of units from 0 to the number of attackers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AttackerLossesExpected { get; init; }

    /// <summary>The number of defenders lost on average, after fortifications absorb their share of the hits.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the losses in the estimate's reasoning sentence and in each melee role case.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/>, <see cref="EstimateCombatTool.Case"/> and <see cref="EstimateCombatTool.Expected"/>.</para>
    /// <para>Expected outcome: A mean count of units from 0 to the number of defenders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double DefenderLossesExpected { get; init; }

    /// <summary>The chance that the hits cover every defender and every hit that fortifications soak.</summary>
    /// <remarks>
    /// <para>Purpose: One of the two inputs of <see cref="EngagementOdds.Category"/>, which names the assessment.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/> and <see cref="EstimateCombatTool.Case"/>.</para>
    /// <para>Expected outcome: A probability from 0 to 1; 1 means the defenders are certain to be wiped out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ProbabilityDefenderEliminated { get; init; }

    /// <summary>The chance that the return fire costs the attackers at least one unit.</summary>
    /// <remarks>
    /// <para>Purpose: The other input of <see cref="EngagementOdds.Category"/>, which names the assessment.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/> and <see cref="EstimateCombatTool.Case"/>.</para>
    /// <para>Expected outcome: A probability from 0 to 1; 0 when the defenders cannot fire back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ProbabilityAttackerLosesUnit { get; init; }

    /// <summary>The chance that the attackers land at least one hit on the defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a commander whether an attack can achieve anything at all, even when it cannot win.</para>
    /// <para>When to use: Set by <see cref="EngagementOdds.Predict"/> and <see cref="EngagementOdds.Average"/>; read by <see cref="EstimateCombatTool.Finish"/> and <see cref="EstimateCombatTool.Case"/>.</para>
    /// <para>Expected outcome: A probability from 0 to 1; 0 when no attacker can hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ProbabilityAtLeastOneHit { get; init; }
}

/// <summary>The odds of an engagement.</summary>
/// <remarks>
/// <para>Purpose: Ports the maths of <c>combatEstimation.ts</c>: the Poisson binomial distribution of hits, the prediction and its category.</para>
/// <para>When to use: By the combat estimate and the Odds column of the best options.</para>
/// <para>Expected outcome: The same floating-point results as the reference, because the sums run in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class EngagementOdds
{
    /// <summary>Gives the chance of each number of hits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>poissonBinomialPMF</c>.</para>
    /// <para>When to use: By <see cref="Predict"/>.</para>
    /// <para>Expected outcome: One entry for each count from 0 to the number of dice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chances">The hit chance of each die.</param>
    public static double[] PoissonBinomial(IReadOnlyList<double> chances)
    {
        ArgumentNullException.ThrowIfNull(chances);
        double[] dp = [1.0];
        foreach (double p in chances)
        {
            double[] next = new double[dp.Length + 1];
            for (int k = 0; k < dp.Length; k++)
            {
                next[k] += dp[k] * (1 - p);
                next[k + 1] += dp[k] * p;
            }

            dp = next;
        }

        return dp;
    }

    /// <summary>Gives the name of an assessment.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>getAssessmentCategory</c>.</para>
    /// <para>When to use: When a prediction gets its label.</para>
    /// <para>Expected outcome: One of five labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="defenderEliminated">The chance that the defenders are wiped out.</param>
    /// <param name="attackerLosesUnit">The chance that the attackers lose a unit.</param>
    public static string Category(double defenderEliminated, double attackerLosesUnit)
    {
        GameLog.Trace("Naming the assessment");
        if (defenderEliminated > 0.75 && attackerLosesUnit < 0.25)
        {
            return "strongly_favorable";
        }

        if (attackerLosesUnit > 0.75 && defenderEliminated < 0.25)
        {
            return "strongly_unfavorable";
        }

        double difference = defenderEliminated - attackerLosesUnit;
        return difference >= 0.2 ? "favorable" : difference <= -0.2 ? "unfavorable" : "even";
    }

    /// <summary>Predicts one engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>computeEngagementPrediction</c>. Soak is the number of hits fortifications absorb before a defender falls.</para>
    /// <para>When to use: By the combat estimate.</para>
    /// <para>Expected outcome: The prediction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attackerChances">The hit chance of each attacking die.</param>
    /// <param name="defenderChances">The hit chance of each die that fires back.</param>
    /// <param name="attackerCount">The number of attackers.</param>
    /// <param name="defenderCount">The number of defenders.</param>
    /// <param name="defenderSoak">The hits that fortifications absorb.</param>
    public static EngagementPrediction Predict(IReadOnlyList<double> attackerChances, IReadOnlyList<double> defenderChances, int attackerCount, int defenderCount, int defenderSoak) =>
        Predict(attackerChances, defenderChances, (OneHitEach(attackerCount), OneHitEach(defenderCount)), defenderSoak);

    /// <summary>The ladder of units that each fall to one hit.</summary>
    /// <remarks>
    /// <para>Purpose: The case with no step losses, where k hits destroy k units.</para>
    /// <para>When to use: By the predictions that count units alone.</para>
    /// <para>Expected outcome: Entry k is k, up to the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The units.</param>
    private static ImmutableArray<int> OneHitEach(int count) => [.. Enumerable.Range(0, Math.Max(count, 0) + 1)];

    /// <summary>Predicts a fight between units that may take several hits.</summary>
    /// <remarks>
    /// <para>Purpose: A ladder says how many units each number of hits destroys, from <see cref="UnitStrength.DestroyedByHits"/>.</para>
    /// <para>When to use: When an estimate knows the hits its units have left.</para>
    /// <para>Expected outcome: Hits are capped at the hits left, and losses count the units destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attackerChances">The chance that each attacking die hits.</param>
    /// <param name="defenderChances">The chance that each returning die hits.</param>
    /// <param name="ladders">The attackers' and the defenders' units destroyed by each number of hits.</param>
    /// <param name="defenderSoak">The hits that fortifications take first.</param>
    public static EngagementPrediction Predict(IReadOnlyList<double> attackerChances, IReadOnlyList<double> defenderChances, (ImmutableArray<int> Attackers, ImmutableArray<int> Defenders) ladders, int defenderSoak)
    {
        (ImmutableArray<int> attackers, ImmutableArray<int> defenders) = ladders;
        int defenderTotal = defenders.Length - 1;
        int attackerTotal = attackers.Length - 1;
        int firstLoss = 1;
        while (firstLoss < attackers.Length && attackers[firstLoss] == 0)
        {
            firstLoss++;
        }

        double attackerHits = 0;
        double defenderLosses = 0;
        double eliminated = 0;
        double atLeastOne = 0;
        double[] hits = PoissonBinomial(attackerChances);
        for (int k = 0; k < hits.Length; k++)
        {
            double p = hits[k];
            attackerHits += Math.Min(k, defenderTotal) * p;
            defenderLosses += defenders[Math.Min(Math.Max(k - defenderSoak, 0), defenderTotal)] * p;
            if (k >= defenderTotal + defenderSoak)
            {
                eliminated += p;
            }

            if (k >= 1)
            {
                atLeastOne += p;
            }
        }

        double attackerLosses = 0;
        double returnHits = 0;
        double losesUnit = 0;
        double[] returned = PoissonBinomial(defenderChances);
        for (int k = 0; k < returned.Length; k++)
        {
            double p = returned[k];
            returnHits += Math.Min(k, attackerTotal) * p;
            attackerLosses += attackers[Math.Min(k, attackerTotal)] * p;
            if (k >= firstLoss)
            {
                losesUnit += p;
            }
        }

        return new EngagementPrediction { AttackerHitsExpected = attackerHits, DefenderHitsExpected = returnHits, AttackerLossesExpected = attackerLosses, DefenderLossesExpected = defenderLosses, ProbabilityDefenderEliminated = eliminated, ProbabilityAttackerLosesUnit = losesUnit, ProbabilityAtLeastOneHit = atLeastOne };
    }

    /// <summary>Averages two predictions.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>averagePredictions</c>, for a melee whose roles are random.</para>
    /// <para>When to use: By the combat estimate for melee.</para>
    /// <para>Expected outcome: The mean of each field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first prediction.</param>
    /// <param name="b">The second prediction.</param>
    public static EngagementPrediction Average(EngagementPrediction a, EngagementPrediction b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return new EngagementPrediction
        {
            AttackerHitsExpected = (a.AttackerHitsExpected + b.AttackerHitsExpected) / 2,
            DefenderHitsExpected = (a.DefenderHitsExpected + b.DefenderHitsExpected) / 2,
            AttackerLossesExpected = (a.AttackerLossesExpected + b.AttackerLossesExpected) / 2,
            DefenderLossesExpected = (a.DefenderLossesExpected + b.DefenderLossesExpected) / 2,
            ProbabilityDefenderEliminated = (a.ProbabilityDefenderEliminated + b.ProbabilityDefenderEliminated) / 2,
            ProbabilityAttackerLosesUnit = (a.ProbabilityAttackerLosesUnit + b.ProbabilityAttackerLosesUnit) / 2,
            ProbabilityAtLeastOneHit = (a.ProbabilityAtLeastOneHit + b.ProbabilityAtLeastOneHit) / 2,
        };
    }

    /// <summary>Gives the chance that a die meets a threshold.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>hitChanceForThreshold</c> for a twenty-sided die.</para>
    /// <para>When to use: For each unit that rolls.</para>
    /// <para>Expected outcome: A chance from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="threshold">The number to roll under or at.</param>
    public static double HitChance(int threshold) => Math.Min(Math.Max(threshold, 0), AgentWars.Core.Combat.CombatValues.DieSides) / (double)AgentWars.Core.Combat.CombatValues.DieSides;

    /// <summary>Gives the hit chances of a side.</summary>
    /// <remarks>
    /// <para>Purpose: One chance for each unit, in order.</para>
    /// <para>When to use: By the combat estimate.</para>
    /// <para>Expected outcome: The chances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="thresholds">The thresholds of the units.</param>
    public static ImmutableArray<double> Chances(IEnumerable<int> thresholds) => [.. thresholds.Select(HitChance)];
}
