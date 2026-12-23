using System.Collections.Immutable;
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
    /// <summary>The hits the attackers land on average, capped by the defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hits the attackers land on average, capped by the defenders.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AttackerHitsExpected { get; init; }

    /// <summary>The hits the defenders land on average, capped by the attackers.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hits the defenders land on average, capped by the attackers.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double DefenderHitsExpected { get; init; }

    /// <summary>The attackers lost on average.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the attackers lost on average.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AttackerLossesExpected { get; init; }

    /// <summary>The defenders lost on average.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the defenders lost on average.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double DefenderLossesExpected { get; init; }

    /// <summary>The chance that every defender and soaked hit is gone.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chance that every defender and soaked hit is gone.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ProbabilityDefenderEliminated { get; init; }

    /// <summary>The chance that the attackers lose a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chance that the attackers lose a unit.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ProbabilityAttackerLosesUnit { get; init; }

    /// <summary>The chance of at least one hit on the defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chance of at least one hit on the defenders.</para>
    /// <para>When to use: Set it when a <see cref="EngagementPrediction"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
    public static EngagementPrediction Predict(IReadOnlyList<double> attackerChances, IReadOnlyList<double> defenderChances, int attackerCount, int defenderCount, int defenderSoak)
    {
        double attackerHits = 0;
        double defenderLosses = 0;
        double eliminated = 0;
        double atLeastOne = 0;
        double[] hits = PoissonBinomial(attackerChances);
        for (int k = 0; k < hits.Length; k++)
        {
            double p = hits[k];
            attackerHits += Math.Min(k, defenderCount) * p;
            defenderLosses += Math.Min(Math.Max(k - defenderSoak, 0), defenderCount) * p;
            if (k >= defenderCount + defenderSoak)
            {
                eliminated += p;
            }

            if (k >= 1)
            {
                atLeastOne += p;
            }
        }

        double attackerLosses = 0;
        double losesUnit = 0;
        double[] returned = PoissonBinomial(defenderChances);
        for (int k = 0; k < returned.Length; k++)
        {
            double p = returned[k];
            attackerLosses += Math.Min(k, attackerCount) * p;
            if (k >= 1)
            {
                losesUnit += p;
            }
        }

        return new EngagementPrediction { AttackerHitsExpected = attackerHits, DefenderHitsExpected = attackerLosses, AttackerLossesExpected = attackerLosses, DefenderLossesExpected = defenderLosses, ProbabilityDefenderEliminated = eliminated, ProbabilityAttackerLosesUnit = losesUnit, ProbabilityAtLeastOneHit = atLeastOne };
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
