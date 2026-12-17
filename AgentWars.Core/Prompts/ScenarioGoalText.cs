using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Text;

namespace AgentWars.Core.Prompts;

/// <summary>The text of the win condition and the scenario objective.</summary>
/// <remarks>
/// <para>Purpose: Tells a commander how it wins and how a side is knocked out.</para>
/// <para>When to use: Read by the system prompt and the coaching text.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScenarioGoalText
{
    /// <summary>The goal a battle's prompt states.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalBattleGoalClause</c>.</para>
    /// <para>When to use: In place of the win condition reminder in the system prompt of a battle.</para>
    /// <para>Expected outcome: One sentence, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleGoal = "Your goal is to engage and defeat enemy forces in this battle. Review the rules, below, for how to order this.";

    /// <summary>The first sentences of the win condition.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the knockout rule.</para>
    /// <para>When to use: Read by the reminder.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FirstSentence = "Your goal is to be the last side standing. A side is knocked out when other sides and Neutral together hold its home region (see the share below), when its home region has no cities left, or when it holds no city hexes anywhere. A knocked-out side's units become neutral garrisons and its land becomes neutral.";

    /// <summary>The turn limit sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Says when the match ends.</para>
    /// <para>When to use: Read by the reminder.</para>
    /// <para>Expected outcome: A sentence with the limit as a placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TurnLimitSentence = "The match ends after turn {L}. If more than one side is left then, the side holding the most city hexes wins.";

    /// <summary>The mutual wipe sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Says what happens when every side would fall at once.</para>
    /// <para>When to use: Read by the reminder.</para>
    /// <para>Expected outcome: Three sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MutualWipeSentence = "If every side would be knocked out on the same turn, none is knocked out and the match ends. The side holding the most city hexes wins. If several sides hold that many, no single side wins.";

    /// <summary>The sentence about destroying enemy force.</summary>
    /// <remarks>
    /// <para>Purpose: Points at the rules.</para>
    /// <para>When to use: Read by the reminder.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SecondSentence = "Enemy units can be destroyed through ranged and melee combat, and production capacity can be destroyed through air strikes. Review the rules, below, for how to order this.";

    /// <summary>The urban share as a whole percent.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the share in the text.</para>
    /// <para>When to use: Called by the text builders.</para>
    /// <para>Expected outcome: A whole number, rounded as JavaScript rounds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="share">The share as a fraction</param>
    public static int SharePercent(double share) => (int)ReferenceNumbers.Round(share * 100);

    /// <summary>Writes the win bullet for a share.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the knockout rule with the share.</para>
    /// <para>When to use: Called when the winning coaching is written.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="share">The share as a fraction</param>
    public static string RegionalWinPathsBullet(double share)
    {
        GameLog.Trace("Writing the win paths bullet");
        int pct = SharePercent(share);
        return string.Create(CultureInfo.InvariantCulture, $"- Win by being the last side standing: an enemy is knocked out when other sides and Neutral together hold its home region (at least {pct}% of its original urban cells), when its home cities are destroyed, or when it holds no city hex anywhere. Those are the cells that matter. A side with only a few city hexes left is close to being knocked out.");
    }

    /// <summary>Writes the win condition reminder.</summary>
    /// <remarks>
    /// <para>Purpose: States the goal and the end of the match.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: Paragraphs joined by a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victory">The match's victory settings</param>
    public static string WinConditionReminder(VictorySettings victory)
    {
        ArgumentNullException.ThrowIfNull(victory);
        GameLog.Trace("Writing the win condition reminder");
        var parts = new List<string> { FirstSentence };
        if (victory.Rule == VictoryRule.MostCityHexesAtTurnLimit && victory.TurnLimit is { } limit)
        {
            parts.Add(TurnLimitSentence.Replace("{L}", limit.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        }

        parts.Add($"{MutualWipeSentence} {SecondSentence}");
        return string.Join("\n\n", parts);
    }

    /// <summary>Writes the scenario objective block.</summary>
    /// <remarks>
    /// <para>Purpose: Names the home regions and the three ways to knock a side out.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: Lines joined by line breaks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ownHome">The name of the commander's home region</param>
    /// <param name="enemyHomes">The names of the other active sides' home regions</param>
    /// <param name="share">The urban share as a fraction, or null when none applies</param>
    public static string ScenarioObjective(string ownHome, ImmutableArray<string> enemyHomes, double? share)
    {
        GameLog.Trace("Writing the scenario objective");
        var lines = new List<string> { HeadingText.TopLevel(SectionHeadings.ScenarioObjective), string.Empty, "- Scenario: region_vs_region" };
        if (ownHome.Length > 0)
        {
            lines.Add($"- Your home region: {ownHome}");
        }

        if (!enemyHomes.IsDefaultOrEmpty)
        {
            lines.Add($"- Enemy home regions: {string.Join(", ", enemyHomes)}");
        }

        string control = share is { } fraction
            ? string.Create(CultureInfo.InvariantCulture, $"Other sides and Neutral together holding enemy home region hexes with at least {SharePercent(fraction)}% of its original urban cells")
            : "Other sides and Neutral together holding every hex of the enemy home region";
        lines.Add($"- Knock an enemy out at the end of a turn by any of these:\n    (1) {control}, OR\n    (2) Eliminating all urban production (tactical urban hexes) in the enemy home region, OR\n    (3) Taking every city hex the enemy holds anywhere.");
        lines.Add("- Every home-region outline is always visible on the map.");
        return string.Join('\n', lines);
    }
}
