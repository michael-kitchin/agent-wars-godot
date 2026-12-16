using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Battles;

/// <summary>Chooses the hex of an AI-only battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>selectAiOnlyBattle</c>. Among the hexes where owners meet, Balanced picks the most even fight, Unbalanced the least even, and Random one by a hash of the seed, the turn and the hexes. Ties fall to the smaller gap and then to the hex's text.</para>
/// <para>When to use: When an observed match is paused for a battle offer.</para>
/// <para>Expected outcome: The same hex for the same rows, mode, seed and turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AiOnlyBattleChoice
{
    /// <summary>Picks a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>selectAiOnlyBattle</c>.</para>
    /// <para>When to use: Once for each offer.</para>
    /// <para>Expected outcome: A hex's text, or null for None, no rows, or rows that hold fewer than two sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    /// <param name="seed">The match's seed.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="rows">The hexes where owners meet.</param>
    public static string? Select(AiOnlyBattles mode, uint seed, int turn, IReadOnlyList<AiOnlyBattleRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        GameLog.Debug("Choosing an AI-only battle among {0} hexes", rows.Count);
        AiOnlyBattleRow[] candidates = [.. rows.Where(row => row.Sides.Length >= 2)];
        if (mode == AiOnlyBattles.None || candidates.Length == 0)
        {
            return null;
        }

        if (mode == AiOnlyBattles.Random)
        {
            string[] hexes = [.. candidates.Select(row => row.Hex).OrderBy(hex => hex, ReferenceOrder.Comparer)];
            uint hash = StableHash.Of(string.Create(CultureInfo.InvariantCulture, $"{seed}|{turn}|{string.Join(',', hexes)}"));
            return hexes[(int)(hash % (uint)hexes.Length)];
        }

        (double Ratio, int Gap, string Hex)? best = null;
        foreach (AiOnlyBattleRow row in candidates)
        {
            PairScore score = mode == AiOnlyBattles.Balanced ? Score(TwoLargest(row.Sides)) : LeastEqual(row.Sides);
            (double Ratio, int Gap, string Hex) candidate = (score.Ratio, score.Gap, row.Hex);
            if (best is null || Wins(mode, candidate, best.Value))
            {
                best = candidate;
            }
        }

        return best?.Hex;
    }

    /// <summary>The ratio and gap of a pair of sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>PairScore</c>. The owner key breaks a tie between pairs.</para>
    /// <para>When to use: By <see cref="Score"/> and <see cref="LeastEqual"/>.</para>
    /// <para>Expected outcome: Plain data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Ratio">The smaller count over the larger, or 0 when both are 0.</param>
    /// <param name="Gap">The difference of the counts.</param>
    /// <param name="OwnerKey">The two owners' texts in order, joined by a null character.</param>
    private readonly record struct PairScore(double Ratio, int Gap, string OwnerKey);

    /// <summary>Scores a pair of sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>scorePair</c>.</para>
    /// <para>When to use: By the choice.</para>
    /// <para>Expected outcome: The pair's score.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pair">The two sides.</param>
    private static PairScore Score((AiOnlyBattleSide Left, AiOnlyBattleSide Right) pair)
    {
        int larger = Math.Max(pair.Left.SubUnits, pair.Right.SubUnits);
        int smaller = Math.Min(pair.Left.SubUnits, pair.Right.SubUnits);
        string[] owners = [.. new[] { StoredOwner(pair.Left.Owner), StoredOwner(pair.Right.Owner) }.OrderBy(owner => owner, ReferenceOrder.Comparer)];
        return new PairScore(larger == 0 ? 0 : (double)smaller / larger, Math.Abs(pair.Left.SubUnits - pair.Right.SubUnits), owners[0] + '\0' + owners[1]);
    }

    /// <summary>Gives the text that the reference compares for an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference compares the owner ids <c>human</c>, <c>opponent</c> and <c>neutral</c> as text. The port compares the seat's text and <c>neutral</c>.</para>
    /// <para>When to use: By the scores and the order of sides.</para>
    /// <para>Expected outcome: <c>seat1</c> and so on, or <c>neutral</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    private static string StoredOwner(Owner owner) => owner.Seat?.ToString() ?? "neutral";

    /// <summary>Takes the two largest sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>twoLargest</c>. Equal sides are ordered by their owner's text.</para>
    /// <para>When to use: By the Balanced mode.</para>
    /// <para>Expected outcome: The two sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The sides, at least two.</param>
    private static (AiOnlyBattleSide, AiOnlyBattleSide) TwoLargest(ImmutableArray<AiOnlyBattleSide> sides)
    {
        AiOnlyBattleSide[] ordered = [.. sides.OrderByDescending(side => side.SubUnits).ThenBy(side => StoredOwner(side.Owner), ReferenceOrder.Comparer)];
        return (ordered[0], ordered[1]);
    }

    /// <summary>Finds the least equal pair of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>leastEqualPair</c>.</para>
    /// <para>When to use: By the Unbalanced mode.</para>
    /// <para>Expected outcome: The pair with the lowest ratio, then the smaller gap, then the first owner key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The sides, at least two.</param>
    private static PairScore LeastEqual(ImmutableArray<AiOnlyBattleSide> sides)
    {
        PairScore? best = null;
        for (int left = 0; left < sides.Length; left++)
        {
            for (int right = left + 1; right < sides.Length; right++)
            {
                PairScore score = Score((sides[left], sides[right]));
                if (best is null || score.Ratio < best.Value.Ratio
                    || (score.Ratio == best.Value.Ratio && score.Gap < best.Value.Gap)
                    || (score.Ratio == best.Value.Ratio && score.Gap == best.Value.Gap && ReferenceOrder.Comparer.Compare(score.OwnerKey, best.Value.OwnerKey) < 0))
                {
                    best = score;
                }
            }
        }

        return best!.Value;
    }

    /// <summary>Tells whether a candidate beats the best so far.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>candidateWins</c>.</para>
    /// <para>When to use: By the choice.</para>
    /// <para>Expected outcome: True for a better ratio, then a smaller gap, then a smaller hex text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">Balanced or Unbalanced.</param>
    /// <param name="candidate">The candidate.</param>
    /// <param name="best">The best so far.</param>
    private static bool Wins(AiOnlyBattles mode, (double Ratio, int Gap, string Hex) candidate, (double Ratio, int Gap, string Hex) best)
    {
        if (candidate.Ratio != best.Ratio)
        {
            return mode == AiOnlyBattles.Balanced ? candidate.Ratio > best.Ratio : candidate.Ratio < best.Ratio;
        }

        return candidate.Gap != best.Gap ? candidate.Gap < best.Gap : ReferenceOrder.Comparer.Compare(candidate.Hex, best.Hex) < 0;
    }
}
