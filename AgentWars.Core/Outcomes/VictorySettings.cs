using AgentWars.Core.Logging;

namespace AgentWars.Core.Outcomes;

/// <summary>The win rule of a match and its turn limit.</summary>
/// <remarks>
/// <para>Purpose: Holds the rule and, for the limit rule, the number of turns.</para>
/// <para>When to use: In the match settings.</para>
/// <para>Expected outcome: Last side standing never has a limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rule">The win rule.</param>
/// <param name="TurnLimit">The turn limit, or null when the rule has none.</param>
public sealed record VictorySettings(VictoryRule Rule, int? TurnLimit)
{
    /// <summary>The turn limit that applies when a request names none or an unknown one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's default.</para>
    /// <para>When to use: By <see cref="ForRequest"/>.</para>
    /// <para>Expected outcome: 50.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultTurnLimit = 50;

    /// <summary>The turn limits that a request may name.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's options.</para>
    /// <para>When to use: By <see cref="ForRequest"/>.</para>
    /// <para>Expected outcome: 20, 30, 40, 50 and 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] TurnLimitOptions = [20, 30, 40, 50, 100];

    /// <summary>Makes the settings for a request.</summary>
    /// <remarks>
    /// <para>Purpose: Last side standing never has a limit. The other rule keeps a listed limit, and any other value becomes 50.</para>
    /// <para>When to use: When a match is created.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rule">The requested rule.</param>
    /// <param name="requestedLimit">The requested turn limit, or null.</param>
    public static VictorySettings ForRequest(VictoryRule rule, int? requestedLimit)
    {
        GameLog.Trace("Making the victory settings for {0}", rule);
        return rule != VictoryRule.MostCityHexesAtTurnLimit
            ? new VictorySettings(VictoryRule.LastSideStanding, null)
            : new VictorySettings(rule, requestedLimit is { } limit && TurnLimitOptions.Contains(limit) ? limit : DefaultTurnLimit);
    }

    /// <summary>Tells whether a turn limit is one of the offered limits.</summary>
    /// <remarks>
    /// <para>Purpose: A request to change the limit during a match is refused unless the limit is one of 20, 30, 40, 50 or 100.</para>
    /// <para>When to use: When the host checks a change of the victory rule.</para>
    /// <para>Expected outcome: True for an offered limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The turn limit.</param>
    /// <returns>Whether it is offered.</returns>
    public static bool IsOffered(int turns) => TurnLimitOptions.Contains(turns);
}
